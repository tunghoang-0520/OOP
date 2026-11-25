using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Đơn thuốc bác sĩ (Rx) &amp; Chi tiết đơn thuốc (hỗ trợ BR06).
/// </summary>
public interface IDonThuocRepository
{
    DonThuoc? GetById(int donThuocId, IUnitOfWork? uow = null);
    DonThuoc? GetByCode(string maDonThuoc, IUnitOfWork? uow = null);

    IReadOnlyList<DonThuoc> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        PrescriptionStatus? trangThai = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    int Insert(DonThuoc prescription, IUnitOfWork? uow = null);
    void Update(DonThuoc prescription, IUnitOfWork? uow = null);

    void UpdateStatus(
        int donThuocId,
        PrescriptionStatus trangThai,
        string? ghiChu,
        DateTime updatedAt,
        IUnitOfWork? uow = null);
}
