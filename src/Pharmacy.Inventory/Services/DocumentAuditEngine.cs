using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Services;

public sealed record DocumentTypeBreakdown(
    string DocumentTypeCode,
    int Count,
    decimal TotalAmount,
    decimal CompletedAmount = 0m);

public sealed record DocumentAuditReport(
    int TotalDocumentCount,
    int CompletedCount,
    int DraftCount,
    int CancelledCount,
    decimal CompletedTotalAmount,
    IReadOnlyList<DocumentTypeBreakdown> BreakdownByType,
    IReadOnlyList<DocumentLedgerSummary> Summaries);

/// <summary>
/// Động cơ kiểm toán chứng từ đa hình xuyên phân hệ (Cross-Module LSP — Tiêu chí 4.4).
/// Nhận cả ImportReceipt/DisposalReceipt/SupplierDebtPayment (TV1) và Invoice/ReturnReceipt (TV2) qua BaseDocument với 0 cast.
/// </summary>
public sealed class DocumentAuditEngine
{
    public DocumentAuditReport GenerateAuditSummary(IEnumerable<BaseDocument> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);

        var summaries = new List<DocumentLedgerSummary>();
        var groupedByType = new Dictionary<string, (int Count, decimal Total, decimal Completed)>(StringComparer.OrdinalIgnoreCase);

        int completedCount = 0;
        int draftCount = 0;
        int cancelledCount = 0;
        decimal completedTotalAmount = 0m;

        foreach (BaseDocument doc in documents)
        {
            ArgumentNullException.ThrowIfNull(doc);

            doc.ValidateBusinessInvariants();
            DocumentLedgerSummary summary = doc.GetLedgerSummary();
            decimal amount = doc.CalculateTotalAmount();

            summaries.Add(summary);

            decimal completedDelta = 0m;
            switch (summary.Status)
            {
                case DocumentStatus.Completed:
                    completedCount++;
                    completedTotalAmount += amount;
                    completedDelta = amount;
                    break;
                case DocumentStatus.Draft:
                    draftCount++;
                    break;
                case DocumentStatus.Cancelled:
                    cancelledCount++;
                    break;
            }

            if (groupedByType.TryGetValue(summary.DocumentTypeCode, out var current))
            {
                groupedByType[summary.DocumentTypeCode] = (current.Count + 1, current.Total + amount, current.Completed + completedDelta);
            }
            else
            {
                groupedByType[summary.DocumentTypeCode] = (1, amount, completedDelta);
            }
        }

        var breakdowns = groupedByType
            .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kvp => new DocumentTypeBreakdown(kvp.Key, kvp.Value.Count, kvp.Value.Total, kvp.Value.Completed))
            .ToList()
            .AsReadOnly();

        return new DocumentAuditReport(
            TotalDocumentCount: summaries.Count,
            CompletedCount: completedCount,
            DraftCount: draftCount,
            CancelledCount: cancelledCount,
            CompletedTotalAmount: completedTotalAmount,
            BreakdownByType: breakdowns,
            Summaries: summaries.AsReadOnly());
    }
}
