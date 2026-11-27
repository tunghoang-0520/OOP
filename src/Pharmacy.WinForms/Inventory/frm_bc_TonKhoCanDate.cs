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
public sealed class frm_bc_TonKhoCanDate : Form
{
    private sealed record IdNameOption(int Id, string Name);
    private sealed record BatchStatusOption(int Value, string Label);

    private sealed record Bc01GridRow(
        string MaThuoc,
        string TenThuoc,
        string TenNhom,
        string DonViTinh,
        string SoLo,
        DateTime NgaySanXuat,
        DateTime HanSuDung,
        int DaysRemaining,
        int SoLuongTon,
        decimal GiaNhapLichSu,
        decimal StockValue,
        string TrangThai,
        string CanhBao,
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

    private DateTimePicker _dtpBc01RefDate = null!;
    private ComboBox _cboWarningDays = null!;
    private ComboBox _cboBc01Group = null!;
    private ComboBox _cboBc01Drug = null!;
    private ComboBox _cboBc01Status = null!;
    private CheckBox _chkOnlyNearOrExpired = null!;
    private Button _btnLoadBc01 = null!;
    private Button _btnResetBc01 = null!;
    private Label _lblBc01Summary = null!;
    private DataGridView _dgvBc01 = null!;

    private DateTimePicker _dtpBc02From = null!;
    private DateTimePicker _dtpBc02To = null!;
    private ComboBox _cboBc02Supplier = null!;
    private Button _btnLoadBc02 = null!;
    private Label _lblBc02Summary = null!;
    private DataGridView _dgvBc02Suppliers = null!;
    private DataGridView _dgvBc02Imports = null!;

    private StockExpiryReportResult? _lastBc01Result;
    private ProcurementDebtReportResult? _lastBc02Result;

    public frm_bc_TonKhoCanDate(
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
        LoadBc01Report();
        LoadBc02Report();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Báo cáo Tồn kho Cận date (BC01) & Nhập hàng Công nợ NCC (BC02)";
        MinimumSize = new Size(1080, 660);

        Panel exportBar = BuildExportBar();

        _tabControl = new TabControl { Dock = DockStyle.Fill, Font = UITheme.DefaultFont };
        var tabBc01 = new TabPage("BC01 — Tồn kho theo Lô & Cận date") { Padding = new Padding(8), BackColor = UITheme.Background };
        var tabBc02 = new TabPage("BC02 — Nhập hàng theo kỳ & Công nợ NCC") { Padding = new Padding(8), BackColor = UITheme.Background };

        BuildBc01Tab(tabBc01);
        BuildBc02Tab(tabBc02);

        _tabControl.TabPages.Add(tabBc01);
        _tabControl.TabPages.Add(tabBc02);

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

    private void BuildBc01Tab(TabPage tab)
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(10),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _dtpBc01RefDate = CreateDatePicker(DateTime.Today, 112);
        _cboWarningDays = new ComboBox { Width = 92, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboWarningDays.Items.AddRange([30, 60, 90]);
        _cboWarningDays.SelectedIndex = 0;

        _cboBc01Group = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboBc01Drug = new ComboBox { Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboBc01Status = new ComboBox { Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboBc01Status.DisplayMember = nameof(BatchStatusOption.Label);
        _cboBc01Status.ValueMember = nameof(BatchStatusOption.Value);
        _cboBc01Status.DataSource = new List<BatchStatusOption>
        {
            new(-1, "(Tất cả lô)"),
            new((int)BatchStatus.Active, "Đang bán (Active)"),
            new((int)BatchStatus.Expired, "Hết hạn (Expired)"),
            new((int)BatchStatus.Disposed, "Đã hủy (Disposed)")
        };

        _chkOnlyNearOrExpired = new CheckBox { Text = "Chỉ cận date / hết hạn", AutoSize = true, Margin = new Padding(6, 6, 6, 0) };

        _btnLoadBc01 = new Button { Text = "Xem BC01", Width = 96 };
        UITheme.StylePrimaryButton(_btnLoadBc01);
        _btnLoadBc01.Click += (_, _) => LoadBc01Report();

        _btnResetBc01 = new Button { Text = "Đặt lại", Width = 80 };
        UITheme.StyleSecondaryButton(_btnResetBc01);
        _btnResetBc01.Click += (_, _) => ResetBc01Filters();

        flow.Controls.Add(new Label { Text = "Ngày mốc:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpBc01RefDate);
        flow.Controls.Add(new Label { Text = "Cận date (ngày):", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboWarningDays);
        flow.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboBc01Group);
        flow.Controls.Add(new Label { Text = "Thuốc:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboBc01Drug);
        flow.Controls.Add(_cboBc01Status);
        flow.Controls.Add(_chkOnlyNearOrExpired);
        flow.Controls.Add(_btnLoadBc01);
        flow.Controls.Add(_btnResetBc01);
        filterCard.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4, 6, 4, 4) };
        _lblBc01Summary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblBc01Summary);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(gridCard);

        _dgvBc01 = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc01);
        ConfigureBc01Columns();
        _dgvBc01.CellFormatting += OnBc01CellFormatting;
        gridCard.Controls.Add(_dgvBc01);

        tab.Controls.Add(gridCard);
        tab.Controls.Add(summaryPanel);
        tab.Controls.Add(filterCard);
    }

    private void BuildBc02Tab(TabPage tab)
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpBc02From = CreateDatePicker(DateTime.Today.AddMonths(-3), 115);
        _dtpBc02To = CreateDatePicker(DateTime.Today, 115);
        _cboBc02Supplier = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };

        _btnLoadBc02 = new Button { Text = "Xem BC02", Width = 102 };
        UITheme.StylePrimaryButton(_btnLoadBc02);
        _btnLoadBc02.Click += (_, _) => LoadBc02Report();

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpBc02From);
        flow.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
        flow.Controls.Add(_dtpBc02To);
        flow.Controls.Add(new Label { Text = "Nhà cung cấp:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
        flow.Controls.Add(_cboBc02Supplier);
        flow.Controls.Add(_btnLoadBc02);
        filterCard.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4, 6, 4, 4) };
        _lblBc02Summary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblBc02Summary);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 210
        };

        var topCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(topCard);
        topCard.Controls.Add(BuildBc02SupplierGrid());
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
        bottomCard.Controls.Add(BuildBc02ImportGrid());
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

    private DataGridView BuildBc02SupplierGrid()
    {
        _dgvBc02Suppliers = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc02Suppliers);

        _dgvBc02Suppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.MaNCC), HeaderText = "Mã NCC", FillWeight = 80 });
        _dgvBc02Suppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.TenNCC), HeaderText = "Tên nhà cung cấp", FillWeight = 180 });

        var colCount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.CompletedImportsInPeriod), HeaderText = "Số phiếu hoàn thành", FillWeight = 85 };
        UIFormatHelper.ConfigureIntegerColumn(colCount);
        _dgvBc02Suppliers.Columns.Add(colCount);

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.TotalImportAmountInPeriod), HeaderText = "Tổng nhập trong kỳ", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvBc02Suppliers.Columns.Add(colTotal);

        var colPaid = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.TotalPaidInPeriod), HeaderText = "Đã thanh toán kỳ", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colPaid);
        _dgvBc02Suppliers.Columns.Add(colPaid);

        var colDebt = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierDebtSummary.CurrentDebt), HeaderText = "Công nợ hiện tại", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colDebt);
        _dgvBc02Suppliers.Columns.Add(colDebt);

        return _dgvBc02Suppliers;
    }

    private DataGridView BuildBc02ImportGrid()
    {
        _dgvBc02Imports = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc02Imports);

        _dgvBc02Imports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.MaPhieuNhap), HeaderText = "Mã phiếu nhập", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.NgayLap), HeaderText = "Ngày lập", FillWeight = 80 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvBc02Imports.Columns.Add(colDate);

        _dgvBc02Imports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.MaNCC), HeaderText = "Mã NCC", FillWeight = 75 });
        _dgvBc02Imports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.TenNCC), HeaderText = "Nhà cung cấp", FillWeight = 155 });

        var colLines = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.SoDongThuoc), HeaderText = "Số dòng", FillWeight = 60 };
        UIFormatHelper.ConfigureIntegerColumn(colLines);
        _dgvBc02Imports.Columns.Add(colLines);

        var colAmount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.TongTienNhap), HeaderText = "Tổng tiền nhập", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colAmount);
        _dgvBc02Imports.Columns.Add(colAmount);

        _dgvBc02Imports.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierProcurementReportRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 80 });
        return _dgvBc02Imports;
    }

    private void ConfigureBc01Columns()
    {
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 72 });
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 140 });
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.TenNhom), HeaderText = "Nhóm", FillWeight = 88 });
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.DonViTinh), HeaderText = "ĐVT", FillWeight = 48 });
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.SoLo), HeaderText = "Số lô", FillWeight = 82 });

        var colNsx = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.NgaySanXuat), HeaderText = "NSX", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colNsx);
        _dgvBc01.Columns.Add(colNsx);

        var colHsd = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.HanSuDung), HeaderText = "HSD", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colHsd);
        _dgvBc01.Columns.Add(colHsd);

        var colDays = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.DaysRemaining), HeaderText = "Còn (ngày)", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colDays);
        _dgvBc01.Columns.Add(colDays);

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.SoLuongTon), HeaderText = "Tồn lô", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvBc01.Columns.Add(colStock);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.GiaNhapLichSu), HeaderText = "Giá vốn", FillWeight = 80 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvBc01.Columns.Add(colPrice);

        var colVal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.StockValue), HeaderText = "Giá trị tồn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colVal);
        _dgvBc01.Columns.Add(colVal);

        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 70 });
        _dgvBc01.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc01GridRow.CanhBao), HeaderText = "Cảnh báo", FillWeight = 95 });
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
            groupOptions.AddRange(_catalogService.GetAllGroups(includeInactive: true).Select(g => new IdNameOption(g.Id, g.TenNhom)));
            _cboBc01Group.DisplayMember = nameof(IdNameOption.Name);
            _cboBc01Group.ValueMember = nameof(IdNameOption.Id);
            _cboBc01Group.DataSource = groupOptions;

            var drugOptions = new List<IdNameOption> { new(0, "(Tất cả thuốc)") };
            drugOptions.AddRange(_catalogService.SearchDrugs(includeInactive: true).Select(d => new IdNameOption(d.ThuocId, $"{d.MaThuoc} - {d.TenThuoc}")));
            _cboBc01Drug.DisplayMember = nameof(IdNameOption.Name);
            _cboBc01Drug.ValueMember = nameof(IdNameOption.Id);
            _cboBc01Drug.DataSource = drugOptions;

            var supplierOptions = new List<IdNameOption> { new(0, "(Tất cả nhà cung cấp)") };
            supplierOptions.AddRange(_catalogService.GetSuppliers(includeInactive: true).Select(s => new IdNameOption(s.Id, $"{s.MaNCC} - {s.TenNCC}")));
            _cboBc02Supplier.DisplayMember = nameof(IdNameOption.Name);
            _cboBc02Supplier.ValueMember = nameof(IdNameOption.Id);
            _cboBc02Supplier.DataSource = supplierOptions;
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

    private void LoadBc01Report()
    {
        try
        {
            int warningDays = _cboWarningDays.SelectedItem is int days ? days : 30;
            int? nhomId = _cboBc01Group.SelectedValue is int gid && gid > 0 ? gid : null;
            int? thuocId = _cboBc01Drug.SelectedValue is int tid && tid > 0 ? tid : null;
            BatchStatus? status = _cboBc01Status.SelectedValue is int st && st >= 0 ? (BatchStatus)st : null;

            StockExpiryReportResult result = _reportService.GetStockAndNearExpiryReport(
                referenceDate: _dtpBc01RefDate.Value.Date,
                warningDays: warningDays,
                thuocId: thuocId,
                nhomThuocId: nhomId,
                trangThai: status,
                onlyNearExpiryOrExpired: _chkOnlyNearOrExpired.Checked);

            _lastBc01Result = result;

            var gridRows = result.Items.Select(item =>
            {
                string warningText = item.IsExpired
                    ? "ĐÃ HẾT HẠN"
                    : item.IsNearExpiry
                        ? $"Cận date (≤ {result.WarningDays}n)"
                        : "Bình thường";

                return new Bc01GridRow(
                    item.Row.MaThuoc,
                    item.Row.TenThuoc,
                    item.Row.TenNhom,
                    item.Row.DonViTinh,
                    item.Row.SoLo,
                    item.Row.NgaySanXuat,
                    item.Row.HanSuDung,
                    item.DaysRemaining,
                    item.Row.SoLuongTon,
                    item.Row.GiaNhapLichSu,
                    item.StockValue,
                    item.Row.TrangThai.ToString(),
                    warningText,
                    item.IsExpired,
                    item.IsNearExpiry);
            }).ToList();

            _dgvBc01.DataSource = new BindingList<Bc01GridRow>(gridRows);
            _lblBc01Summary.Text =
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

    private void ResetBc01Filters()
    {
        _dtpBc01RefDate.Value = DateTime.Today;
        _cboWarningDays.SelectedIndex = 0;
        if (_cboBc01Group.Items.Count > 0)
        {
            _cboBc01Group.SelectedIndex = 0;
        }

        if (_cboBc01Drug.Items.Count > 0)
        {
            _cboBc01Drug.SelectedIndex = 0;
        }

        _cboBc01Status.SelectedIndex = 0;
        _chkOnlyNearOrExpired.Checked = false;
        LoadBc01Report();
    }

    private void LoadBc02Report()
    {
        _errorProvider.SetError(_dtpBc02To, string.Empty);

        DateTime fromDate = _dtpBc02From.Value.Date;
        DateTime toDate = _dtpBc02To.Value.Date;
        if (toDate < fromDate)
        {
            _errorProvider.SetError(_dtpBc02To, "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
            return;
        }

        try
        {
            int? supplierId = _cboBc02Supplier.SelectedValue is int sid && sid > 0 ? sid : null;
            ProcurementDebtReportResult result = _reportService.GetProcurementAndDebtReport(
                fromDate: fromDate,
                toDate: toDate.AddDays(1).AddSeconds(-1),
                nhaCungCapId: supplierId);

            _lastBc02Result = result;
            _dgvBc02Suppliers.DataSource = new BindingList<SupplierDebtSummary>([.. result.SupplierSummaries]);
            _dgvBc02Imports.DataSource = new BindingList<SupplierProcurementReportRow>([.. result.ImportRows]);

            _lblBc02Summary.Text =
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

        bool isBc01 = _tabControl.SelectedIndex == 0;
        if (isBc01 && _lastBc01Result is null)
        {
            LoadBc01Report();
        }
        else if (!isBc01 && _lastBc02Result is null)
        {
            LoadBc02Report();
        }

        ReportExportRequest? request = isBc01 ? BuildBc01ExportRequest() : BuildBc02ExportRequest();
        if (request is null)
        {
            return;
        }

        string defaultPrefix = isBc01 ? "BC01_TonKho_CanDate" : "BC02_NhapHang_CongNoNCC";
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

    private ReportExportRequest? BuildBc01ExportRequest()
    {
        if (_lastBc01Result is null)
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

        var rows = new List<IReadOnlyList<string>>(_lastBc01Result.Items.Count);
        foreach (StockBatchReportItem item in _lastBc01Result.Items)
        {
            string warningText = item.IsExpired
                ? "ĐÃ HẾT HẠN"
                : item.IsNearExpiry
                    ? $"Cận date (<= {_lastBc01Result.WarningDays} ngày)"
                    : "Bình thường";

            rows.Add(
            [
                item.Row.MaThuoc,
                item.Row.TenThuoc,
                item.Row.TenNhom,
                item.Row.DonViTinh,
                item.Row.SoLo,
                UIFormatHelper.FormatDate(item.Row.NgaySanXuat),
                UIFormatHelper.FormatDate(item.Row.HanSuDung),
                UIFormatHelper.FormatNumber(item.DaysRemaining),
                UIFormatHelper.FormatNumber(item.Row.SoLuongTon),
                UIFormatHelper.FormatCurrencyPlain(item.Row.GiaNhapLichSu),
                UIFormatHelper.FormatCurrencyPlain(item.StockValue),
                item.Row.TrangThai.ToString(),
                warningText
            ]);
        }

        var totals = new Dictionary<string, string>
        {
            ["Tổng số lô"] = UIFormatHelper.FormatNumber(_lastBc01Result.TotalBatches),
            ["Số lô cận date"] = UIFormatHelper.FormatNumber(_lastBc01Result.NearExpiryBatchCount),
            ["Số lô hết hạn còn tồn"] = UIFormatHelper.FormatNumber(_lastBc01Result.ExpiredBatchCount),
            ["Tổng đơn vị tồn"] = UIFormatHelper.FormatNumber(_lastBc01Result.TotalUnitsInStock),
            ["Tổng giá trị tồn vốn"] = UIFormatHelper.FormatCurrency(_lastBc01Result.TotalStockCostValue)
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO TỒN KHO THEO LÔ & CẢNH BÁO CẬN DATE (BC01)",
            Subtitle: $"Ngày mốc: {UIFormatHelper.FormatDate(_lastBc01Result.ReferenceDate)} | Ngưỡng cận date: {_lastBc01Result.WarningDays} ngày",
            GeneratedAt: DateTime.Now,
            GeneratedBy: userDisplay,
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }

    private ReportExportRequest? BuildBc02ExportRequest()
    {
        if (_lastBc02Result is null)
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

        var rows = new List<IReadOnlyList<string>>(_lastBc02Result.SupplierSummaries.Count);
        foreach (SupplierDebtSummary s in _lastBc02Result.SupplierSummaries)
        {
            rows.Add(
            [
                s.MaNCC,
                s.TenNCC,
                UIFormatHelper.FormatNumber(s.CompletedImportsInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.TotalImportAmountInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.TotalPaidInPeriod),
                UIFormatHelper.FormatCurrencyPlain(s.CurrentDebt)
            ]);
        }

        var totals = new Dictionary<string, string>
        {
            ["Tổng số phiếu hoàn thành"] = UIFormatHelper.FormatNumber(_lastBc02Result.TotalCompletedImports),
            ["Tổng tiền nhập trong kỳ"] = UIFormatHelper.FormatCurrency(_lastBc02Result.TotalImportAmount),
            ["Tổng đã thanh toán trong kỳ"] = UIFormatHelper.FormatCurrency(_lastBc02Result.TotalDebtPaidInPeriod),
            ["Tổng công nợ NCC hiện tại"] = UIFormatHelper.FormatCurrency(_lastBc02Result.TotalOutstandingDebt)
        };

        return new ReportExportRequest(
            ReportTitle: "BÁO CÁO NHẬP HÀNG THEO KỲ & CÔNG NỢ NHÀ CUNG CẤP (BC02)",
            Subtitle: $"Từ {UIFormatHelper.FormatDate(_lastBc02Result.FromDate)} đến {UIFormatHelper.FormatDate(_lastBc02Result.ToDate)}",
            GeneratedAt: DateTime.Now,
            GeneratedBy: userDisplay,
            Headers: headers,
            Rows: rows,
            SummaryTotals: totals);
    }

    private void OnBc01CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvBc01.Rows.Count)
        {
            return;
        }

        if (_dgvBc01.Rows[e.RowIndex].DataBoundItem is not Bc01GridRow row || e.CellStyle is null)
        {
            return;
        }

        if (row.IsExpired && row.SoLuongTon > 0)
        {
            e.CellStyle.BackColor = ColorTranslator.FromHtml("#FEE2E2");
        }
        else if (row.IsNearExpiry)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }
}
