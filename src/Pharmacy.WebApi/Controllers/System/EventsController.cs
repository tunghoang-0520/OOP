using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Patterns;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;
using Pharmacy.WebApi.Services;

namespace Pharmacy.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/events")]
public sealed class EventsController : ControllerBase
{
    private readonly ISystemConfigProvider _systemConfigProvider;
    private readonly LowStockAlertObserver _lowStockObserver;
    private readonly NearExpiryAlertObserver _nearExpiryObserver;
    private readonly DashboardMetricsObserver _dashboardObserver;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly InventoryBatchService _batchService;
    private readonly RealtimeEventBroadcaster _broadcaster;
    private readonly ICurrentUserContext _userContext;

    public EventsController(
        ISystemConfigProvider systemConfigProvider,
        LowStockAlertObserver lowStockObserver,
        NearExpiryAlertObserver nearExpiryObserver,
        DashboardMetricsObserver dashboardObserver,
        IInventoryQueryService inventoryQueryService,
        InventoryBatchService batchService,
        RealtimeEventBroadcaster broadcaster,
        ICurrentUserContext userContext)
    {
        _systemConfigProvider = systemConfigProvider;
        _lowStockObserver = lowStockObserver;
        _nearExpiryObserver = nearExpiryObserver;
        _dashboardObserver = dashboardObserver;
        _inventoryQueryService = inventoryQueryService;
        _batchService = batchService;
        _broadcaster = broadcaster;
        _userContext = userContext;
    }

    [HttpGet("alerts")]
    public ActionResult<IReadOnlyList<InventoryAlertItem>> GetAlerts()
    {
        var alerts = new List<InventoryAlertItem>();
        alerts.AddRange(_lowStockObserver.GetCurrentAlerts());
        alerts.AddRange(_nearExpiryObserver.GetCurrentAlerts());

        // Bổ sung quét thực tế từ DB để chuông cảnh báo luôn hiển thị ngay khi vừa đăng nhập
        IReadOnlyList<DrugSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
        foreach (DrugSummaryDto d in drugs.Where(x => x.IsActive && x.TotalAvailableStock < x.MinimumStockLevel))
        {
            if (!alerts.Any(a => a.Category == "LOW_STOCK" && a.DrugId == d.DrugId))
            {
                alerts.Add(new InventoryAlertItem(
                    Category: "LOW_STOCK",
                    Severity: d.TotalAvailableStock == 0 ? InventoryAlertSeverity.Critical : InventoryAlertSeverity.Warning,
                    DrugId: d.DrugId,
                    Title: $"Tồn dưới định mức: {d.DrugName}",
                    Message: $"{d.DrugCode} — Tồn {d.TotalAvailableStock} {d.Unit} (ĐM tối thiểu {d.MinimumStockLevel}).",
                    OccurredAt: DateTime.Now));
            }
        }

        BatchManagementResult batches = _batchService.SearchBatches(
            referenceDate: DateTime.Today,
            warningDays: _systemConfigProvider.Current.NearExpiryWarningDays,
            onlyInStock: true,
            onlyNearExpiryOrExpired: true);

        foreach (BatchManagementItem b in batches.Items.Take(10))
        {
            if (!alerts.Any(a => a.Category == "NEAR_EXPIRY" && a.DrugId == b.Row.DrugId && a.Title.Contains(b.Row.BatchNumber, StringComparison.OrdinalIgnoreCase)))
            {
                alerts.Add(new InventoryAlertItem(
                    Category: "NEAR_EXPIRY",
                    Severity: b.IsExpired ? InventoryAlertSeverity.Critical : InventoryAlertSeverity.Warning,
                    DrugId: b.Row.DrugId,
                    Title: b.IsExpired ? $"Lô hết hạn: {b.Row.BatchNumber}" : $"Lô cận date: {b.Row.BatchNumber}",
                    Message: $"{b.Row.DrugName} • Tồn {b.Row.QuantityOnHand} {b.Row.Unit} • HSD {b.Row.ExpiryDate:dd/MM/yyyy} ({(b.IsExpired ? "Đã quá hạn" : $"Còn {Math.Max(0, b.DaysRemaining)} ngày")}).",
                    OccurredAt: DateTime.Now));
            }
        }

        return Ok(alerts
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.OccurredAt)
            .ToList());
    }

    [HttpGet("metrics")]
    public ActionResult<DashboardMetricsSnapshot> GetMetrics()
    {
        RoleGuard.RequireRoles(_userContext, UserRole.Admin, UserRole.Pharmacist);
        return Ok(_dashboardObserver.GetSnapshot());
    }

    [HttpGet("stream")]
    public async Task Stream(CancellationToken cancellationToken)
    {
        bool canReceiveSalesMetrics = _userContext.Role is UserRole.Admin or UserRole.Pharmacist;
        Response.Headers.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        (Guid clientId, var reader) = _broadcaster.Subscribe();
        try
        {
            string initJson = JsonSerializer.Serialize(new
            {
                eventName = "connected",
                payload = new { serverTime = DateTime.Now }
            });
            await Response.WriteAsync($"data: {initJson}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            await foreach (string message in reader.ReadAllAsync(cancellationToken))
            {
                if (!canReceiveSalesMetrics && message.Contains("\"metrics-updated\"", StringComparison.Ordinal))
                {
                    continue;
                }

                await Response.WriteAsync($"data: {message}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Client đóng kết nối SSE bình thường khi unmount
        }
        finally
        {
            _broadcaster.Unsubscribe(clientId);
        }
    }
}
