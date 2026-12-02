using Pharmacy.Inventory.Domain;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IDrugRepository
{
    IReadOnlyList<DrugCategory> GetAllGroups(bool includeInactive = false, IUnitOfWork? uow = null);
    DrugCategory? GetGroupById(int drugGroupId, IUnitOfWork? uow = null);
    int AddGroup(DrugCategory drugGroup, IUnitOfWork? uow = null);
    void UpdateGroup(DrugCategory drugGroup, IUnitOfWork? uow = null);

    Drug? GetById(int drugId, IUnitOfWork? uow = null);
    Drug? GetByCode(string drugCode, IUnitOfWork? uow = null);
    Drug? GetByBarcode(string barcode, IUnitOfWork? uow = null);
    DrugSummaryDto? GetSummaryById(int drugId, DateTime? asOfDate = null, IUnitOfWork? uow = null);
    IReadOnlyList<DrugSummaryDto> Search(
        string? keyword = null,
        int? drugGroupId = null,
        bool onlyBelowMinimum = false,
        bool includeInactive = false,
        DateTime? asOfDate = null,
        IUnitOfWork? uow = null,
        bool? isPrescriptionDrug = null);

    int Add(Drug drug, IUnitOfWork? uow = null);
    void Update(Drug drug, IUnitOfWork? uow = null);
}
