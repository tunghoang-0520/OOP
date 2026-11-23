using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IThuocRepo
{
    IReadOnlyList<NhomThuoc> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null);
    NhomThuoc? GetGroupById(int nhomThuocId, IUnitOfWork? uow = null);
    int AddGroup(NhomThuoc nhomThuoc, IUnitOfWork? uow = null);
    void UpdateGroup(NhomThuoc nhomThuoc, IUnitOfWork? uow = null);

    Thuoc? GetById(int thuocId, IUnitOfWork? uow = null);
    Thuoc? GetByCode(string maThuoc, IUnitOfWork? uow = null);
    ThuocSummaryDto? GetSummaryById(int thuocId, DateTime? asOfDate = null, IUnitOfWork? uow = null);
    IReadOnlyList<ThuocSummaryDto> Search(
        string? keyword = null,
        int? nhomThuocId = null,
        bool? isPrescriptionOnly = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null);

    int Add(Thuoc thuoc, IUnitOfWork? uow = null);
    void Update(Thuoc thuoc, IUnitOfWork? uow = null);
}
