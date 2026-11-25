using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Khách hàng (hỗ trợ BR07 dị ứng &amp; BR10 tích điểm/thăng hạng).
/// </summary>
public interface IKhachHangRepository
{
    KhachHang? GetById(int khachHangId, IUnitOfWork? uow = null);
    KhachHang? GetByCode(string maKhachHang, IUnitOfWork? uow = null);
    KhachHang? GetByPhone(string soDienThoai, IUnitOfWork? uow = null);

    IReadOnlyList<KhachHang> Search(
        string? keyword = null,
        CustomerTier? hangThanhVien = null,
        bool? isActive = null,
        IUnitOfWork? uow = null);

    int Insert(KhachHang customer, IUnitOfWork? uow = null);
    void Update(KhachHang customer, IUnitOfWork? uow = null);

    /// <summary>
    /// Cập nhật nguyên tử điểm tích lũy và hạng thành viên trong cùng IUnitOfWork Transaction với hóa đơn &amp; tồn kho TV1.
    /// </summary>
    void UpdateLoyalty(
        int khachHangId,
        int diemTichLuy,
        CustomerTier hangThanhVien,
        DateTime updatedAt,
        IUnitOfWork? uow = null);
}
