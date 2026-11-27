using Pharmacy.Inventory.Patterns;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Shell;

/// <summary>
/// Khung màn hình chính dùng chung cho toàn bộ phân hệ Kho (TV1) và Bán thuốc (TV2).
/// Quản lý điều hướng RBAC 3 vai trò và nhận cảnh báo thời gian thực từ Observer (nhớ Detach khi đóng).
/// </summary>
public class frm000_MainShell : Form
{
    private sealed record NavItemSpec(string Key, string Label, string Group, params UserRole[] AllowedRoles);

    private static readonly NavItemSpec[] NavItems =
    [
        // 1. Quản trị hệ thống (BFD.pdf)
        new("frm_nv_QuanLyNguoiDung", "Quản lý Tài khoản", "SYS", UserRole.Admin),

        // 2. Quản lý thông tin danh mục (BFD.pdf)
        new("frm_dm_Thuoc", "Danh mục Thuốc", "CAT", UserRole.Admin, UserRole.WarehouseManager, UserRole.Pharmacist),
        new("frm_dm_NhaCungCap", "Danh mục Nhà cung cấp", "CAT", UserRole.Admin, UserRole.WarehouseManager),
        new("frm_dm_KhachHang", "Danh mục Khách hàng", "CAT", UserRole.Admin, UserRole.Pharmacist, UserRole.WarehouseManager),
        new("frm_dm_KhuyenMai", "Danh mục Khuyến mãi", "CAT", UserRole.Admin, UserRole.Pharmacist, UserRole.WarehouseManager),

        // 3. Quản lý kho thuốc (BFD.pdf)
        new("frm_nv_PhieuNhapKho", "Quản lý Nhập kho", "INV", UserRole.Admin, UserRole.WarehouseManager),
        new("frm_nv_QuanLyLoThuoc", "Quản lý Lô thuốc", "INV", UserRole.Admin, UserRole.WarehouseManager, UserRole.Pharmacist),
        new("frm_nv_KiemKeXuatHuy", "Kiểm kê & Xuất hủy", "INV", UserRole.Admin, UserRole.WarehouseManager),
        new("frm_nv_ThanhToanCongNo", "Thanh toán Công nợ NCC", "INV", UserRole.Admin, UserRole.WarehouseManager),

        // 4. Quản lý bán thuốc (BFD.pdf)
        new("frm_nv_DonThuocRx", "Quản lý Đơn thuốc Rx", "SAL", UserRole.Admin, UserRole.Pharmacist),
        new("frm_nv_BanThuocHoaDon", "Lập Hóa đơn & Thanh toán", "SAL", UserRole.Admin, UserRole.Pharmacist),
        new("frm_nv_DoiTraThuoc", "Quản lý Đổi trả", "SAL", UserRole.Admin, UserRole.Pharmacist),

        // 5. Báo cáo thống kê (BFD.pdf)
        new("frm_bc_DoanhThuLoiNhuan", "BC Doanh thu & Lợi nhuận", "RPT", UserRole.Admin, UserRole.Pharmacist),
        new("frm_bc_TonKhoCanDate", "BC Tồn kho & Cận date", "RPT", UserRole.Admin, UserRole.WarehouseManager),
        new("frm_bc_NhapHangCongNo", "BC Nhập hàng & Công nợ", "RPT", UserRole.Admin, UserRole.WarehouseManager),
        new("frm_nv_TroLyLamSangVaDuBao", "Dự báo Nhập, Xả kho & LS", "RPT", UserRole.Admin, UserRole.Pharmacist, UserRole.WarehouseManager)
    ];

    private readonly ICurrentUserContext _userContext;
    private readonly LowStockAlertObserver? _lowStockObserver;
    private readonly NearExpiryAlertObserver? _nearExpiryObserver;
    private readonly IReadOnlyDictionary<string, Func<Form>> _formFactories;
    private readonly Dictionary<string, Button> _navButtons = new(StringComparer.OrdinalIgnoreCase);

    private Panel _pnlSidebar = null!;
    private Panel _pnlHeader = null!;
    private Panel _pnlContent = null!;
    private Panel _pnlAlertDrawer = null!;
    private ListBox _lstAlerts = null!;
    private Label _lblPageTitle = null!;
    private Button _btnAlerts = null!;
    private Button _btnLogout = null!;
    private StatusStrip _statusStrip = null!;
    private ToolStripStatusLabel _lblUserStatus = null!;
    private ToolStripStatusLabel _lblTimeStatus = null!;
    private System.Windows.Forms.Timer _clockTimer = null!;
    private Form? _activeChildForm;
    private string? _activeNavKey;

    public bool LogoutRequested { get; private set; }

    public frm000_MainShell()
        : this(new GuestUserContext())
    {
    }

    public frm000_MainShell(
        ICurrentUserContext userContext,
        LowStockAlertObserver? lowStockObserver = null,
        NearExpiryAlertObserver? nearExpiryObserver = null,
        IReadOnlyDictionary<string, Func<Form>>? formFactories = null)
    {
        ArgumentNullException.ThrowIfNull(userContext);

        _userContext = userContext;
        _lowStockObserver = lowStockObserver;
        _nearExpiryObserver = nearExpiryObserver;
        _formFactories = formFactories ?? new Dictionary<string, Func<Form>>(StringComparer.OrdinalIgnoreCase);

        InitializeLayout();
        ApplyRolePermissions();
        SubscribeObservers();
        RefreshAlertBanner();
        UpdateStatusBar();
    }

    public void RegisterOrOpenModule(string moduleKey)
    {
        OpenModule(moduleKey);
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Hệ thống Quản lý Nhà thuốc GPP — MI4090";
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1160, 720);

        _pnlSidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 248,
            BackColor = UITheme.SidebarBackground,
            Padding = new Padding(10, 12, 10, 12),
            AutoScroll = true
        };

        var lblBrand = new Label
        {
            Text = "NHÀ THUỐC GPP\r\nMI4090 — TV1 & TV2",
            ForeColor = Color.White,
            Font = UITheme.SectionFont,
            Dock = DockStyle.Top,
            Height = 56,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 8)
        };
        _pnlSidebar.Controls.Add(lblBrand);

        var navContainer = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UITheme.SidebarBackground
        };

        AddNavSection(navContainer, "1. QUẢN TRỊ HỆ THỐNG", NavItems.Where(n => n.Group == "SYS"));
        AddNavSection(navContainer, "2. THÔNG TIN DANH MỤC", NavItems.Where(n => n.Group == "CAT"));
        AddNavSection(navContainer, "3. QUẢN LÝ KHO THUỐC", NavItems.Where(n => n.Group == "INV"));
        AddNavSection(navContainer, "4. QUẢN LÝ BÁN THUỐC", NavItems.Where(n => n.Group == "SAL"));
        AddNavSection(navContainer, "5. BÁO CÁO & DỰ BÁO", NavItems.Where(n => n.Group == "RPT"));

        _pnlSidebar.Controls.Add(navContainer);
        navContainer.BringToFront();

        _pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = UITheme.Surface,
            Padding = new Padding(16, 8, 16, 8)
        };
        _pnlHeader.Paint += (_, e) =>
        {
            using var pen = new Pen(UITheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, _pnlHeader.Height - 1, _pnlHeader.Width, _pnlHeader.Height - 1);
        };

        _lblPageTitle = new Label
        {
            Text = "Bảng điều khiển chính",
            Font = UITheme.HeaderFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 620,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _btnAlerts = new Button
        {
            Text = "Cảnh báo kho (0)",
            Dock = DockStyle.Right,
            Width = 175
        };
        UITheme.StyleSecondaryButton(_btnAlerts);
        _btnAlerts.Click += (_, _) => _pnlAlertDrawer.Visible = !_pnlAlertDrawer.Visible;

        _btnLogout = new Button
        {
            Text = "Đăng xuất",
            Dock = DockStyle.Right,
            Width = 104,
            Margin = new Padding(8, 0, 0, 0)
        };
        UITheme.StyleDangerButton(_btnLogout);
        _btnLogout.Click += (_, _) => RequestLogout();

        _pnlHeader.Controls.Add(_lblPageTitle);
        _pnlHeader.Controls.Add(_btnAlerts);
        _pnlHeader.Controls.Add(_btnLogout);

        _pnlAlertDrawer = new Panel
        {
            Dock = DockStyle.Right,
            Width = 340,
            Visible = false,
            BackColor = UITheme.Surface,
            Padding = new Padding(10)
        };
        _pnlAlertDrawer.Paint += (_, e) =>
        {
            using var pen = new Pen(UITheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, 0, _pnlAlertDrawer.Height);
        };

        var lblAlertHeader = new Label
        {
            Text = "CẢNH BÁO TỒN KHO & CẬN DATE",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _lstAlerts = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = UITheme.SmallFont,
            BorderStyle = BorderStyle.FixedSingle,
            HorizontalScrollbar = true
        };

        _pnlAlertDrawer.Controls.Add(_lstAlerts);
        _pnlAlertDrawer.Controls.Add(lblAlertHeader);

        _pnlContent = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.Background,
            Padding = new Padding(14)
        };

        ShowWelcomeView();

        _statusStrip = new StatusStrip
        {
            BackColor = UITheme.Surface
        };
        _lblUserStatus = new ToolStripStatusLabel
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lblTimeStatus = new ToolStripStatusLabel
        {
            TextAlign = ContentAlignment.MiddleRight
        };
        _statusStrip.Items.Add(_lblUserStatus);
        _statusStrip.Items.Add(_lblTimeStatus);

        _clockTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _clockTimer.Tick += (_, _) => UpdateStatusBar();
        _clockTimer.Start();

        Controls.Add(_pnlContent);
        Controls.Add(_pnlAlertDrawer);
        Controls.Add(_pnlHeader);
        Controls.Add(_pnlSidebar);
        Controls.Add(_statusStrip);
    }

    private void AddNavSection(FlowLayoutPanel container, string title, IEnumerable<NavItemSpec> items)
    {
        var lblGroup = new Label
        {
            Text = title,
            ForeColor = ColorTranslator.FromHtml("#99F6E4"),
            Font = UITheme.SmallFont,
            Width = 222,
            Height = 26,
            Margin = new Padding(2, 10, 2, 2),
            TextAlign = ContentAlignment.BottomLeft
        };
        container.Controls.Add(lblGroup);

        foreach (NavItemSpec spec in items)
        {
            var btn = new Button
            {
                Text = $"  {spec.Label}",
                Tag = spec,
                Width = 222,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = UITheme.SidebarBackground,
                ForeColor = Color.White,
                Font = UITheme.DefaultFont,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Margin = new Padding(2, 2, 2, 2)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = UITheme.Primary;
            btn.Click += (_, _) => OpenModule(spec.Key);

            _navButtons[spec.Key] = btn;
            container.Controls.Add(btn);
        }
    }

    private void ApplyRolePermissions()
    {
        UserRole? role = _userContext.Role;
        foreach (Button btn in _navButtons.Values)
        {
            if (btn.Tag is not NavItemSpec spec)
            {
                continue;
            }

            if (!_userContext.IsAuthenticated || role is null)
            {
                btn.Visible = true;
                btn.Enabled = _formFactories.ContainsKey(spec.Key);
                continue;
            }

            bool allowed = spec.AllowedRoles.Contains(role.Value);
            btn.Visible = allowed;
            btn.Enabled = allowed;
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

        if (_activeChildForm is not null)
        {
            _pnlContent.Controls.Remove(_activeChildForm);
            _activeChildForm.Close();
            _activeChildForm.Dispose();
            _activeChildForm = null;
        }

        _pnlContent.Controls.Clear();

        if (_formFactories.TryGetValue(spec.Key, out Func<Form>? factory))
        {
            Form child = factory();
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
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

    private void HighlightSelectedNavButton()
    {
        foreach ((string key, Button btn) in _navButtons)
        {
            bool selected = string.Equals(key, _activeNavKey, StringComparison.OrdinalIgnoreCase);
            btn.BackColor = selected ? UITheme.SidebarActive : UITheme.SidebarBackground;
            btn.Font = selected ? UITheme.BoldFont : UITheme.DefaultFont;
        }
    }

    private void ShowWelcomeView()
    {
        _pnlContent.Controls.Clear();
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24)
        };
        UITheme.StyleCardPanel(card);

        var lbl = new Label
        {
            Text = "Chào mừng đến với Hệ thống Quản lý Nhà thuốc GPP (MI4090)\r\n\r\n" +
                   "• Chọn chức năng ở thanh điều hướng bên trái để làm việc.\r\n" +
                   "• Quyền thao tác được kiểm soát theo RBAC 3 vai trò (Admin, WarehouseManager, Pharmacist) tại cả UI và Service.",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 140
        };
        card.Controls.Add(lbl);
        _pnlContent.Controls.Add(card);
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

        _userContext.Clear();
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

        _btnAlerts.Text = $"Cảnh báo kho ({ordered.Count})";
        if (ordered.Any(a => a.Severity == InventoryAlertSeverity.Critical))
        {
            _btnAlerts.BackColor = UITheme.Danger;
            _btnAlerts.ForeColor = Color.White;
        }
        else if (ordered.Count > 0)
        {
            _btnAlerts.BackColor = UITheme.Warning;
            _btnAlerts.ForeColor = Color.White;
        }
        else
        {
            UITheme.StyleSecondaryButton(_btnAlerts);
        }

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
            ? $"{_userContext.FullName} ({_userContext.Username}) | Vai trò: {_userContext.Role}"
            : "Chưa đăng nhập (Khung xem trước)";
        _lblUserStatus.Text = userDisplay;
        _lblTimeStatus.Text = UIFormatHelper.FormatDateTime(DateTime.Now);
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
