using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Pharmacy.Inventory.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;
using Pharmacy.WinForms.Sales;

namespace Pharmacy.WinForms.Shell;

/// <summary>
/// Khung màn hình chính dùng chung cho toàn bộ phân hệ Kho (TV1) và Bán thuốc (TV2).
/// Thiết kế theo Stitch "Clinical Clarity — PharmCare Pro":
/// Sidebar sáng tinh gọn 5 nhánh BFD.pdf, Header nổi kèm Global Search (F3),
/// Chuông cảnh báo kho, Badge người dùng + Đăng xuất, và Dashboard trực quan dữ liệu thật.
/// </summary>
public class MainShellForm : Form
{
    private const string DashboardKey = "__DASHBOARD__";

    private sealed record NavItemSpec(string Key, string Label, string Group, StitchIconKind Icon, params UserRole[] AllowedRoles);

    private static readonly NavItemSpec[] NavItems =
    [
        // 1. Quản trị hệ thống (BFD.pdf)
        new("UserManagementForm", "Quản lý Tài khoản", "SYS", StitchIconKind.Settings, UserRole.Admin),

        // 2. Quản lý thông tin danh mục (BFD.pdf)
        new("DrugCatalogForm", "Danh mục Thuốc", "CAT", StitchIconKind.Medicine, UserRole.Admin, UserRole.WarehouseManager, UserRole.Pharmacist),
        new("SupplierCatalogForm", "Nhà cung cấp", "CAT", StitchIconKind.Supplier, UserRole.Admin, UserRole.WarehouseManager),
        new("CustomerCatalogForm", "Khách hàng", "CAT", StitchIconKind.Customer, UserRole.Admin, UserRole.Pharmacist, UserRole.WarehouseManager),
        new("PromotionCatalogForm", "Khuyến mãi", "CAT", StitchIconKind.Promotion, UserRole.Admin, UserRole.Pharmacist, UserRole.WarehouseManager),

        // 3. Quản lý kho thuốc (BFD.pdf)
        new("ImportReceiptForm", "Quản lý Nhập kho", "INV", StitchIconKind.Import, UserRole.Admin, UserRole.WarehouseManager),
        new("DrugBatchManagementForm", "Quản lý Lô thuốc", "INV", StitchIconKind.Batch, UserRole.Admin, UserRole.WarehouseManager, UserRole.Pharmacist),
        new("StockDisposalForm", "Kiểm kê & Xuất hủy", "INV", StitchIconKind.Dispose, UserRole.Admin, UserRole.WarehouseManager),
        new("SupplierDebtPaymentForm", "Thanh toán Công nợ NCC", "INV", StitchIconKind.Debt, UserRole.Admin, UserRole.WarehouseManager),

        // 4. Quản lý bán thuốc (BFD.pdf)
        new("PrescriptionForm", "Đơn thuốc Rx", "SAL", StitchIconKind.Prescription, UserRole.Admin, UserRole.Pharmacist),
        new("PosCheckoutForm", "Lập Hóa đơn POS", "SAL", StitchIconKind.Sales, UserRole.Admin, UserRole.Pharmacist),
        new("ReturnExchangeForm", "Quản lý Đổi trả", "SAL", StitchIconKind.Return, UserRole.Admin, UserRole.Pharmacist),

        // 5. Báo cáo thống kê (BFD.pdf)
        new("RevenueProfitReportForm", "BC Doanh thu & Lợi nhuận", "RPT", StitchIconKind.Report, UserRole.Admin, UserRole.Pharmacist),
        new("InventoryExpiryReportForm", "BC Tồn kho & Cận date", "RPT", StitchIconKind.Inventory, UserRole.Admin, UserRole.WarehouseManager),
        new("ProcurementDebtReportForm", "BC Nhập hàng & Công nợ", "RPT", StitchIconKind.Wallet, UserRole.Admin, UserRole.WarehouseManager),
        new("ClinicalAdvisorAndForecastForm", "Dự báo nhập hàng, xả kho", "RPT", StitchIconKind.Alert, UserRole.Admin, UserRole.WarehouseManager)
    ];

    private sealed record NavSectionGroup(string GroupCode, Label HeaderLabel, List<Button> Buttons);

    private readonly ICurrentUserContext _userContext;
    private readonly LowStockAlertObserver? _lowStockObserver;
    private readonly NearExpiryAlertObserver? _nearExpiryObserver;
    private readonly IReadOnlyDictionary<string, Func<Form>> _formFactories;
    private readonly Func<ShellDashboardData>? _dashboardDataProvider;
    private readonly AuthUserService? _authUserService;
    private readonly Dictionary<string, Button> _navButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<NavSectionGroup> _navGroups = [];

    private Panel _pnlSidebar = null!;
    private Panel _pnlHeader = null!;
    private Panel _pnlContent = null!;
    private Panel _pnlAlertDrawer = null!;
    private ListBox _lstAlerts = null!;
    private Label _lblPageTitle = null!;
    private StitchSearchBox _searchBox = null!;
    private Button _btnQuickPos = null!;
    private Button _btnQuickImport = null!;
    private Button _btnDashboardNav = null!;
    private Button _btnAlerts = null!;
    private Button _btnChangePassword = null!;
    private Button _btnLogout = null!;
    private StatusStrip _statusStrip = null!;
    private ToolStripStatusLabel _lblUserStatus = null!;
    private ToolStripStatusLabel _lblTimeStatus = null!;
    private System.Windows.Forms.Timer _clockTimer = null!;
    private Form? _activeChildForm;
    private string? _activeNavKey;

    public bool LogoutRequested { get; private set; }

    public MainShellForm()
        : this(new GuestUserContext())
    {
    }

    public MainShellForm(
        ICurrentUserContext userContext,
        LowStockAlertObserver? lowStockObserver = null,
        NearExpiryAlertObserver? nearExpiryObserver = null,
        IReadOnlyDictionary<string, Func<Form>>? formFactories = null,
        Func<ShellDashboardData>? dashboardDataProvider = null,
        AuthUserService? authUserService = null)
    {
        ArgumentNullException.ThrowIfNull(userContext);

        _userContext = userContext;
        _lowStockObserver = lowStockObserver;
        _nearExpiryObserver = nearExpiryObserver;
        _formFactories = formFactories ?? new Dictionary<string, Func<Form>>(StringComparer.OrdinalIgnoreCase);
        _dashboardDataProvider = dashboardDataProvider;
        _authUserService = authUserService;

        InitializeLayout();
        ApplyRolePermissions();
        SubscribeObservers();
        RefreshAlertBanner();
        UpdateStatusBar();
        ShowDashboardView();
    }

    public void RegisterOrOpenModule(string moduleKey)
    {
        OpenModule(moduleKey);
    }

    /// <summary>
    /// Mở nhanh màn hình POS (BFD 4.2) và nạp sẵn ngữ cảnh đổi thuốc từ màn hình Đổi trả (BFD 4.3).
    /// </summary>
    public void OpenPosForExchange(
        int? customerId,
        string exchangeNote,
        int? replacementDrugId = null,
        int replacementQuantity = 1)
    {
        OpenModule("PosCheckoutForm");
        if (_activeChildForm is PosCheckoutForm posForm)
        {
            posForm.PrepareExchangeOrder(customerId, exchangeNote, replacementDrugId, replacementQuantity);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F2:
                TryOpenShortcutModule("PosCheckoutForm");
                return true;
            case Keys.F3:
                _searchBox.FocusInput();
                return true;
            case Keys.F4:
                TryOpenShortcutModule("ImportReceiptForm");
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "PharmCare Pro — Hệ thống Quản lý Nhà thuốc Chuẩn GPP";
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1220, 740);
        KeyPreview = true;

        BuildSidebar();
        BuildHeader();
        BuildAlertDrawer();

        _pnlContent = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.Background,
            Padding = new Padding(18, 16, 18, 14)
        };

        BuildStatusStrip();

        Controls.Add(_pnlContent);
        Controls.Add(_pnlAlertDrawer);
        Controls.Add(_pnlHeader);
        Controls.Add(_pnlSidebar);
        Controls.Add(_statusStrip);
    }

    private void BuildSidebar()
    {
        _pnlSidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 250,
            BackColor = UITheme.SidebarBackground
        };
        _pnlSidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(UITheme.SurfaceMid, 1);
            e.Graphics.DrawLine(pen, _pnlSidebar.Width - 1, 0, _pnlSidebar.Width - 1, _pnlSidebar.Height);
        };

        // 1. Brand header (62px)
        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = UITheme.SidebarBackground,
            Cursor = Cursors.Hand
        };
        brandPanel.Click += (_, _) => ShowDashboardView();
        brandPanel.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            StitchGraphics.DrawPharmCareLogo(g, new Rectangle(14, 13, 34, 34));
            TextRenderer.DrawText(
                g,
                "PharmCare Pro",
                new Font("Segoe UI", 12f, FontStyle.Bold),
                new Rectangle(56, 11, 186, 22),
                UITheme.Primary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                g,
                "HỆ THỐNG NHÀ THUỐC GPP",
                UITheme.MicroBoldFont,
                new Rectangle(56, 33, 186, 16),
                UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        // 2. Branch card (#EFF4FF)
        var branchHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(12, 4, 12, 6),
            BackColor = UITheme.SidebarBackground
        };
        var branchCard = new Panel
        {
            Dock = DockStyle.Fill,
            Cursor = Cursors.Hand
        };
        branchCard.Click += (_, _) => ShowDashboardView();
        branchCard.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            StitchGraphics.DrawCardSurface(g, branchCard.ClientRectangle, UITheme.SidebarBackground, UITheme.SurfaceLow, UITheme.Border, 9f, drawShadow: false);
            StitchGraphics.DrawVectorIcon(g, new Rectangle(10, 14, 16, 16), StitchIconKind.Store, UITheme.Primary);
            TextRenderer.DrawText(
                g,
                "Chi nhánh hoạt động",
                UITheme.MicroBoldFont,
                new Rectangle(32, 5, branchCard.Width - 38, 16),
                UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                g,
                "Chi nhánh Trung tâm - HN",
                UITheme.SmallFont,
                new Rectangle(32, 21, branchCard.Width - 38, 18),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };
        branchHost.Controls.Add(branchCard);

        // 3. Quick action pair: Bán (F2) & Nhập (F4)
        var quickHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(12, 2, 12, 8),
            BackColor = UITheme.SidebarBackground
        };
        var quickGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = UITheme.SidebarBackground
        };
        quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _btnQuickPos = new Button
        {
            Text = "Bán (F2)",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 3, 0),
            Font = UITheme.MicroBoldFont
        };
        UITheme.StylePrimaryButton(_btnQuickPos, StitchIconKind.Sales);
        _btnQuickPos.Font = UITheme.MicroBoldFont;
        _btnQuickPos.Click += (_, _) => OpenModule("PosCheckoutForm");

        _btnQuickImport = new Button
        {
            Text = "Nhập (F4)",
            Dock = DockStyle.Fill,
            Margin = new Padding(3, 0, 0, 0),
            Font = UITheme.MicroBoldFont
        };
        UITheme.StyleMintButton(_btnQuickImport, StitchIconKind.Import);
        _btnQuickImport.Font = UITheme.MicroBoldFont;
        _btnQuickImport.Click += (_, _) => OpenModule("ImportReceiptForm");

        quickGrid.Controls.Add(_btnQuickPos, 0, 0);
        quickGrid.Controls.Add(_btnQuickImport, 1, 0);
        quickHost.Controls.Add(quickGrid);

        // 4. Bottom GPP Verified footer
        var footerHost = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            Padding = new Padding(12, 6, 12, 10),
            BackColor = UITheme.SidebarBackground
        };
        var gppCard = new Panel { Dock = DockStyle.Fill };
        gppCard.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            StitchGraphics.DrawCardSurface(g, gppCard.ClientRectangle, UITheme.SidebarBackground, UITheme.SurfaceLow, UITheme.Border, 8f, drawShadow: false);
            StitchGraphics.DrawVectorIcon(g, new Rectangle(11, 10, 15, 15), StitchIconKind.Shield, UITheme.Primary);
            TextRenderer.DrawText(
                g,
                "GPP Verified",
                UITheme.MicroBoldFont,
                new Rectangle(32, 0, 110, gppCard.Height),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                g,
                "v3.2.0",
                UITheme.MonoFont,
                new Rectangle(gppCard.Width - 68, 0, 58, gppCard.Height),
                UITheme.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };
        footerHost.Controls.Add(gppCard);

        // 5. Scrollable navigation list
        var navScrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(10, 4, 8, 8),
            BackColor = UITheme.SidebarBackground
        };
        navScrollPanel.HorizontalScroll.Enabled = false;
        navScrollPanel.HorizontalScroll.Visible = false;

        var navStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UITheme.SidebarBackground
        };

        _btnDashboardNav = new Button
        {
            Text = "Tổng quan Hệ thống",
            Tag = DashboardKey,
            Width = 216,
            Height = 36,
            Margin = new Padding(0, 2, 0, 4)
        };
        StitchButtonDecorator.Apply(_btnDashboardNav, StitchButtonVariant.NavActive, StitchIconKind.Dashboard);
        _btnDashboardNav.Click += (_, _) => ShowDashboardView();
        _navButtons[DashboardKey] = _btnDashboardNav;
        navStack.Controls.Add(_btnDashboardNav);

        AddNavSection(navStack, "SYS", "1. QUẢN TRỊ HỆ THỐNG", NavItems.Where(n => n.Group == "SYS"));
        AddNavSection(navStack, "CAT", "2. QUẢN LÝ DANH MỤC", NavItems.Where(n => n.Group == "CAT"));
        AddNavSection(navStack, "INV", "3. QUẢN LÝ KHO THUỐC", NavItems.Where(n => n.Group == "INV"));
        AddNavSection(navStack, "SAL", "4. QUẢN LÝ BÁN THUỐC", NavItems.Where(n => n.Group == "SAL"));
        AddNavSection(navStack, "RPT", "5. BÁO CÁO & THỐNG KÊ", NavItems.Where(n => n.Group == "RPT"));

        navScrollPanel.Controls.Add(navStack);

        _pnlSidebar.Controls.Add(navScrollPanel);
        _pnlSidebar.Controls.Add(footerHost);
        _pnlSidebar.Controls.Add(quickHost);
        _pnlSidebar.Controls.Add(branchHost);
        _pnlSidebar.Controls.Add(brandPanel);
    }

    private void AddNavSection(FlowLayoutPanel container, string groupCode, string title, IEnumerable<NavItemSpec> items)
    {
        var lblGroup = new Label
        {
            Text = title,
            ForeColor = UITheme.TextMuted,
            Font = UITheme.MicroBoldFont,
            Width = 216,
            Height = 24,
            Margin = new Padding(4, 10, 0, 2),
            TextAlign = ContentAlignment.BottomLeft,
            UseMnemonic = false
        };
        container.Controls.Add(lblGroup);

        var buttons = new List<Button>();
        foreach (NavItemSpec spec in items)
        {
            var btn = new Button
            {
                Text = spec.Label,
                Tag = spec,
                Width = 216,
                Height = 35,
                Margin = new Padding(0, 1, 0, 1)
            };
            StitchButtonDecorator.Apply(btn, StitchButtonVariant.Nav, spec.Icon);
            btn.Click += (_, _) => OpenModule(spec.Key);

            _navButtons[spec.Key] = btn;
            buttons.Add(btn);
            container.Controls.Add(btn);
        }

        _navGroups.Add(new NavSectionGroup(groupCode, lblGroup, buttons));
    }

    private void BuildHeader()
    {
        _pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = UITheme.Surface,
            Padding = new Padding(16, 10, 16, 10)
        };
        _pnlHeader.Paint += (_, e) =>
        {
            using var pen = new Pen(UITheme.SurfaceMid, 1);
            e.Graphics.DrawLine(pen, 0, _pnlHeader.Height - 1, _pnlHeader.Width, _pnlHeader.Height - 1);
        };

        _lblPageTitle = new Label
        {
            Text = "Tổng quan Hệ thống",
            Font = new Font("Segoe UI", 12.25f, FontStyle.Bold),
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Left,
            Width = 248,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false
        };

        var searchWrap = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 2, 12, 2),
            BackColor = UITheme.Surface
        };
        _searchBox = new StitchSearchBox("Tìm thuốc, hoạt chất, số lô...", "F3")
        {
            Dock = DockStyle.Fill
        };
        _searchBox.SearchSubmitted += (_, _) => ExecuteGlobalSearch();
        searchWrap.Controls.Add(_searchBox);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = UITheme.Surface,
            Padding = new Padding(0, 2, 0, 0)
        };

        var onlinePill = new Panel
        {
            Width = 122,
            Height = 32,
            Margin = new Padding(0, 3, 6, 0),
            BackColor = UITheme.Surface,
            Visible = false
        };
        onlinePill.Paint += (_, e) =>
        {
            StitchGraphics.DrawPillBadge(
                e.Graphics,
                new RectangleF(1f, 3f, onlinePill.Width - 2f, 26f),
                "Hệ thống online",
                UITheme.MicroBoldFont,
                UITheme.SuccessSoft,
                ColorTranslator.FromHtml("#047857"),
                UITheme.SuccessBorder,
                UITheme.Success);
        };
        _pnlHeader.Resize += (_, _) => onlinePill.Visible = _pnlHeader.Width >= 1120;

        _btnAlerts = new Button
        {
            Text = string.Empty,
            Width = 38,
            Height = 36,
            Margin = new Padding(0, 2, 6, 0)
        };
        StitchButtonDecorator.Apply(_btnAlerts, StitchButtonVariant.IconGhost, StitchIconKind.Bell, badgeCount: 0);
        _btnAlerts.Click += (_, _) => _pnlAlertDrawer.Visible = !_pnlAlertDrawer.Visible;

        var divider = new Panel
        {
            Width = 1,
            Height = 26,
            BackColor = UITheme.Border,
            Margin = new Padding(2, 7, 8, 0)
        };

        var userBadge = new Panel
        {
            Width = 178,
            Height = 38,
            Margin = new Padding(0, 1, 8, 0),
            BackColor = UITheme.Surface
        };
        userBadge.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            string displayName = _userContext.IsAuthenticated && !string.IsNullOrWhiteSpace(_userContext.FullName)
                ? _userContext.FullName!
                : "Khách xem trước";
            string roleText = TranslateRole(_userContext.Role);

            TextRenderer.DrawText(
                g,
                displayName,
                UITheme.BoldFont,
                new Rectangle(0, 2, userBadge.Width - 42, 18),
                UITheme.TextPrimary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                roleText,
                UITheme.SmallFont,
                new Rectangle(0, 20, userBadge.Width - 42, 16),
                UITheme.Primary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            var avatarRect = new Rectangle(userBadge.Width - 34, 2, 32, 32);
            using (var avatarBrush = new SolidBrush(UITheme.SurfaceLow))
            {
                g.FillEllipse(avatarBrush, avatarRect);
            }
            using (var avatarRing = new Pen(UITheme.PrimaryHover, 1.5f))
            {
                g.DrawEllipse(avatarRing, avatarRect);
            }

            string initials = ExtractInitials(displayName);
            TextRenderer.DrawText(
                g,
                initials,
                UITheme.MicroBoldFont,
                avatarRect,
                UITheme.Primary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            var dotRect = new Rectangle(userBadge.Width - 10, 25, 9, 9);
            using (var dotBrush = new SolidBrush(UITheme.Success))
            {
                g.FillEllipse(dotBrush, dotRect);
            }
            using (var dotRing = new Pen(UITheme.Surface, 1.5f))
            {
                g.DrawEllipse(dotRing, dotRect);
            }
        };

        _btnChangePassword = new Button
        {
            Text = "Đổi mật khẩu",
            Width = 128,
            Height = 36,
            Margin = new Padding(0, 2, 6, 0)
        };
        UITheme.StyleSecondaryButton(_btnChangePassword, StitchIconKind.Shield);
        _btnChangePassword.Click += (_, _) => OpenChangeOwnPasswordDialog();

        _btnLogout = new Button
        {
            Text = "Đăng xuất",
            Width = 118,
            Height = 36,
            Margin = new Padding(0, 2, 0, 0)
        };
        UITheme.StyleDangerButton(_btnLogout, StitchIconKind.Logout);
        _btnLogout.Click += (_, _) => RequestLogout();

        rightFlow.Controls.Add(onlinePill);
        rightFlow.Controls.Add(_btnAlerts);
        rightFlow.Controls.Add(divider);
        rightFlow.Controls.Add(userBadge);
        rightFlow.Controls.Add(_btnChangePassword);
        rightFlow.Controls.Add(_btnLogout);

        _pnlHeader.Controls.Add(searchWrap);
        _pnlHeader.Controls.Add(rightFlow);
        _pnlHeader.Controls.Add(_lblPageTitle);
    }

    private void BuildAlertDrawer()
    {
        _pnlAlertDrawer = new Panel
        {
            Dock = DockStyle.Right,
            Width = 356,
            Visible = false,
            BackColor = UITheme.Surface,
            Padding = new Padding(14)
        };
        _pnlAlertDrawer.Paint += (_, e) =>
        {
            using var pen = new Pen(UITheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, 0, _pnlAlertDrawer.Height);
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 34 };
        var lblAlertHeader = new Label
        {
            Text = "CẢNH BÁO TỒN KHO & CẬN DATE",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var btnCloseDrawer = new Button
        {
            Text = "Đóng",
            Dock = DockStyle.Right,
            Width = 64,
            Height = 28
        };
        UITheme.StyleSecondaryButton(btnCloseDrawer);
        btnCloseDrawer.Click += (_, _) => _pnlAlertDrawer.Visible = false;
        header.Controls.Add(lblAlertHeader);
        header.Controls.Add(btnCloseDrawer);

        _lstAlerts = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = UITheme.SmallFont,
            BorderStyle = BorderStyle.FixedSingle,
            HorizontalScrollbar = true,
            BackColor = UITheme.Background,
            ForeColor = UITheme.TextPrimary,
            ItemHeight = 22
        };

        _pnlAlertDrawer.Controls.Add(_lstAlerts);
        _pnlAlertDrawer.Controls.Add(header);
    }

    private void BuildStatusStrip()
    {
        _statusStrip = new StatusStrip
        {
            BackColor = UITheme.Surface
        };
        _lblUserStatus = new ToolStripStatusLabel
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UITheme.TextSecondary
        };
        _lblTimeStatus = new ToolStripStatusLabel
        {
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = UITheme.TextMuted
        };
        _statusStrip.Items.Add(_lblUserStatus);
        _statusStrip.Items.Add(_lblTimeStatus);

        _clockTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _clockTimer.Tick += (_, _) => UpdateStatusBar();
        _clockTimer.Start();
    }

    private void ApplyRolePermissions()
    {
        UserRole? role = _userContext.Role;
        foreach (NavSectionGroup group in _navGroups)
        {
            bool anyVisible = false;
            foreach (Button btn in group.Buttons)
            {
                if (btn.Tag is not NavItemSpec spec)
                {
                    continue;
                }

                if (!_userContext.IsAuthenticated || role is null)
                {
                    btn.Visible = true;
                    btn.Enabled = _formFactories.ContainsKey(spec.Key);
                    anyVisible = true;
                }
                else
                {
                    bool allowed = spec.AllowedRoles.Contains(role.Value);
                    btn.Visible = allowed;
                    btn.Enabled = allowed;
                    if (allowed)
                    {
                        anyVisible = true;
                    }
                }
            }

            group.HeaderLabel.Visible = anyVisible;
        }

        bool canSell = !_userContext.IsAuthenticated || role is UserRole.Admin or UserRole.Pharmacist;
        bool canImport = !_userContext.IsAuthenticated || role is UserRole.Admin or UserRole.WarehouseManager;
        _btnQuickPos.Visible = canSell;
        _btnQuickImport.Visible = canImport;
        _btnChangePassword.Visible = _userContext.IsAuthenticated && _authUserService is not null;
    }

    private void TryOpenShortcutModule(string moduleKey)
    {
        NavItemSpec? spec = NavItems.FirstOrDefault(n => string.Equals(n.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        if (spec is null)
        {
            return;
        }

        if (_userContext.IsAuthenticated && _userContext.Role is not null && !spec.AllowedRoles.Contains(_userContext.Role.Value))
        {
            return;
        }

        OpenModule(moduleKey);
    }

    private void ExecuteGlobalSearch()
    {
        string keyword = _searchBox.Text.Trim();
        UserRole? role = _userContext.Role;

        string targetKey = "DrugBatchManagementForm";
        if (_userContext.IsAuthenticated && role is not null)
        {
            NavItemSpec? batchSpec = NavItems.FirstOrDefault(n => n.Key == "DrugBatchManagementForm");
            if (batchSpec is not null && !batchSpec.AllowedRoles.Contains(role.Value))
            {
                targetKey = "DrugCatalogForm";
            }
        }

        OpenModule(targetKey);
        if (_activeChildForm is ISearchableModule searchable && !string.IsNullOrEmpty(keyword))
        {
            searchable.ApplySearchKeyword(keyword);
        }
    }

    private void OpenModule(string moduleKey)
    {
        NavItemSpec? spec = NavItems.FirstOrDefault(n => string.Equals(n.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        if (spec is null)
        {
            return;
        }

        if (_userContext.IsAuthenticated && _userContext.Role is not null && !spec.AllowedRoles.Contains(_userContext.Role.Value))
        {
            MessageBox.Show(
                $"Vai trò {_userContext.Role} không có quyền truy cập chức năng '{spec.Label}'.",
                "Phân quyền RBAC",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _activeNavKey = spec.Key;
        _lblPageTitle.Text = spec.Label;
        HighlightSelectedNavButton();
        DisposeActiveChildForm();

        if (_formFactories.TryGetValue(spec.Key, out Func<Form>? factory))
        {
            Form child = factory();
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
            child.MinimumSize = Size.Empty;
            child.Dock = DockStyle.Fill;
            _activeChildForm = child;
            _pnlContent.Controls.Add(child);
            child.Show();
        }
        else
        {
            ShowModulePlaceholder(spec);
        }
    }

    private void ShowDashboardView()
    {
        _activeNavKey = DashboardKey;
        _lblPageTitle.Text = "Tổng quan Hệ thống";
        HighlightSelectedNavButton();
        DisposeActiveChildForm();

        ShellDashboardData data = LoadDashboardSnapshot();

        var scrollHost = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = UITheme.Background
        };

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            BackColor = UITheme.Background,
            Padding = new Padding(0, 0, 4, 8)
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        int row = 0;
        AddStackedSection(stack, row++, BuildGspBanner(data), 12);
        AddStackedSection(stack, row++, BuildKpiStrip(data.Kpis), 12);
        AddStackedSection(stack, row++, BuildModuleQuickStrip(), 12);
        AddStackedSection(stack, row++, BuildBatchTableCard(data), 12);
        AddStackedSection(stack, row, BuildBottomSplitCards(data), 0);

        scrollHost.Controls.Add(stack);
        _pnlContent.Controls.Add(scrollHost);
    }

    private static void AddStackedSection(TableLayoutPanel stack, int rowIndex, Control control, int bottomMargin)
    {
        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 0, 0, bottomMargin);
        stack.Controls.Add(control, 0, rowIndex);
    }

    private ShellDashboardData LoadDashboardSnapshot()
    {
        if (_dashboardDataProvider is not null)
        {
            try
            {
                return _dashboardDataProvider();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // Fallback gracefully to offline preview metadata if DB temporarily unavailable
            }
        }

        return new ShellDashboardData(
            BannerTitle: "Kho Dược Trung Tâm - Đạt Chuẩn Thực Hành Tốt Bảo Quản Thuốc (GSP)",
            BannerSubtitle: "Đồng bộ tự động cùng Dữ liệu Dược Quốc gia & Cảnh báo kiểm định Lô - Hạn dùng thời gian thực",
            UpdatedAtText: $"Cập nhật: {DateTime.Now:HH:mm} Hôm nay",
            Kpis:
            [
                new("Tổng giá trị tồn kho", "0", "đ", "GSP Ready", "Chưa nạp dữ liệu kho", "Primary", 0.78f, "InventoryExpiryReportForm"),
                new("Mặt hàng tồn kho", "0", "loại thuốc", "0 dưới ĐM", "Định mức an toàn", "Success", 0.90f, "DrugCatalogForm"),
                new("Lô thuốc sắp hết hạn", "0", "lô thuốc", "≤ 30 ngày", "Cần ưu tiên FEFO", "Danger", 0.35f, "DrugBatchManagementForm"),
                new("Công nợ NCC hiện tại", "0", "đ", "0 đối tác", "Quản lý công nợ NCC", "PrimaryDark", 0.60f, "SupplierDebtPaymentForm")
            ],
            GridTitle: "Danh Mục Lô Thuốc Hiện Hành (FEFO)",
            GridCountBadge: "0 Lô thực tế",
            Batches: [],
            LeftFeedTitle: "Phiếu Nhập Kho Gần Nhất",
            LeftFeedActionLabel: "Xem tất cả phiếu nhập →",
            LeftFeedModuleKey: "ImportReceiptForm",
            RecentDocs: [],
            RightFeedTitle: "Lịch Trả Công Nợ NCC",
            RightFeedBadge: "Theo dõi kỳ này",
            ScheduleItems: [],
            RightFooterLabel: "Tổng dư nợ cần thanh toán:",
            RightFooterValue: "0 đ");
    }

    private Panel BuildGspBanner(ShellDashboardData data)
    {
        var banner = new Panel
        {
            Height = 64,
            Padding = new Padding(14, 10, 14, 10)
        };
        UITheme.StyleSoftPanel(banner);

        var leftInfo = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        leftInfo.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var iconRect = new RectangleF(0, 4, 36, 36);
            using (GraphicsPath iconPath = StitchGraphics.CreateRoundedRect(iconRect, 8f))
            using (var iconBg = new SolidBrush(Color.FromArgb(26, UITheme.Primary)))
            {
                g.FillPath(iconBg, iconPath);
            }
            StitchGraphics.DrawVectorIcon(g, new Rectangle(9, 13, 18, 18), StitchIconKind.Shield, UITheme.Primary);

            TextRenderer.DrawText(
                g,
                data.BannerTitle,
                UITheme.SectionFont,
                new Rectangle(46, 2, Math.Max(80, leftInfo.Width - 52), 22),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                data.BannerSubtitle,
                UITheme.SmallFont,
                new Rectangle(46, 24, Math.Max(80, leftInfo.Width - 52), 18),
                UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        var rightBadges = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };

        var tempPill = new Panel { Width = 176, Height = 30, Margin = new Padding(0, 3, 6, 0), BackColor = Color.Transparent };
        tempPill.Paint += (_, e) =>
        {
            StitchGraphics.DrawPillBadge(
                e.Graphics,
                new RectangleF(1f, 2f, tempPill.Width - 2f, 26f),
                "GSP: 21.4°C / 58% RH",
                UITheme.MicroBoldFont,
                UITheme.Surface,
                UITheme.Primary,
                UITheme.Border,
                UITheme.Primary);
        };

        var updatedPill = new Panel { Width = 154, Height = 30, Margin = new Padding(0, 3, 6, 0), BackColor = Color.Transparent };
        updatedPill.Paint += (_, e) =>
        {
            StitchGraphics.DrawPillBadge(
                e.Graphics,
                new RectangleF(1f, 2f, updatedPill.Width - 2f, 26f),
                data.UpdatedAtText,
                UITheme.SmallFont,
                UITheme.SurfaceMid,
                UITheme.TextSecondary);
        };

        var btnRefresh = new Button
        {
            Text = "Làm mới",
            Width = 116,
            Height = 32,
            Margin = new Padding(0, 2, 0, 0)
        };
        UITheme.StyleSecondaryButton(btnRefresh, StitchIconKind.Refresh);
        btnRefresh.Click += (_, _) => ShowDashboardView();

        rightBadges.Controls.Add(tempPill);
        rightBadges.Controls.Add(updatedPill);
        rightBadges.Controls.Add(btnRefresh);

        banner.Controls.Add(leftInfo);
        banner.Controls.Add(rightBadges);
        return banner;
    }

    private TableLayoutPanel BuildKpiStrip(IReadOnlyList<DashboardKpiItem> kpis)
    {
        var table = new TableLayoutPanel
        {
            Height = 122,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = UITheme.Background
        };

        for (int i = 0; i < 4; i++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        for (int i = 0; i < Math.Min(4, kpis.Count); i++)
        {
            DashboardKpiItem item = kpis[i];
            (StitchIconKind icon, Color accent, Color iconBg, Color badgeBg, Color badgeText) = item.AccentKind switch
            {
                "Success" => (StitchIconKind.Medicine, UITheme.Success, UITheme.SuccessSoft, UITheme.SuccessSoft, ColorTranslator.FromHtml("#047857")),
                "Danger" => (StitchIconKind.Alert, UITheme.Danger, UITheme.DangerSoft, UITheme.DangerSoft, UITheme.DangerText),
                "Warning" => (StitchIconKind.Alert, UITheme.Warning, UITheme.WarningSoft, UITheme.WarningSoft, UITheme.WarningText),
                "PrimaryDark" => (StitchIconKind.Debt, UITheme.PrimaryDark, UITheme.SurfaceHigh, UITheme.SurfaceLow, UITheme.PrimaryDark),
                _ => (StitchIconKind.Wallet, UITheme.Primary, UITheme.MintContainer, UITheme.SurfaceLow, UITheme.Primary)
            };

            var card = new StitchKpiCard
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 0)
            };
            card.Configure(
                item.Title,
                item.Value,
                item.UnitSuffix,
                item.BadgeText,
                item.Subtitle,
                icon,
                accent,
                iconBg,
                badgeBg,
                badgeText,
                item.ProgressRatio);

            if (!string.IsNullOrWhiteSpace(item.TargetModuleKey))
            {
                string key = item.TargetModuleKey;
                card.Click += (_, _) => TryOpenShortcutModule(key);
            }

            table.Controls.Add(card, i, 0);
        }

        return table;
    }

    private Panel BuildModuleQuickStrip()
    {
        var strip = new Panel
        {
            Height = 60,
            Padding = new Padding(12, 11, 12, 11)
        };
        UITheme.StyleCardPanel(strip);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = UITheme.Surface
        };

        void AddQuickPill(string label, string moduleKey, StitchIconKind icon, bool primary = false, bool danger = false)
        {
            NavItemSpec? spec = NavItems.FirstOrDefault(n => n.Key == moduleKey);
            if (spec is not null && _userContext.IsAuthenticated && _userContext.Role is not null && !spec.AllowedRoles.Contains(_userContext.Role.Value))
            {
                return;
            }

            Size measured = TextRenderer.MeasureText(label, UITheme.BoldFont, new Size(int.MaxValue, 34), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            var btn = new Button
            {
                Text = label,
                Width = measured.Width + 52,
                Height = 34,
                Margin = new Padding(0, 0, 6, 0)
            };
            if (primary)
            {
                UITheme.StylePrimaryButton(btn, icon);
            }
            else if (danger)
            {
                UITheme.StyleDangerButton(btn, icon);
            }
            else
            {
                UITheme.StyleSecondaryButton(btn, icon);
            }

            btn.Click += (_, _) => OpenModule(moduleKey);
            flow.Controls.Add(btn);
        }

        AddQuickPill("Quản lý Lô & Tồn", "DrugBatchManagementForm", StitchIconKind.Batch, primary: true);
        AddQuickPill("Lập Hóa đơn POS", "PosCheckoutForm", StitchIconKind.Sales);
        AddQuickPill("Nhập kho mới", "ImportReceiptForm", StitchIconKind.Import);
        AddQuickPill("Kiểm kê & Xuất hủy", "StockDisposalForm", StitchIconKind.Dispose, danger: true);
        AddQuickPill("Công nợ NCC", "SupplierDebtPaymentForm", StitchIconKind.Debt);
        AddQuickPill("Dự báo & Xả kho", "ClinicalAdvisorAndForecastForm", StitchIconKind.Report);

        strip.Controls.Add(flow);
        return strip;
    }

    private Panel BuildBatchTableCard(ShellDashboardData data)
    {
        var card = new Panel
        {
            Height = 318,
            Padding = new Padding(14, 12, 14, 12)
        };
        UITheme.StyleCardPanel(card);

        var header = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = UITheme.Surface };
        header.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Size titleSize = TextRenderer.MeasureText(g, data.GridTitle, UITheme.SectionFont, new Size(header.Width, 34), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int titleWidth = Math.Min(titleSize.Width + 4, Math.Max(140, header.Width - 420));
            TextRenderer.DrawText(
                g,
                data.GridTitle,
                UITheme.SectionFont,
                new Rectangle(2, 0, titleWidth, 34),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            Size pillTextSize = TextRenderer.MeasureText(g, data.GridCountBadge, UITheme.MicroBoldFont, new Size(160, 22), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            float pillWidth = pillTextSize.Width + 18f;
            float pillX = titleWidth + 12f;
            StitchGraphics.DrawPillBadge(
                g,
                new RectangleF(pillX, 6f, pillWidth, 22f),
                data.GridCountBadge,
                UITheme.MicroBoldFont,
                UITheme.SuccessSoft,
                ColorTranslator.FromHtml("#047857"),
                UITheme.SuccessBorder);

            float minLegendLeft = pillX + pillWidth + 16f;
            int rightCursor = header.Width - 6;
            rightCursor = DrawLegendItemRightAligned(g, rightCursor, minLegendLeft, 10, UITheme.Danger, "Hết hạn");
            rightCursor = DrawLegendItemRightAligned(g, rightCursor - 14, minLegendLeft, 10, UITheme.Warning, "Cận date");
            DrawLegendItemRightAligned(g, rightCursor - 14, minLegendLeft, 10, UITheme.Success, "> 30 ngày");
        };

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(grid);
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.BatchNumber), HeaderText = "Mã Lô", FillWeight = 90 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.DrugName), HeaderText = "Tên Biệt Dược", FillWeight = 132 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.ActiveIngredientAndGroup), HeaderText = "Hoạt Chất & Nhóm", FillWeight = 130 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.SupplierDisplay), HeaderText = "Nhà Cung Cấp", FillWeight = 104 });

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.QuantityOnHand), HeaderText = "Tồn", FillWeight = 46 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        grid.Columns.Add(colQty);

        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.Unit), HeaderText = "ĐVT", FillWeight = 44 });

        var colExp = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.ExpiryDate), HeaderText = "Hạn Dùng", FillWeight = 82 };
        UIFormatHelper.ConfigureDateColumn(colExp);
        grid.Columns.Add(colExp);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.CostPrice), HeaderText = "Giá Nhập", FillWeight = 76 };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        grid.Columns.Add(colCost);

        var colList = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.ListPrice), HeaderText = "Giá Lẻ", FillWeight = 76 };
        UIFormatHelper.ConfigureCurrencyColumn(colList);
        grid.Columns.Add(colList);

        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DashboardBatchPreviewRow.StatusBadge), HeaderText = "Trạng Thái", FillWeight = 96 });
        UITheme.EnableStatusBadgeColumn(grid, nameof(DashboardBatchPreviewRow.StatusBadge));

        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count && grid.Rows[e.RowIndex].DataBoundItem is DashboardBatchPreviewRow row && e.CellStyle is not null)
            {
                if (row.DaysRemaining <= 0)
                {
                    e.CellStyle.BackColor = UITheme.DangerRowBackground;
                }
                else if (row.StatusBadge.Contains("Cận date", StringComparison.OrdinalIgnoreCase))
                {
                    e.CellStyle.BackColor = UITheme.LowStockRowBackground;
                }
            }
        };
        grid.DoubleClick += (_, _) => TryOpenShortcutModule("DrugBatchManagementForm");
        grid.DataSource = new BindingList<DashboardBatchPreviewRow>(data.Batches.ToList());

        card.Controls.Add(grid);
        card.Controls.Add(header);
        return card;
    }

    private static int DrawLegendItemRightAligned(Graphics g, int rightX, float minLeft, int y, Color dotColor, string text)
    {
        Size textSize = TextRenderer.MeasureText(g, text, UITheme.SmallFont, new Size(180, 18), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        int itemWidth = 14 + textSize.Width;
        int startX = rightX - itemWidth;
        if (startX < minLeft)
        {
            return rightX;
        }

        using var dotBrush = new SolidBrush(dotColor);
        g.FillEllipse(dotBrush, startX, y + 4, 8, 8);
        TextRenderer.DrawText(
            g,
            text,
            UITheme.SmallFont,
            new Rectangle(startX + 12, y - 1, textSize.Width + 4, 18),
            UITheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        return startX;
    }

    private TableLayoutPanel BuildBottomSplitCards(ShellDashboardData data)
    {
        var split = new TableLayoutPanel
        {
            Height = 268,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = UITheme.Background
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Left feed card (Recent Imports or Recent Invoices)
        var leftCard = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 7, 0),
            Padding = new Padding(16, 14, 16, 12)
        };
        UITheme.StyleCardPanel(leftCard);

        var leftHeader = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = UITheme.Surface };
        var lblLeftTitle = new Label
        {
            Text = data.LeftFeedTitle,
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Left,
            Width = 280,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var btnSeeAll = new Button
        {
            Text = data.LeftFeedActionLabel,
            Dock = DockStyle.Right,
            Width = 196,
            Height = 28
        };
        UITheme.StyleSecondaryButton(btnSeeAll);
        btnSeeAll.Click += (_, _) => TryOpenShortcutModule(data.LeftFeedModuleKey);
        leftHeader.Controls.Add(lblLeftTitle);
        leftHeader.Controls.Add(btnSeeAll);

        var leftStack = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = UITheme.Surface,
            Padding = new Padding(0, 6, 0, 0)
        };

        if (data.RecentDocs.Count == 0)
        {
            leftStack.Controls.Add(new Label
            {
                Text = "Chưa có chứng từ phát sinh gần đây.",
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 32
            });
        }
        else
        {
            var docs = data.RecentDocs.Take(2).ToList();
            for (int i = docs.Count - 1; i >= 0; i--)
            {
                if (i < docs.Count - 1)
                {
                    leftStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UITheme.Surface });
                }

                Panel tile = CreateRecentDocTile(docs[i]);
                tile.Dock = DockStyle.Top;
                leftStack.Controls.Add(tile);
            }
        }

        leftCard.Controls.Add(leftStack);
        leftCard.Controls.Add(leftHeader);

        // Right schedule card (Supplier Debt or Pending Rx)
        var rightCard = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(7, 0, 0, 0),
            Padding = new Padding(14, 12, 14, 12)
        };
        UITheme.StyleCardPanel(rightCard);

        var rightHeader = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = UITheme.Surface };
        rightHeader.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TextRenderer.DrawText(
                g,
                data.RightFeedTitle,
                UITheme.SectionFont,
                new Rectangle(0, 0, Math.Max(120, rightHeader.Width - 125), 30),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            StitchGraphics.DrawPillBadge(
                g,
                new RectangleF(rightHeader.Width - 120f, 4f, 118f, 22f),
                data.RightFeedBadge,
                UITheme.MicroBoldFont,
                UITheme.DangerSoft,
                UITheme.DangerText,
                UITheme.DangerBorder);
        };

        var rightFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            Padding = new Padding(10, 0, 10, 0)
        };
        UITheme.StyleSoftPanel(rightFooter);
        rightFooter.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            StitchGraphics.DrawCardSurface(g, rightFooter.ClientRectangle, UITheme.Surface, UITheme.SurfaceLow, UITheme.Border, 8f, drawShadow: false);
            TextRenderer.DrawText(
                g,
                data.RightFooterLabel,
                UITheme.SmallFont,
                new Rectangle(12, 0, 210, rightFooter.Height),
                UITheme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(
                g,
                data.RightFooterValue,
                UITheme.MonoBoldFont,
                new Rectangle(180, 0, Math.Max(80, rightFooter.Width - 192), rightFooter.Height),
                UITheme.Primary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        var rightStack = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = UITheme.Surface,
            Padding = new Padding(0, 6, 0, 4)
        };

        if (data.ScheduleItems.Count == 0)
        {
            rightStack.Controls.Add(new Label
            {
                Text = "Không có khoản công nợ hay đơn Rx chờ xử lý.",
                ForeColor = UITheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 32
            });
        }
        else
        {
            var items = data.ScheduleItems.Take(3).ToList();
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (i < items.Count - 1)
                {
                    rightStack.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, BackColor = UITheme.Surface });
                }

                Panel tile = CreateScheduleTile(items[i]);
                tile.Dock = DockStyle.Top;
                rightStack.Controls.Add(tile);
            }
        }

        rightCard.Controls.Add(rightStack);
        rightCard.Controls.Add(rightFooter);
        rightCard.Controls.Add(rightHeader);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        return split;
    }

    private Panel CreateRecentDocTile(DashboardRecentDocItem doc)
    {
        var tile = new Panel
        {
            Height = 82,
            Padding = new Padding(12, 10, 12, 10),
            Cursor = Cursors.Hand
        };
        UITheme.StyleSoftPanel(tile);

        tile.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            StitchGraphics.DrawCardSurface(g, tile.ClientRectangle, UITheme.Surface, UITheme.SurfaceLow, UITheme.Border, 9f, drawShadow: false);

            var iconRect = new RectangleF(12, 20, 38, 38);
            using (GraphicsPath iconPath = StitchGraphics.CreateRoundedRect(iconRect, 8f))
            using (var iconBg = new SolidBrush(UITheme.SurfaceHigh))
            {
                g.FillPath(iconBg, iconPath);
            }
            StitchGraphics.DrawVectorIcon(g, new Rectangle(21, 29, 20, 20), StitchIconKind.Supplier, UITheme.Primary);

            TextRenderer.DrawText(
                g,
                doc.Code,
                UITheme.MonoBoldFont,
                new Rectangle(58, 10, 134, 20),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            bool ok = doc.StatusText.Contains("Hoàn", StringComparison.OrdinalIgnoreCase)
                || doc.StatusText.Contains("Đã", StringComparison.OrdinalIgnoreCase);
            StitchGraphics.DrawPillBadge(
                g,
                new RectangleF(194f, 10f, 104f, 20f),
                doc.StatusText,
                UITheme.MicroBoldFont,
                ok ? UITheme.SuccessSoft : UITheme.WarningSoft,
                ok ? ColorTranslator.FromHtml("#047857") : UITheme.WarningText,
                ok ? UITheme.SuccessBorder : UITheme.WarningBorder);

            TextRenderer.DrawText(
                g,
                doc.PrimaryInfo,
                UITheme.DefaultFont,
                new Rectangle(58, 32, Math.Max(80, tile.Width - 190), 20),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                doc.SecondaryInfo,
                UITheme.SmallFont,
                new Rectangle(58, 54, Math.Max(80, tile.Width - 190), 18),
                UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                doc.AmountDisplay,
                UITheme.MonoBoldFont,
                new Rectangle(tile.Width - 138, 16, 124, 24),
                UITheme.TextPrimary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                doc.ActionLabel,
                UITheme.MicroBoldFont,
                new Rectangle(tile.Width - 138, 44, 124, 20),
                UITheme.Primary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        tile.Click += (_, _) => TryOpenShortcutModule(doc.TargetModuleKey);
        return tile;
    }

    private Panel CreateScheduleTile(DashboardScheduleItem item)
    {
        var tile = new Panel
        {
            Height = 56,
            Padding = new Padding(10, 11, 10, 11)
        };

        tile.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color bg = item.IsUrgent ? UITheme.DangerSoft : UITheme.SurfaceLow;
            Color border = item.IsUrgent ? UITheme.DangerBorder : UITheme.Border;
            StitchGraphics.DrawCardSurface(g, tile.ClientRectangle, UITheme.Surface, bg, border, 9f, drawShadow: false);

            int textRight = Math.Max(80, tile.Width - 208);
            TextRenderer.DrawText(
                g,
                item.Title,
                UITheme.BoldFont,
                new Rectangle(12, 8, textRight, 20),
                UITheme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                item.DueText,
                UITheme.SmallFont,
                new Rectangle(12, 29, textRight, 18),
                item.IsUrgent ? UITheme.DangerText : UITheme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                item.AmountDisplay,
                UITheme.MonoBoldFont,
                new Rectangle(tile.Width - 196, 16, 114, 22),
                item.IsUrgent ? UITheme.Danger : UITheme.TextPrimary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        var btnAction = new Button
        {
            Text = item.ActionLabel,
            Width = 68,
            Height = 30,
            Dock = DockStyle.Right
        };
        if (item.IsUrgent)
        {
            UITheme.StylePrimaryButton(btnAction);
        }
        else
        {
            UITheme.StyleSecondaryButton(btnAction);
        }
        btnAction.Font = UITheme.MicroBoldFont;
        btnAction.Click += (_, _) => TryOpenShortcutModule(item.TargetModuleKey);
        tile.Controls.Add(btnAction);

        return tile;
    }

    private void DisposeActiveChildForm()
    {
        if (_activeChildForm is not null)
        {
            _pnlContent.Controls.Remove(_activeChildForm);
            _activeChildForm.Close();
            _activeChildForm.Dispose();
            _activeChildForm = null;
        }

        _pnlContent.Controls.Clear();
    }

    private void HighlightSelectedNavButton()
    {
        foreach ((string key, Button btn) in _navButtons)
        {
            bool selected = string.Equals(key, _activeNavKey, StringComparison.OrdinalIgnoreCase);
            StitchIconKind icon = btn.Tag is NavItemSpec spec ? spec.Icon : StitchIconKind.Dashboard;
            StitchButtonDecorator.Apply(btn, selected ? StitchButtonVariant.NavActive : StitchButtonVariant.Nav, icon);
        }
    }

    private void ShowModulePlaceholder(NavItemSpec spec)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24)
        };
        UITheme.StyleCardPanel(card);

        var lbl = new Label
        {
            Text = $"Màn hình '{spec.Label}' ({spec.Key}) chưa được đăng ký trong CompositionRoot.",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 60
        };
        card.Controls.Add(lbl);
        _pnlContent.Controls.Add(card);
    }

    private void SubscribeObservers()
    {
        if (_lowStockObserver is not null)
        {
            _lowStockObserver.Attach();
            _lowStockObserver.AlertsChanged += OnAlertsChanged;
        }

        if (_nearExpiryObserver is not null)
        {
            _nearExpiryObserver.Attach();
            _nearExpiryObserver.AlertsChanged += OnAlertsChanged;
        }
    }

    private void OpenChangeOwnPasswordDialog()
    {
        if (!_userContext.IsAuthenticated || _authUserService is null)
        {
            return;
        }

        using var dialog = new Form
        {
            Text = $"Đổi mật khẩu cá nhân — {_userContext.Username}",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(440, 250)
        };
        UITheme.ApplyFormStyle(dialog);

        var errProvider = new ErrorProvider { ContainerControl = dialog };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(16, 14, 16, 8)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var txtCurrent = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Fill };
        var txtNew = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Fill };
        var txtConfirm = new TextBox { UseSystemPasswordChar = true, Dock = DockStyle.Fill };

        void AddFieldRow(int rowIdx, string caption, Control input)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(new Label
            {
                Text = caption,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 8, 12, 8),
                Font = UITheme.DefaultFont
            }, 0, rowIdx);
            input.Margin = new Padding(0, 5, 16, 5);
            table.Controls.Add(input, 1, rowIdx);
        }

        AddFieldRow(0, "Mật khẩu hiện tại *:", txtCurrent);
        AddFieldRow(1, "Mật khẩu mới (≥ 6 ký tự) *:", txtNew);
        AddFieldRow(2, "Xác nhận mật khẩu mới *:", txtConfirm);

        var lblHint = new Label
        {
            Text = "Mật khẩu mới sẽ được băm an toàn bằng PBKDF2-SHA256 và áp dụng ngay cho phiên đăng nhập tiếp theo.",
            ForeColor = UITheme.TextMuted,
            Font = UITheme.SmallFont,
            AutoSize = false,
            Height = 32,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0)
        };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(lblHint, 0, 3);
        table.SetColumnSpan(lblHint, 2);

        var bottomBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(14, 6, 14, 8),
            BackColor = UITheme.SurfaceLow
        };

        var btnCancel = new Button { Text = "Đóng", Width = 88, Height = 32, DialogResult = DialogResult.Cancel };
        var btnSave = new Button { Text = "Cập nhật mật khẩu", Width = 152, Height = 32 };
        UITheme.StyleSecondaryButton(btnCancel);
        UITheme.StylePrimaryButton(btnSave);

        btnSave.Click += (_, _) =>
        {
            FormValidationHelper.ClearErrors(errProvider, dialog);

            bool ok = true;
            if (string.IsNullOrEmpty(txtCurrent.Text))
            {
                errProvider.SetError(txtCurrent, "Vui lòng nhập mật khẩu hiện tại.");
                ok = false;
            }

            if (string.IsNullOrWhiteSpace(txtNew.Text) || txtNew.Text.Length < 6)
            {
                errProvider.SetError(txtNew, "Mật khẩu mới phải có ít nhất 6 ký tự.");
                ok = false;
            }
            else if (string.Equals(txtCurrent.Text, txtNew.Text, StringComparison.Ordinal))
            {
                errProvider.SetError(txtNew, "Mật khẩu mới phải khác mật khẩu hiện tại.");
                ok = false;
            }

            if (!string.Equals(txtNew.Text, txtConfirm.Text, StringComparison.Ordinal))
            {
                errProvider.SetError(txtConfirm, "Xác nhận mật khẩu mới không khớp.");
                ok = false;
            }

            if (!ok)
            {
                return;
            }

            try
            {
                _authUserService.ChangeOwnPassword(txtCurrent.Text, txtNew.Text);
                MessageBox.Show(
                    "Đổi mật khẩu cá nhân thành công! Hãy sử dụng mật khẩu mới cho lần đăng nhập tiếp theo.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Không thể đổi mật khẩu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        bottomBar.Controls.Add(btnCancel);
        bottomBar.Controls.Add(btnSave);

        dialog.Controls.Add(table);
        dialog.Controls.Add(bottomBar);
        dialog.AcceptButton = btnSave;
        dialog.CancelButton = btnCancel;
        dialog.ShowDialog(this);
        errProvider.Dispose();
    }

    private void RequestLogout()
    {
        if (!_userContext.IsAuthenticated)
        {
            LogoutRequested = true;
            Close();
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Đăng xuất khỏi tài khoản '{_userContext.FullName} ({_userContext.Username})'?",
            "Xác nhận đăng xuất",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        if (_authUserService is not null)
        {
            _authUserService.Logout();
        }
        else
        {
            _userContext.Clear();
        }

        LogoutRequested = true;
        Close();
    }

    private void OnAlertsChanged(IReadOnlyList<InventoryAlertItem> _)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(RefreshAlertBanner));
            return;
        }

        RefreshAlertBanner();
    }

    private void RefreshAlertBanner()
    {
        var combined = new List<InventoryAlertItem>();
        if (_lowStockObserver is not null)
        {
            combined.AddRange(_lowStockObserver.GetCurrentAlerts());
        }

        if (_nearExpiryObserver is not null)
        {
            combined.AddRange(_nearExpiryObserver.GetCurrentAlerts());
        }

        var ordered = combined
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.OccurredAt)
            .ToList();

        StitchButtonDecorator.UpdateBadgeCount(_btnAlerts, ordered.Count);

        _lstAlerts.Items.Clear();
        if (ordered.Count == 0)
        {
            _lstAlerts.Items.Add("Không có cảnh báo tồn kho hay cận date.");
            return;
        }

        foreach (InventoryAlertItem alert in ordered)
        {
            _lstAlerts.Items.Add($"[{alert.Category}] {alert.Title} — {alert.Message}");
        }
    }

    private void UpdateStatusBar()
    {
        string userDisplay = _userContext.IsAuthenticated
            ? $"{_userContext.FullName} ({_userContext.Username})  |  Vai trò: {TranslateRole(_userContext.Role)}  |  Nhấn F2: Bán nhanh  •  F3: Tra cứu nhanh  •  F4: Nhập kho"
            : "Chưa đăng nhập (Khung xem trước)";
        _lblUserStatus.Text = userDisplay;
        _lblTimeStatus.Text = UIFormatHelper.FormatDateTime(DateTime.Now);
    }

    private static string TranslateRole(UserRole? role)
    {
        return role switch
        {
            UserRole.Admin => "Quản trị viên (Admin)",
            UserRole.WarehouseManager => "Thủ kho (Warehouse)",
            UserRole.Pharmacist => "Dược sĩ bán hàng",
            _ => "Khách xem trước"
        };
    }

    private static string ExtractInitials(string fullName)
    {
        string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return "PP";
        }

        if (parts.Length == 1)
        {
            return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        }

        return $"{char.ToUpperInvariant(parts[^2][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }

    private void DetachObserversAndChild()
    {
        if (_lowStockObserver is not null)
        {
            _lowStockObserver.AlertsChanged -= OnAlertsChanged;
            _lowStockObserver.Detach();
        }

        if (_nearExpiryObserver is not null)
        {
            _nearExpiryObserver.AlertsChanged -= OnAlertsChanged;
            _nearExpiryObserver.Detach();
        }

        if (_activeChildForm is not null)
        {
            if (!_activeChildForm.IsDisposed)
            {
                _activeChildForm.Close();
                _activeChildForm.Dispose();
            }

            _activeChildForm = null;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _clockTimer.Stop();
        DetachObserversAndChild();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clockTimer.Stop();
            _clockTimer.Dispose();
            DetachObserversAndChild();
        }

        base.Dispose(disposing);
    }

    private sealed class GuestUserContext : ICurrentUserContext
    {
        public int? UserId => null;
        public string? Username => null;
        public string? FullName => null;
        public UserRole? Role => null;
        public bool IsAuthenticated => false;

        public void SetCurrentUser(int userId, string username, string fullName, UserRole role)
        {
        }

        public void Clear()
        {
        }
    }
}
