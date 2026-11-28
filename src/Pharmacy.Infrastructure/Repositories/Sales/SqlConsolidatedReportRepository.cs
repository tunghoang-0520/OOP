using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository báo cáo tối ưu dùng CTE &amp; JOIN (0 N+1 query, 0 nhân bản dòng, 100% SqlParameter)
/// cho BC03 (Doanh thu), BC04 (Khách hàng &amp; Đơn Rx) và BC05 (Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp TV1 ↔ TV2).
/// </summary>
public sealed class SqlConsolidatedReportRepository : IConsolidatedReportRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public SqlConsolidatedReportRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public IReadOnlyList<RevenueReportRow> GetRevenueReport(
        DateTime fromDate,
        DateTime toDate,
        int? createdByUserId = null,
        bool? isPrescriptionOnly = null,
        IUnitOfWork? uow = null)
    {
        DateTime toDateExclusive = NormalizeExclusiveEnd(toDate);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                WITH LineCogs AS (
                    SELECT item.InvoiceId,
                           SUM(CAST(item.Quantity AS DECIMAL(18,2)) * item.HistoricalCostPrice) AS TotalCogs
                    FROM dbo.InvoiceItem item
                    INNER JOIN dbo.Invoice inv ON inv.InvoiceId = item.InvoiceId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                    GROUP BY item.InvoiceId
                ),
                ReturnByInvoice AS (
                    SELECT rr.OriginalInvoiceId AS InvoiceId,
                           SUM(rr.TotalRefundAmount) AS ReturnRefundAmount
                    FROM dbo.ReturnReceipt rr
                    WHERE rr.Status = 2
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                    GROUP BY rr.OriginalInvoiceId
                ),
                RestoredCogsByInvoice AS (
                    SELECT rr.OriginalInvoiceId AS InvoiceId,
                           SUM(CAST(rri.ReturnedQuantity AS DECIMAL(18,2)) * ii.HistoricalCostPrice) AS RestoredCogs
                    FROM dbo.ReturnReceiptItem rri
                    INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = rri.ReturnReceiptId
                    INNER JOIN dbo.InvoiceItem ii
                        ON ii.InvoiceId = rr.OriginalInvoiceId AND ii.DrugBatchId = rri.DrugBatchId
                    WHERE rr.Status = 2
                      AND rri.RestockToInventory = 1
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                    GROUP BY rr.OriginalInvoiceId
                )
                SELECT
                    CAST(inv.DocumentDate AS DATE) AS ReportDate,
                    inv.CreatedByUserId,
                    u.UserCode,
                    u.FullName AS StaffName,
                    CAST(CASE WHEN inv.PrescriptionId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS IsPrescriptionSale,
                    COUNT(inv.InvoiceId) AS InvoiceCount,
                    SUM(inv.Subtotal) AS TotalSubtotal,
                    SUM(inv.DiscountAmount) AS TotalDiscount,
                    SUM(ISNULL(ret.ReturnRefundAmount, 0)) AS TotalReturnRefund,
                    SUM(inv.TotalAmount - ISNULL(ret.ReturnRefundAmount, 0)) AS NetRevenue,
                    SUM(ISNULL(lc.TotalCogs, 0) - ISNULL(rc.RestoredCogs, 0)) AS TotalCogs
                FROM dbo.Invoice inv
                INNER JOIN dbo.[User] u ON u.UserId = inv.CreatedByUserId
                LEFT JOIN LineCogs lc ON lc.InvoiceId = inv.InvoiceId
                LEFT JOIN ReturnByInvoice ret ON ret.InvoiceId = inv.InvoiceId
                LEFT JOIN RestoredCogsByInvoice rc ON rc.InvoiceId = inv.InvoiceId
                WHERE inv.Status = 2
                  AND inv.DocumentDate >= @FromDate
                  AND inv.DocumentDate < @ToDateExclusive
                  AND (@CreatedByUserId IS NULL OR inv.CreatedByUserId = @CreatedByUserId)
                  AND (@IsPrescriptionOnly IS NULL
                       OR (@IsPrescriptionOnly = 1 AND inv.PrescriptionId IS NOT NULL)
                       OR (@IsPrescriptionOnly = 0 AND inv.PrescriptionId IS NULL))
                GROUP BY
                    CAST(inv.DocumentDate AS DATE),
                    inv.CreatedByUserId,
                    u.UserCode,
                    u.FullName,
                    CASE WHEN inv.PrescriptionId IS NOT NULL THEN 1 ELSE 0 END
                ORDER BY ReportDate DESC, StaffName ASC, IsPrescriptionSale DESC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, createdByUserId);
            SqlRepositoryHelper.AddParam(cmd, "@IsPrescriptionOnly", SqlDbType.Bit, isPrescriptionOnly);

            var rows = new List<RevenueReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                decimal totalReturnRefund = reader.GetDecimal(8);
                decimal netRevenue = reader.GetDecimal(9);
                decimal totalCogs = reader.GetDecimal(10);

                rows.Add(new RevenueReportRow(
                    Date: reader.GetDateTime(0),
                    CreatedByUserId: reader.GetInt32(1),
                    UserCode: reader.GetString(2),
                    StaffName: reader.GetString(3),
                    IsPrescriptionSale: reader.GetBoolean(4),
                    InvoiceCount: reader.GetInt32(5),
                    TotalSubtotal: reader.GetDecimal(6),
                    TotalDiscount: reader.GetDecimal(7),
                    NetRevenue: netRevenue,
                    TotalCogs: totalCogs,
                    GrossProfit: netRevenue - totalCogs,
                    TotalReturnRefund: totalReturnRefund));
            }

            return (IReadOnlyList<RevenueReportRow>)rows.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public IReadOnlyList<CustomerPrescriptionReportRow> GetCustomerPrescriptionReport(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CustomerTier? memberTier = null,
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        DateTime? toDateExclusive = toDate.HasValue ? NormalizeExclusiveEnd(toDate.Value) : null;
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string sql = """
                WITH RxStats AS (
                    SELECT
                        p.CustomerId,
                        COUNT(*) AS TotalPrescriptions,
                        SUM(CASE WHEN p.Status = 2 THEN 1 ELSE 0 END) AS FulfilledPrescriptions,
                        SUM(CASE WHEN p.Status = 1 THEN 1 ELSE 0 END) AS PendingPrescriptions,
                        SUM(CASE WHEN p.Status = 3 THEN 1 ELSE 0 END) AS ExpiredPrescriptions
                    FROM dbo.Prescription p
                    WHERE (@FromDate IS NULL OR p.PrescriptionDate >= CAST(@FromDate AS DATE))
                      AND (@ToDateExclusive IS NULL OR p.PrescriptionDate < CAST(@ToDateExclusive AS DATE))
                    GROUP BY p.CustomerId
                ),
                SalesStats AS (
                    SELECT
                        inv.CustomerId,
                        COUNT(*) AS CompletedInvoices,
                        SUM(inv.TotalAmount) AS TotalSpent
                    FROM dbo.Invoice inv
                    WHERE inv.CustomerId IS NOT NULL
                      AND inv.Status = 2
                      AND (@FromDate IS NULL OR inv.DocumentDate >= @FromDate)
                      AND (@ToDateExclusive IS NULL OR inv.DocumentDate < @ToDateExclusive)
                    GROUP BY inv.CustomerId
                )
                SELECT
                    c.CustomerId,
                    c.CustomerCode,
                    c.FullName,
                    c.PhoneNumber,
                    c.MemberTier,
                    c.LoyaltyPoints,
                    c.AllergyHistory,
                    ISNULL(rx.TotalPrescriptions, 0) AS TotalPrescriptions,
                    ISNULL(rx.FulfilledPrescriptions, 0) AS FulfilledPrescriptions,
                    ISNULL(rx.PendingPrescriptions, 0) AS PendingPrescriptions,
                    ISNULL(rx.ExpiredPrescriptions, 0) AS ExpiredPrescriptions,
                    ISNULL(ss.CompletedInvoices, 0) AS CompletedInvoices,
                    ISNULL(ss.TotalSpent, 0) AS TotalSpent
                FROM dbo.Customer c
                LEFT JOIN RxStats rx ON rx.CustomerId = c.CustomerId
                LEFT JOIN SalesStats ss ON ss.CustomerId = c.CustomerId
                WHERE (@MemberTier IS NULL OR c.MemberTier = @MemberTier)
                  AND (@Keyword IS NULL
                       OR c.CustomerCode LIKE @KeywordPattern
                       OR c.FullName LIKE @KeywordPattern
                       OR ISNULL(c.PhoneNumber, N'') LIKE @KeywordPattern)
                ORDER BY TotalSpent DESC, c.LoyaltyPoints DESC, c.CustomerCode ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@MemberTier", SqlDbType.TinyInt, memberTier.HasValue ? (byte)memberTier.Value : null);
            SqlRepositoryHelper.AddParam(cmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
            SqlRepositoryHelper.AddParam(cmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

            var rows = new List<CustomerPrescriptionReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CustomerPrescriptionReportRow(
                    CustomerId: reader.GetInt32(0),
                    CustomerCode: reader.GetString(1),
                    FullName: reader.GetString(2),
                    PhoneNumber: reader.IsDBNull(3) ? null : reader.GetString(3),
                    MemberTier: (CustomerTier)reader.GetByte(4),
                    LoyaltyPoints: reader.GetInt32(5),
                    AllergyHistory: reader.IsDBNull(6) ? null : reader.GetString(6),
                    TotalPrescriptions: reader.GetInt32(7),
                    FulfilledPrescriptions: reader.GetInt32(8),
                    PendingPrescriptions: reader.GetInt32(9),
                    ExpiredPrescriptions: reader.GetInt32(10),
                    CompletedInvoices: reader.GetInt32(11),
                    TotalSpent: reader.GetDecimal(12)));
            }

            return (IReadOnlyList<CustomerPrescriptionReportRow>)rows.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public ConsolidatedProfitSummaryDto GetConsolidatedProfitReport(
        DateTime fromDate,
        DateTime toDate,
        IUnitOfWork? uow = null)
    {
        DateTime toDateExclusive = NormalizeExclusiveEnd(toDate);

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string summarySql = """
                WITH InvoiceSummary AS (
                    SELECT
                        SUM(CASE WHEN inv.Status = 2 THEN 1 ELSE 0 END) AS CompletedInvoiceCount,
                        SUM(CASE WHEN inv.Status = 3 THEN 1 ELSE 0 END) AS CancelledInvoiceCount,
                        ISNULL(SUM(CASE WHEN inv.Status = 2 THEN inv.Subtotal ELSE 0 END), 0) AS TotalSubtotal,
                        ISNULL(SUM(CASE WHEN inv.Status = 2 THEN inv.DiscountAmount ELSE 0 END), 0) AS TotalDiscount,
                        ISNULL(SUM(CASE WHEN inv.Status = 2 THEN inv.TotalAmount ELSE 0 END), 0) AS GrossRevenue
                    FROM dbo.Invoice inv
                    WHERE inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                ),
                CogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(item.Quantity AS DECIMAL(18,2)) * item.HistoricalCostPrice), 0) AS TotalCogs
                    FROM dbo.InvoiceItem item
                    INNER JOIN dbo.Invoice inv ON inv.InvoiceId = item.InvoiceId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                ),
                ReturnSummary AS (
                    SELECT
                        ISNULL(SUM(rr.TotalRefundAmount), 0) AS TotalReturnRefund
                    FROM dbo.ReturnReceipt rr
                    WHERE rr.Status = 2
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                ),
                RestoredCogsSummary AS (
                    SELECT
                        ISNULL(SUM(CAST(rri.ReturnedQuantity AS DECIMAL(18,2)) * ii.HistoricalCostPrice), 0) AS TotalRestoredCogs
                    FROM dbo.ReturnReceiptItem rri
                    INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = rri.ReturnReceiptId
                    INNER JOIN dbo.InvoiceItem ii
                        ON ii.InvoiceId = rr.OriginalInvoiceId AND ii.DrugBatchId = rri.DrugBatchId
                    WHERE rr.Status = 2
                      AND rri.RestockToInventory = 1
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                ),
                DisposalSummary AS (
                    SELECT
                        ISNULL(SUM(dr.TotalLossAmount), 0) AS TotalDisposalLoss
                    FROM dbo.DisposalReceipt dr
                    WHERE dr.Status = 2
                      AND dr.DocumentDate >= @FromDate
                      AND dr.DocumentDate < @ToDateExclusive
                ),
                ImportSummary AS (
                    SELECT
                        ISNULL(SUM(ir.TotalImportAmount), 0) AS TotalImportValue
                    FROM dbo.ImportReceipt ir
                    WHERE ir.Status = 2
                      AND ir.DocumentDate >= @FromDate
                      AND ir.DocumentDate < @ToDateExclusive
                )
                SELECT
                    ISNULL(inv.CompletedInvoiceCount, 0),
                    ISNULL(inv.CancelledInvoiceCount, 0),
                    inv.TotalSubtotal,
                    inv.TotalDiscount,
                    inv.GrossRevenue - ret.TotalReturnRefund AS NetRevenueAfterReturns,
                    cogs.TotalCogs - rc.TotalRestoredCogs AS NetCogs,
                    disp.TotalDisposalLoss,
                    imp.TotalImportValue,
                    ret.TotalReturnRefund
                FROM InvoiceSummary inv
                CROSS JOIN CogsSummary cogs
                CROSS JOIN ReturnSummary ret
                CROSS JOIN RestoredCogsSummary rc
                CROSS JOIN DisposalSummary disp
                CROSS JOIN ImportSummary imp;
                """;

            int completedInvoiceCount = 0;
            int cancelledInvoiceCount = 0;
            decimal totalSubtotal = 0m;
            decimal totalDiscount = 0m;
            decimal netRevenue = 0m;
            decimal totalCogs = 0m;
            decimal totalDisposalLoss = 0m;
            decimal totalImportValue = 0m;
            decimal totalReturnRefund = 0m;

            using (var summaryCmd = SqlRepositoryHelper.CreateCommand(conn, tx, summarySql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(summaryCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(summaryCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);

                using var reader = summaryCmd.ExecuteReader();
                if (reader.Read())
                {
                    completedInvoiceCount = reader.GetInt32(0);
                    cancelledInvoiceCount = reader.GetInt32(1);
                    totalSubtotal = reader.GetDecimal(2);
                    totalDiscount = reader.GetDecimal(3);
                    netRevenue = reader.GetDecimal(4);
                    totalCogs = reader.GetDecimal(5);
                    totalDisposalLoss = reader.GetDecimal(6);
                    totalImportValue = reader.GetDecimal(7);
                    totalReturnRefund = reader.GetDecimal(8);
                }
            }

            const string detailSql = """
                WITH ImportAgg AS (
                    SELECT
                        iri.DrugId,
                        SUM(iri.Quantity) AS TotalImportedQuantity,
                        SUM(CAST(iri.Quantity AS DECIMAL(18,2)) * iri.UnitImportPrice) AS TotalImportValue
                    FROM dbo.ImportReceiptItem iri
                    INNER JOIN dbo.ImportReceipt ir ON ir.ImportReceiptId = iri.ImportReceiptId
                    WHERE ir.Status = 2
                      AND ir.DocumentDate >= @FromDate
                      AND ir.DocumentDate < @ToDateExclusive
                    GROUP BY iri.DrugId
                ),
                SalesAgg AS (
                    SELECT
                        ii.DrugId,
                        SUM(ii.Quantity) AS TotalSoldQuantity,
                        SUM(CAST(ii.Quantity AS DECIMAL(18,2)) * ii.HistoricalUnitPrice) AS TotalGrossSales,
                        SUM(CAST(ii.Quantity AS DECIMAL(18,2)) * ii.HistoricalCostPrice) AS TotalSalesCogs
                    FROM dbo.InvoiceItem ii
                    INNER JOIN dbo.Invoice inv ON inv.InvoiceId = ii.InvoiceId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                    GROUP BY ii.DrugId
                ),
                RestoredCogsAgg AS (
                    SELECT
                        rri.DrugId,
                        SUM(CAST(rri.ReturnedQuantity AS DECIMAL(18,2)) * ii.HistoricalCostPrice) AS RestoredCogs
                    FROM dbo.ReturnReceiptItem rri
                    INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = rri.ReturnReceiptId
                    INNER JOIN dbo.InvoiceItem ii
                        ON ii.InvoiceId = rr.OriginalInvoiceId AND ii.DrugBatchId = rri.DrugBatchId
                    WHERE rr.Status = 2
                      AND rri.RestockToInventory = 1
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                    GROUP BY rri.DrugId
                ),
                DisposalAgg AS (
                    SELECT
                        db.DrugId,
                        SUM(dri.DisposedQuantity) AS TotalDisposedQuantity,
                        SUM(CAST(dri.DisposedQuantity AS DECIMAL(18,2)) * dri.HistoricalCostPrice) AS TotalDisposalLoss
                    FROM dbo.DisposalReceiptItem dri
                    INNER JOIN dbo.DisposalReceipt dr ON dr.DisposalReceiptId = dri.DisposalReceiptId
                    INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = dri.DrugBatchId
                    WHERE dr.Status = 2
                      AND dr.DocumentDate >= @FromDate
                      AND dr.DocumentDate < @ToDateExclusive
                    GROUP BY db.DrugId
                ),
                StockAgg AS (
                    SELECT
                        db.DrugId,
                        SUM(CASE WHEN db.Status = 1 THEN db.QuantityOnHand ELSE 0 END) AS CurrentStockQuantity
                    FROM dbo.DrugBatch db
                    GROUP BY db.DrugId
                )
                SELECT
                    d.DrugId,
                    d.DrugCode,
                    d.DrugName,
                    d.Unit,
                    d.IsPrescriptionOnly,
                    ISNULL(i.TotalImportedQuantity, 0) AS TotalImportedQuantity,
                    ISNULL(i.TotalImportValue, 0) AS TotalImportValue,
                    ISNULL(s.TotalSoldQuantity, 0) AS TotalSoldQuantity,
                    ISNULL(s.TotalGrossSales, 0) AS TotalGrossSales,
                    ISNULL(s.TotalSalesCogs, 0) - ISNULL(rc.RestoredCogs, 0) AS TotalSalesCogs,
                    ISNULL(disp.TotalDisposedQuantity, 0) AS TotalDisposedQuantity,
                    ISNULL(disp.TotalDisposalLoss, 0) AS TotalDisposalLoss,
                    ISNULL(st.CurrentStockQuantity, 0) AS CurrentStockQuantity
                FROM dbo.Drug d
                LEFT JOIN ImportAgg i ON i.DrugId = d.DrugId
                LEFT JOIN SalesAgg s ON s.DrugId = d.DrugId
                LEFT JOIN RestoredCogsAgg rc ON rc.DrugId = d.DrugId
                LEFT JOIN DisposalAgg disp ON disp.DrugId = d.DrugId
                LEFT JOIN StockAgg st ON st.DrugId = d.DrugId
                ORDER BY TotalGrossSales DESC, d.DrugCode ASC;
                """;

            var detailRows = new List<ConsolidatedInventoryProfitRow>();
            using (var detailCmd = SqlRepositoryHelper.CreateCommand(conn, tx, detailSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(detailCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(detailCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);

                using var reader = detailCmd.ExecuteReader();
                while (reader.Read())
                {
                    detailRows.Add(new ConsolidatedInventoryProfitRow(
                        DrugId: reader.GetInt32(0),
                        DrugCode: reader.GetString(1),
                        DrugName: reader.GetString(2),
                        Unit: reader.GetString(3),
                        IsPrescriptionOnly: reader.GetBoolean(4),
                        TotalImportedQuantity: reader.GetInt32(5),
                        TotalImportValue: reader.GetDecimal(6),
                        TotalSoldQuantity: reader.GetInt32(7),
                        TotalGrossSales: reader.GetDecimal(8),
                        TotalSalesCogs: reader.GetDecimal(9),
                        TotalDisposedQuantity: reader.GetInt32(10),
                        TotalDisposalLoss: reader.GetDecimal(11),
                        CurrentStockQuantity: reader.GetInt32(12)));
                }
            }

            decimal grossProfit = netRevenue - totalCogs - totalDisposalLoss;
            decimal grossProfitMarginPercent = netRevenue > 0m
                ? Math.Round((grossProfit / netRevenue) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new ConsolidatedProfitSummaryDto(
                FromDate: fromDate,
                ToDate: toDate,
                CompletedInvoiceCount: completedInvoiceCount,
                CancelledInvoiceCount: cancelledInvoiceCount,
                TotalSubtotal: totalSubtotal,
                TotalDiscount: totalDiscount,
                NetRevenue: netRevenue,
                TotalCogs: totalCogs,
                TotalDisposalLoss: totalDisposalLoss,
                TotalImportValue: totalImportValue,
                GrossProfit: grossProfit,
                GrossProfitMarginPercent: grossProfitMarginPercent,
                DrugDetails: detailRows.AsReadOnly(),
                TotalReturnRefund: totalReturnRefund);
        });
    }

    private static DateTime NormalizeExclusiveEnd(DateTime toDate)
    {
        return toDate.TimeOfDay == TimeSpan.Zero
            ? toDate.Date.AddDays(1)
            : toDate.AddSeconds(1);
    }
}
