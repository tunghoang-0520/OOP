using System.ComponentModel;
using System.Diagnostics;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Màn hình Báo cáo Dự báo Nhập hàng &amp; Kịch bản Xả kho Cận date (BFD 5.4 — Admin &amp; WarehouseManager):
/// - Tab 1: Dự báo Nhập hàng Thông minh theo tốc độ tiêu thụ thực tế (AvgDailySales &amp; DaysOfSupply).
/// - Tab 2: Kịch bản Xả kho Cứu vốn Lô cận date ≤ 30 ngày áp dụng chiến lược BR12 (NEAR_EXPIRY_10).
/// (Tư vấn An toàn Lâm sàng BR07+/BR11 được tích hợp trực tiếp tại PosCheckoutForm thuộc nhánh 4.2.)
/// </summary>
public sealed class ClinicalAdvisorAndForecastForm : Form
{
    private sealed record ForecastGridRow(
        ReorderPriority PriorityValue,
        string DrugCode,
        string DrugName,
        string Category,
        int CurrentStockQuantity,
        int MinimumStockLevel,
        int PeriodSoldQuantity,
        decimal AvgDailySales,
        decimal DaysOfSupply,
        int SuggestedReorderQty,
        string PriorityLabel,
        string Reason);

    private sealed record NearExpiryClearanceRow(
        string DrugCode,
        string DrugName,
        string BatchNumber,
        DateTime ExpiryDate,
        int DaysRemaining,
        int QuantityOnHand,
        decimal HistoricalCostPrice,
        decimal ListPrice,
        decimal ClearancePrice,
        decimal AtRiskCapital,
        decimal ProjectedRevenue,
        string Recommendation);

    private readonly SmartReorderForecastService _forecastService;
    private readonly InventoryReportService _inventoryReportService;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly ICurrentUserContext _userContext;
    private readonly bool _canAccessForecast;

    private SmartForecastSummary? _lastForecastSummary;
    private List<NearExpiryClearanceExportItem> _lastClearanceItems = [];

    private TabControl _tabControl = null!;

    // Tab 1: Dự báo Nhập hàng Thông minh (DaysOfSupply)
    private DateTimePicker _dtpForecastFrom = null!;
    private DateTimePicker _dtpForecastTo = null!;
    private NumericUpDown _nudCoverDays = null!;
    private Button _btnRunForecast = null!;
    private Button _btnExportForecastExcel = null!;
    private Button _btnExportForecastPdf = null!;
    private Label _lblKpiUrgent = null!;
    private Label _lblKpiSoon = null!;
    private Label _lblKpiStable = null!;
    private Label _lblKpiSuggestedUnits = null!;
    private DataGridView _dgvForecast = null!;

    // Tab 2: Kịch bản Xả kho Cứu vốn Cận date (BR12 -10%)
    private DateTimePicker _dtpClearanceRefDate = null!;
    private NumericUpDown _nudClearanceWarningDays = null!;
    private Button _btnRunClearance = null!;
    private Button _btnExportClearanceExcel = null!;
    private Button _btnExportClearancePdf = null!;
    private Label _lblKpiBatchCount = null!;
    private Label _lblKpiAtRiskCapital = null!;
    private Label _lblKpiProjectedRevenue = null!;
    private Label _lblKpiProjectedMargin = null!;
    private DataGridView _dgvNearExpiry = null!;

    public ClinicalAdvisorAndForecastForm(
        SmartReorderForecastService forecastService,
        InventoryReportService inventoryReportService,
        ReportExporterFactory exporterFactory,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(forecastService);
        ArgumentNullException.ThrowIfNull(inventoryReportService);
        ArgumentNullException.ThrowIfNull(exporterFactory);
        ArgumentNullException.ThrowIfNull(userContext);

        _forecastService = forecastService;
        _inventoryReportService = inventoryReportService;
        _exporterFactory = exporterFactory;
        _userContext = userContext;
        _canAccessForecast = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);

        InitializeLayout();

        if (_canAccessForecast)
        {
            RunReorderForecast();
            RunNearExpiryClearanceSimulation();
        }
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Dự báo Nhập hàng & Kịch bản Xả kho Cận date (BFD 5.4)";

        if (!_canAccessForecast)
        {
            Controls.Add(new Label
            {
                Text = "Chức năng 'Dự báo nhập hàng, xả kho' (BFD 5.4) chỉ dành cho vai trò Admin và Thủ kho (WarehouseManager).",
                Font = UITheme.SectionFont,
                ForeColor = UITheme.Danger,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            });
            return;
        }

        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont
        };
        UITheme.StyleTabControl(_tabControl);

        var tabForecast = new TabPage("1. Dự báo Nhập hàng Thông minh (DaysOfSupply)")
        {
            BackColor = UITheme.Background,
            Padding = new Padding(8)
        };
        tabForecast.Controls.Add(BuildForecastTabContent());
        _tabControl.TabPages.Add(tabForecast);

        var tabClearance = new TabPage("2. Kịch bản Xả kho Cận date (BR12 -10%)")
        {
            BackColor = UITheme.Background,
            Padding = new Padding(8)
        };
        tabClearance.Controls.Add(BuildClearanceTabContent());
        _tabControl.TabPages.Add(tabClearance);

        Controls.Add(_tabControl);
    }

    private Control BuildForecastTabContent()
    {
        var container = new Panel { Dock = DockStyle.Fill };

        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(12, 10, 12, 10)
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpForecastFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = new DateTime(2026, 9, 1),
            Width = 108,
            Margin = new Padding(4, 4, 8, 0)
        };

        _dtpForecastTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = new DateTime(2026, 12, 1),
            Width = 108,
            Margin = new Padding(4, 4, 8, 0)
        };

        _nudCoverDays = new NumericUpDown
        {
            Minimum = 7,
            Maximum = 180,
            Value = 30,
            Width = 60,
            Margin = new Padding(4, 4, 10, 0)
        };

        _btnRunForecast = new Button
        {
            Text = "Chạy Dự báo",
            Width = 126,
            Margin = new Padding(0, 0, 6, 0)
        };
        UITheme.StylePrimaryButton(_btnRunForecast);
        _btnRunForecast.Click += (_, _) => RunReorderForecast();

        _btnExportForecastExcel = new Button
        {
            Text = "Xuất Excel",
            Width = 100,
            Margin = new Padding(0, 0, 6, 0)
        };
        UITheme.StyleSecondaryButton(_btnExportForecastExcel);
        _btnExportForecastExcel.Click += (_, _) => ExportForecast("EXCEL");

        _btnExportForecastPdf = new Button
        {
            Text = "Xuất PDF",
            Width = 92
        };
        UITheme.StyleSecondaryButton(_btnExportForecastPdf);
        _btnExportForecastPdf.Click += (_, _) => ExportForecast("PDF");

        flow.Controls.AddRange(new Control[]
        {
            CreateInlineLabel("Kỳ bán từ:"),
            _dtpForecastFrom,
            CreateInlineLabel("đến:"),
            _dtpForecastTo,
            CreateInlineLabel("Phủ tồn (ngày):"),
            _nudCoverDays,
            _btnRunForecast,
            _btnExportForecastExcel,
            _btnExportForecastPdf
        });

        filterCard.Controls.Add(flow);

        var kpiRow = CreateKpiTable(4);
        kpiRow.Controls.Add(CreateKpiCard("KHẨN CẤP (URGENT)", UITheme.Danger, out _lblKpiUrgent), 0, 0);
        kpiRow.Controls.Add(CreateKpiCard("CẦN NHẬP SỚM (< MỤC TIÊU)", UITheme.Warning, out _lblKpiSoon), 1, 0);
        kpiRow.Controls.Add(CreateKpiCard("TỒN KHO ỔN ĐỊNH", UITheme.Success, out _lblKpiStable), 2, 0);
        kpiRow.Controls.Add(CreateKpiCard("TỔNG SL ĐỀ XUẤT NHẬP", UITheme.Primary, out _lblKpiSuggestedUnits), 3, 0);

        var gridCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(gridCard);

        _dgvForecast = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvForecast);

        _dgvForecast.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.DrugCode), HeaderText = "Mã", FillWeight = 62 });
        _dgvForecast.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 145 });
        _dgvForecast.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.Category), HeaderText = "Loại", FillWeight = 48 });

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.CurrentStockQuantity), HeaderText = "Tồn hiện tại", FillWeight = 78 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvForecast.Columns.Add(colStock);

        var colMin = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.MinimumStockLevel), HeaderText = "Định mức Min", FillWeight = 82 };
        UIFormatHelper.ConfigureIntegerColumn(colMin);
        _dgvForecast.Columns.Add(colMin);

        var colSold = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.PeriodSoldQuantity), HeaderText = "Đã bán kỳ", FillWeight = 72 };
        UIFormatHelper.ConfigureIntegerColumn(colSold);
        _dgvForecast.Columns.Add(colSold);

        var colAvg = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.AvgDailySales), HeaderText = "Bán/ngày", FillWeight = 68 };
        colAvg.DefaultCellStyle.Format = "0.00";
        colAvg.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _dgvForecast.Columns.Add(colAvg);

        var colDos = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.DaysOfSupply), HeaderText = "Đủ bán (ngày)", FillWeight = 86 };
        colDos.DefaultCellStyle.Format = "0.0";
        colDos.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _dgvForecast.Columns.Add(colDos);

        var colSuggest = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.SuggestedReorderQty), HeaderText = "Đề xuất nhập", FillWeight = 85 };
        UIFormatHelper.ConfigureIntegerColumn(colSuggest);
        _dgvForecast.Columns.Add(colSuggest);

        _dgvForecast.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.PriorityLabel), HeaderText = "Ưu tiên", FillWeight = 85 });
        _dgvForecast.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ForecastGridRow.Reason), HeaderText = "Lý do phân tích", FillWeight = 200 });
        UITheme.EnableStatusBadgeColumn(_dgvForecast, nameof(ForecastGridRow.PriorityLabel));
        _dgvForecast.RowPrePaint += OnForecastRowPrePaint;

        gridCard.Controls.Add(_dgvForecast);

        container.Controls.Add(gridCard);
        container.Controls.Add(kpiRow);
        container.Controls.Add(filterCard);
        return container;
    }

    private Control BuildClearanceTabContent()
    {
        var container = new Panel { Dock = DockStyle.Fill };

        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(12, 10, 12, 10)
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpClearanceRefDate = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = new DateTime(2026, 12, 1),
            Width = 108,
            Margin = new Padding(4, 4, 8, 0)
        };

        _nudClearanceWarningDays = new NumericUpDown
        {
            Minimum = 7,
            Maximum = 90,
            Value = 30,
            Width = 60,
            Margin = new Padding(4, 4, 10, 0)
        };

        _btnRunClearance = new Button
        {
            Text = "Mô phỏng Xả kho (-10%)",
            Width = 180,
            Margin = new Padding(0, 0, 6, 0)
        };
        UITheme.StylePrimaryButton(_btnRunClearance);
        _btnRunClearance.Click += (_, _) => RunNearExpiryClearanceSimulation();

        _btnExportClearanceExcel = new Button
        {
            Text = "Xuất Excel",
            Width = 100,
            Margin = new Padding(0, 0, 6, 0)
        };
        UITheme.StyleSecondaryButton(_btnExportClearanceExcel);
        _btnExportClearanceExcel.Click += (_, _) => ExportClearance("EXCEL");

        _btnExportClearancePdf = new Button
        {
            Text = "Xuất PDF",
            Width = 92
        };
        UITheme.StyleSecondaryButton(_btnExportClearancePdf);
        _btnExportClearancePdf.Click += (_, _) => ExportClearance("PDF");

        flow.Controls.AddRange(new Control[]
        {
            CreateInlineLabel("Ngày tham chiếu:"),
            _dtpClearanceRefDate,
            CreateInlineLabel("Ngưỡng cận date (ngày):"),
            _nudClearanceWarningDays,
            _btnRunClearance,
            _btnExportClearanceExcel,
            _btnExportClearancePdf
        });

        filterCard.Controls.Add(flow);

        var kpiRow = CreateKpiTable(4);
        kpiRow.Controls.Add(CreateKpiCard("LÔ CẬN DATE CẦN XỬ LÝ", UITheme.Warning, out _lblKpiBatchCount), 0, 0);
        kpiRow.Controls.Add(CreateKpiCard("VỐN NGUY CƠ MẤT TRẮNG", UITheme.Danger, out _lblKpiAtRiskCapital), 1, 0);
        kpiRow.Controls.Add(CreateKpiCard("DOANH THU DỰ KIẾN (-10%)", UITheme.Primary, out _lblKpiProjectedRevenue), 2, 0);
        kpiRow.Controls.Add(CreateKpiCard("LÃI / VỐN GIỮ LẠI DỰ KIẾN", UITheme.Success, out _lblKpiProjectedMargin), 3, 0);

        var gridCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(gridCard);

        _dgvNearExpiry = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvNearExpiry);

        _dgvNearExpiry.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.DrugCode), HeaderText = "Mã", FillWeight = 62 });
        _dgvNearExpiry.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 145 });
        _dgvNearExpiry.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.BatchNumber), HeaderText = "Số lô FEFO", FillWeight = 100 });

        var colExpiryDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.ExpiryDate), HeaderText = "Hạn SD", FillWeight = 85 };
        UIFormatHelper.ConfigureDateColumn(colExpiryDate);
        _dgvNearExpiry.Columns.Add(colExpiryDate);

        var colDays = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.DaysRemaining), HeaderText = "Còn (ngày)", FillWeight = 72 };
        UIFormatHelper.ConfigureIntegerColumn(colDays);
        _dgvNearExpiry.Columns.Add(colDays);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.QuantityOnHand), HeaderText = "SL tồn", FillWeight = 65 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvNearExpiry.Columns.Add(colQty);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.HistoricalCostPrice), HeaderText = "Giá vốn", FillWeight = 82 };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        _dgvNearExpiry.Columns.Add(colCost);

        var colListPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.ListPrice), HeaderText = "Giá niêm yết", FillWeight = 88 };
        UIFormatHelper.ConfigureCurrencyColumn(colListPrice);
        _dgvNearExpiry.Columns.Add(colListPrice);

        var colClearPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.ClearancePrice), HeaderText = "Giá xả (-10%)", FillWeight = 88 };
        UIFormatHelper.ConfigureCurrencyColumn(colClearPrice);
        _dgvNearExpiry.Columns.Add(colClearPrice);

        var colRisk = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.AtRiskCapital), HeaderText = "Vốn nguy cơ", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colRisk);
        _dgvNearExpiry.Columns.Add(colRisk);

        var colRev = new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.ProjectedRevenue), HeaderText = "Thu hồi dự kiến", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colRev);
        _dgvNearExpiry.Columns.Add(colRev);

        _dgvNearExpiry.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NearExpiryClearanceRow.Recommendation), HeaderText = "Đề xuất hành động", FillWeight = 140 });

        gridCard.Controls.Add(_dgvNearExpiry);

        container.Controls.Add(gridCard);
        container.Controls.Add(kpiRow);
        container.Controls.Add(filterCard);
        return container;
    }

    private void RunReorderForecast()
    {
        try
        {
            SmartForecastSummary summary = _forecastService.GenerateReorderForecast(
                fromDate: _dtpForecastFrom.Value.Date,
                toDate: _dtpForecastTo.Value.Date,
                targetCoverDays: (int)_nudCoverDays.Value);

            _lastForecastSummary = summary;

            _lblKpiUrgent.Text = $"{UIFormatHelper.FormatNumber(summary.UrgentCount)} thuốc";
            _lblKpiSoon.Text = $"{UIFormatHelper.FormatNumber(summary.ReorderSoonCount)} thuốc";
            _lblKpiStable.Text = $"{UIFormatHelper.FormatNumber(summary.StableCount)} thuốc";
            _lblKpiSuggestedUnits.Text = $"{UIFormatHelper.FormatNumber(summary.TotalSuggestedUnits)} ĐV";

            var rows = summary.Suggestions.Select(s => new ForecastGridRow(
                PriorityValue: s.Priority,
                DrugCode: s.DrugCode,
                DrugName: s.DrugName,
                Category: s.IsPrescriptionOnly ? "Rx" : "OTC",
                CurrentStockQuantity: s.CurrentStockQuantity,
                MinimumStockLevel: s.MinimumStockLevel,
                PeriodSoldQuantity: s.PeriodSoldQuantity,
                AvgDailySales: s.AvgDailySales,
                DaysOfSupply: s.DaysOfSupply,
                SuggestedReorderQty: s.SuggestedReorderQty,
                PriorityLabel: FormatPriority(s.Priority),
                Reason: s.Reason)).ToList();

            _dgvForecast.DataSource = new BindingList<ForecastGridRow>(rows);
            _dgvForecast.ClearSelection();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo dự báo nhập hàng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RunNearExpiryClearanceSimulation()
    {
        try
        {
            StockExpiryReportResult report = _inventoryReportService.GetStockAndNearExpiryReport(
                referenceDate: _dtpClearanceRefDate.Value.Date,
                warningDays: (int)_nudClearanceWarningDays.Value,
                onlyNearExpiryOrExpired: true);

            decimal discountFactor = 1m - NearExpiryClearanceStrategy.DiscountRate;
            var nearExpiryItems = report.Items.Where(i => i.IsNearExpiry).ToList();

            var rows = new List<NearExpiryClearanceRow>(nearExpiryItems.Count);
            decimal totalAtRiskCapital = 0m;
            decimal totalProjectedRevenue = 0m;

            foreach (StockBatchReportItem item in nearExpiryItems)
            {
                decimal clearanceUnitPrice = Math.Round(
                    item.Row.ListPrice * discountFactor,
                    0,
                    MidpointRounding.AwayFromZero);
                decimal projectedRevenue = item.Row.QuantityOnHand * clearanceUnitPrice;

                totalAtRiskCapital += item.StockValue;
                totalProjectedRevenue += projectedRevenue;

                rows.Add(new NearExpiryClearanceRow(
                    DrugCode: item.Row.DrugCode,
                    DrugName: item.Row.DrugName,
                    BatchNumber: item.Row.BatchNumber,
                    ExpiryDate: item.Row.ExpiryDate,
                    DaysRemaining: item.DaysRemaining,
                    QuantityOnHand: item.Row.QuantityOnHand,
                    HistoricalCostPrice: item.Row.HistoricalCostPrice,
                    ListPrice: item.Row.ListPrice,
                    ClearancePrice: clearanceUnitPrice,
                    AtRiskCapital: item.StockValue,
                    ProjectedRevenue: projectedRevenue,
                    Recommendation: $"Bật mã {NearExpiryClearanceStrategy.StrategyCode} (-10%) tại POS"));
            }

            _lastClearanceItems = rows.Select(r => new NearExpiryClearanceExportItem(
                DrugCode: r.DrugCode,
                DrugName: r.DrugName,
                BatchNumber: r.BatchNumber,
                ExpiryDate: r.ExpiryDate,
                DaysRemaining: r.DaysRemaining,
                QuantityOnHand: r.QuantityOnHand,
                HistoricalCostPrice: r.HistoricalCostPrice,
                ListPrice: r.ListPrice,
                ClearancePrice: r.ClearancePrice,
                AtRiskCapital: r.AtRiskCapital,
                ProjectedRevenue: r.ProjectedRevenue,
                Recommendation: r.Recommendation)).ToList();

            decimal projectedMargin = totalProjectedRevenue - totalAtRiskCapital;

            _lblKpiBatchCount.Text = $"{UIFormatHelper.FormatNumber(rows.Count)} lô";
            _lblKpiAtRiskCapital.Text = UIFormatHelper.FormatCurrency(totalAtRiskCapital);
            _lblKpiProjectedRevenue.Text = UIFormatHelper.FormatCurrency(totalProjectedRevenue);
            _lblKpiProjectedMargin.Text = UIFormatHelper.FormatCurrency(projectedMargin);
            _lblKpiProjectedMargin.ForeColor = projectedMargin >= 0m ? UITheme.Success : UITheme.Danger;

            _dgvNearExpiry.DataSource = new BindingList<NearExpiryClearanceRow>(rows);
            _dgvNearExpiry.ClearSelection();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo mô phỏng xả kho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportForecast(string formatCode)
    {
        if (_lastForecastSummary is null)
        {
            RunReorderForecast();
            if (_lastForecastSummary is null)
            {
                return;
            }
        }

        try
        {
            ReportExportRequest request = _forecastService.BuildForecastExportRequest(_lastForecastSummary);
            ExportWithFactory(request, formatCode, $"DuBao_NhapHang_DaysOfSupply_{DateTime.Now:yyyyMMdd_HHmm}");
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể xuất báo cáo dự báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportClearance(string formatCode)
    {
        try
        {
            ReportExportRequest request = _forecastService.BuildNearExpiryClearanceExportRequest(
                referenceDate: _dtpClearanceRefDate.Value.Date,
                warningDays: (int)_nudClearanceWarningDays.Value,
                items: _lastClearanceItems);
            ExportWithFactory(request, formatCode, $"KichBan_XaKho_CanDate_BR12_{DateTime.Now:yyyyMMdd_HHmm}");
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể xuất kịch bản xả kho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportWithFactory(ReportExportRequest request, string formatCode, string defaultFileName)
    {
        ReportFormatOption? formatOption = _exporterFactory
            .GetSupportedFormats()
            .FirstOrDefault(f => string.Equals(f.FormatCode, formatCode, StringComparison.OrdinalIgnoreCase));

        if (formatOption is null)
        {
            MessageBox.Show(
                $"Định dạng xuất '{formatCode}' chưa được đăng ký trong ReportExporterFactory.",
                "Không tìm thấy định dạng",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var saveDialog = new SaveFileDialog
        {
            Title = $"Xuất báo cáo định dạng {formatOption.DisplayName}",
            FileName = $"{defaultFileName}{formatOption.FileExtension}",
            Filter = $"{formatOption.DisplayName} (*{formatOption.FileExtension})|*{formatOption.FileExtension}",
            AddExtension = true
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        IReportExporter exporter = _exporterFactory.Create(formatOption.FormatCode);
        exporter.Export(request, saveDialog.FileName);

        DialogResult openPrompt = MessageBox.Show(
            $"Xuất báo cáo thành công tại:\n{saveDialog.FileName}\n\nBạn có muốn mở tệp ngay bây giờ?",
            "Xuất báo cáo thành công",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information);

        if (openPrompt == DialogResult.Yes)
        {
            Process.Start(new ProcessStartInfo(saveDialog.FileName) { UseShellExecute = true });
        }
    }

    private void OnForecastRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvForecast.Rows.Count)
        {
            return;
        }

        if (_dgvForecast.Rows[e.RowIndex].DataBoundItem is not ForecastGridRow row)
        {
            return;
        }

        DataGridViewCellStyle style = _dgvForecast.Rows[e.RowIndex].DefaultCellStyle;
        if (row.PriorityValue == ReorderPriority.Urgent)
        {
            style.BackColor = UITheme.DangerRowBackground;
            style.ForeColor = UITheme.DangerText;
        }
        else if (row.PriorityValue == ReorderPriority.ReorderSoon)
        {
            style.BackColor = UITheme.LowStockRowBackground;
            style.ForeColor = UITheme.WarningText;
        }
    }

    private static Label CreateInlineLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = UITheme.DefaultFont,
            Margin = new Padding(0, 8, 2, 0)
        };
    }

    private static TableLayoutPanel CreateKpiTable(int columns)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 82,
            ColumnCount = columns,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 8)
        };

        float percent = 100f / columns;
        for (int i = 0; i < columns; i++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
        }

        return table;
    }

    private static Panel CreateKpiCard(string title, Color valueColor, out Label valueLabel)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 0, 4, 0),
            Padding = new Padding(12, 8, 12, 8)
        };
        UITheme.StyleCardPanel(card);

        var lblTitle = new Label
        {
            Text = title,
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 20
        };

        valueLabel = new Label
        {
            Text = "0",
            Font = UITheme.HeaderFont,
            ForeColor = valueColor,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        card.Controls.Add(valueLabel);
        card.Controls.Add(lblTitle);
        return card;
    }

    private static string FormatPriority(ReorderPriority priority)
    {
        return priority switch
        {
            ReorderPriority.Urgent => "KHẨN CẤP",
            ReorderPriority.ReorderSoon => "Nhập sớm",
            _ => "Ổn định"
        };
    }
}
