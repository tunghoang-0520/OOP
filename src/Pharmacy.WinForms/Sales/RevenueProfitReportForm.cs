using System.ComponentModel;
using System.Diagnostics;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Inventory.Services;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Báo cáo Doanh thu (BC03), Khách hàng &amp; Đơn Rx (BC04) và Tổng hợp Lợi nhuận gộp liên phân hệ TV1↔TV2 (BC05).
/// - Đồng bộ 100% UITheme, UIFormatHelper (#,##0, dd/MM/yyyy), 0 SQL trong Form.
/// - Nạp động định dạng xuất Excel/PDF/CSV từ GoF ReportExporterFactory của TV1.
/// - Kết nối GoF DashboardMetricsObserver cập nhật số liệu thời gian thực (Unsubscribe trong OnFormClosing).
/// </summary>
public sealed class RevenueProfitReportForm : Form
{
    private sealed record StaffOption(int? UserId, string DisplayName);
    private sealed record ChannelOption(bool? IsPrescriptionOnly, string Label);
    private sealed record TierFilterOption(CustomerTier? Tier, string Label);

    private sealed record Bc03GridRow(
        DateTime Date,
        string UserCode,
        string StaffName,
        string Category,
        int InvoiceCount,
        decimal TotalSubtotal,
        decimal TotalDiscount,
        decimal TotalReturnRefund,
        decimal NetRevenue,
        decimal TotalCogs,
        decimal GrossProfit);

    private sealed record Bc04GridRow(
        string CustomerCode,
        string FullName,
        string PhoneNumber,
        string MemberTier,
        int LoyaltyPoints,
        string AllergyHistory,
        int TotalPrescriptions,
        int FulfilledPrescriptions,
        int PendingPrescriptions,
        int ExpiredPrescriptions,
        int CompletedInvoices,
        decimal TotalSpent);

    private sealed record Bc05GridRow(
        string DrugCode,
        string DrugName,
        string Unit,
        string Category,
        int TotalImportedQuantity,
        decimal TotalImportValue,
        int TotalSoldQuantity,
        decimal TotalGrossSales,
        decimal TotalSalesCogs,
        int TotalDisposedQuantity,
        decimal TotalDisposalLoss,
        int CurrentStockQuantity);

    private readonly ConsolidatedReportService _reportService;
    private readonly AuthUserService _authUserService;
    private readonly ReportExporterFactory _exporterFactory;
    private readonly DashboardMetricsObserver _dashboardObserver;
    private readonly ICurrentUserContext _userContext;
    private readonly Func<DateTime, DateTime, DocumentAuditReport>? _auditReportProvider;
    private readonly ErrorProvider _errorProvider;

    private ComboBox _cboExportFormat = null!;
    private Button _btnExport = null!;
    private Button _btnAuditDocuments = null!;

    private DateTimePicker _dtpFromDate = null!;
    private DateTimePicker _dtpToDate = null!;
    private ComboBox _cboStaff = null!;
    private ComboBox _cboDrugChannel = null!;
    private Button _btnLoadAll = null!;
    private Button _btnResetFilter = null!;
    private Label _lblObserverBanner = null!;

    private TabControl _tabControl = null!;

    // BC03 controls
    private Label _lblBc03Summary = null!;
    private DataGridView _dgvBc03 = null!;

    // BC04 controls
    private ComboBox _cboBc04Tier = null!;
    private TextBox _txtBc04Keyword = null!;
    private Label _lblBc04Summary = null!;
    private DataGridView _dgvBc04 = null!;

    // BC05 controls
    private Panel _pnlBc05Content = null!;
    private Label _lblBc05AccessNotice = null!;
    private StitchKpiCard _kpiBc05NetRevenue = null!;
    private StitchKpiCard _kpiBc05Cogs = null!;
    private StitchKpiCard _kpiBc05DisposalLoss = null!;
    private StitchKpiCard _kpiBc05GrossProfit = null!;
    private StitchKpiCard _kpiBc05Margin = null!;
    private DataGridView _dgvBc05 = null!;

    private IReadOnlyList<RevenueReportRow> _lastBc03Rows = Array.Empty<RevenueReportRow>();
    private IReadOnlyList<CustomerPrescriptionReportRow> _lastBc04Rows = Array.Empty<CustomerPrescriptionReportRow>();
    private ConsolidatedProfitSummaryDto? _lastBc05Summary;
    private bool _observerSubscribed;

    public RevenueProfitReportForm(
        ConsolidatedReportService reportService,
        AuthUserService authUserService,
        ReportExporterFactory exporterFactory,
        DashboardMetricsObserver dashboardObserver,
        ICurrentUserContext userContext,
        Func<DateTime, DateTime, DocumentAuditReport>? auditReportProvider = null)
    {
        ArgumentNullException.ThrowIfNull(reportService);
        ArgumentNullException.ThrowIfNull(authUserService);
        ArgumentNullException.ThrowIfNull(exporterFactory);
        ArgumentNullException.ThrowIfNull(dashboardObserver);
        ArgumentNullException.ThrowIfNull(userContext);

        _reportService = reportService;
        _authUserService = authUserService;
        _exporterFactory = exporterFactory;
        _dashboardObserver = dashboardObserver;
        _userContext = userContext;
        _auditReportProvider = auditReportProvider;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        BindExportFormats();
        LoadStaffFilterOptions();
        SubscribeObserver();
        RefreshObserverBanner(_dashboardObserver.GetSnapshot());
        LoadAllReports();
    }

    private void SubscribeObserver()
    {
        if (_observerSubscribed)
        {
            return;
        }

        _dashboardObserver.MetricsChanged += OnDashboardMetricsChanged;
        _observerSubscribed = true;
    }

    private void OnDashboardMetricsChanged(DashboardMetricsSnapshot snapshot)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        void ApplyUpdate()
        {
            if (IsDisposed)
            {
                return;
            }

            RefreshObserverBanner(snapshot);
            LoadAllReports();
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(ApplyUpdate));
        }
        else
        {
            ApplyUpdate();
        }
    }

    private void UnsubscribeObserver()
    {
        if (_observerSubscribed)
        {
            _dashboardObserver.MetricsChanged -= OnDashboardMetricsChanged;
            _observerSubscribed = false;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnsubscribeObserver();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnsubscribeObserver();
            _errorProvider.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Báo cáo Doanh thu (BC03), Khách hàng Rx (BC04) & Lợi nhuận gộp TV1↔TV2 (BC05)";
        MinimumSize = new Size(1120, 680);

        Panel exportBar = BuildExportBar();
        Panel filterBar = BuildSharedFilterBar();
        Panel observerBar = BuildObserverBanner();

        _tabControl = new TabControl { Dock = DockStyle.Fill, Font = UITheme.DefaultFont };
        UITheme.StyleTabControl(_tabControl);

        var tabBc03 = new TabPage("BC03 — Doanh thu Kỳ / NV / OTC-Rx") { Padding = new Padding(8), BackColor = UITheme.Background };
        var tabBc04 = new TabPage("BC04 — Khách hàng & Đơn Rx (Phụ trợ 5.1)") { Padding = new Padding(8), BackColor = UITheme.Background };
        var tabBc05 = new TabPage("BC05 — Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận Gộp (TV1↔TV2)") { Padding = new Padding(8), BackColor = UITheme.Background };

        BuildBc03Tab(tabBc03);
        BuildBc04Tab(tabBc04);
        BuildBc05Tab(tabBc05);

        _tabControl.TabPages.Add(tabBc03);
        _tabControl.TabPages.Add(tabBc04);
        _tabControl.TabPages.Add(tabBc05);

        Controls.Add(_tabControl);
        Controls.Add(observerBar);
        Controls.Add(filterBar);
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
            Text = "BÁO CÁO BÁN HÀNG & LỢI NHUẬN GỘP TV1↔TV2",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _btnExport = new Button { Text = "Xuất báo cáo", Width = 132 };
        UITheme.StylePrimaryButton(_btnExport);
        _btnExport.Click += (_, _) => ExportActiveTab();

        _cboExportFormat = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };

        _btnAuditDocuments = new Button
        {
            Text = "Đối soát Sổ chứng từ (LSP)",
            Width = 204,
            Margin = new Padding(0, 0, 10, 0),
            Visible = RoleGuard.HasAnyRole(_userContext, UserRole.Admin) && _auditReportProvider is not null
        };
        UITheme.StyleSecondaryButton(_btnAuditDocuments, StitchIconKind.Shield);
        _btnAuditDocuments.Click += (_, _) => OpenCrossModuleAuditDialog();

        rightFlow.Controls.Add(_btnExport);
        rightFlow.Controls.Add(_cboExportFormat);
        rightFlow.Controls.Add(new Label { Text = "Định dạng:", AutoSize = true, Margin = new Padding(0, 6, 6, 0) });
        rightFlow.Controls.Add(_btnAuditDocuments);

        bar.Controls.Add(lblTitle);
        bar.Controls.Add(rightFlow);
        return bar;
    }

    private Panel BuildSharedFilterBar()
    {
        var filterBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(10, 10, 10, 8),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterBar);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpFromDate = CreateDatePicker(DateTime.Today.AddMonths(-3), 98);
        _dtpToDate = CreateDatePicker(DateTime.Today, 98);

        _cboStaff = new ComboBox
        {
            Width = 148,
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        _cboDrugChannel = new ComboBox
        {
            Width = 118,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ChannelOption.Label),
            ValueMember = nameof(ChannelOption.IsPrescriptionOnly),
            DataSource = new List<ChannelOption>
            {
                new(null, "Tất cả (OTC & Rx)"),
                new(false, "Chỉ thuốc OTC"),
                new(true, "Chỉ thuốc Rx")
            }
        };

        _btnLoadAll = new Button { Text = "Xem BC", Width = 88 };
        UITheme.StylePrimaryButton(_btnLoadAll);
        _btnLoadAll.Click += (_, _) => LoadAllReports();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 78 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) => ResetFilters();

        flow.Controls.Add(new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 6, 3, 0) });
        flow.Controls.Add(_dtpFromDate);
        flow.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(6, 6, 3, 0) });
        flow.Controls.Add(_dtpToDate);
        flow.Controls.Add(new Label { Text = "NV:", AutoSize = true, Margin = new Padding(6, 6, 3, 0) });
        flow.Controls.Add(_cboStaff);
        flow.Controls.Add(new Label { Text = "Loại:", AutoSize = true, Margin = new Padding(6, 6, 3, 0) });
        flow.Controls.Add(_cboDrugChannel);
        flow.Controls.Add(_btnLoadAll);
        flow.Controls.Add(_btnResetFilter);

        filterBar.Controls.Add(flow);
        return filterBar;
    }

    private Panel BuildObserverBanner()
    {
        var banner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 34,
            BackColor = UITheme.SurfaceLow,
            Padding = new Padding(12, 0, 12, 0)
        };
        UITheme.StyleSoftPanel(banner);

        _lblObserverBanner = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        banner.Controls.Add(_lblObserverBanner);
        return banner;
    }

    private void BuildBc03Tab(TabPage tab)
    {
        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4, 6, 4, 4) };
        _lblBc03Summary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "BC03: Chưa tải dữ liệu."
        };
        summaryPanel.Controls.Add(_lblBc03Summary);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(gridCard);

        _dgvBc03 = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc03);

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc03GridRow.Date), HeaderText = "Ngày", FillWeight = 78 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvBc03.Columns.Add(colDate);

        _dgvBc03.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc03GridRow.UserCode), HeaderText = "Mã NV", FillWeight = 66 });
        _dgvBc03.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc03GridRow.StaffName), HeaderText = "Nhân viên", FillWeight = 120 });
        _dgvBc03.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc03GridRow.Category), HeaderText = "Loại", FillWeight = 62 });

        var colCount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc03GridRow.InvoiceCount), HeaderText = "Số HĐ", FillWeight = 58 };
        UIFormatHelper.ConfigureIntegerColumn(colCount);
        _dgvBc03.Columns.Add(colCount);

        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.TotalSubtotal), "Tạm tính (VNĐ)", 92);
        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.TotalDiscount), "Giảm giá (VNĐ)", 82);
        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.TotalReturnRefund), "Tiền hoàn đổi trả", 92);
        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.NetRevenue), "Doanh thu thuần sau ĐT", 104);
        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.TotalCogs), "Giá vốn COGS", 92);
        AddCurrencyColumn(_dgvBc03, nameof(Bc03GridRow.GrossProfit), "Lợi nhuận gộp", 98);
        UITheme.EnableStatusBadgeColumn(_dgvBc03, nameof(Bc03GridRow.Category));

        gridCard.Controls.Add(_dgvBc03);
        tab.Controls.Add(gridCard);
        tab.Controls.Add(summaryPanel);
    }

    private void BuildBc04Tab(TabPage tab)
    {
        var subFilter = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(8, 6, 8, 6),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(subFilter);

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _cboBc04Tier = new ComboBox
        {
            Width = 148,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TierFilterOption.Label),
            ValueMember = nameof(TierFilterOption.Tier),
            DataSource = new List<TierFilterOption>
            {
                new(null, "Tất cả hạng TV"),
                new(CustomerTier.Standard, "Standard"),
                new(CustomerTier.Silver, "Silver"),
                new(CustomerTier.Gold, "Gold"),
                new(CustomerTier.VIP, "VIP")
            }
        };
        _cboBc04Tier.SelectedIndexChanged += (_, _) => LoadBc04Report();

        _txtBc04Keyword = new TextBox { Width = 220, PlaceholderText = "Tìm mã KH, họ tên, SĐT..." };
        _txtBc04Keyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadBc04Report();
            }
        };

        var btnFilterBc04 = new Button { Text = "Lọc BC04", Width = 92, Height = 30 };
        UITheme.StyleSecondaryButton(btnFilterBc04);
        btnFilterBc04.Click += (_, _) => LoadBc04Report();

        flow.Controls.Add(new Label { Text = "Hạng khách hàng:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_cboBc04Tier);
        flow.Controls.Add(new Label { Text = "Tìm KH:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
        flow.Controls.Add(_txtBc04Keyword);
        flow.Controls.Add(btnFilterBc04);
        subFilter.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(4, 6, 4, 4) };
        _lblBc04Summary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblBc04Summary);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(gridCard);

        _dgvBc04 = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc04);

        _dgvBc04.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc04GridRow.CustomerCode), HeaderText = "Mã KH", FillWeight = 66 });
        _dgvBc04.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc04GridRow.FullName), HeaderText = "Khách hàng", FillWeight = 125 });
        _dgvBc04.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc04GridRow.PhoneNumber), HeaderText = "SĐT", FillWeight = 82 });
        _dgvBc04.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc04GridRow.MemberTier), HeaderText = "Hạng", FillWeight = 62 });
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.LoyaltyPoints), "Điểm", 56);
        _dgvBc04.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc04GridRow.AllergyHistory), HeaderText = "Dị ứng (BR07)", FillWeight = 95 });
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.TotalPrescriptions), "Tổng Rx", 58);
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.FulfilledPrescriptions), "Đã cấp", 56);
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.PendingPrescriptions), "Chờ cấp", 58);
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.ExpiredPrescriptions), "Hết hạn", 58);
        AddIntColumn(_dgvBc04, nameof(Bc04GridRow.CompletedInvoices), "Số HĐ", 56);
        AddCurrencyColumn(_dgvBc04, nameof(Bc04GridRow.TotalSpent), "Tổng chi tiêu (VNĐ)", 105);
        UITheme.EnableStatusBadgeColumn(_dgvBc04, nameof(Bc04GridRow.MemberTier));

        gridCard.Controls.Add(_dgvBc04);
        tab.Controls.Add(gridCard);
        tab.Controls.Add(summaryPanel);
        tab.Controls.Add(subFilter);
    }

    private void BuildBc05Tab(TabPage tab)
    {
        _lblBc05AccessNotice = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Danger,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "Báo cáo Tổng hợp Lợi nhuận gộp TV1↔TV2 (BC05) chỉ dành cho vai trò Quản trị viên (Admin).",
            Visible = false
        };

        _pnlBc05Content = new Panel { Dock = DockStyle.Fill };

        // 5 Stitch KPI Cards row
        var kpiTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 130,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = UITheme.Background,
            Padding = new Padding(0, 2, 0, 8)
        };
        for (int i = 0; i < 5; i++)
        {
            kpiTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        }
        kpiTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _kpiBc05NetRevenue = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 0) };
        _kpiBc05Cogs = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0) };
        _kpiBc05DisposalLoss = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0) };
        _kpiBc05GrossProfit = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0) };
        _kpiBc05Margin = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(3, 0, 0, 0) };

        kpiTable.Controls.Add(_kpiBc05NetRevenue, 0, 0);
        kpiTable.Controls.Add(_kpiBc05Cogs, 1, 0);
        kpiTable.Controls.Add(_kpiBc05DisposalLoss, 2, 0);
        kpiTable.Controls.Add(_kpiBc05GrossProfit, 3, 0);
        kpiTable.Controls.Add(_kpiBc05Margin, 4, 0);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        UITheme.StyleCardPanel(gridCard);

        _dgvBc05 = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBc05);

        _dgvBc05.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc05GridRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 68 });
        _dgvBc05.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc05GridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 135 });
        _dgvBc05.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc05GridRow.Unit), HeaderText = "ĐVT", FillWeight = 48 });
        _dgvBc05.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Bc05GridRow.Category), HeaderText = "Loại", FillWeight = 46 });
        AddIntColumn(_dgvBc05, nameof(Bc05GridRow.TotalImportedQuantity), "SL Nhập", 60);
        AddCurrencyColumn(_dgvBc05, nameof(Bc05GridRow.TotalImportValue), "Giá trị Nhập", 92);
        AddIntColumn(_dgvBc05, nameof(Bc05GridRow.TotalSoldQuantity), "SL Bán", 58);
        AddCurrencyColumn(_dgvBc05, nameof(Bc05GridRow.TotalGrossSales), "Tiền bán (trước GG)", 96);
        AddCurrencyColumn(_dgvBc05, nameof(Bc05GridRow.TotalSalesCogs), "Giá vốn COGS", 92);
        AddIntColumn(_dgvBc05, nameof(Bc05GridRow.TotalDisposedQuantity), "SL Hủy", 58);
        AddCurrencyColumn(_dgvBc05, nameof(Bc05GridRow.TotalDisposalLoss), "Thiệt hại hủy", 90);
        AddIntColumn(_dgvBc05, nameof(Bc05GridRow.CurrentStockQuantity), "Tồn kho", 62);
        UITheme.EnableStatusBadgeColumn(_dgvBc05, nameof(Bc05GridRow.Category));

        gridCard.Controls.Add(_dgvBc05);
        _pnlBc05Content.Controls.Add(gridCard);
        _pnlBc05Content.Controls.Add(kpiTable);

        tab.Controls.Add(_pnlBc05Content);
        tab.Controls.Add(_lblBc05AccessNotice);
    }

    private static DateTimePicker CreateDatePicker(DateTime value, int width)
    {
        return new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = value,
            Width = width
        };
    }

    private static void AddCurrencyColumn(DataGridView grid, string prop, string header, float weight)
    {
        var col = new DataGridViewTextBoxColumn { DataPropertyName = prop, HeaderText = header, FillWeight = weight };
        UIFormatHelper.ConfigureCurrencyColumn(col);
        grid.Columns.Add(col);
    }

    private static void AddIntColumn(DataGridView grid, string prop, string header, float weight)
    {
        var col = new DataGridViewTextBoxColumn { DataPropertyName = prop, HeaderText = header, FillWeight = weight };
        UIFormatHelper.ConfigureIntegerColumn(col);
        grid.Columns.Add(col);
    }

    private void BindExportFormats()
    {
        IReadOnlyList<ReportFormatOption> formats = _exporterFactory.GetSupportedFormats();
        _cboExportFormat.DisplayMember = nameof(ReportFormatOption.DisplayName);
        _cboExportFormat.ValueMember = nameof(ReportFormatOption.FormatCode);
        _cboExportFormat.DataSource = formats.ToList();
        _btnExport.Enabled = formats.Count > 0;
    }

    private void LoadStaffFilterOptions()
    {
        var options = new List<StaffOption> { new(null, "(Tất cả nhân viên)") };

        if (RoleGuard.HasAnyRole(_userContext, UserRole.Admin))
        {
            try
            {
                IReadOnlyList<User> users = _authUserService.SearchUsers();
                options.AddRange(users.Select(u => new StaffOption(u.Id, $"[{u.UserCode}] {u.FullName}")));
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else if (_userContext.UserId.HasValue)
        {
            options.Add(new StaffOption(_userContext.UserId.Value, _userContext.FullName ?? _userContext.Username ?? "Nhân viên hiện tại"));
        }

        _cboStaff.DisplayMember = nameof(StaffOption.DisplayName);
        _cboStaff.ValueMember = nameof(StaffOption.UserId);
        _cboStaff.DataSource = options;
    }

    private void RefreshObserverBanner(DashboardMetricsSnapshot snapshot)
    {
        string updatedText = snapshot.LastUpdatedAt.HasValue
            ? snapshot.LastUpdatedAt.Value.ToString("HH:mm:ss")
            : "Chưa phát sinh giao dịch trong phiên";

        _lblObserverBanner.Text =
            $"Theo dõi trực tiếp (DashboardMetricsObserver): HĐ hoàn tất: {UIFormatHelper.FormatNumber(snapshot.CompletedInvoiceCount)} " +
            $"| HĐ đã hủy: {UIFormatHelper.FormatNumber(snapshot.CancelledInvoiceCount)} " +
            $"| Doanh thu ròng phiên: {UIFormatHelper.FormatCurrency(snapshot.NetSessionRevenue)} " +
            $"| Cập nhật gần nhất: {updatedText}";
    }

    private void ResetFilters()
    {
        _dtpFromDate.Value = DateTime.Today.AddMonths(-3);
        _dtpToDate.Value = DateTime.Today;
        if (_cboStaff.Items.Count > 0)
        {
            _cboStaff.SelectedIndex = 0;
        }

        if (_cboDrugChannel.Items.Count > 0)
        {
            _cboDrugChannel.SelectedIndex = 0;
        }

        if (_cboBc04Tier.Items.Count > 0)
        {
            _cboBc04Tier.SelectedIndex = 0;
        }

        _txtBc04Keyword.Text = string.Empty;
        LoadAllReports();
    }

    private void LoadAllReports()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        if (_dtpFromDate.Value.Date > _dtpToDate.Value.Date)
        {
            _errorProvider.SetError(_dtpFromDate, "Từ ngày không được lớn hơn đến ngày.");
            return;
        }

        LoadBc03Report();
        LoadBc04Report();
        LoadBc05Report();
    }

    private void LoadBc03Report()
    {
        try
        {
            int? staffId = (_cboStaff.SelectedItem as StaffOption)?.UserId;
            bool? isRx = (_cboDrugChannel.SelectedItem as ChannelOption)?.IsPrescriptionOnly;

            _lastBc03Rows = _reportService.GetRevenueReport(
                fromDate: _dtpFromDate.Value.Date,
                toDate: _dtpToDate.Value.Date,
                createdByUserId: staffId,
                isPrescriptionOnly: isRx);

            var gridRows = _lastBc03Rows.Select(r => new Bc03GridRow(
                Date: r.Date,
                UserCode: r.UserCode,
                StaffName: r.StaffName,
                Category: r.IsPrescriptionSale ? "Rx" : "OTC",
                InvoiceCount: r.InvoiceCount,
                TotalSubtotal: r.TotalSubtotal,
                TotalDiscount: r.TotalDiscount,
                TotalReturnRefund: r.TotalReturnRefund,
                NetRevenue: r.NetRevenue,
                TotalCogs: r.TotalCogs,
                GrossProfit: r.GrossProfit)).ToList();

            _dgvBc03.DataSource = new BindingList<Bc03GridRow>(gridRows);

            int totalInvoices = _lastBc03Rows.Sum(x => x.InvoiceCount);
            decimal totalReturns = _lastBc03Rows.Sum(x => x.TotalReturnRefund);
            decimal totalRevenue = _lastBc03Rows.Sum(x => x.NetRevenue);
            decimal totalCogs = _lastBc03Rows.Sum(x => x.TotalCogs);
            decimal totalProfit = _lastBc03Rows.Sum(x => x.GrossProfit);

            _lblBc03Summary.Text =
                $"BC03: {UIFormatHelper.FormatNumber(totalInvoices)} HĐ hoàn tất " +
                $"| Tiền hoàn đổi trả: {UIFormatHelper.FormatCurrency(totalReturns)} " +
                $"| Doanh thu thuần sau ĐT: {UIFormatHelper.FormatCurrency(totalRevenue)} " +
                $"| COGS: {UIFormatHelper.FormatCurrency(totalCogs)} " +
                $"| Lợi nhuận gộp: {UIFormatHelper.FormatCurrency(totalProfit)}";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo BC03", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadBc04Report()
    {
        try
        {
            CustomerTier? tier = (_cboBc04Tier.SelectedItem as TierFilterOption)?.Tier;

            _lastBc04Rows = _reportService.GetCustomerPrescriptionReport(
                fromDate: _dtpFromDate.Value.Date,
                toDate: _dtpToDate.Value.Date,
                memberTier: tier,
                keyword: _txtBc04Keyword.Text);

            var gridRows = _lastBc04Rows.Select(r => new Bc04GridRow(
                CustomerCode: r.CustomerCode,
                FullName: r.FullName,
                PhoneNumber: r.PhoneNumber ?? string.Empty,
                MemberTier: r.MemberTier.ToString(),
                LoyaltyPoints: r.LoyaltyPoints,
                AllergyHistory: r.AllergyHistory ?? string.Empty,
                TotalPrescriptions: r.TotalPrescriptions,
                FulfilledPrescriptions: r.FulfilledPrescriptions,
                PendingPrescriptions: r.PendingPrescriptions,
                ExpiredPrescriptions: r.ExpiredPrescriptions,
                CompletedInvoices: r.CompletedInvoices,
                TotalSpent: r.TotalSpent)).ToList();

            _dgvBc04.DataSource = new BindingList<Bc04GridRow>(gridRows);

            int totalRx = _lastBc04Rows.Sum(x => x.TotalPrescriptions);
            int fulfilledRx = _lastBc04Rows.Sum(x => x.FulfilledPrescriptions);
            decimal totalSpend = _lastBc04Rows.Sum(x => x.TotalSpent);

            _lblBc04Summary.Text =
                $"BC04 (Phụ trợ 5.1): {UIFormatHelper.FormatNumber(_lastBc04Rows.Count)} khách hàng " +
                $"| Tổng đơn Rx: {UIFormatHelper.FormatNumber(totalRx)} (Đã cấp phát: {UIFormatHelper.FormatNumber(fulfilledRx)}) " +
                $"| Tổng chi tiêu hoàn tất: {UIFormatHelper.FormatCurrency(totalSpend)}";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo BC04", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadBc05Report()
    {
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        _pnlBc05Content.Visible = isAdmin;
        _lblBc05AccessNotice.Visible = !isAdmin;

        if (!isAdmin)
        {
            _lastBc05Summary = null;
            return;
        }

        try
        {
            _lastBc05Summary = _reportService.GetGrossProfitReport(
                fromDate: _dtpFromDate.Value.Date,
                toDate: _dtpToDate.Value.Date);

            _kpiBc05NetRevenue.Configure(
                "Doanh thu thuần sau ĐT",
                UIFormatHelper.FormatCurrencyPlain(_lastBc05Summary.NetRevenue),
                "đ",
                $"{UIFormatHelper.FormatNumber(_lastBc05Summary.CompletedInvoiceCount)} HĐ",
                $"Hoàn ĐT {UIFormatHelper.FormatCurrency(_lastBc05Summary.TotalReturnRefund)}",
                StitchIconKind.Sales,
                UITheme.Primary,
                UITheme.MintContainer,
                UITheme.SurfaceLow,
                UITheme.Primary,
                0.85f);

            _kpiBc05Cogs.Configure(
                "Giá vốn hàng bán (COGS)",
                UIFormatHelper.FormatCurrencyPlain(_lastBc05Summary.TotalCogs),
                "đ",
                "Kho FEFO TV1",
                "trừ vốn hoàn đổi trả",
                StitchIconKind.Batch,
                UITheme.PrimaryDark,
                UITheme.SurfaceHigh,
                UITheme.SurfaceLow,
                UITheme.PrimaryDark,
                0.72f);

            _kpiBc05DisposalLoss.Configure(
                "Thiệt hại xuất hủy (TV1)",
                UIFormatHelper.FormatCurrencyPlain(_lastBc05Summary.TotalDisposalLoss),
                "đ",
                "BR04 Approved",
                "giá vốn lô xuất hủy",
                StitchIconKind.Dispose,
                UITheme.Warning,
                UITheme.WarningSoft,
                UITheme.WarningSoft,
                UITheme.WarningText,
                0.30f);

            bool positiveProfit = _lastBc05Summary.GrossProfit >= 0m;
            _kpiBc05GrossProfit.Configure(
                "Lợi nhuận gộp (TV1↔TV2)",
                UIFormatHelper.FormatCurrencyPlain(_lastBc05Summary.GrossProfit),
                "đ",
                positiveProfit ? "Có lãi" : "Âm vốn",
                "Doanh thu − COGS − Hủy",
                StitchIconKind.Wallet,
                positiveProfit ? UITheme.Success : UITheme.Danger,
                positiveProfit ? UITheme.SuccessSoft : UITheme.DangerSoft,
                positiveProfit ? UITheme.SuccessSoft : UITheme.DangerSoft,
                positiveProfit ? ColorTranslator.FromHtml("#047857") : UITheme.DangerText,
                0.80f);

            _kpiBc05Margin.Configure(
                "Tỷ suất LN & Nhập kho",
                $"{_lastBc05Summary.GrossProfitMarginPercent:0.##}",
                "%",
                "Margin / Net",
                $"Nhập: {UIFormatHelper.FormatCurrency(_lastBc05Summary.TotalImportValue)}",
                StitchIconKind.Report,
                UITheme.Primary,
                UITheme.SurfaceLow,
                UITheme.SurfaceLow,
                UITheme.PrimaryDark,
                Math.Clamp((float)_lastBc05Summary.GrossProfitMarginPercent / 50f, 0.15f, 0.95f));

            bool? isRx = (_cboDrugChannel.SelectedItem as ChannelOption)?.IsPrescriptionOnly;
            IEnumerable<ConsolidatedInventoryProfitRow> filteredRows = _lastBc05Summary.DrugDetails;
            if (isRx.HasValue)
            {
                filteredRows = filteredRows.Where(r => r.IsPrescriptionOnly == isRx.Value);
            }

            var gridRows = filteredRows.Select(r => new Bc05GridRow(
                DrugCode: r.DrugCode,
                DrugName: r.DrugName,
                Unit: r.Unit,
                Category: r.IsPrescriptionOnly ? "Rx" : "OTC",
                TotalImportedQuantity: r.TotalImportedQuantity,
                TotalImportValue: r.TotalImportValue,
                TotalSoldQuantity: r.TotalSoldQuantity,
                TotalGrossSales: r.TotalGrossSales,
                TotalSalesCogs: r.TotalSalesCogs,
                TotalDisposedQuantity: r.TotalDisposedQuantity,
                TotalDisposalLoss: r.TotalDisposalLoss,
                CurrentStockQuantity: r.CurrentStockQuantity)).ToList();

            _dgvBc05.DataSource = new BindingList<Bc05GridRow>(gridRows);
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo BC05", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExportActiveTab()
    {
        if (_cboExportFormat.SelectedItem is not ReportFormatOption formatOption)
        {
            MessageBox.Show("Vui lòng chọn định dạng xuất báo cáo.", "Thiếu định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            int activeTabIndex = _tabControl.SelectedIndex;
            ReportExportRequest exportRequest;
            string defaultFileName;

            switch (activeTabIndex)
            {
                case 0:
                    exportRequest = _reportService.BuildBc03ExportRequest(_dtpFromDate.Value.Date, _dtpToDate.Value.Date, _lastBc03Rows);
                    defaultFileName = $"BC03_DoanhThu_{DateTime.Now:yyyyMMdd_HHmm}";
                    break;
                case 1:
                    exportRequest = _reportService.BuildBc04ExportRequest(_dtpFromDate.Value.Date, _dtpToDate.Value.Date, _lastBc04Rows);
                    defaultFileName = $"BC04_KhachHang_DonRx_{DateTime.Now:yyyyMMdd_HHmm}";
                    break;
                case 2:
                    if (_lastBc05Summary is null)
                    {
                        throw new UnauthorizedAccessDomainException(
                            [UserRole.Admin],
                            _userContext.Role,
                            "Chỉ Quản trị viên (Admin) mới được phép xuất báo cáo tổng hợp BC05.");
                    }

                    exportRequest = _reportService.BuildBc05ExportRequest(_lastBc05Summary);
                    defaultFileName = $"BC05_TongHopLoiNhuan_TV1_TV2_{DateTime.Now:yyyyMMdd_HHmm}";
                    break;
                default:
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
            exporter.Export(exportRequest, saveDialog.FileName);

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
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể xuất báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed record AuditBreakdownGridRow(
        string DocumentTypeCode,
        string TypeDisplayName,
        int Count,
        decimal TotalAmount);

    private sealed record AuditLedgerGridRow(
        string DocumentTypeCode,
        string DocumentCode,
        DateTime DocumentDate,
        string StatusText,
        int ItemCount,
        decimal TotalAmount,
        string Description);

    private void OpenCrossModuleAuditDialog()
    {
        if (_auditReportProvider is null || !RoleGuard.HasAnyRole(_userContext, UserRole.Admin))
        {
            return;
        }

        if (_dtpFromDate.Value.Date > _dtpToDate.Value.Date)
        {
            _errorProvider.SetError(_dtpFromDate, "Từ ngày không được lớn hơn đến ngày.");
            return;
        }

        try
        {
            DateTime from = _dtpFromDate.Value.Date;
            DateTime to = _dtpToDate.Value.Date;
            DocumentAuditReport report = _auditReportProvider(from, to);

            using var dialog = new Form
            {
                Text = $"Đối soát Sổ chứng từ Đa hình (Cross-Module LSP) — Kỳ {from:dd/MM/yyyy} đến {to:dd/MM/yyyy}",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(1080, 660),
                MinimumSize = new Size(920, 560)
            };
            UITheme.ApplyFormStyle(dialog);

            var summaryCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                Padding = new Padding(12, 10, 12, 10)
            };
            UITheme.StyleSoftPanel(summaryCard);

            var lblSummary = new Label
            {
                Dock = DockStyle.Fill,
                Font = UITheme.BoldFont,
                ForeColor = UITheme.PrimaryDark,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                Text =
                    $"Tổng chứng từ (6 phân loại TV1↔TV2): {UIFormatHelper.FormatNumber(report.TotalDocumentCount)}  |  " +
                    $"Hoàn tất (Completed): {UIFormatHelper.FormatNumber(report.CompletedCount)}  |  " +
                    $"Nháp (Draft): {UIFormatHelper.FormatNumber(report.DraftCount)}  |  " +
                    $"Đã hủy (Cancelled): {UIFormatHelper.FormatNumber(report.CancelledCount)}  |  " +
                    $"Tổng giá trị Completed: {UIFormatHelper.FormatCurrency(report.CompletedTotalAmount)}"
            };
            summaryCard.Controls.Add(lblSummary);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 175,
                Panel1MinSize = 130,
                Panel2MinSize = 220,
                Padding = new Padding(10, 8, 10, 8)
            };

            // Top: Breakdown by BaseDocument type
            var topCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            UITheme.StyleCardPanel(topCard);
            var lblTop = new Label
            {
                Text = "PHÂN BỔ THEO LOẠI CHỨNG TỪ (DocumentAuditEngine — BaseDocument LSP)",
                Font = UITheme.BoldFont,
                ForeColor = UITheme.Primary,
                Dock = DockStyle.Top,
                Height = 24
            };
            var dgvBreakdown = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
            UITheme.StyleDataGridView(dgvBreakdown);
            dgvBreakdown.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditBreakdownGridRow.DocumentTypeCode), HeaderText = "Mã loại", FillWeight = 70 });
            dgvBreakdown.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditBreakdownGridRow.TypeDisplayName), HeaderText = "Phân loại chứng từ (TV1↔TV2)", FillWeight = 180 });
            AddIntColumn(dgvBreakdown, nameof(AuditBreakdownGridRow.Count), "Số chứng từ", 75);
            AddCurrencyColumn(dgvBreakdown, nameof(AuditBreakdownGridRow.TotalAmount), "Tổng giá trị (VNĐ)", 110);
            dgvBreakdown.DataSource = new BindingList<AuditBreakdownGridRow>(
                report.BreakdownByType.Select(b => new AuditBreakdownGridRow(
                    b.DocumentTypeCode,
                    TranslateDocumentTypeCode(b.DocumentTypeCode),
                    b.Count,
                    b.TotalAmount)).ToList());

            topCard.Controls.Add(dgvBreakdown);
            topCard.Controls.Add(lblTop);
            split.Panel1.Controls.Add(topCard);

            // Bottom: Full DocumentLedgerSummary ledger
            var bottomCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            UITheme.StyleCardPanel(bottomCard);
            var lblBottom = new Label
            {
                Text = "NHẬT KÝ SỔ CHỨNG TỪ ĐA HÌNH (0 CAST — ValidateBusinessInvariants + GetLedgerSummary)",
                Font = UITheme.BoldFont,
                ForeColor = UITheme.Primary,
                Dock = DockStyle.Top,
                Height = 24
            };
            var dgvLedger = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
            UITheme.StyleDataGridView(dgvLedger);
            dgvLedger.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditLedgerGridRow.DocumentTypeCode), HeaderText = "Loại", FillWeight = 62 });
            dgvLedger.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditLedgerGridRow.DocumentCode), HeaderText = "Số chứng từ", FillWeight = 105 });
            var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditLedgerGridRow.DocumentDate), HeaderText = "Ngày chứng từ", FillWeight = 90 };
            UIFormatHelper.ConfigureDateColumn(colDate);
            dgvLedger.Columns.Add(colDate);
            dgvLedger.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditLedgerGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 78 });
            AddIntColumn(dgvLedger, nameof(AuditLedgerGridRow.ItemCount), "Số dòng", 58);
            AddCurrencyColumn(dgvLedger, nameof(AuditLedgerGridRow.TotalAmount), "Giá trị (VNĐ)", 95);
            dgvLedger.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(AuditLedgerGridRow.Description), HeaderText = "Diễn giải kiểm toán", FillWeight = 230 });
            UITheme.EnableStatusBadgeColumn(dgvLedger, nameof(AuditLedgerGridRow.StatusText));
            dgvLedger.DataSource = new BindingList<AuditLedgerGridRow>(
                report.Summaries
                    .OrderByDescending(s => s.DocumentDate)
                    .Select(s => new AuditLedgerGridRow(
                        s.DocumentTypeCode,
                        s.DocumentCode,
                        s.DocumentDate,
                        s.Status.ToString(),
                        s.LineCount,
                        s.TotalAmount,
                        s.SummaryNote))
                    .ToList());

            bottomCard.Controls.Add(dgvLedger);
            bottomCard.Controls.Add(lblBottom);
            split.Panel2.Controls.Add(bottomCard);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10, 8, 10, 8), BackColor = UITheme.SurfaceLow };
            var btnClose = new Button { Text = "Đóng", Width = 96, Height = 32, Dock = DockStyle.Right, DialogResult = DialogResult.OK };
            UITheme.StylePrimaryButton(btnClose);
            footer.Controls.Add(btnClose);

            dialog.Controls.Add(split);
            dialog.Controls.Add(summaryCard);
            dialog.Controls.Add(footer);
            dialog.AcceptButton = btnClose;
            dialog.ShowDialog(this);
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi đối soát chứng từ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string TranslateDocumentTypeCode(string code)
    {
        return code.ToUpperInvariant() switch
        {
            "PN" => "Phiếu Nhập kho (TV1 — ImportReceipt)",
            "PXH" => "Phiếu Xuất hủy (TV1 — DisposalReceipt)",
            "PCN" => "Phiếu Chi công nợ NCC (TV1 — SupplierDebtPayment)",
            "DT" => "Đơn thuốc Bác sĩ Rx (TV2 — Prescription)",
            "HD" => "Hóa đơn Bán hàng POS (TV2 — Invoice)",
            "RETURN_EXCHANGE" => "Phiếu Đổi trả Thuốc (TV2 — ReturnReceipt)",
            _ => code
        };
    }
}
