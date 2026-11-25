using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Shell;

/// <summary>
/// Màn hình Đăng nhập hệ thống (UC09 — xác thực PBKDF2-SHA256 hash, không hard-code mật khẩu,
/// Validation lớp 1 bằng ErrorProvider, nạp CurrentUserContext mở frm000_MainShell).
/// </summary>
public sealed class frm000_Login : Form
{
    private readonly AuthUserService _authUserService;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtUsername = null!;
    private TextBox _txtPassword = null!;
    private CheckBox _chkShowPassword = null!;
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
        Text = "Đăng nhập — Hệ thống Quản lý Nhà thuốc GPP";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 360);

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 82,
            BackColor = UITheme.Primary,
            Padding = new Padding(22, 14, 22, 12)
        };

        var lblBrand = new Label
        {
            Text = "HỆ THỐNG QUẢN LÝ NHÀ THUỐC GPP",
            Font = UITheme.HeaderFont,
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var lblSubtitle = new Label
        {
            Text = "Đăng nhập phiên làm việc — Kiểm soát phân quyền RBAC 3 vai trò",
            Font = UITheme.SmallFont,
            ForeColor = ColorTranslator.FromHtml("#CCFBF1"),
            Dock = DockStyle.Top,
            Height = 22,
            TextAlign = ContentAlignment.MiddleLeft
        };

        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Controls.Add(lblBrand);

        var bodyContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 18, 22, 18),
            BackColor = UITheme.Background
        };

        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 14)
        };
        UITheme.StyleCardPanel(card);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtUsername = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Nhập tên đăng nhập..."
        };

        _txtPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = true,
            PlaceholderText = "Nhập mật khẩu..."
        };

        _chkShowPassword = new CheckBox
        {
            Text = "Hiển thị mật khẩu",
            AutoSize = true,
            ForeColor = UITheme.TextMuted
        };
        _chkShowPassword.CheckedChanged += (_, _) =>
        {
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;
        };

        AddRow(table, 0, "Tên đăng nhập (*):", _txtUsername);
        AddRow(table, 1, "Mật khẩu (*):", _txtPassword);
        AddRow(table, 2, string.Empty, _chkShowPassword);

        _lblError = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 38,
            ForeColor = UITheme.Danger,
            Font = UITheme.SmallFont,
            Text = string.Empty,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        _btnLogin = new Button { Text = "Đăng nhập", Width = 128 };
        UITheme.StylePrimaryButton(_btnLogin);
        _btnLogin.Click += (_, _) => ExecuteLogin();

        _btnExit = new Button { Text = "Thoát", Width = 96 };
        UITheme.StyleSecondaryButton(_btnExit);
        _btnExit.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        btnPanel.Controls.Add(_btnLogin);
        btnPanel.Controls.Add(_btnExit);

        card.Controls.Add(btnPanel);
        card.Controls.Add(_lblError);
        card.Controls.Add(table);

        bodyContainer.Controls.Add(card);

        Controls.Add(bodyContainer);
        Controls.Add(headerPanel);

        AcceptButton = _btnLogin;
        CancelButton = _btnExit;

        Shown += (_, _) => _txtUsername.Focus();
    }

    private static void AddRow(TableLayoutPanel table, int rowIndex, string labelText, Control input)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 6, 7)
        };
        input.Margin = new Padding(0, 5, 18, 5);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }

    private void ExecuteLogin()
    {
        _lblError.Text = string.Empty;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validUsername = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtUsername, "Tên đăng nhập");
        bool validPassword = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPassword, "Mật khẩu");
        if (!validUsername || !validPassword)
        {
            _lblError.Text = "Vui lòng điền đầy đủ tên đăng nhập và mật khẩu.";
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
