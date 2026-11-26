using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.Sales.Services;

/// <summary>
/// Dịch vụ quản lý Khách hàng, tiền sử dị ứng (BR07) và hạng điểm tích lũy (BR10).
/// Kiểm soát RBAC tại tầng Service: WarehouseManager chỉ được xem; Admin/Pharmacist được tạo và cập nhật.
/// </summary>
public sealed class CustomerService
{
    private readonly IKhachHangRepository _khachHangRepo;
    private readonly ICurrentUserContext _userContext;

    public CustomerService(IKhachHangRepository khachHangRepo, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(khachHangRepo);
        ArgumentNullException.ThrowIfNull(userContext);

        _khachHangRepo = khachHangRepo;
        _userContext = userContext;
    }

    public KhachHang? GetById(int khachHangId)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (khachHangId <= 0)
        {
            throw new ValidationDomainException("Mã khách hàng phải lớn hơn 0.");
        }

        return _khachHangRepo.GetById(khachHangId);
    }

    public KhachHang? GetByPhone(string phone)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ValidationDomainException("Số điện thoại cần tra cứu không được để trống.");
        }

        return _khachHangRepo.GetByPhone(phone.Trim());
    }

    public IReadOnlyList<KhachHang> Search(
        string? keyword = null,
        CustomerTier? hangThanhVien = null,
        bool? isActive = null)
    {
        RoleGuard.RequireAuthenticated(_userContext);
        return _khachHangRepo.Search(keyword, hangThanhVien, isActive);
    }

    public KhachHang CreateCustomer(
        string maKhachHang,
        string hoTen,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        DateTime? ngaySinh = null,
        string? tienSuDiUng = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        if (!string.IsNullOrWhiteSpace(maKhachHang) && _khachHangRepo.GetByCode(maKhachHang.Trim()) is not null)
        {
            throw new BusinessRuleException($"Mã khách hàng '{maKhachHang.Trim()}' đã tồn tại.");
        }

        var customer = new KhachHang(
            maKhachHang: maKhachHang,
            hoTen: hoTen,
            soDienThoai: soDienThoai,
            email: email,
            diaChi: diaChi,
            ngaySinh: ngaySinh,
            tienSuDiUng: tienSuDiUng,
            diemTichLuy: 0,
            isActive: true,
            createdAt: DateTime.Now);

        _khachHangRepo.Insert(customer);
        return customer;
    }

    public KhachHang UpdateCustomer(
        int khachHangId,
        string hoTen,
        string? soDienThoai = null,
        string? email = null,
        string? diaChi = null,
        DateTime? ngaySinh = null,
        string? tienSuDiUng = null)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        KhachHang customer = _khachHangRepo.GetById(khachHangId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{khachHangId}.");

        DateTime now = DateTime.Now;
        customer.UpdateContactInfo(hoTen, soDienThoai, email, diaChi, now);
        customer.UpdateMedicalProfile(ngaySinh, tienSuDiUng, now);

        _khachHangRepo.Update(customer);
        return customer;
    }

    public KhachHang SetCustomerActive(int khachHangId, bool isActive)
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);

        KhachHang customer = _khachHangRepo.GetById(khachHangId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{khachHangId}.");

        DateTime now = DateTime.Now;
        if (isActive)
        {
            customer.Activate(now);
        }
        else
        {
            customer.Deactivate(now);
        }

        _khachHangRepo.Update(customer);
        return customer;
    }

    public void EnsureNoAllergyConflict(int khachHangId, string activeIngredient)
    {
        RoleGuard.RequireAuthenticated(_userContext);

        KhachHang customer = _khachHangRepo.GetById(khachHangId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng #{khachHangId}.");

        customer.EnsureNoAllergyConflict(activeIngredient);
    }
}
