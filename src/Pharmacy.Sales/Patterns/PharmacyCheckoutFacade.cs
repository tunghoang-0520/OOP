using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// Một dòng thuốc khách hàng yêu cầu mua tại quầy POS.
/// </summary>
public sealed record SaleItemRequest(int ThuocId, int Quantity);

/// <summary>
/// Yêu cầu thanh toán hóa đơn bán lẻ OTC/Rx đi qua GoF Facade.
/// </summary>
public sealed record CompleteSaleRequest(
    string MaHoaDon,
    IReadOnlyList<SaleItemRequest> Items,
    int? KhachHangId = null,
    int? DonThuocId = null,
    string? DiscountStrategyCode = null,
    PaymentMethod PaymentMethod = PaymentMethod.Cash,
    string? GhiChu = null,
    DateTime? SaleDate = null);

/// <summary>
/// Kết quả sau khi hoàn tất giao dịch bán thuốc nguyên tử xuyên phân hệ TV2 ↔ TV1.
/// </summary>
public sealed record CompleteSaleResult(
    HoaDon Invoice,
    int PointsEarned,
    CustomerTier? PreviousTier,
    CustomerTier? CurrentTier);

/// <summary>
/// GoF Facade cầu nối xuyên phân hệ TV2 ↔ TV1 điều phối toàn bộ giao dịch Bán thuốc (UC07)
/// và Hủy hóa đơn hoàn kho (UC08) trong duy nhất 1 ACID Transaction (IUnitOfWork).
/// Chỉ phụ thuộc vào Interface trong Pharmacy.Shared (0 tham chiếu Pharmacy.Inventory / SQL / WinForms).
/// </summary>
public sealed class PharmacyCheckoutFacade
{
    private readonly IInventoryService _inventoryService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly IHoaDonRepository _hoaDonRepo;
    private readonly IDonThuocRepository _donThuocRepo;
    private readonly IKhachHangRepository _khachHangRepo;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly IUnitOfWork _uow;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;

    public PharmacyCheckoutFacade(
        IInventoryService inventoryService,
        IInventoryQueryService inventoryQueryService,
        IHoaDonRepository hoaDonRepo,
        IDonThuocRepository donThuocRepo,
        IKhachHangRepository khachHangRepo,
        DiscountStrategyResolver discountStrategyResolver,
        IUnitOfWork uow,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(inventoryService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(hoaDonRepo);
        ArgumentNullException.ThrowIfNull(donThuocRepo);
        ArgumentNullException.ThrowIfNull(khachHangRepo);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(uow);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _inventoryService = inventoryService;
        _inventoryQueryService = inventoryQueryService;
        _hoaDonRepo = hoaDonRepo;
        _donThuocRepo = donThuocRepo;
        _khachHangRepo = khachHangRepo;
        _discountStrategyResolver = discountStrategyResolver;
        _uow = uow;
        _eventBus = eventBus;
        _userContext = userContext;
    }

    /// <summary>
    /// UC07: Bán thuốc OTC/Rx xuyên phân hệ TV2 → TV1:
    /// RBAC (Admin/Pharmacist) → BR07 (dị ứng) → BR06 (đơn Rx ≤ 5 ngày, ≤ SL kê) →
    /// BeginTransaction → AllocateAndDeductFefo (TV1) → Snapshot giá &amp; Strategy (BR08) →
    /// Insert HoaDon + Fulfill DonThuoc + EarnPoints KhachHang (BR10) → Commit → Publish Events.
    /// Bất kỳ lỗi nào ở giữa đều Rollback sạch cả tồn kho LoThuoc bên TV1 và rethrow.
    /// </summary>
    public CompleteSaleResult CompleteSale(CompleteSaleRequest request)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.MaHoaDon))
        {
            throw new ValidationDomainException("Mã hóa đơn không được để trống.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationDomainException("Hóa đơn bán thuốc phải có ít nhất một dòng thuốc.");
        }

        DateTime saleDate = request.SaleDate ?? DateTime.Now;

        // Gộp các dòng trùng ThuocId để phân bổ FEFO & đối chiếu đơn Rx chính xác
        var mergedItems = new Dictionary<int, int>();
        var orderedDrugIds = new List<int>();
        foreach (SaleItemRequest item in request.Items)
        {
            if (item.ThuocId <= 0)
            {
                throw new ValidationDomainException("Mã thuốc cần bán phải lớn hơn 0.");
            }

            if (item.Quantity <= 0)
            {
                throw new ValidationDomainException("Số lượng bán của từng thuốc phải lớn hơn 0.");
            }

            if (mergedItems.TryGetValue(item.ThuocId, out int existingQty))
            {
                mergedItems[item.ThuocId] = checked(existingQty + item.Quantity);
            }
            else
            {
                mergedItems[item.ThuocId] = item.Quantity;
                orderedDrugIds.Add(item.ThuocId);
            }
        }

        IDiscountStrategy discountStrategy = _discountStrategyResolver.Resolve(request.DiscountStrategyCode);
        if (discountStrategy is CatalogPromotionDiscountStrategy catalogPromotion
            && !catalogPromotion.Promotion.IsEffectiveOn(saleDate))
        {
            throw new BusinessRuleException(
                $"Chương trình khuyến mãi '{catalogPromotion.Promotion.MaKhuyenMai}' đang bị khóa hoặc đã hết hiệu lực tại ngày {saleDate:dd/MM/yyyy} (BR14).");
        }

        KhachHang? customer = null;
        if (request.KhachHangId.HasValue)
        {
            customer = _khachHangRepo.GetById(request.KhachHangId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{request.KhachHangId.Value}.");

            if (!customer.IsActive)
            {
                throw new BusinessRuleException($"Khách hàng '{customer.HoTen}' đang ở trạng thái ngừng hoạt động.");
            }
        }

        // Tra cứu thuốc qua IInventoryQueryService (ISP — chỉ đọc TV1), kiểm BR07 dị ứng & lọc thuốc Rx
        var drugMap = new Dictionary<int, ThuocSummaryDto>();
        var rxQuantitiesByDrug = new Dictionary<int, int>();
        foreach (int thuocId in orderedDrugIds)
        {
            ThuocSummaryDto drug = _inventoryQueryService.GetDrugInfo(thuocId)
                ?? throw new BusinessRuleException($"Không tìm thấy thông tin thuốc #{thuocId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.TenThuoc}' đã ngừng kinh doanh, không thể xuất bán.");
            }

            // BR07: Chặn bán nếu khách hàng dị ứng với hoạt chất của thuốc
            customer?.EnsureNoAllergyConflict(drug.HoatChat);

            drugMap[thuocId] = drug;
            if (drug.IsPrescriptionOnly)
            {
                rxQuantitiesByDrug[thuocId] = mergedItems[thuocId];
            }
        }

        // BR06: Kiểm tra bắt buộc đơn thuốc Rx hợp lệ (Pending, ≤ 5 ngày, SL bán ≤ SL kê)
        DonThuoc? prescription = null;
        if (rxQuantitiesByDrug.Count > 0)
        {
            if (!request.DonThuocId.HasValue)
            {
                throw new BusinessRuleException(
                    "Hóa đơn chứa thuốc kê đơn (Rx), bắt buộc phải gắn đơn thuốc bác sĩ hợp lệ (BR06).");
            }

            prescription = _donThuocRepo.GetById(request.DonThuocId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc Rx #{request.DonThuocId.Value} (BR06).");

            if (customer is not null && prescription.KhachHangId != customer.Id)
            {
                throw new BusinessRuleException(
                    $"Đơn thuốc {prescription.MaDonThuoc} thuộc khách hàng #{prescription.KhachHangId}, không khớp khách hàng đang mua #{customer.Id} (BR06).");
            }

            prescription.ValidateMatchesSaleItems(rxQuantitiesByDrug, saleDate);
        }
        else if (request.DonThuocId.HasValue)
        {
            prescription = _donThuocRepo.GetById(request.DonThuocId.Value)
                ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{request.DonThuocId.Value}.");

            if (customer is not null && prescription.KhachHangId != customer.Id)
            {
                throw new BusinessRuleException(
                    $"Đơn thuốc {prescription.MaDonThuoc} không thuộc khách hàng #{customer.Id}.");
            }

            prescription.EnsureValidForDispensing(saleDate);
        }

        CustomerTier? previousTier = customer?.HangThanhVien;
        int pointsEarned = 0;
        HoaDon invoice;

        _uow.BeginTransaction();
        try
        {
            invoice = new HoaDon(
                maHoaDon: request.MaHoaDon,
                ngayLap: saleDate,
                nguoiLapId: actorUserId,
                khachHangId: customer?.Id,
                donThuocId: prescription?.Id,
                phuongThucThanhToan: request.PaymentMethod,
                ghiChu: request.GhiChu,
                createdAt: saleDate);

            // Gọi TV1 phân bổ và trừ kho theo FEFO trong CÙNG IUnitOfWork Transaction
            foreach (int thuocId in orderedDrugIds)
            {
                ThuocSummaryDto drug = drugMap[thuocId];
                int quantity = mergedItems[thuocId];

                IReadOnlyList<BatchAllocationResult> allocations =
                    _inventoryService.AllocateAndDeductFefo(thuocId, quantity, saleDate, _uow);

                if (allocations is null || allocations.Count == 0)
                {
                    throw new InsufficientStockException(thuocId, quantity, 0);
                }

                foreach (BatchAllocationResult batchAlloc in allocations)
                {
                    invoice.AddLineItem(
                        thuocId: batchAlloc.ThuocId,
                        loThuocId: batchAlloc.LoThuocId,
                        soLuong: batchAlloc.SoLuongXuat,
                        donGiaBanLichSu: drug.GiaBanNiemYet,
                        donGiaVonLichSu: batchAlloc.GiaNhapLichSu,
                        now: saleDate);
                }
            }

            // Áp dụng GoF Strategy giảm giá & bảo toàn bất biến BR08
            invoice.ApplyDiscount(discountStrategy, customer, saleDate);

            // BR10: Tích điểm & tự động thăng hạng nếu có khách hàng thành viên
            if (customer is not null)
            {
                pointsEarned = customer.EarnPoints(invoice.TongThanhToan, saleDate);
            }

            invoice.Complete(pointsEarned, saleDate);

            // Lưu Hóa đơn + Chi tiết trong cùng Transaction
            _hoaDonRepo.Insert(invoice, _uow);

            // Đánh dấu Đơn thuốc Rx đã cấp phát
            if (prescription is not null)
            {
                prescription.MarkFulfilled(saleDate, saleDate);
                _donThuocRepo.UpdateStatus(
                    prescription.Id,
                    prescription.TrangThaiDon,
                    prescription.GhiChu,
                    saleDate,
                    _uow);
            }

            // Cập nhật điểm & hạng khách hàng trong cùng Transaction
            if (customer is not null && pointsEarned > 0)
            {
                _khachHangRepo.UpdateLoyalty(
                    customer.Id,
                    customer.DiemTichLuy,
                    customer.HangThanhVien,
                    saleDate,
                    _uow);
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        // Chỉ phát sự kiện sau khi Transaction Commit thành công
        _eventBus.Publish(new InvoiceCompletedEvent(
            HoaDonId: invoice.Id,
            MaHoaDon: invoice.MaHoaDon,
            KhachHangId: invoice.KhachHangId,
            TongThanhToan: invoice.TongThanhToan,
            CompletedAt: saleDate));

        if (prescription is not null)
        {
            _eventBus.Publish(new PrescriptionFulfilledEvent(
                DonThuocId: prescription.Id,
                MaDonThuoc: prescription.MaDonThuoc,
                HoaDonId: invoice.Id,
                KhachHangId: prescription.KhachHangId,
                FulfilledAt: saleDate));
        }

        if (customer is not null && previousTier.HasValue && customer.HangThanhVien != previousTier.Value)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                KhachHangId: customer.Id,
                MaKhachHang: customer.MaKhachHang,
                HoTen: customer.HoTen,
                PreviousTier: previousTier.Value,
                NewTier: customer.HangThanhVien,
                CurrentPoints: customer.DiemTichLuy,
                ChangedAt: saleDate));
        }

        return new CompleteSaleResult(
            Invoice: invoice,
            PointsEarned: pointsEarned,
            PreviousTier: previousTier,
            CurrentTier: customer?.HangThanhVien);
    }

    /// <summary>
    /// UC08: Hủy Hóa đơn &amp; Hoàn tồn kho xuyên phân hệ TV2 → TV1:
    /// RBAC (chỉ Admin) → State Guard BR09 (cấm hủy 2 lần, ≤ 24 giờ) →
    /// BeginTransaction → Update HoaDon=Cancelled → RestoreBatchStock (TV1) → DeductPoints KhachHang → Commit → Publish Event.
    /// Lỗi ở bất kỳ bước nào đều Rollback sạch 100% và rethrow.
    /// </summary>
    public HoaDon CancelInvoice(int hoaDonId, string reason, DateTime? cancelTime = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (hoaDonId <= 0)
        {
            throw new ValidationDomainException("Mã hóa đơn cần hủy phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationDomainException("Lý do hủy hóa đơn không được để trống.");
        }

        HoaDon invoice = _hoaDonRepo.GetById(hoaDonId)
            ?? throw new BusinessRuleException($"Không tìm thấy hóa đơn #{hoaDonId}.");

        bool wasCompleted = invoice.TrangThai == DocumentStatus.Completed;
        DateTime effectiveCancelTime = cancelTime ?? DateTime.Now;

        // BR09 State Guard: cấm hủy lần 2, kiểm tra Admin & thời hạn 24 giờ
        invoice.Cancel(_userContext.Role!.Value, actorUserId, effectiveCancelTime, reason);

        IReadOnlyList<BatchRestoreRequest> restoreRequests = wasCompleted
            ? invoice.ChiTiet
                .Select(line => new BatchRestoreRequest(line.LoThuocId, line.SoLuong))
                .ToList()
                .AsReadOnly()
            : Array.Empty<BatchRestoreRequest>();

        KhachHang? customer = null;
        CustomerTier? previousTier = null;
        if (wasCompleted && invoice.KhachHangId.HasValue && invoice.DiemTichLuyCong > 0)
        {
            customer = _khachHangRepo.GetById(invoice.KhachHangId.Value);
            previousTier = customer?.HangThanhVien;
        }

        _uow.BeginTransaction();
        try
        {
            _hoaDonRepo.UpdateStatusAndCancellation(invoice, _uow);

            if (restoreRequests.Count > 0)
            {
                _inventoryService.RestoreBatchStock(restoreRequests, _uow);
            }

            if (customer is not null && invoice.DiemTichLuyCong > 0)
            {
                int deducted = customer.DeductPoints(invoice.DiemTichLuyCong, effectiveCancelTime);
                if (deducted > 0)
                {
                    _khachHangRepo.UpdateLoyalty(
                        customer.Id,
                        customer.DiemTichLuy,
                        customer.HangThanhVien,
                        effectiveCancelTime,
                        _uow);
                }
            }

            _uow.Commit();
        }
        catch
        {
            _uow.Rollback();
            throw;
        }

        _eventBus.Publish(new InvoiceCancelledEvent(
            HoaDonId: invoice.Id,
            MaHoaDon: invoice.MaHoaDon,
            KhachHangId: invoice.KhachHangId,
            TongThanhToan: invoice.TongThanhToan,
            CancelledAt: effectiveCancelTime,
            Reason: invoice.LyDoHuy ?? reason.Trim()));

        if (customer is not null && previousTier.HasValue && customer.HangThanhVien != previousTier.Value)
        {
            _eventBus.Publish(new CustomerTierChangedEvent(
                KhachHangId: customer.Id,
                MaKhachHang: customer.MaKhachHang,
                HoTen: customer.HoTen,
                PreviousTier: previousTier.Value,
                NewTier: customer.HangThanhVien,
                CurrentPoints: customer.DiemTichLuy,
                ChangedAt: effectiveCancelTime));
        }

        return invoice;
    }
}
