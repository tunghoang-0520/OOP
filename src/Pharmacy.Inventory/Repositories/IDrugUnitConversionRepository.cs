using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

public interface IDrugUnitConversionRepository
{
    IReadOnlyList<DrugUnitConversion> GetByDrugId(int drugId, IUnitOfWork? uow = null);

    IReadOnlyDictionary<int, IReadOnlyList<DrugUnitConversion>> GetAllGroupedByDrugId(IUnitOfWork? uow = null);

    DrugUnitConversion? GetByBarcode(string barcode, IUnitOfWork? uow = null);

    void ReplaceForDrug(int drugId, IReadOnlyList<DrugUnitConversion> conversions, IUnitOfWork? uow = null);
}
