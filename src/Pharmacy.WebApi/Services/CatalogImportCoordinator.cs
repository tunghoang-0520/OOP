using Pharmacy.Infrastructure.FileServices;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.WebApi.Services;

public sealed record CatalogImportSummary(
    int ImportedCount,
    int UpdatedCount,
    int SkippedCount,
    IReadOnlyList<object> Errors);

public sealed record GppAutoEnrichSummary(
    int TotalScanned,
    int EnrichedCount,
    int SkippedCount);

/// <summary>
/// Điều phối nghiệp vụ nhập danh mục thuốc/nhà cung cấp từ file Excel/CSV và làm giàu dữ liệu GPP,
/// tách khỏi CatalogController để giữ đúng nguyên lý Single Responsibility (SRP).
/// </summary>
public static class CatalogImportCoordinator
{
    public static GppAutoEnrichSummary AutoEnrichGppMetadata(CatalogService catalogService)
    {
        IReadOnlyList<DrugSummaryDto> allDrugs = catalogService.SearchDrugs(includeInactive: true);
        int enrichedCount = 0;
        int skippedCount = 0;

        foreach (DrugSummaryDto summary in allDrugs)
        {
            Drug? drug = catalogService.GetDrugByCode(summary.DrugCode);
            if (drug is null)
            {
                skippedCount++;
                continue;
            }

            GppEnrichmentResult enrichment = NationalDrugReferenceProvider.BuildGppEnrichment(drug);
            if (!enrichment.HasChanges)
            {
                skippedCount++;
                continue;
            }

            catalogService.UpdateDrug(
                drugId: drug.Id,
                drugName: drug.DrugName,
                drugGroupId: drug.DrugGroupId,
                activeIngredient: drug.ActiveIngredient,
                unit: drug.Unit,
                listPrice: drug.ListPrice,
                minimumStockLevel: drug.MinimumStockLevel,
                storageCondition: drug.StorageCondition,
                isReturnable: drug.IsReturnable,
                barcode: drug.Barcode,
                maximumStockLevel: drug.MaximumStockLevel,
                nationalDrugCode: enrichment.NationalDrugCode,
                registrationNumber: enrichment.RegistrationNumber,
                dosageForm: enrichment.DosageForm,
                concentration: enrichment.Concentration,
                manufacturer: enrichment.Manufacturer,
                countryOfOrigin: enrichment.CountryOfOrigin,
                isPrescriptionDrug: drug.IsPrescriptionDrug,
                shortName: enrichment.ShortName,
                storageLocation: enrichment.StorageLocation);
            enrichedCount++;
        }

        return new GppAutoEnrichSummary(allDrugs.Count, enrichedCount, skippedCount);
    }

    public static CatalogImportSummary ImportDrugs(CatalogService catalogService, Stream stream, string fileName)
    {
        IReadOnlyList<DrugImportRow> rows = DrugCatalogFileService.ParseImportFile(stream, fileName);

        int importedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;
        var errors = new List<object>();

        foreach (DrugImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, drugCode = row.DrugCode, message = row.ValidationError });
                continue;
            }

            try
            {
                bool existed = catalogService.GetDrugByCode(row.DrugCode) is not null;
                var drug = new Drug(
                    drugCode: row.DrugCode,
                    drugName: row.DrugName,
                    drugGroupId: row.DrugGroupId,
                    activeIngredient: row.ActiveIngredient,
                    unit: row.Unit,
                    listPrice: row.ListPrice,
                    minimumStockLevel: row.MinimumStockLevel,
                    storageCondition: row.StorageCondition,
                    isReturnable: row.IsReturnable,
                    barcode: row.Barcode,
                    nationalDrugCode: row.NationalDrugCode,
                    registrationNumber: row.RegistrationNumber,
                    dosageForm: row.DosageForm,
                    concentration: row.Concentration,
                    manufacturer: row.Manufacturer,
                    countryOfOrigin: row.CountryOfOrigin,
                    isPrescriptionDrug: row.IsPrescriptionDrug,
                    shortName: row.ShortName,
                    storageLocation: row.StorageLocation);

                ApplyAutoGppEnrichment(drug);
                catalogService.ImportDrugUpsert(drug);
                if (existed)
                {
                    updatedCount++;
                }
                else
                {
                    importedCount++;
                }
            }
            catch (PharmacyDomainException ex)
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, drugCode = row.DrugCode, message = ex.Message });
            }
        }

        return new CatalogImportSummary(importedCount, updatedCount, skippedCount, errors);
    }

    public static CatalogImportSummary ImportSuppliers(CatalogService catalogService, Stream stream, string fileName)
    {
        IReadOnlyList<SupplierImportRow> rows = SupplierCatalogFileService.ParseImportFile(stream, fileName);

        Dictionary<string, SupplierGroup> groupByCode = catalogService
            .GetSupplierGroups(includeInactive: true)
            .ToDictionary(g => g.GroupCode, StringComparer.OrdinalIgnoreCase);

        Dictionary<string, Supplier> existingByCode = catalogService
            .GetSuppliers(includeInactive: true)
            .ToDictionary(s => s.SupplierCode, StringComparer.OrdinalIgnoreCase);

        int importedCount = 0;
        int updatedCount = 0;
        int skippedCount = 0;
        var errors = new List<object>();

        foreach (SupplierImportRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.ValidationError))
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, supplierCode = row.SupplierCode, message = row.ValidationError });
                continue;
            }

            try
            {
                int? resolvedGroupId = ResolveSupplierGroupId(row, groupByCode);

                if (existingByCode.TryGetValue(row.SupplierCode, out Supplier? existing))
                {
                    catalogService.UpdateSupplier(
                        supplierId: existing.Id,
                        supplierName: row.SupplierName,
                        taxCode: row.TaxCode,
                        phoneNumber: row.PhoneNumber,
                        email: row.Email,
                        address: row.Address,
                        supplierGroupId: resolvedGroupId ?? existing.SupplierGroupId,
                        contactPerson: row.ContactPerson,
                        paymentTermDays: row.PaymentTermDays);
                    updatedCount++;
                }
                else
                {
                    var supplier = new Supplier(
                        supplierCode: row.SupplierCode,
                        supplierName: row.SupplierName,
                        taxCode: row.TaxCode,
                        phoneNumber: row.PhoneNumber,
                        email: row.Email,
                        address: row.Address,
                        supplierGroupId: resolvedGroupId,
                        contactPerson: row.ContactPerson,
                        paymentTermDays: row.PaymentTermDays);
                    catalogService.CreateSupplier(supplier);
                    existingByCode[row.SupplierCode] = supplier;
                    importedCount++;
                }
            }
            catch (PharmacyDomainException ex)
            {
                skippedCount++;
                errors.Add(new { row = row.RowNumber, supplierCode = row.SupplierCode, message = ex.Message });
            }
        }

        return new CatalogImportSummary(importedCount, updatedCount, skippedCount, errors);
    }

    private static int? ResolveSupplierGroupId(
        SupplierImportRow row,
        IReadOnlyDictionary<string, SupplierGroup> groupByCode)
    {
        if (row.SupplierGroupId.HasValue || string.IsNullOrWhiteSpace(row.GroupCode))
        {
            return row.SupplierGroupId;
        }

        if (!groupByCode.TryGetValue(row.GroupCode, out SupplierGroup? group))
        {
            throw new ValidationDomainException($"Không tìm thấy nhóm nhà cung cấp có mã '{row.GroupCode}'.");
        }

        return group.Id;
    }

    public static void ApplyAutoGppEnrichment(Drug drug)
    {
        GppEnrichmentResult enrichment = NationalDrugReferenceProvider.BuildGppEnrichment(drug);
        if (!enrichment.HasChanges)
        {
            return;
        }

        drug.UpdateDetails(
            drug.DrugName,
            drug.DrugGroupId,
            drug.ActiveIngredient,
            drug.Unit,
            storageCondition: drug.StorageCondition,
            isReturnable: drug.IsReturnable,
            barcode: drug.Barcode,
            nationalDrugCode: enrichment.NationalDrugCode,
            registrationNumber: enrichment.RegistrationNumber,
            dosageForm: enrichment.DosageForm,
            concentration: enrichment.Concentration,
            manufacturer: enrichment.Manufacturer,
            countryOfOrigin: enrichment.CountryOfOrigin,
            isPrescriptionDrug: drug.IsPrescriptionDrug,
            shortName: enrichment.ShortName,
            storageLocation: enrichment.StorageLocation);
    }
}
