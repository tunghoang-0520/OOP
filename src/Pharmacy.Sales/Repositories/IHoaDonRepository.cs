using Pharmacy.Sales.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Sales.Repositories;

/// <summary>
/// Hợp đồng truy xuất dữ liệu Hóa đơn bán thuốc &amp; Chi tiết hóa đơn (hỗ trợ BR08, BR09, ACID xuyên PH).
/// </summary>
public interface IHoaDonRepository
{
    HoaDon? GetById(int hoaDonId, IUnitOfWork? uow = null);
    HoaDon? GetByCode(string maHoaDon, IUnitOfWork? uow = null);

    IReadOnlyList<HoaDon> Search(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? khachHangId = null,
        int? nguoiLapId = null,
        DocumentStatus? trangThai = null,
        bool? isPrescriptionSale = null,
        string? keyword = null,
        IUnitOfWork? uow = null);

    int Insert(HoaDon invoice, IUnitOfWork? uow = null);
    void UpdateStatusAndCancellation(HoaDon invoice, IUnitOfWork? uow = null);
}
