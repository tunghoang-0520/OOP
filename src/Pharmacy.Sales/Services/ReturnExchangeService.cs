using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

public sealed record ReturnExchangeItemRequest(
    int ThuocId,
    int LoThuocId,
    int SoLuongTra,
    bool CoHoanKho = true);

public sealed record CreateReturnExchangeRequest(
    string MaPhieuDoiTra,
    int HoaDonGocId,
    ReturnExchangeType LoaiGiaoDich,
    string LyDo,
    IReadOnlyList<ReturnExchangeItemRequest> Items,
    string? GhiChu = null,
    DateTime? ReturnDate = null);

public sealed record ReturnExchangeResult(
    PhieuDoiTra ReturnDocument,
    int PointsDeducted,
    int RestoredBatchCount);

public sealed record ReturnableInvoiceLineDto(
    int ThuocId,
    int LoThuocId,
    int SoLuongMua,
    int SoLuongDaTra,
    int SoLuongConDuocTra,
    decimal DonGiaBanLichSu);

/// <summary>
/// Dịch vụ Quản lý Đổi Trả Thuốc liên phân hệ TV2 ↔ TV1 (BFD 4.3, BR15).
/// Giao tiếp 100% qua Interface trong Pharmacy.Shared (IInventoryService.RestoreBatchStock, IUnitOfWork, IPharmacyEventBus),
/// tuyệt đối không tham chiếu trực tiếp Pharmacy.Inventory / SqlClient / WinForms.
/// </summary>
public sealed class ReturnExchangeService
{
    private readonly IPhieuDoiTraRepository _returnRepo;
    private readonly IHoaDonRepository _hoaDonRepo;
    private readonly IKhachHangRepository _khachHangRepo;
    private readonly IInventoryService _inventoryService;
    private readonly IUnitOfWork _uow;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;

    public ReturnExchangeService(
        IPhieuDoiTraRepository returnRepo,
        IHoaDonRepository hoaDonRepo,
        IKhachHangRepository khachHangRepo,
        IInventoryService inventoryService,
        IUnitOfWork uow,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(returnRepo);
        ArgumentNullException.ThrowIfNull(hoaDonRepo);
        ArgumentNullException.ThrowIfNull(khachHangRepo);
        ArgumentNullException.ThrowIfNull(inventoryService);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _returnRepo = returnRepo;
        _hoaDonRepo = hoaDonRepo;
        _khachHangRepo = khachHangRepo;
        _inventoryService = inventoryService;
        _uow = uow;
        _eventBus = eventBus;
        _userContext = userContext;
    }

    public PhieuDoiTra? GetById(int phieuDoiTraId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (phieuDoiTraId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả phải lớn hơn 0.");
        }

        return _returnRepo.GetById(phieuDoiTraId);
    }

    public IReadOnlyList<PhieuDoiTra> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? hoaDonGocId = null,
        ReturnExchangeType? loaiGiaoDich = null,
        DocumentStatus? trangThai = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new ValidationDomainException("Từ ngày lọc phiếu đổi trả không được lớn hơn đến ngày.");
        }

        return _returnRepo.Search(fromDate, toDate, hoaDonGocId, loaiGiaoDich, trangThai, keyword);
    }

    /// <summary>
    /// Nạp danh sách các dòng thuốc trên hóa đơn gốc kèm SL đã trả trước đó và SL tối đa còn được phép trả (BR15).
    /// </summary>
    public IReadOnlyList<ReturnableInvoiceLineDto> GetReturnableLinesForInvoice(int hoaDonGocId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (hoaDonGocId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn gốc phải lớn hơn 0.");
        }

        HoaDon invoice = _hoaDonRepo.GetById(hoaDonGocId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn gốc #{hoaDonGocId}.");

        if (invoice.TrangThai != DocumentStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Chỉ được lập đổi trả cho hóa đơn đang ở trạng thái Completed (hóa đơn {invoice.MaHoaDon} đang {invoice.TrangThai}) (BR15).");
        }

        IReadOnlyDictionary<int, int> returnedByBatch = _returnRepo.GetReturnedQuantitiesByInvoiceId(hoaDonGocId);

        var lines = new List<ReturnableInvoiceLineDto>(invoice.ChiTiet.Count);
        foreach (ChiTietHoaDon line in invoice.ChiTiet)
        {
            int alreadyReturned = returnedByBatch.GetValueOrDefault(line.LoThuocId, 0);
            int remaining = Math.Max(0, line.SoLuong - alreadyReturned);
            lines.Add(new ReturnableInvoiceLineDto(
                ThuocId: line.ThuocId,
                LoThuocId: line.LoThuocId,
                SoLuongMua: line.SoLuong,
                SoLuongDaTra: alreadyReturned,
                SoLuongConDuocTra: remaining,
                DonGiaBanLichSu: line.DonGiaBanLichSu));
        }

        return lines.AsReadOnly();
    }

    /// <summary>
    /// Lập và hoàn tất phiếu đổi trả trong 1 ACID Transaction xuyên phân hệ (BR15):
    /// RBAC (Admin/Pharmacist) → Kiểm tra hóa đơn Completed &amp; hạn &lt;= 7 ngày →
    /// Kiểm tra tổng SL trả cộng dồn &lt;= SL đã mua → BeginTransaction → Insert PhieuDoiTra + ChiTietDoiTra →
    /// Nếu CoHoanKho = true gọi IInventoryService.RestoreBatchStock (TV1) → Trừ điểm KH → Commit → Publish Events.
    /// </summary>
    public ReturnExchangeResult CreateAndCompleteReturn(CreateReturnExchangeRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.MaPhieuDoiTra))
        {
            throw new ValidationDomainException("Mã phiếu đổi trả không được để trống.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Phiếu đổi trả phải có ít nhất một dòng thuốc cần đổi trả.");
        }

        if (_returnRepo.GetByCode(request.MaPhieuDoiTra.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã phiếu đổi trả '{request.MaPhieuDoiTra.Trim()}' đã tồn tại.");
        }

        HoaDon originalInvoice = _hoaDonRepo.GetById(request.HoaDonGocId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn gốc #{request.HoaDonGocId} (BR15).");

        if (originalInvoice.TrangThai != DocumentStatus.Completed)
        {
            throw new BusinessRuleException(
                $"Chỉ cho phép đổi trả hóa đơn ở trạng thái Completed (hóa đơn {originalInvoice.MaHoaDon} đang {originalInvoice.TrangThai}) (BR15).");
        }

        DateTime returnDate = request.ReturnDate ?? DateTime.Now;
        var returnDoc = new PhieuDoiTra(
            maPhieuDoiTra: request.MaPhieuDoiTra,
            hoaDonGocId: originalInvoice.Id,
            ngayLap: returnDate,
            nguoiLapId: actorUserId,
            loaiGiaoDich: request.LoaiGiaoDich,
            lyDo: request.LyDo,
            khachHangId: originalInvoice.KhachHangId,
            ghiChu: request.GhiChu,
            createdAt: returnDate);

        // BR15: Kiểm tra hạn đổi trả <= 7 ngày kể từ ngày lập hóa đơn gốc
        returnDoc.EnsureWithinReturnWindow(originalInvoice.NgayLap);

        IReadOnlyDictionary<int, int> alreadyReturnedByBatch = _returnRepo.GetReturnedQuantitiesByInvoiceId(originalInvoice.Id);
        Dictionary<int, ChiTietHoaDon> originalLinesByBatch = originalInvoice.ChiTiet.ToDictionary(x => x.LoThuocId);

        var restoreRequests = new List<BatchRestoreRequest>();
        foreach (ReturnExchangeItemRequest item in request.Items)
        {
            if (item.SoLuongTra <= 0)
            {
                throw new ValidationDomainException("Số lượng đổi trả của từng dòng phải lớn hơn 0.");
            }

            if (!originalLinesByBatch.TryGetValue(item.LoThuocId, out ChiTietHoaDon? origLine)
                || origLine.ThuocId != item.ThuocId)
            {
                throw new BusinessRuleException(
                    $"Lô thuốc #{item.LoThuocId} (Thuốc #{item.ThuocId}) không tồn tại trên hóa đơn gốc {originalInvoice.MaHoaDon} (BR15).");
            }

            int alreadyReturned = alreadyReturnedByBatch.GetValueOrDefault(item.LoThuocId, 0);
            int remainingQty = origLine.SoLuong - alreadyReturned;
            if (item.SoLuongTra > remainingQty)
            {
                throw new BusinessRuleException(
                    $"Số lượng đổi trả ({item.SoLuongTra}) cho lô #{item.LoThuocId} vượt quá số lượng còn được phép trả ({remainingQty}, đã mua {origLine.SoLuong}, đã trả trước đó {alreadyReturned}) (BR15).");
            }

            returnDoc.AddLineItem(
                thuocId: origLine.ThuocId,
                loThuocId: origLine.LoThuocId,
                soLuongTra: item.SoLuongTra,
                donGiaHoanLichSu: origLine.DonGiaBanLichSu,
                coHoanKho: item.CoHoanKho,
                now: returnDate);

            if (item.CoHoanKho)
            {
                restoreRequests.Add(new BatchRestoreRequest(origLine.LoThuocId, item.SoLuongTra));
            }
        }

        int pointsDeducted = 0;
        KhachHang? updatedCustomer = null;
        CustomerTier? previousTier = null;

        _uow.BeginTransaction();
        try
        {
            returnDoc.Complete(returnDate);
            _returnRepo.Insert(returnDoc, _uow);

            // Gọi TV1 hoàn tồn kho đúng từng LoThuocId nếu có dòng CoHoanKho = true
            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests.AsReadOnly(), _uow);
            }

            // Trừ điểm tích lũy khách hàng tương ứng với số tiền hoàn trả (BR10 + BR15)
            if (originalInvoice.KhachHangId.HasValue && returnDoc.TongTienHoan > 0m)
            {
                KhachHang? customer = _khachHangRepo.GetById(originalInvoice.KhachHangId.Value, _uow);
                if (customer is not null)
                {
                    int pointsToDeduct = KhachHang.CalculatePointsFromAmount(returnDoc.TongTienHoan);
                    if (pointsToDeduct > 0)
                    {
                        previousTier = customer.HangThanhVien;
                        pointsDeducted = customer.DeductPoints(pointsToDeduct, returnDate);
                        _khachHangRepo.UpdateLoyalty(
                            customer.Id,
                            customer.DiemTichLuy,
                            customer.HangThanhVien,
                            returnDate,
                            _uow);
                        updatedCustomer = customer;
                    }
                }
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        // Chỉ publish sự kiện sau khi ACID Transaction đã Commit thành công
        _eventBus.Publish(new ReturnExchangeCompletedEvent(
            PhieuDoiTraId: returnDoc.Id,
            MaPhieuDoiTra: returnDoc.MaPhieuDoiTra,
            HoaDonGocId: returnDoc.HoaDonGocId,
            KhachHangId: returnDoc.KhachHangId,
            TongTienHoan: returnDoc.TongTienHoan,
            HasRestoredStock: restoreRequests.Count > 0,
            CompletedAt: returnDate));

        if (updatedCustomer is not null && previousTier.HasValue && previousTier.Value != updatedCustomer.HangThanhVien)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                KhachHangId: updatedCustomer.Id,
                MaKhachHang: updatedCustomer.MaKhachHang,
                HoTen: updatedCustomer.HoTen,
                PreviousTier: previousTier.Value,
                NewTier: updatedCustomer.HangThanhVien,
                CurrentPoints: updatedCustomer.DiemTichLuy,
                ChangedAt: returnDate));
        }

        return new ReturnExchangeResult(
            ReturnDocument: returnDoc,
            PointsDeducted: pointsDeducted,
            RestoredBatchCount: restoreRequests.Count);
    }

    /// <summary>
    /// Hủy phiếu đổi trả (BR15): chỉ Admin được phép hủy (trong vòng 24 giờ đối với phiếu Completed).
    /// </summary>
    public PhieuDoiTra CancelReturn(int phieuDoiTraId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);

        if (phieuDoiTraId <= 0)
        {
            throw new ValidationDomainException("Mã phiếu đổi trả cần hủy phải lớn hơn 0.");
        }

        PhieuDoiTra returnDoc = _returnRepo.GetById(phieuDoiTraId)
            ?? throw new BusinessRuleException($"Không tìm thấy phiếu đổi trả #{phieuDoiTraId}.");

        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;
        bool wasCompleted = returnDoc.TrangThai == DocumentStatus.Completed;
        returnDoc.Cancel(UserRole.Admin, effectiveCancelTime, reason);

        _uow.BeginTransaction();
        try
        {
            _returnRepo.UpdateStatus(returnDoc, _uow);

            // Nếu hủy phiếu đã Completed của khách hàng thành viên, cộng hoàn lại điểm đã bị trừ trước đó
            if (wasCompleted && returnDoc.KhachHangId.HasValue && returnDoc.TongTienHoan > 0m)
            {
                KhachHang? customer = _khachHangRepo.GetById(returnDoc.KhachHangId.Value, _uow);
                if (customer is not null)
                {
                    int earnedBack = customer.EarnPoints(returnDoc.TongTienHoan, effectiveCancelTime);
                    if (earnedBack > 0)
                    {
                        _khachHangRepo.UpdateLoyalty(
                            customer.Id,
                            customer.DiemTichLuy,
                            customer.HangThanhVien,
                            effectiveCancelTime,
                            _uow);
                    }
                }
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        _eventBus.Publish(new ReturnExchangeCancelledEvent(
            PhieuDoiTraId: returnDoc.Id,
            MaPhieuDoiTra: returnDoc.MaPhieuDoiTra,
            HoaDonGocId: returnDoc.HoaDonGocId,
            TongTienHoan: returnDoc.TongTienHoan,
            CancelledAt: effectiveCancelTime));

        return returnDoc;
    }
}
