namespace Pharmacy.WinForms.Shell;

public interface ISearchableModule
{
    void ApplySearchKeyword(string keyword);
}

public sealed record DashboardKpiItem(
    string Title,
    string Value,
    string UnitSuffix,
    string BadgeText,
    string Subtitle,
    string AccentKind,
    float ProgressRatio,
    string? TargetModuleKey = null);

public sealed record DashboardBatchPreviewRow(
    string BatchNumber,
    string DrugName,
    string ActiveIngredientAndGroup,
    string SupplierDisplay,
    int QuantityOnHand,
    string Unit,
    DateTime ManufactureDate,
    DateTime ExpiryDate,
    int DaysRemaining,
    decimal CostPrice,
    decimal ListPrice,
    string StatusBadge);

public sealed record DashboardRecentDocItem(
    string Code,
    string StatusText,
    string PrimaryInfo,
    string SecondaryInfo,
    string AmountDisplay,
    string ActionLabel,
    string TargetModuleKey);

public sealed record DashboardScheduleItem(
    string Title,
    string DueText,
    string AmountDisplay,
    string ActionLabel,
    bool IsUrgent,
    string TargetModuleKey);

public sealed record ShellDashboardData(
    string BannerTitle,
    string BannerSubtitle,
    string UpdatedAtText,
    IReadOnlyList<DashboardKpiItem> Kpis,
    string GridTitle,
    string GridCountBadge,
    IReadOnlyList<DashboardBatchPreviewRow> Batches,
    string LeftFeedTitle,
    string LeftFeedActionLabel,
    string LeftFeedModuleKey,
    IReadOnlyList<DashboardRecentDocItem> RecentDocs,
    string RightFeedTitle,
    string RightFeedBadge,
    IReadOnlyList<DashboardScheduleItem> ScheduleItems,
    string RightFooterLabel,
    string RightFooterValue);
