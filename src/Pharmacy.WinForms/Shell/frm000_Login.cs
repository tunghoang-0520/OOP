using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Shell;

/// <summary>
/// Màn hình Đăng nhập hệ thống (UC09 — xác thực PBKDF2-SHA256 hash, không hard-code mật khẩu,
/// Validation lớp 1 bằng ErrorProvider, giao diện Stitch Clinical Clarity PharmCare Pro).
/// </summary>
public sealed class frm000_Login : Form
{
    private readonly AuthUserService _authUserService;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtUsername = null!;
    private TextBox _txtPassword = null!;
    private CheckBox _chkShowPassword = null!;
    private Panel _pnlErrorBanner = null!;
    private Label _lblError = null!;
    private Button _btnLogin = null!;
    private Button _btnExit = null!;

    public NguoiDung? AuthenticatedUser { get; private set; }

    public frm000_Login(AuthUserService authUserService)
    {
        ArgumentNullException.ThrowIfNull(authUserService);

        _authUserService = authUserService;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Đăng nhập — PharmCare Pro (GPP / MI4090)";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(880, 505);
        BackColor = UITheme.Surface;

        var leftPanel = BuildHeroBrandPanel();
        var rightPanel = BuildLoginFormPanel();

        Controls.Add(rightPanel);
        Controls.Add(leftPanel);

        AcceptButton = _btnLogin;
        CancelButton = _btnExit;

        Shown += (_, _) => _txtUsername.Focus();
    }

    private Panel BuildHeroBrandPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 362,
            Padding = new Padding(28, 28, 24, 24)
        };
        panel.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using var grad = new LinearGradientBrush(
                panel.ClientRectangle,
                ColorTranslator.FromHtml("#00685F"),
                ColorTranslator.FromHtml("#004740"),
                LinearGradientMode.Vertical);
            g.FillRectangle(grad, panel.ClientRectangle);

            using var glow1 = new SolidBrush(Color.FromArgb(24, ColorTranslator.FromHtml("#71F8E4")));
            g.FillEllipse(glow1, panel.Width - 130, -55, 200, 200);
            g.FillEllipse(glow1, -70, panel.Height - 140, 210, 210);

            StitchGraphics.DrawPharmCareLogo(g, new Rectangle(28, 30, 42, 42));

            TextRenderer.DrawText(
                g,
                "PharmCare Pro",
                new Font("Segoe UI", 16f, FontStyle.Bold),
                new Rectangle(80, 28, 232, 28),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                "HỆ THỐNG NHÀ THUỐC GPP",
                UITheme.MicroBoldFont,
                new Rectangle(80, 54, 232, 18),
                ColorTranslator.FromHtml("#99F6E4"),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                "Quản trị kho chuẩn GSP, điều phối lô FEFO, bán hàng POS và trợ lý lâm sàng thời gian thực.",
                UITheme.DefaultFont,
                new Rectangle(28, 94, 304, 66),
                ColorTranslator.FromHtml("#E6FFFA"),
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            DrawFeatureBadge(g, 28, 174, StitchIconKind.Shield, "Kiểm soát Lô & Cận date FEFO", "Tự động ưu tiên lô HSD gần nhất");
            DrawFeatureBadge(g, 28, 240, StitchIconKind.Medicine, "Cảnh báo Dị ứng & Đơn Rx", "Đối chiếu dị ứng chéo nhóm dược lý");
            DrawFeatureBadge(g, 28, 306, StitchIconKind.Settings, "Phân quyền RBAC 3 Vai trò", "Admin • Thủ kho • Dược sĩ bán hàng");

            var footerRect = new RectangleF(28f, panel.Height - 58f, panel.Width - 56f, 34f);
            using GraphicsPath pill = StitchGraphics.CreateRoundedRect(footerRect, 8f);
            using var pillBrush = new SolidBrush(Color.FromArgb(35, 255, 255, 255));
            g.FillPath(pillBrush, pill);
            StitchGraphics.DrawVectorIcon(g, new Rectangle(40, panel.Height - 49, 16, 16), StitchIconKind.Shield, ColorTranslator.FromHtml("#71F8E4"));
            TextRenderer.DrawText(
                g,
                "GPP Verified   •   v3.2.0",
                UITheme.MicroBoldFont,
                new Rectangle(64, panel.Height - 58, panel.Width - 96, 34),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        };

        return panel;
    }

    private static void DrawFeatureBadge(Graphics g, int x, int y, StitchIconKind icon, string title, string subtitle)
    {
        var box = new RectangleF(x, y, 306f, 54f);
        using GraphicsPath path = StitchGraphics.CreateRoundedRect(box, 9f);
        using var fill = new SolidBrush(Color.FromArgb(26, 255, 255, 255));
        g.FillPath(fill, path);

        var iconBox = new RectangleF(x + 10f, y + 11f, 32f, 32f);
        using GraphicsPath iconPath = StitchGraphics.CreateRoundedRect(iconBox, 7f);
        using var iconBg = new SolidBrush(Color.FromArgb(45, ColorTranslator.FromHtml("#71F8E4")));
        g.FillPath(iconBg, iconPath);
        StitchGraphics.DrawVectorIcon(g, new Rectangle(x + 18, y + 19, 16, 16), icon, ColorTranslator.FromHtml("#71F8E4"));

        TextRenderer.DrawText(
            g,
            title,
            UITheme.BoldFont,
            new Rectangle(x + 50, y + 8, 248, 20),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(
            g,
            subtitle,
            UITheme.SmallFont,
            new Rectangle(x + 50, y + 28, 248, 18),
            ColorTranslator.FromHtml("#CCFBF1"),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private Panel BuildLoginFormPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.Surface,
            Padding = new Padding(42, 34, 42, 28)
        };

        var lblTitle = new Label
        {
            Text = "Đăng nhập phiên làm việc",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.BottomLeft
        };

        var lblSubtitle = new Label
        {
            Text = "Xác thực PBKDF2-SHA256 và nạp phân quyền theo vai trò công việc.",
            Font = UITheme.DefaultFont,
            ForeColor = UITheme.TextMuted,
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.TopLeft
        };

        var formBody = new Panel
        {
            Dock = DockStyle.Top,
            Height = 264,
            Padding = new Padding(0, 14, 0, 0),
            BackColor = UITheme.Surface
        };

        var lblUser = new Label
        {
            Text = "Tên đăng nhập (*)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.BottomLeft
        };

        _txtUsername = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
            BackColor = UITheme.Surface,
            ForeColor = UITheme.TextPrimary,
            PlaceholderText = "admin, kho01, banhang01..."
        };
        Panel userWrap = CreateRoundedInputBox(_txtUsername, StitchIconKind.User);

        var spacer1 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = UITheme.Surface };

        var lblPass = new Label
        {
            Text = "Mật khẩu (*)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.BottomLeft
        };

        _txtPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
            BackColor = UITheme.Surface,
            ForeColor = UITheme.TextPrimary,
            UseSystemPasswordChar = true,
            PlaceholderText = "Nhập mật khẩu phiên làm việc..."
        };
        Panel passWrap = CreateRoundedInputBox(_txtPassword, StitchIconKind.Shield);

        _chkShowPassword = new CheckBox
        {
            Text = "Hiển thị mật khẩu",
            Dock = DockStyle.Top,
            Height = 30,
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextSecondary,
            Padding = new Padding(0, 6, 0, 0)
        };
        _chkShowPassword.CheckedChanged += (_, _) =>
        {
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;
        };

        _pnlErrorBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Visible = false,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 8, 0, 0)
        };
        _pnlErrorBanner.Paint += (_, e) =>
        {
            StitchGraphics.DrawCardSurface(
                e.Graphics,
                _pnlErrorBanner.ClientRectangle,
                UITheme.Surface,
                UITheme.DangerSoft,
                UITheme.DangerBorder,
                8f,
                drawShadow: false);
        };

        _lblError = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = UITheme.DangerText,
            BackColor = Color.Transparent,
            Font = UITheme.SmallFont,
            Text = string.Empty,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _pnlErrorBanner.Controls.Add(_lblError);

        formBody.Controls.Add(_pnlErrorBanner);
        formBody.Controls.Add(_chkShowPassword);
        formBody.Controls.Add(passWrap);
        formBody.Controls.Add(lblPass);
        formBody.Controls.Add(spacer1);
        formBody.Controls.Add(userWrap);
        formBody.Controls.Add(lblUser);

        var btnPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            BackColor = UITheme.Surface
        };

        _btnLogin = new Button
        {
            Text = "Đăng nhập hệ thống",
            Dock = DockStyle.Fill,
            Height = 40
        };
        UITheme.StylePrimaryButton(_btnLogin, StitchIconKind.Shield);
        _btnLogin.Click += (_, _) => ExecuteLogin();

        _btnExit = new Button
        {
            Text = "Thoát",
            Dock = DockStyle.Right,
            Width = 104,
            Height = 40
        };
        UITheme.StyleSecondaryButton(_btnExit);
        _btnExit.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var btnGap = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = UITheme.Surface };

        btnPanel.Controls.Add(_btnLogin);
        btnPanel.Controls.Add(btnGap);
        btnPanel.Controls.Add(_btnExit);

        panel.Controls.Add(btnPanel);
        panel.Controls.Add(formBody);
        panel.Controls.Add(lblSubtitle);
        panel.Controls.Add(lblTitle);

        return panel;
    }

    private static Panel CreateRoundedInputBox(TextBox innerTextBox, StitchIconKind icon)
    {
        bool focused = false;
        var container = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = UITheme.Surface,
            Padding = new Padding(38, 10, 14, 8)
        };

        container.Paint += (_, e) =>
        {
            Color border = focused ? UITheme.Primary : UITheme.InputBorder;
            StitchGraphics.DrawCardSurface(e.Graphics, container.ClientRectangle, UITheme.Surface, UITheme.Surface, border, 8f, drawShadow: false);
            StitchGraphics.DrawVectorIcon(e.Graphics, new Rectangle(12, 13, 16, 16), icon, focused ? UITheme.Primary : UITheme.TextMuted);
        };

        innerTextBox.GotFocus += (_, _) =>
        {
            focused = true;
            container.Invalidate();
        };
        innerTextBox.LostFocus += (_, _) =>
        {
            focused = false;
            container.Invalidate();
        };
        container.Click += (_, _) => innerTextBox.Focus();

        container.Controls.Add(innerTextBox);
        return container;
    }

    private void ExecuteLogin()
    {
        _lblError.Text = string.Empty;
        _pnlErrorBanner.Visible = false;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validUsername = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtUsername, "Tên đăng nhập");
        bool validPassword = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPassword, "Mật khẩu");
        if (!validUsername || !validPassword)
        {
            _lblError.Text = "Vui lòng điền đầy đủ tên đăng nhập và mật khẩu.";
            _pnlErrorBanner.Visible = true;
            if (!validUsername)
            {
                _txtUsername.Focus();
            }
            else
            {
                _txtPassword.Focus();
            }

            return;
        }

        _btnLogin.Enabled = false;
        try
        {
            NguoiDung user = _authUserService.Login(_txtUsername.Text.Trim(), _txtPassword.Text);
            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (PharmacyDomainException ex)
        {
            _lblError.Text = ex.Message;
            _pnlErrorBanner.Visible = true;
            _txtPassword.Clear();
            _txtPassword.Focus();
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnLogin.Enabled = true;
            }
        }
    }
}
