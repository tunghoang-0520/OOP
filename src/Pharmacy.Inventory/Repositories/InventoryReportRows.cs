using Pharmacy.Shared.Domain;

namespace Pharmacy.Inventory.Repositories;

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC01 (Tồn kho theo Lô &amp; Cảnh báo Cận date).
/// </summary>
public sealed record StockBatchReportRow(
    int BatchId,
    int DrugId,
    string DrugCode,
    string DrugName,
    string GroupName,
    string ActiveIngredient,
    string Unit,
    string BatchNumber,
    DateTime ManufactureDate,
    DateTime ExpiryDate,
    int InitialQuantity,
    int QuantityOnHand,
    decimal HistoricalCostPrice,
    decimal ListPrice,
    BatchStatus Status,
    int MinimumStockLevel);

/// <summary>
/// Dữ liệu đọc phẳng cho báo cáo BC02 (Nhập hàng theo kỳ &amp; Công nợ NCC).
/// </summary>
public sealed record SupplierProcurementReportRow(
    int ImportReceiptId,
    string ImportReceiptCode,
    DateTime DocumentDate,
    int SupplierId,
    string SupplierCode,
    string SupplierName,
    decimal CurrentDebt,
    DocumentStatus Status,
    decimal TotalImportAmount,
    int LineCount);

/// <summary>
/// Dữ liệu đọc phẳng phục vụ màn hình Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf).
/// </summary>
public sealed record BatchManagementRow(
    int BatchId,
    int DrugId,
    string DrugCode,
    string DrugName,
    int DrugGroupId,
    string GroupName,
    string ActiveIngredient,
    string Unit,
    int ImportReceiptId,
    string ImportReceiptCode,
    DateTime ImportDate,
    string SupplierCode,
    string SupplierName,
    string BatchNumber,
    DateTime ManufactureDate,
    DateTime ExpiryDate,
    int InitialQuantity,
    int QuantityOnHand,
    decimal HistoricalCostPrice,
    decimal ListPrice,
    BatchStatus Status,
    int MinimumStockLevel);
