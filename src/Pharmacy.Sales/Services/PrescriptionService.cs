using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dòng thuốc bác sĩ kê khi tiếp nhận Đơn thuốc Rx (UC06).
/// </summary>
public sealed record PrescriptionItemInput(
    int ThuocId,
    int SoLuongKe,
    string LieuDung,
    string? GhiChuCachDung = null);

/// <summary>
/// Dịch vụ tiếp nhận và quản lý Đơn thuốc Bác sĩ (Rx — UC06, BR06, BR07).
/// Chỉ cho phép Admin và Pharmacist thao tác qua RoleGuard ở đầu mỗi phương thức.
/// </summary>
public sealed class PrescriptionService
{
    private readonly IDonThuocRepository _donThuocRepo;
    private readonly IKhachHangRepository _khachHangRepo;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;

    public PrescriptionService(
        IDonThuocRepository donThuocRepo,
        IKhachHangRepository khachHangRepo,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(donThuocRepo);
        ArgumentNullException.ThrowIfNull(khachHangRepo);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _donThuocRepo = donThuocRepo;
        _khachHangRepo = khachHangRepo;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
    }

    public DonThuoc? GetById(int donThuocId)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (donThuocId <= 0)
        {
            throw new ValidationDomainException("Mã đơn thuốc phải lớn hơn 0.");
        }

        return _donThuocRepo.GetById(donThuocId);
    }

    public IReadOnlyList<DonThuoc> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        PrescriptionStatus? trangThai = null,
        string? keyword = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return _donThuocRepo.Search(fromDate, toDate, khachHangId, trangThai, keyword);
    }

    public IReadOnlyList<DonThuoc> GetValidPendingForCustomer(int khachHangId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (khachHangId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        DateTime checkDate = asOfDate ?? DateTime.Now;
        IReadOnlyList<DonThuoc> pending = _donThuocRepo.Search(
            khachHangId: khachHangId,
            trangThai: PrescriptionStatus.Pending);

        return pending
            .Where(rx => rx.IsValidForDispensing(checkDate))
            .ToList()
            .AsReadOnly();
    }

    public DonThuoc CreatePrescription(
        string maDonThuoc,
        int khachHangId,
        string bacSiKeDon,
        string coSoYTe,
        string chanDoan,
        DateTime ngayKeDon,
        IReadOnlyList<PrescriptionItemInput> items,
        string? ghiChu = null,
        DateTime? ngayLap = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        int actorUserId = RoleGuard.RequireAuthenticatedUserId(_userContext);

        if (items is null || items.Count == 0)
        {
            throw new ValidationDomainException("Đơn thuốc Rx phải có ít nhất một dòng thuốc kê đơn.");
        }

        if (!string.IsNullOrWhiteSpace(maDonThuoc) && _donThuocRepo.GetByCode(maDonThuoc.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã đơn thuốc '{maDonThuoc.Trim()}' đã tồn tại.");
        }

        KhachHang customer = _khachHangRepo.GetById(khachHangId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{khachHangId}.");

        if (!customer.IsActive)
        {
            throw new BusinessRuleException($"Khách hàng '{customer.HoTen}' đang ngừng hoạt động.");
        }

        DateTime createdAt = ngayLap ?? DateTime.Now;
        var prescription = new DonThuoc(
            maDonThuoc: maDonThuoc,
            khachHangId: khachHangId,
            nguoiLapId: actorUserId,
            bacSiKeDon: bacSiKeDon,
            coSoYTe: coSoYTe,
            chanDoan: chanDoan,
            ngayKeDon: ngayKeDon,
            ngayHetHanDon: ngayKeDon.Date.AddDays(DonThuoc.DefaultValidityDays),
            ngayLap: createdAt,
            trangThaiDon: PrescriptionStatus.Pending,
            ghiChu: ghiChu,
            createdAt: createdAt);

        foreach (PrescriptionItemInput item in items)
        {
            ThuocSummaryDto drug = _inventoryQueryService.GetDrugInfo(item.ThuocId)
                ?? throw new BusinessRuleException($"Không tìm thấy thuốc #{item.ThuocId} trong danh mục kho.");

            if (!drug.IsActive)
            {
                throw new BusinessRuleException($"Thuốc '{drug.TenThuoc}' đã ngừng kinh doanh.");
            }

            // BR07: Cảnh báo/chặn ngay nếu đơn Rx có thuốc chứa hoạt chất khách hàng dị ứng
            customer.EnsureNoAllergyConflict(drug.HoatChat);

            prescription.AddPrescribedDrug(
                thuocId: item.ThuocId,
                soLuongKe: item.SoLuongKe,
                lieuDung: item.LieuDung,
                ghiChuCachDung: item.GhiChuCachDung,
                now: createdAt);
        }

        prescription.ValidateBusinessInvariants();
        _donThuocRepo.Insert(prescription);
        return prescription;
    }

    public DonThuoc CancelPrescription(int donThuocId, string reason)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        DonThuoc prescription = _donThuocRepo.GetById(donThuocId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{donThuocId}.");

        DateTime now = DateTime.Now;
        prescription.Cancel(reason, now);
        _donThuocRepo.UpdateStatus(prescription.Id, prescription.TrangThaiDon, prescription.GhiChu, now);
        return prescription;
    }

    public DonThuoc MarkExpiredIfOverdue(int donThuocId, DateTime? asOfDate = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        DonThuoc prescription = _donThuocRepo.GetById(donThuocId)
            ?? throw new BusinessRuleException($"Không tìm thấy đơn thuốc #{donThuocId}.");

        DateTime checkDate = asOfDate ?? DateTime.Now;
        if (!prescription.IsExpired(checkDate))
        {
            throw new BusinessRuleException(
                $"Đơn thuốc {prescription.MaDonThuoc} vẫn còn hạn đến ngày {prescription.NgayHetHanDon:dd/MM/yyyy}.");
        }

        prescription.MarkExpired(checkDate);
        _donThuocRepo.UpdateStatus(prescription.Id, prescription.TrangThaiDon, prescription.GhiChu, checkDate);
        return prescription;
    }
}
