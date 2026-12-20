using System.Data;
using Microsoft.Data.SqlClient;
using Pharmacy.Infrastructure.Data;
using Pharmacy.Sales.Repositories;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.Repositories.Sales;

/// <summary>
/// Repository báo cáo tối ưu dùng CTE &amp; JOIN (0 N+1 query, 0 nhân bản dòng, 100% SqlParameter)
/// cho BC03 (Doanh thu), BC04 (Đơn thuốc) và BC05 (Tổng hợp Nhập–Xuất–Tồn &amp; Lợi nhuận gộp TV1 ↔ TV2).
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
                RestoredCogsByReturn AS (
                    SELECT rri.ReturnReceiptId,
                           SUM(CAST(rri.ReturnedQuantity AS DECIMAL(18,2)) * ii.HistoricalCostPrice) AS RestoredCogs
                    FROM dbo.ReturnReceiptItem rri
                    INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = rri.ReturnReceiptId
                    INNER JOIN dbo.InvoiceItem ii
                        ON ii.InvoiceId = rr.OriginalInvoiceId AND ii.DrugBatchId = rri.DrugBatchId
                    WHERE rr.Status = 2
                      AND rri.RestockToInventory = 1
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                    GROUP BY rri.ReturnReceiptId
                ),
                RevenueEntries AS (
                    SELECT
                        CAST(inv.DocumentDate AS DATE) AS ReportDate,
                        inv.CreatedByUserId,
                        1 AS InvoiceCount,
                        inv.Subtotal AS TotalSubtotal,
                        inv.DiscountAmount AS TotalDiscount,
                        CAST(0 AS DECIMAL(18,2)) AS ReturnRefundAmount,
                        inv.TotalAmount AS NetRevenue,
                        ISNULL(lc.TotalCogs, 0) AS TotalCogs
                    FROM dbo.Invoice inv
                    LEFT JOIN LineCogs lc ON lc.InvoiceId = inv.InvoiceId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive

                    UNION ALL

                    SELECT
                        CAST(rr.DocumentDate AS DATE) AS ReportDate,
                        origInv.CreatedByUserId,
                        0 AS InvoiceCount,
                        CAST(0 AS DECIMAL(18,2)) AS TotalSubtotal,
                        CAST(0 AS DECIMAL(18,2)) AS TotalDiscount,
                        rr.TotalRefundAmount AS ReturnRefundAmount,
                        -rr.TotalRefundAmount AS NetRevenue,
                        -ISNULL(rc.RestoredCogs, 0) AS TotalCogs
                    FROM dbo.ReturnReceipt rr
                    INNER JOIN dbo.Invoice origInv ON origInv.InvoiceId = rr.OriginalInvoiceId
                    LEFT JOIN RestoredCogsByReturn rc ON rc.ReturnReceiptId = rr.ReturnReceiptId
                    WHERE rr.Status = 2
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                )
                SELECT
                    x.ReportDate,
                    x.CreatedByUserId,
                    u.UserCode,
                    u.FullName AS StaffName,
                    SUM(x.InvoiceCount) AS InvoiceCount,
                    SUM(x.TotalSubtotal) AS TotalSubtotal,
                    SUM(x.TotalDiscount) AS TotalDiscount,
                    SUM(x.ReturnRefundAmount) AS TotalReturnRefund,
                    SUM(x.NetRevenue) AS NetRevenue,
                    SUM(x.TotalCogs) AS TotalCogs
                FROM RevenueEntries x
                INNER JOIN dbo.[User] u ON u.UserId = x.CreatedByUserId
                WHERE (@CreatedByUserId IS NULL OR x.CreatedByUserId = @CreatedByUserId)
                GROUP BY
                    x.ReportDate,
                    x.CreatedByUserId,
                    u.UserCode,
                    u.FullName
                ORDER BY x.ReportDate DESC, StaffName ASC;
                """;

            using var cmd = SqlRepositoryHelper.CreateCommand(conn, tx, sql, _connectionFactory.CommandTimeoutSeconds);
            SqlRepositoryHelper.AddParam(cmd, "@FromDate", SqlDbType.DateTime2, fromDate);
            SqlRepositoryHelper.AddParam(cmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
            SqlRepositoryHelper.AddParam(cmd, "@CreatedByUserId", SqlDbType.Int, createdByUserId);

            var rows = new List<RevenueReportRow>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                decimal totalReturnRefund = reader.GetDecimal(7);
                decimal netRevenue = reader.GetDecimal(8);
                decimal totalCogs = reader.GetDecimal(9);

                rows.Add(new RevenueReportRow(
                    Date: reader.GetDateTime(0),
                    CreatedByUserId: reader.GetInt32(1),
                    UserCode: reader.GetString(2),
                    StaffName: reader.GetString(3),
                    InvoiceCount: reader.GetInt32(4),
                    TotalSubtotal: reader.GetDecimal(5),
                    TotalDiscount: reader.GetDecimal(6),
                    NetRevenue: netRevenue,
                    TotalCogs: totalCogs,
                    GrossProfit: netRevenue - totalCogs,
                    TotalReturnRefund: totalReturnRefund));
            }

            return (IReadOnlyList<RevenueReportRow>)rows.AsReadOnly();
        });
    }

    /// <inheritdoc />
    public PrescriptionSalesReportResult GetPrescriptionSalesReport(
        DateTime fromDate,
        DateTime toDate,
        string rxFilter = "RX",
        string? keyword = null,
        IUnitOfWork? uow = null)
    {
        DateTime toDateExclusive = NormalizeExclusiveEnd(toDate);
        string normalizedFilter = string.IsNullOrWhiteSpace(rxFilter) ? "RX" : rxFilter.Trim().ToUpperInvariant();
        string? normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        string? pattern = normalizedKeyword is null ? null : $"%{normalizedKeyword}%";

        return SqlRepositoryHelper.ExecuteWithConnection(_connectionFactory, uow, (conn, tx) =>
        {
            const string summarySql = """
                WITH InvoiceRxFlag AS (
                    SELECT
                        inv.InvoiceId,
                        MAX(CASE WHEN d.IsPrescriptionDrug = 1 THEN 1 ELSE 0 END) AS HasRx
                    FROM dbo.Invoice inv
                    INNER JOIN dbo.InvoiceItem ii ON ii.InvoiceId = inv.InvoiceId
                    INNER JOIN dbo.Drug d ON d.DrugId = ii.DrugId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                    GROUP BY inv.InvoiceId
                ),
                ItemAgg AS (
                    SELECT
                        ISNULL(SUM(CASE WHEN d.IsPrescriptionDrug = 1 THEN ii.Quantity ELSE 0 END), 0) AS TotalPrescriptionUnits,
                        ISNULL(SUM(CASE WHEN d.IsPrescriptionDrug = 1 THEN CAST(ii.Quantity AS DECIMAL(18,2)) * ii.HistoricalUnitPrice ELSE 0 END), 0) AS PrescriptionRevenue,
                        ISNULL(SUM(CASE WHEN d.IsPrescriptionDrug = 0 THEN CAST(ii.Quantity AS DECIMAL(18,2)) * ii.HistoricalUnitPrice ELSE 0 END), 0) AS OtcRevenue
                    FROM dbo.Invoice inv
                    INNER JOIN dbo.InvoiceItem ii ON ii.InvoiceId = inv.InvoiceId
                    INNER JOIN dbo.Drug d ON d.DrugId = ii.DrugId
                    WHERE inv.Status = 2
                      AND inv.DocumentDate >= @FromDate
                      AND inv.DocumentDate < @ToDateExclusive
                )
                SELECT
                    (SELECT COUNT(*) FROM InvoiceRxFlag) AS TotalInvoiceCount,
                    (SELECT ISNULL(SUM(HasRx), 0) FROM InvoiceRxFlag) AS PrescriptionInvoiceCount,
                    ia.TotalPrescriptionUnits,
                    ia.PrescriptionRevenue,
                    ia.OtcRevenue
                FROM ItemAgg ia;
                """;

            int totalInvoiceCount = 0;
            int prescriptionInvoiceCount = 0;
            int totalPrescriptionUnits = 0;
            decimal prescriptionRevenue = 0m;
            decimal otcRevenue = 0m;

            using (var summaryCmd = SqlRepositoryHelper.CreateCommand(conn, tx, summarySql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(summaryCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(summaryCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);

                using var reader = summaryCmd.ExecuteReader();
                if (reader.Read())
                {
                    totalInvoiceCount = reader.GetInt32(0);
                    prescriptionInvoiceCount = reader.GetInt32(1);
                    totalPrescriptionUnits = reader.GetInt32(2);
                    prescriptionRevenue = reader.GetDecimal(3);
                    otcRevenue = reader.GetDecimal(4);
                }
            }

            const string detailSql = """
                SELECT
                    inv.InvoiceId,
                    inv.InvoiceCode,
                    inv.DocumentDate,
                    c.CustomerCode,
                    ISNULL(c.FullName, N'Khách vãng lai') AS CustomerName,
                    u.UserCode AS StaffCode,
                    u.FullName AS StaffName,
                    d.DrugId,
                    d.DrugCode,
                    d.DrugName,
                    d.ActiveIngredient,
                    d.Unit,
                    db.BatchNumber,
                    d.IsPrescriptionDrug,
                    ii.Quantity,
                    ii.HistoricalUnitPrice,
                    CAST(ii.Quantity AS DECIMAL(18,2)) * ii.HistoricalUnitPrice AS LineTotal
                FROM dbo.Invoice inv
                INNER JOIN dbo.InvoiceItem ii ON ii.InvoiceId = inv.InvoiceId
                INNER JOIN dbo.Drug d ON d.DrugId = ii.DrugId
                INNER JOIN dbo.DrugBatch db ON db.DrugBatchId = ii.DrugBatchId
                INNER JOIN dbo.[User] u ON u.UserId = inv.CreatedByUserId
                LEFT JOIN dbo.Customer c ON c.CustomerId = inv.CustomerId
                WHERE inv.Status = 2
                  AND inv.DocumentDate >= @FromDate
                  AND inv.DocumentDate < @ToDateExclusive
                  AND (
                        @RxFilter = 'ALL'
                        OR (@RxFilter = 'RX' AND d.IsPrescriptionDrug = 1)
                        OR (@RxFilter = 'OTC' AND d.IsPrescriptionDrug = 0)
                  )
                  AND (
                        @Keyword IS NULL
                        OR inv.InvoiceCode LIKE @KeywordPattern
                        OR d.DrugCode LIKE @KeywordPattern
                        OR d.DrugName LIKE @KeywordPattern
                        OR d.ActiveIngredient LIKE @KeywordPattern
                        OR db.BatchNumber LIKE @KeywordPattern
                        OR ISNULL(c.CustomerCode, N'') LIKE @KeywordPattern
                        OR ISNULL(c.FullName, N'Khách vãng lai') LIKE @KeywordPattern
                        OR u.FullName LIKE @KeywordPattern
                  )
                ORDER BY inv.DocumentDate DESC, inv.InvoiceCode DESC, d.DrugCode ASC;
                """;

            var items = new List<PrescriptionSalesReportRow>();
            using (var detailCmd = SqlRepositoryHelper.CreateCommand(conn, tx, detailSql, _connectionFactory.CommandTimeoutSeconds))
            {
                SqlRepositoryHelper.AddParam(detailCmd, "@FromDate", SqlDbType.DateTime2, fromDate);
                SqlRepositoryHelper.AddParam(detailCmd, "@ToDateExclusive", SqlDbType.DateTime2, toDateExclusive);
                SqlRepositoryHelper.AddParam(detailCmd, "@RxFilter", SqlDbType.VarChar, normalizedFilter);
                SqlRepositoryHelper.AddParam(detailCmd, "@Keyword", SqlDbType.NVarChar, normalizedKeyword);
                SqlRepositoryHelper.AddParam(detailCmd, "@KeywordPattern", SqlDbType.NVarChar, pattern);

                using var reader = detailCmd.ExecuteReader();
                while (reader.Read())
                {
                    items.Add(new PrescriptionSalesReportRow(
                        InvoiceId: reader.GetInt32(0),
                        InvoiceCode: reader.GetString(1),
                        DocumentDate: reader.GetDateTime(2),
                        CustomerCode: reader.IsDBNull(3) ? null : reader.GetString(3),
                        CustomerName: reader.GetString(4),
                        StaffCode: reader.GetString(5),
                        StaffName: reader.GetString(6),
                        DrugId: reader.GetInt32(7),
                        DrugCode: reader.GetString(8),
                        DrugName: reader.GetString(9),
                        ActiveIngredient: reader.GetString(10),
                        Unit: reader.GetString(11),
                        BatchNumber: reader.GetString(12),
                        IsPrescriptionDrug: reader.GetBoolean(13),
                        Quantity: reader.GetInt32(14),
                        HistoricalUnitPrice: reader.GetDecimal(15),
                        LineTotal: reader.GetDecimal(16)));
                }
            }

            int otcOnlyInvoiceCount = totalInvoiceCount - prescriptionInvoiceCount;
            decimal totalGross = prescriptionRevenue + otcRevenue;
            decimal prescriptionRevenueSharePercent = totalGross > 0m
                ? Math.Round((prescriptionRevenue / totalGross) * 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;

            return new PrescriptionSalesReportResult(
                FromDate: fromDate,
                ToDate: toDate,
                FilterMode: normalizedFilter,
                TotalInvoiceCount: totalInvoiceCount,
                PrescriptionInvoiceCount: prescriptionInvoiceCount,
                OtcOnlyInvoiceCount: otcOnlyInvoiceCount,
                TotalPrescriptionUnits: totalPrescriptionUnits,
                PrescriptionRevenue: prescriptionRevenue,
                OtcRevenue: otcRevenue,
                PrescriptionRevenueSharePercent: prescriptionRevenueSharePercent,
                Items: items.AsReadOnly());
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
                ReturnQtyAgg AS (
                    SELECT
                        rri.DrugId,
                        SUM(rri.ReturnedQuantity) AS TotalReturnedQuantity
                    FROM dbo.ReturnReceiptItem rri
                    INNER JOIN dbo.ReturnReceipt rr ON rr.ReturnReceiptId = rri.ReturnReceiptId
                    WHERE rr.Status = 2
                      AND rr.DocumentDate >= @FromDate
                      AND rr.DocumentDate < @ToDateExclusive
                    GROUP BY rri.DrugId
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
                    ISNULL(i.TotalImportedQuantity, 0) AS TotalImportedQuantity,
                    ISNULL(i.TotalImportValue, 0) AS TotalImportValue,
                    CASE
                        WHEN ISNULL(s.TotalSoldQuantity, 0) - ISNULL(rq.TotalReturnedQuantity, 0) < 0 THEN 0
                        ELSE ISNULL(s.TotalSoldQuantity, 0) - ISNULL(rq.TotalReturnedQuantity, 0)
                    END AS TotalSoldQuantity,
                    ISNULL(s.TotalGrossSales, 0) AS TotalGrossSales,
                    ISNULL(s.TotalSalesCogs, 0) - ISNULL(rc.RestoredCogs, 0) AS TotalSalesCogs,
                    ISNULL(disp.TotalDisposedQuantity, 0) AS TotalDisposedQuantity,
                    ISNULL(disp.TotalDisposalLoss, 0) AS TotalDisposalLoss,
                    ISNULL(st.CurrentStockQuantity, 0) AS CurrentStockQuantity
                FROM dbo.Drug d
                LEFT JOIN ImportAgg i ON i.DrugId = d.DrugId
                LEFT JOIN SalesAgg s ON s.DrugId = d.DrugId
                LEFT JOIN ReturnQtyAgg rq ON rq.DrugId = d.DrugId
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
                        TotalImportedQuantity: reader.GetInt32(4),
                        TotalImportValue: reader.GetDecimal(5),
                        TotalSoldQuantity: reader.GetInt32(6),
                        TotalGrossSales: reader.GetDecimal(7),
                        TotalSalesCogs: reader.GetDecimal(8),
                        TotalDisposedQuantity: reader.GetInt32(9),
                        TotalDisposalLoss: reader.GetDecimal(10),
                        CurrentStockQuantity: reader.GetInt32(11)));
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
