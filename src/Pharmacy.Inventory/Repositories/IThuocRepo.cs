using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IThuocRepo
{
    IReadOnlyList<NhomThuoc> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null);
    NhomThuoc? GetGroupById(int drugGroupId, IUnitOfWork? uow = null);
    int AddGroup(NhomThuoc drugGroup, IUnitOfWork? uow = null);
    void UpdateGroup(NhomThuoc drugGroup, IUnitOfWork? uow = null);

    Thuoc? GetById(int drugId, IUnitOfWork? uow = null);
    Thuoc? GetByCode(string drugCode, IUnitOfWork? uow = null);
    ThuocSummaryDto? GetSummaryById(int drugId, DateTime? asOfDate = null, IUnitOfWork? uow = null);
    IReadOnlyList<ThuocSummaryDto> Search(
        string? keyword = null,
        int? drugGroupId = null,
        bool? isPrescriptionOnly = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null);

    int Add(Thuoc drug, IUnitOfWork? uow = null);
    void Update(Thuoc drug, IUnitOfWork? uow = null);
}
