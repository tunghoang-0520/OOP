using System.ComponentModel;
using System.Diagnostics;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Báo cáo Kho tổng hợp BC01 (Tồn theo Lô &amp; Cận date) và BC02 (Nhập hàng &amp; Công nợ NCC).
/// Nạp động các định dạng xuất báo cáo từ GoF ReportExporterFactory (Excel/PDF/CSV...).
/// </summary>
public sealed class InventoryExpiryReportForm : Form
{
    private sealed record IdNameOption(int Id, string Name);
    private sealed record BatchStatusOption(int Value, string Label);

    private sealed record StockExpiryGridRow(
        string DrugCode,
        string DrugName,
        string GroupName,
        string Unit,
        string BatchNumber,
        DateTime ManufactureDate,
        DateTime ExpiryDate,
        int DaysRemaining,
        int QuantityOnHand,
        decimal HistoricalCostPrice,
        decimal StockValue,
        string StatusText,
        string WarningText,
        bool IsExpired,
        bool IsNearExpiry);

    private readonly InventoryReportService _reportService;
    private readonly CatalogService _catalogService;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private ComboBox _cboExportFormat = null!;
    private Button _btnExport = null!;
    private TabControl _tabControl = null!;

    private DateTimePicker _dtpStockRefDate = null!;
    private ComboBox _cboWarningDays = null!;
    private ComboBox _cboStockGroup = null!;
    private ComboBox _cboStockDrug = null!;
    private ComboBox _cboStockStatus = null!;
    private CheckBox _chkOnlyNearOrExpired = null!;
    private Button _btnLoadStockReport = null!;
    private Button _btnResetStockReport = null!;
    private Label _lblStockSummary = null!;
    private DataGridView _dgvStockReport = null!;

    private DateTimePicker _dtpProcurementFrom = null!;
    private DateTimePicker _dtpProcurementTo = null!;
    private ComboBox _cboProcurementSupplier = null!;
    private Button _btnLoadProcurementReport = null!;
    private Label _lblProcurementSummary = null!;
    private DataGridView _dgvProcurementSuppliers = null!;
    private DataGridView _dgvProcurementImports = null!;

    private StockExpiryReportResult? _lastStockReport;
    private ProcurementDebtReportResult? _lastProcurementReport;

    public InventoryExpiryReportForm(
        InventoryReportService reportService,
        CatalogService catalogService,
        ReportExporterFactory exporterFactory,
        ICurrentUserContext userContext,
        int initialTabIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(reportService);
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(exporterFactory);
        ArgumentNullException.ThrowIfNull(userContext);

        _reportService = reportService;
        _catalogService = catalogService;
        _exporterFactory = exporterFactory;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        if (initialTabIndex >= 0 && initialTabIndex < _tabControl.TabCount)
        {
            _tabControl.SelectedIndex = initialTabIndex;
        }

        LoadReferenceFilters();
        BindExportFormats();
        LoadStockReport();
        LoadProcurementReport();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Báo cáo Tồn kho Cận date (BC01) & Nhập hàng Công nợ NCC (BC02)";
        MinimumSize = new Size(1080, 660);

        Panel exportBar = BuildExportBar();

        _tabControl = new TabControl { Dock = DockStyle.Fill, Font = UITheme.DefaultFont };
        UITheme.StyleTabControl(_tabControl);
        var tabStockReport = new TabPage("BC01 — Tồn kho theo Lô & Cận date") { Padding = new Padding(8), BackColor = UITheme.Background };
        var tabProcurementReport = new TabPage("BC02 — Nhập hàng theo kỳ & Công nợ NCC") { Padding = new Padding(8), BackColor = UITheme.Background };

        BuildStockReportTab(tabStockReport);
        BuildProcurementReportTab(tabProcurementReport);

        _tabControl.TabPages.Add(tabStockReport);
        _tabControl.TabPages.Add(tabProcurementReport);

        Controls.Add(_tabControl);
        Controls.Add(exportBar);
    }

    private Panel BuildExportBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(bar);

        var lblTitle = new Label
        {
            Text = "BÁO CÁO PHÂN HỆ KHO THUỐC (XUẤT CHUẨN UNICODE)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Left,
            Width = 480,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 420,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _btnExport = new Button { Text = "Xuất báo cáo", Width = 132 };
        UITheme.StylePrimaryButton(_btnExport);
        _btnExport.Click += (_, _) => ExportActiveTab();

        _cboExportFormat = new ComboBox { Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };

        rightFlow.Controls.Add(_btnExport);
        rightFlow.Controls.Add(_cboExportFormat);
        rightFlow.Controls.Add(new Label { Text = "Định dạng:", AutoSize = true, Margin = new Padding(0, 6, 6, 0) });

        bar.Controls.Add(lblTitle);
        bar.Controls.Add(rightFlow);
        return bar;
    }

    private void BuildStockReportTab(TabPage tab)
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _dtpStockRefDate = CreateDatePicker(DateTime.Today, 112);
        _cboWarningDays = new ComboBox { Width = 92, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboWarningDays.Items.AddRange([30, 60, 90]);
        _cboWarningDays.SelectedIndex = 0;

        _cboStockGroup = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboStockDrug = new ComboBox { Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboStockStatus = new ComboBox { Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboStockStatus.DisplayMember = nameof(BatchStatusOption.Label);
        _cboStockStatus.ValueMember = nameof(BatchStatusOption.Value);
        _cboStockStatus.DataSource = new List<BatchStatusOption>
        {
            new(-1, "(Tất cả lô)"),
            new((int)BatchStatus.Active, "Đang bán (Active)"),
            new((int)BatchStatus.Expired, "Hết hạn (Expired)"),
            new((int)BatchStatus.Disposed, "Đã hủy (Disposed)")
        };

        _chkOnlyNearOrExpired = new CheckBox { Text = "Chỉ cận date / hết hạn", AutoSize = true, Margin = new Padding(6, 6, 6, 0) };

        _btnLoadStockReport = new Button { Text = "Xem BC01", Width = 96 };
        UITheme.StylePrimaryButton(_btnLoadStockReport);
        _btnLoadStockReport.Click += (_, _) => LoadStockReport();

        _btnResetStockReport = new Button { Text = "Đặt lại", Width = 80 };
        UITheme.StyleSecondaryButton(_btnResetStockReport);
        _btnResetStockReport.Click += (_, _) => ResetStockReportFilters();

        flow.Controls.Add(new Label { Text = "Ngày mốc:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpStockRefDate);
        flow.Controls.Add(new Label { Text = "Cận date (ngày):", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboWarningDays);
        flow.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboStockGroup);
        flow.Controls.Add(new Label { Text = "Thuốc:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboStockDrug);
        flow.Controls.Add(_cboStockStatus);
        flow.Controls.Add(_chkOnlyNearOrExpired);
        flow.Controls.Add(_btnLoadStockReport);
        flow.Controls.Add(_btnResetStockReport);
        filterCard.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4, 6, 4, 4) };
        _lblStockSummary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblStockSummary);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(gridCard);

        _dgvStockReport = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvStockReport);
        ConfigureStockReportColumns();
        _dgvStockReport.CellFormatting += OnStockReportCellFormatting;
        gridCard.Controls.Add(_dgvStockReport);

        tab.Controls.Add(gridCard);
        tab.Controls.Add(summaryPanel);
        tab.Controls.Add(filterCard);
    }

    private void BuildProcurementReportTab(TabPage tab)
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpProcurementFrom = CreateDatePicker(DateTime.Today.AddMonths(-3), 115);
        _dtpProcurementTo = CreateDatePicker(DateTime.Today, 115);
        _cboProcurementSupplier = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };

        _btnLoadProcurementReport = new Button { Text = "Xem BC02", Width = 102 };
        UITheme.StylePrimaryButton(_btnLoadProcurementReport);
        _btnLoadProcurementReport.Click += (_, _) => LoadProcurementReport();

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpProcurementFrom);
        flow.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
        flow.Controls.Add(_dtpProcurementTo);
        flow.Controls.Add(new Label { Text = "Nhà cung cấp:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
        flow.Controls.Add(_cboProcurementSupplier);
        flow.Controls.Add(_btnLoadProcurementReport);
        filterCard.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4, 6, 4, 4) };
        _lblProcurementSummary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblProcurementSummary);

        var split = new SplitContainer
        {
            Width = 920,
            Height = 460,
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 210
        };

        var topCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(topCard);
        topCard.Controls.Add(BuildProcurementSupplierGrid());
        topCard.Controls.Add(new Label
        {
            Text = "TỔNG HỢP NHẬP HÀNG & CÔNG NỢ HIỆN TẠI THEO NHÀ CUNG CẤP",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 24
        });

        var bottomCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(bottomCard);
        bottomCard.Controls.Add(BuildProcurementImportGrid());
        bottomCard.Controls.Add(new Label
        {
            Text = "CHI TIẾT PHIẾU NHẬP TRONG KỲ",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 24
        });

        split.Panel1.Controls.Add(topCard);
        split.Panel2.Controls.Add(bottomCard);

        tab.Controls.Add(split);
        tab.Controls.Add(summaryPanel);
        tab.Controls.Add(filterCard);
    }

    private DataGridView BuildProcurementSupplierGrid()
    {
        _dgvProcurementSuppliers = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvProcurementSuppliers);

        _dgvProcurementSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.SupplierCode), HeaderText = "Mã NCC", FillWeight = 80 });
        _dgvProcurementSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.SupplierName), HeaderText = "Tên nhà cung cấp", FillWeight = 180 });

        var colCount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.CompletedImportsInPeriod), HeaderText = "Số phiếu hoàn thành", FillWeight = 85 };
        UIFormatHelper.ConfigureIntegerColumn(colCount);
        _dgvProcurementSuppliers.Columns.Add(colCount);

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.TotalImportAmountInPeriod), HeaderText = "Tổng nhập trong kỳ", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvProcurementSuppliers.Columns.Add(colTotal);

        var colPaid = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.TotalPaidInPeriod), HeaderText = "Đã thanh toán kỳ", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colPaid);
        _dgvProcurementSuppliers.Columns.Add(colPaid);

        var colDebt = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.CurrentDebt), HeaderText = "Công nợ hiện tại", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colDebt);
        _dgvProcurementSuppliers.Columns.Add(colDebt);

        return _dgvProcurementSuppliers;
    }

    private DataGridView BuildProcurementImportGrid()
    {
        _dgvProcurementImports = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvProcurementImports);

        _dgvProcurementImports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.ImportReceiptCode), HeaderText = "Mã phiếu nhập", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.DocumentDate), HeaderText = "Ngày lập", FillWeight = 80 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvProcurementImports.Columns.Add(colDate);

        _dgvProcurementImports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.SupplierCode), HeaderText = "Mã NCC", FillWeight = 75 });
        _dgvProcurementImports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.SupplierName), HeaderText = "Nhà cung cấp", FillWeight = 155 });

        var colLines = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.LineCount), HeaderText = "Số dòng", FillWeight = 60 };
        UIFormatHelper.ConfigureIntegerColumn(colLines);
        _dgvProcurementImports.Columns.Add(colLines);

        var colAmount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.TotalImportAmount), HeaderText = "Tổng tiền nhập", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colAmount);
        _dgvProcurementImports.Columns.Add(colAmount);

        _dgvProcurementImports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.Status), HeaderText = "Trạng thái", FillWeight = 80 });
        UITheme.EnableStatusBadgeColumn(_dgvProcurementImports, nameof(SupplierProcurementReportRow.Status));
        return _dgvProcurementImports;
    }

    private void ConfigureStockReportColumns()
    {
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 72 });
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 140 });
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.GroupName), HeaderText = "Nhóm", FillWeight = 88 });
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.Unit), HeaderText = "ĐVT", FillWeight = 48 });
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.BatchNumber), HeaderText = "Số lô", FillWeight = 82 });

        var colManufactureDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.ManufactureDate), HeaderText = "NSX", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colManufactureDate);
        _dgvStockReport.Columns.Add(colManufactureDate);

        var colExpiryDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.ExpiryDate), HeaderText = "HSD", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colExpiryDate);
        _dgvStockReport.Columns.Add(colExpiryDate);

        var colDays = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.DaysRemaining), HeaderText = "Còn (ngày)", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colDays);
        _dgvStockReport.Columns.Add(colDays);

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.QuantityOnHand), HeaderText = "Tồn lô", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvStockReport.Columns.Add(colStock);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.HistoricalCostPrice), HeaderText = "Giá vốn", FillWeight = 80 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvStockReport.Columns.Add(colPrice);

        var colVal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.StockValue), HeaderText = "Giá trị tồn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colVal);
        _dgvStockReport.Columns.Add(colVal);

        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 70 });
        _dgvStockReport.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockExpiryGridRow.WarningText), HeaderText = "Cảnh báo", FillWeight = 95 });
        UITheme.EnableStatusBadgeColumn(_dgvStockReport, nameof(StockExpiryGridRow.StatusText), nameof(StockExpiryGridRow.WarningText));
    }

    private static DateTimePicker CreateDatePicker(DateTime initialValue, int width)
    {
        return new DateTimePicker
        {
            Width = width,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = initialValue
        };
    }

    private void LoadReferenceFilters()
    {
        try
        {
            var groupOptions = new List<IdNameOption> { new(0, "(Tất cả nhóm)") };
            groupOptions.AddRange(_catalogService.GetAllGroups(includeInactive: true).Select(g => new IdNameOption(g.Id, g.GroupName)));
            _cboStockGroup.DisplayMember = nameof(IdNameOption.Name);
            _cboStockGroup.ValueMember = nameof(IdNameOption.Id);
            _cboStockGroup.DataSource = groupOptions;

            var drugOptions = new List<IdNameOption> { new(0, "(Tất cả thuốc)") };
            drugOptions.AddRange(_catalogService.SearchDrugs(includeInactive: true).Select(d => new IdNameOption(d.DrugId, $"{d.DrugCode} - {d.DrugName}")));
            _cboStockDrug.DisplayMember = nameof(IdNameOption.Name);
            _cboStockDrug.ValueMember = nameof(IdNameOption.Id);
            _cboStockDrug.DataSource = drugOptions;

            var supplierOptions = new List<IdNameOption> { new(0, "(Tất cả nhà cung cấp)") };
            supplierOptions.AddRange(_catalogService.GetSuppliers(includeInactive: true).Select(s => new IdNameOption(s.Id, $"{s.SupplierCode} - {s.SupplierName}")));
            _cboProcurementSupplier.DisplayMember = nameof(IdNameOption.Name);
            _cboProcurementSupplier.ValueMember = nameof(IdNameOption.Id);
            _cboProcurementSupplier.DataSource = supplierOptions;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp bộ lọc báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BindExportFormats()
    {
        IReadOnlyList<ReportFormatOption> formats = _exporterFactory.GetSupportedFormats();
        _cboExportFormat.DisplayMember = nameof(ReportFormatOption.DisplayName);
        _cboExportFormat.ValueMember = nameof(ReportFormatOption.FormatCode);
        _cboExportFormat.DataSource = formats.ToList();
        _btnExport.Enabled = formats.Count > 0;
    }

    private void LoadStockReport()
    {
        try
        {
            int warningDays = _cboWarningDays.SelectedItem is int days ? days : 30;
            int? drugGroupId = _cboStockGroup.SelectedValue is int gid && gid > 0 ? gid : null;
            int? drugId = _cboStockDrug.SelectedValue is int tid && tid > 0 ? tid : null;
            BatchStatus? status = _cboStockStatus.SelectedValue is int st && st >= 0 ? (BatchStatus)st : null;

            StockExpiryReportResult result = _reportService.GetStockAndNearExpiryReport(
                referenceDate: _dtpStockRefDate.Value.Date,
                warningDays: warningDays,
                drugId: drugId,
                drugGroupId: drugGroupId,
                status: status,
                onlyNearExpiryOrExpired: _chkOnlyNearOrExpired.Checked);

            _lastStockReport = result;

            var gridRows = result.Items.Select(item =>
            {
                string warningText = item.IsExpired
                    ? "ĐÃ HẾT HẠN"
                    : item.IsNearExpiry
                        ? $"Cận date (≤ {result.WarningDays}n)"
                        : "Bình thường";

                return new StockExpiryGridRow(
                    item.Row.DrugCode,
                    item.Row.DrugName,
                    item.Row.GroupName,
                    item.Row.Unit,
                    item.Row.BatchNumber,
                    item.Row.ManufactureDate,
                    item.Row.ExpiryDate,
                    item.DaysRemaining,
                    item.Row.QuantityOnHand,
                    item.Row.HistoricalCostPrice,
                    item.StockValue,
                    item.Row.Status.ToString(),
                    warningText,
                    item.IsExpired,
                    item.IsNearExpiry);
            }).ToList();

            _dgvStockReport.DataSource = new BindingList<StockExpiryGridRow>(gridRows);
            _lblStockSummary.Text =
                $"Tổng số lô: {UIFormatHelper.FormatNumber(result.TotalBatches)} | " +
                $"Lô cận date: {UIFormatHelper.FormatNumber(result.NearExpiryBatchCount)} | " +
                $"Lô hết hạn còn tồn: {UIFormatHelper.FormatNumber(result.ExpiredBatchCount)} | " +
                $"Tổng tồn: {UIFormatHelper.FormatNumber(result.TotalUnitsInStock)} ĐVT | " +
                $"Tổng giá trị vốn: {UIFormatHelper.FormatCurrency(result.TotalStockCostValue)}";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tải báo cáo BC01", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResetStockReportFilters()
    {
        _dtpStockRefDate.Value = DateTime.Today;
        _cboWarningDays.SelectedIndex = 0;
        if (_cboStockGroup.Items.Count > 0)
        {
            _cboStockGroup.SelectedIndex = 0;
        }

        if (_cboStockDrug.Items.Count > 0)
        {
            _cboStockDrug.SelectedIndex = 0;
        }

        _cboStockStatus.SelectedIndex = 0;
        _chkOnlyNearOrExpired.Checked = false;
        LoadStockReport();
    }

    private void LoadProcurementReport()
    {
        _errorProvider.SetError(_dtpProcurementTo, string.Empty);

        DateTime fromDate = _dtpProcurementFrom.Value.Date;
        DateTime toDate = _dtpProcurementTo.Value.Date;
        if (toDate < fromDate)
        {
            _errorProvider.SetError(_dtpProcurementTo, "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
            return;
        }

        try
        {
            int? supplierId = _cboProcurementSupplier.SelectedValue is int sid && sid > 0 ? sid : null;
            ProcurementDebtReportResult result = _reportService.GetProcurementAndDebtReport(
                fromDate: fromDate,
                toDate: toDate.AddDays(1).AddSeconds(-1),
                supplierId: supplierId);

            _lastProcurementReport = result;
            _dgvProcurementSuppliers.DataSource = new BindingList<SupplierDebtSummary>([.. result.SupplierSummaries]);
            _dgvProcurementImports.DataSource = new BindingList<SupplierProcurementReportRow>([.. result.ImportRows]);

            _lblProcurementSummary.Text =
                $"Phiếu nhập hoàn thành: {UIFormatHelper.FormatNumber(result.TotalCompletedImports)} | " +
                $"Tổng tiền nhập kỳ: {UIFormatHelper.FormatCurrency(result.TotalImportAmount)} | " +
                $"Đã thanh toán kỳ: {UIFormatHelper.FormatCurrency(result.TotalDebtPaidInPeriod)} | " +
                $"Tổng công nợ NCC hiện tại: {UIFormatHelper.FormatCurrency(result.TotalOutstandingDebt)}";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tải báo cáo BC02", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportActiveTab()
    {
        if (_cboExportFormat.SelectedItem is not ReportFormatOption formatOption)
        {
            MessageBox.Show("Chưa có định dạng xuất báo cáo nào được đăng ký.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool isStockTab = _tabControl.SelectedIndex == 0;
        if (isStockTab && _lastStockReport is null)
        {
            LoadStockReport();
        }
        else if (!isStockTab && _lastProcurementReport is null)
        {
            LoadProcurementReport();
        }

        ReportExportRequest? request = isStockTab ? BuildStockExportRequest() : BuildProcurementExportRequest();
        if (request is null)
        {
            return;
        }

        string defaultPrefix = isStockTab ? "BC01_TonKho_CanDate" : "BC02_NhapHang_CongNoNCC";
        using var sfd = new SaveFileDialog
        {
            Title = $"Xuất {request.ReportTitle}",
            FileName = $"{defaultPrefix}_{DateTime.Now:yyyyMMdd_HHmm}{formatOption.FileExtension}",
            Filter = $"{formatOption.DisplayName} (*{formatOption.FileExtension})|*{formatOption.FileExtension}"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            IReportExporter exporter = _exporterFactory.Create(formatOption.FormatCode);
            exporter.Export(request, sfd.FileName);

            DialogResult openNow = MessageBox.Show(
                $"Xuất báo cáo '{Path.GetFileName(sfd.FileName)}' thành công!\nBạn có muốn mở tệp ngay để kiểm tra?",
                "Xuất báo cáo thành công",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (openNow == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi xuất báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (IOException ioEx)
        {
            MessageBox.Show($"Không thể ghi tệp báo cáo (có thể tệp đang được mở): {ioEx.Message}", "Lỗi ghi tệp", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (UnauthorizedAccessException authEx)
        {
            MessageBox.Show($"Không có quyền ghi vào đường dẫn đã chọn: {authEx.Message}", "Lỗi quyền truy cập", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private ReportExportRequest? BuildStockExportRequest()
    {
        if (_lastStockReport is null)
        {
            return null;
        }

        string userDisplay = _userContext.IsAuthenticated
            ? $"{_userContext.FullName} ({_userContext.Username})"
            : "Hệ thống";

        var headers = new List<string>
        {
            "Mã thuốc", "Tên thuốc", "Nhóm thuốc", "ĐVT", "Số lô", "NSX", "HSD",
            "Còn (ngày)", "Tồn lô", "Giá vốn", "Giá trị tồn", "Trạng thái", "Cảnh báo"
        };

        var rows = new List<IReadOnlyList<string>>(_lastStockReport.Items.Count);
        foreach (StockBatchReportItem item in _lastStockReport.Items)
        {
            string warningText = item.IsExpired
                ? "ĐÃ HẾT HẠN"
                : item.IsNearExpiry
                    ? $"Cận date (<= {_lastStockReport.WarningDays} ngày)"
                    : "Bình thường";

            rows.Add(
            [
                item.Row.DrugCode,
                item.Row.DrugName,
                item.Row.GroupName,
                item.Row.Unit,
                item.Row.BatchNumber,
                UIFormatHelper.FormatDate(item.Row.ManufactureDate),
                UIFormatHelper.FormatDate(item.Row.ExpiryDate),
                UIFormatHelper.FormatNumber(item.DaysRemaining),
                UIFormatHelper.FormatNumber(item.Row.QuantityOnHand),
                UIFormatHelper.FormatCurrencyPlain(item.Row.HistoricalCostPrice),
                UIFormatHelper.FormatCurrencyPlain(item.StockValue),
                item.Row.Status.ToString(),
                warningText
            ]);
        }

        var totals = new Dictionary<string, string>
        {
            ["Tổng số lô"] = UIFormatHelper.FormatNumber(_lastStockReport.TotalBatches),
            ["Số lô cận date"] = UIFormatHelper.FormatNumber(_lastStockReport.NearExpiryBatchCount),
            ["Số lô hết hạn còn tồn"] = UIFormatHelper.FormatNumber(_lastStockReport.ExpiredBatchCount),
            ["Tổng đơn vị tồn"] = UIFormatHelper.FormatNumber(_lastStockReport.TotalUnitsInStock),
            ["Tổng giá trị tồn vốn"] = UIFormatHelper.FormatCurrency(_lastStockReport.TotalStockCostValue)
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỒN KHO THEO LÔ & CẢNH BÁO CẬN DATE (BC01)",
            Subtitle: $"Ngày mốc: {UIFormatHelper.FormatDate(_lastStockReport.ReferenceDate)} | Ngưỡng cận date: {_lastStockReport.WarningDays} ngày",
            GeneratedAt: DateTime.Now,
            GeneratedBy: userDisplay,
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }

    private ReportExportRequest? BuildProcurementExportRequest()
    {
        if (_lastProcurementReport is null)
        {
            return null;
        }

        string userDisplay = _userContext.IsAuthenticated
            ? $"{_userContext.FullName} ({_userContext.Username})"
            : "Hệ thống";

        var headers = new List<string>
        {
            "Mã NCC", "Tên nhà cung cấp", "Phiếu hoàn thành", "Tổng nhập trong kỳ (VNĐ)", "Đã thanh toán kỳ (VNĐ)", "Công nợ hiện tại (VNĐ)"
        };

        var rows = new List<IReadOnlyList<string>>(_lastProcurementReport.SupplierSummaries.Count);
        foreach (SupplierDebtSummary s in _lastProcurementReport.SupplierSummaries)
        {
            rows.Add(
            [
                s.SupplierCode,
                s.SupplierName,
                UIFormatHelper.FormatNumber(s.CompletedImportsInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.TotalImportAmountInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.TotalPaidInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.CurrentDebt)
            ]);
        }

        var totals = new Dictionary<string, string>
        {
            ["Tổng số phiếu hoàn thành"] = UIFormatHelper.FormatNumber(_lastProcurementReport.TotalCompletedImports),
            ["Tổng tiền nhập trong kỳ"] = UIFormatHelper.FormatCurrency(_lastProcurementReport.TotalImportAmount),
            ["Tổng đã thanh toán trong kỳ"] = UIFormatHelper.FormatCurrency(_lastProcurementReport.TotalDebtPaidInPeriod),
            ["Tổng công nợ NCC hiện tại"] = UIFormatHelper.FormatCurrency(_lastProcurementReport.TotalOutstandingDebt)
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO NHẬP HÀNG THEO KỲ & CÔNG NỢ NHÀ CUNG CẤP (BC02)",
            Subtitle: $"Từ {UIFormatHelper.FormatDate(_lastProcurementReport.FromDate)} đến {UIFormatHelper.FormatDate(_lastProcurementReport.ToDate)}",
            GeneratedAt: DateTime.Now,
            GeneratedBy: userDisplay,
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }

    private void OnStockReportCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvStockReport.Rows.Count)
        {
            return;
        }

        if (_dgvStockReport.Rows[e.RowIndex].DataBoundItem is not StockExpiryGridRow row || e.CellStyle is null)
        {
            return;
        }

        if (row.IsExpired && row.QuantityOnHand > 0)
        {
            e.CellStyle.BackColor = UITheme.DangerRowBackground;
        }
        else if (row.IsNearExpiry)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }
}
