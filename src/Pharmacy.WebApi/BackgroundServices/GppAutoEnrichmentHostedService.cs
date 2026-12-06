using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pharmacy.Infrastructure.FileServices;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;

namespace Pharmacy.WebApi.BackgroundServices;

/// <summary>
/// Background service tự động đối chiếu và điền bù các trường GPP / Dược Quốc Gia
/// còn trống cho danh mục thuốc khi hệ thống khởi động và định kỳ mỗi 6 giờ.
/// </summary>
public sealed class GppAutoEnrichmentHostedService : BackgroundService
{
    private static readonly TimeSpan SyncInterval = TimeSpan.FromHours(6);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GppAutoEnrichmentHostedService> _logger;

    public GppAutoEnrichmentHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<GppAutoEnrichmentHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Chạy ngay 1 lần khi hệ thống khởi động (sau 2s để API sẵn sàng nhận request trước)
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        RunSafeEnrichment();

        using var timer = new PeriodicTimer(SyncInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            RunSafeEnrichment();
        }
    }

    private void RunSafeEnrichment()
    {
        try
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            IDrugRepository drugRepo = scope.ServiceProvider.GetRequiredService<IDrugRepository>();

            IReadOnlyList<DrugSummaryDto> allDrugs = drugRepo.Search(includeInactive: true);
            int enrichedCount = 0;

            foreach (DrugSummaryDto summary in allDrugs)
            {
                Drug? drug = drugRepo.GetById(summary.DrugId);
                if (drug is null)
                {
                    continue;
                }

                GppEnrichmentResult enrichment = NationalDrugReferenceProvider.BuildGppEnrichment(drug);
                if (!enrichment.HasChanges)
                {
                    continue;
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

                drugRepo.Update(drug);
                enrichedCount++;
            }

            if (enrichedCount > 0)
            {
                _logger.LogInformation(
                    "GppAutoEnrichmentHostedService: Tự động bổ sung thông tin GPP cho {EnrichedCount}/{TotalCount} thuốc.",
                    enrichedCount,
                    allDrugs.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GppAutoEnrichmentHostedService: Bỏ qua chu kỳ tự động cập nhật GPP do lỗi kết nối/dữ liệu.");
        }
    }
}
