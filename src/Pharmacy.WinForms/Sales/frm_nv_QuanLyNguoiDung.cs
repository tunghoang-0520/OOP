using System.ComponentModel;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Quản trị Người dùng &amp; Phân quyền RBAC (UC09 — chỉ Admin).
/// Tạo tài khoản, đổi vai trò, đặt lại mật khẩu băm PBKDF2-SHA256, khóa/mở khóa tài khoản.
/// Chỉ gọi AuthUserService, 0 SQL trong Form, Validation 2 lớp.
/// </summary>
public sealed class frm_nv_QuanLyNguoiDung : Form
{
    private sealed record RoleOption(UserRole? Value, string Label);
    private sealed record ActiveOption(bool? Value, string Label);

    private sealed record UserGridRow(
        int Id,
        string UserCode,
        string Username,
        string FullName,
        UserRole RoleValue,
        string RoleLabel,
        string PhoneNumber,
        string Email,
        string Address,
        bool IsActive,
        string StatusText,
        DateTime CreatedAt);

    private readonly AuthUserService _authUserService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtSearch = null!;
    private ComboBox _cboFilterRole = null!;
    private ComboBox _cboFilterStatus = null!;
    private Button _btnSearch = null!;
    private Button _btnResetFilter = null!;
    private Label _lblSummary = null!;
    private DataGridView _dgvUsers = null!;

    private TextBox _txtUserCode = null!;
    private TextBox _txtUsername = null!;
    private TextBox _txtInitialPassword = null!;
    private TextBox _txtFullName = null!;
    private ComboBox _cboRole = null!;
    private TextBox _txtPhoneNumber = null!;
    private TextBox _txtEmail = null!;
    private TextBox _txtAddress = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleLock = null!;

    private TextBox _txtResetPassword = null!;
    private TextBox _txtConfirmResetPassword = null!;
    private Button _btnResetPassword = null!;

    private int? _selectedUserId;
    private bool _selectedIsActive = true;
    private bool _suppressSelectionChanged;

    public frm_nv_QuanLyNguoiDung(AuthUserService authUserService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(authUserService);
        ArgumentNullException.ThrowIfNull(userContext);

        _authUserService = authUserService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadUserGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Quản trị Tài khoản & Phân quyền RBAC";
        MinimumSize = new Size(1040, 620);

        var filterPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterPanel);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _txtSearch = new TextBox { Width = 220, PlaceholderText = "Tìm mã NV, username, họ tên..." };
        _txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadUserGrid();
            }
        };

        _cboFilterRole = new ComboBox
        {
            Width = 175,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(RoleOption.Label),
            ValueMember = nameof(RoleOption.Value),
            DataSource = new List<RoleOption>
            {
                new(null, "Tất cả vai trò"),
                new(UserRole.Admin, FormatRoleLabel(UserRole.Admin)),
                new(UserRole.WarehouseManager, FormatRoleLabel(UserRole.WarehouseManager)),
                new(UserRole.Pharmacist, FormatRoleLabel(UserRole.Pharmacist))
            }
        };

        _cboFilterStatus = new ComboBox
        {
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ActiveOption.Label),
            ValueMember = nameof(ActiveOption.Value),
            DataSource = new List<ActiveOption>
            {
                new(null, "Tất cả trạng thái"),
                new(true, "Đang hoạt động"),
                new(false, "Đã khóa")
            }
        };

        _btnSearch = new Button { Text = "Tìm kiếm", Width = 96 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadUserGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 84 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) =>
        {
            _txtSearch.Text = string.Empty;
            _cboFilterRole.SelectedIndex = 0;
            _cboFilterStatus.SelectedIndex = 0;
            LoadUserGrid();
        };

        flow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_txtSearch);
        flow.Controls.Add(new Label { Text = "Vai trò:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        flow.Controls.Add(_cboFilterRole);
        flow.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        flow.Controls.Add(_cboFilterStatus);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnResetFilter);
        filterPanel.Controls.Add(flow);

        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        var detailCard = new Panel
        {
            Dock = DockStyle.Right,
            Width = 410,
            Padding = new Padding(14),
            AutoScroll = true
        };
        UITheme.StyleCardPanel(detailCard);
        BuildDetailEditor(detailCard);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        UITheme.StyleCardPanel(gridCard);

        _lblSummary = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.TextMuted,
            Text = "Tổng số tài khoản: 0"
        };

        _dgvUsers = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvUsers);
        ConfigureColumns();
        _dgvUsers.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _dgvUsers.RowPrePaint += OnGridRowPrePaint;

        gridCard.Controls.Add(_dgvUsers);
        gridCard.Controls.Add(_lblSummary);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 10 };
        mainPanel.Controls.Add(gridCard);
        mainPanel.Controls.Add(spacer);
        mainPanel.Controls.Add(detailCard);

        Controls.Add(mainPanel);
        Controls.Add(filterPanel);
    }

    private void BuildDetailEditor(Panel container)
    {
        var lblTitle = new Label
        {
            Text = "THÔNG TIN TÀI KHOẢN & RBAC",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 8)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtUserCode = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: NV005" };
        _txtUsername = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "3–50 ký tự, không dấu" };
        _txtInitialPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = true,
            PlaceholderText = "Tối thiểu 6 ký tự (khi tạo mới)"
        };
        _txtFullName = new TextBox { Dock = DockStyle.Fill };

        _cboRole = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(RoleOption.Label),
            ValueMember = nameof(RoleOption.Value),
            DataSource = new List<RoleOption>
            {
                new(UserRole.Admin, FormatRoleLabel(UserRole.Admin)),
                new(UserRole.WarehouseManager, FormatRoleLabel(UserRole.WarehouseManager)),
                new(UserRole.Pharmacist, FormatRoleLabel(UserRole.Pharmacist))
            }
        };

        _txtPhoneNumber = new TextBox { Dock = DockStyle.Fill };
        _txtEmail = new TextBox { Dock = DockStyle.Fill };
        _txtAddress = new TextBox { Dock = DockStyle.Fill };
        _lblStatus = new Label
        {
            Text = "Thêm mới tài khoản",
            AutoSize = true,
            ForeColor = UITheme.Primary,
            Font = UITheme.BoldFont
        };

        AddRow(table, 0, "Mã nhân viên (*):", _txtUserCode);
        AddRow(table, 1, "Tên đăng nhập (*):", _txtUsername);
        AddRow(table, 2, "Mật khẩu tạo (*):", _txtInitialPassword);
        AddRow(table, 3, "Họ tên (*):", _txtFullName);
        AddRow(table, 4, "Vai trò RBAC (*):", _cboRole);
        AddRow(table, 5, "Số điện thoại:", _txtPhoneNumber);
        AddRow(table, 6, "Email:", _txtEmail);
        AddRow(table, 7, "Địa chỉ:", _txtAddress);
        AddRow(table, 8, "Trạng thái:", _lblStatus);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 2, 0, 6)
        };

        _btnNew = new Button { Text = "Nhập mới", Width = 100 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => ClearEditor();

        _btnSave = new Button { Text = "Lưu tài khoản", Width = 122 };
        UITheme.StylePrimaryButton(_btnSave);
        _btnSave.Click += (_, _) => SaveUser();

        _btnToggleLock = new Button { Text = "Khóa TK", Width = 120, Enabled = false };
        UITheme.StyleDangerButton(_btnToggleLock);
        _btnToggleLock.Click += (_, _) => ToggleLockUser();

        btnPanel.Controls.Add(_btnNew);
        btnPanel.Controls.Add(_btnSave);
        btnPanel.Controls.Add(_btnToggleLock);

        var divider = new Panel
        {
            Dock = DockStyle.Top,
            Height = 2,
            BackColor = UITheme.Border,
            Margin = new Padding(0, 8, 0, 8)
        };

        var lblResetHeader = new Label
        {
            Text = "ĐẶT LẠI MẬT KHẨU (PBKDF2-SHA256 HASH)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(0, 6, 0, 0)
        };

        var resetTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 4, 0, 6)
        };
        resetTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134));
        resetTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtResetPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = true,
            PlaceholderText = "Mật khẩu mới (≥ 6 ký tự)"
        };

        _txtConfirmResetPassword = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = true,
            PlaceholderText = "Nhập lại mật khẩu mới"
        };

        AddRow(resetTable, 0, "Mật khẩu mới (*):", _txtResetPassword);
        AddRow(resetTable, 1, "Xác nhận MK (*):", _txtConfirmResetPassword);

        var resetBtnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnResetPassword = new Button { Text = "Đặt lại mật khẩu", Width = 160, Enabled = false };
        UITheme.StyleSecondaryButton(_btnResetPassword);
        _btnResetPassword.Click += (_, _) => ExecuteResetPassword();
        resetBtnPanel.Controls.Add(_btnResetPassword);

        container.Controls.Add(resetBtnPanel);
        container.Controls.Add(resetTable);
        container.Controls.Add(lblResetHeader);
        container.Controls.Add(divider);
        container.Controls.Add(btnPanel);
        container.Controls.Add(table);
        container.Controls.Add(lblTitle);
    }

    private static void AddRow(TableLayoutPanel table, int rowIndex, string labelText, Control input)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 4, 6)
        };
        input.Margin = new Padding(0, 4, 16, 4);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }

    private void ConfigureColumns()
    {
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.Id), Visible = false });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.UserCode), HeaderText = "Mã NV", FillWeight = 68 });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.Username), HeaderText = "Tên đăng nhập", FillWeight = 95 });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.FullName), HeaderText = "Họ tên", FillWeight = 135 });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.RoleLabel), HeaderText = "Vai trò", FillWeight = 115 });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.PhoneNumber), HeaderText = "SĐT", FillWeight = 85 });
        _dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 78 });

        var colCreated = new DataGridViewTextBoxColumn { DataPropertyName = nameof(UserGridRow.CreatedAt), HeaderText = "Ngày tạo", FillWeight = 80 };
        UIFormatHelper.ConfigureDateColumn(colCreated);
        _dgvUsers.Columns.Add(colCreated);
        UITheme.EnableStatusBadgeColumn(_dgvUsers, nameof(UserGridRow.RoleLabel), nameof(UserGridRow.StatusText));
    }

    private void ApplyRolePermissions()
    {
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        _btnNew.Enabled = isAdmin;
        _btnSave.Enabled = isAdmin;
        _btnToggleLock.Enabled = isAdmin && _selectedUserId.HasValue;
        _btnResetPassword.Enabled = isAdmin && _selectedUserId.HasValue;
        _txtResetPassword.Enabled = isAdmin && _selectedUserId.HasValue;
        _txtConfirmResetPassword.Enabled = isAdmin && _selectedUserId.HasValue;
    }

    private void LoadUserGrid()
    {
        try
        {
            UserRole? filterRole = _cboFilterRole.SelectedItem is RoleOption roleOpt ? roleOpt.Value : null;
            bool? filterActive = _cboFilterStatus.SelectedItem is ActiveOption activeOpt ? activeOpt.Value : null;

            IReadOnlyList<NguoiDung> users = _authUserService.SearchUsers(
                keyword: _txtSearch.Text,
                role: filterRole,
                isActive: filterActive);

            var rows = users.Select(u => new UserGridRow(
                Id: u.Id,
                UserCode: u.UserCode,
                Username: u.Username,
                FullName: u.FullName,
                RoleValue: u.Role,
                RoleLabel: FormatRoleLabel(u.Role),
                PhoneNumber: u.PhoneNumber ?? string.Empty,
                Email: u.Email ?? string.Empty,
                Address: u.Address ?? string.Empty,
                IsActive: u.IsActive,
                StatusText: u.IsActive ? "Hoạt động" : "Đã khóa",
                CreatedAt: u.CreatedAt)).ToList();

            int activeCount = rows.Count(r => r.IsActive);
            _lblSummary.Text = $"Tổng: {UIFormatHelper.FormatNumber(rows.Count)} tài khoản | Hoạt động: {UIFormatHelper.FormatNumber(activeCount)} | Đã khóa: {UIFormatHelper.FormatNumber(rows.Count - activeCount)}";

            _suppressSelectionChanged = true;
            try
            {
                _dgvUsers.DataSource = new BindingList<UserGridRow>(rows);
                _dgvUsers.ClearSelection();
            }
            finally
            {
                _suppressSelectionChanged = false;
            }

            ClearEditor();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Phân quyền / Nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnGridRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvUsers.Rows.Count)
        {
            return;
        }

        if (_dgvUsers.Rows[e.RowIndex].DataBoundItem is UserGridRow row && !row.IsActive)
        {
            _dgvUsers.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.DangerRowBackground;
            _dgvUsers.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_suppressSelectionChanged || _dgvUsers.CurrentRow?.DataBoundItem is not UserGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedUserId = row.Id;
        _selectedIsActive = row.IsActive;

        _txtUserCode.Text = row.UserCode;
        _txtUserCode.ReadOnly = true;
        _txtUserCode.BackColor = UITheme.Background;

        _txtUsername.Text = row.Username;
        _txtUsername.ReadOnly = true;
        _txtUsername.BackColor = UITheme.Background;

        _txtInitialPassword.Clear();
        _txtInitialPassword.Enabled = false;

        _txtFullName.Text = row.FullName;
        SelectRoleOption(row.RoleValue);
        _txtPhoneNumber.Text = row.PhoneNumber;
        _txtEmail.Text = row.Email;
        _txtAddress.Text = row.Address;

        _txtResetPassword.Clear();
        _txtConfirmResetPassword.Clear();

        _lblStatus.Text = $"Đang sửa: {row.Username} ({row.StatusText})";
        _lblStatus.ForeColor = row.IsActive ? UITheme.Primary : UITheme.Danger;

        _btnToggleLock.Text = row.IsActive ? "Khóa TK" : "Mở khóa TK";
        ApplyRolePermissions();
    }

    private void SelectRoleOption(UserRole role)
    {
        for (int i = 0; i < _cboRole.Items.Count; i++)
        {
            if (_cboRole.Items[i] is RoleOption opt && opt.Value == role)
            {
                _cboRole.SelectedIndex = i;
                return;
            }
        }
    }

    private void ClearEditor()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedUserId = null;
        _selectedIsActive = true;

        _txtUserCode.Text = string.Empty;
        _txtUserCode.ReadOnly = false;
        _txtUserCode.BackColor = UITheme.Surface;

        _txtUsername.Text = string.Empty;
        _txtUsername.ReadOnly = false;
        _txtUsername.BackColor = UITheme.Surface;

        _txtInitialPassword.Clear();
        _txtInitialPassword.Enabled = true;

        _txtFullName.Text = string.Empty;
        SelectRoleOption(UserRole.Pharmacist);
        _txtPhoneNumber.Text = string.Empty;
        _txtEmail.Text = string.Empty;
        _txtAddress.Text = string.Empty;

        _txtResetPassword.Clear();
        _txtConfirmResetPassword.Clear();

        _lblStatus.Text = "Thêm mới tài khoản";
        _lblStatus.ForeColor = UITheme.Primary;

        _btnToggleLock.Text = "Khóa TK";
        ApplyRolePermissions();
    }

    private bool ValidateAccountLayer1()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool ok = true;
        if (!_selectedUserId.HasValue)
        {
            ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtUserCode, "Mã nhân viên");
            ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtUsername, "Tên đăng nhập");
            ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtInitialPassword, "Mật khẩu tạo");

            if (!string.IsNullOrWhiteSpace(_txtInitialPassword.Text) && _txtInitialPassword.Text.Length < 6)
            {
                _errorProvider.SetError(_txtInitialPassword, "Mật khẩu phải có tối thiểu 6 ký tự.");
                ok = false;
            }
        }

        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtFullName, "Họ tên");
        ok &= FormValidationHelper.RequireComboSelected(_errorProvider, _cboRole, "vai trò RBAC");
        ok &= FormValidationHelper.ValidateOptionalPhone(_errorProvider, _txtPhoneNumber);
        ok &= FormValidationHelper.ValidateOptionalEmail(_errorProvider, _txtEmail);
        return ok;
    }

    private void SaveUser()
    {
        if (!ValidateAccountLayer1())
        {
            return;
        }

        if (_cboRole.SelectedItem is not RoleOption { Value: UserRole selectedRole })
        {
            _errorProvider.SetError(_cboRole, "Vui lòng chọn vai trò hợp lệ.");
            return;
        }

        try
        {
            if (!_selectedUserId.HasValue)
            {
                _authUserService.CreateUser(
                    userCode: _txtUserCode.Text.Trim(),
                    username: _txtUsername.Text.Trim(),
                    plainPassword: _txtInitialPassword.Text,
                    fullName: _txtFullName.Text.Trim(),
                    role: selectedRole,
                    phoneNumber: _txtPhoneNumber.Text.Trim(),
                    email: _txtEmail.Text.Trim(),
                    address: _txtAddress.Text.Trim());

                MessageBox.Show("Tạo tài khoản mới (đã băm mật khẩu PBKDF2-SHA256) thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _authUserService.UpdateUser(
                    userId: _selectedUserId.Value,
                    fullName: _txtFullName.Text.Trim(),
                    role: selectedRole,
                    phoneNumber: _txtPhoneNumber.Text.Trim(),
                    email: _txtEmail.Text.Trim(),
                    address: _txtAddress.Text.Trim());

                MessageBox.Show("Cập nhật tài khoản & vai trò RBAC thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadUserGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ToggleLockUser()
    {
        if (!_selectedUserId.HasValue)
        {
            return;
        }

        string actionText = _selectedIsActive ? "khóa" : "mở khóa";
        DialogResult confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn {actionText} tài khoản '{_txtUsername.Text.Trim()}'?",
            "Xác nhận quản trị RBAC",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            if (_selectedIsActive)
            {
                _authUserService.LockUser(_selectedUserId.Value);
                MessageBox.Show("Đã khóa tài khoản thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _authUserService.UnlockUser(_selectedUserId.Value);
                MessageBox.Show("Đã mở khóa tài khoản thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadUserGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExecuteResetPassword()
    {
        if (!_selectedUserId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool ok = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtResetPassword, "Mật khẩu mới");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtConfirmResetPassword, "Xác nhận mật khẩu");

        if (ok && _txtResetPassword.Text.Length < 6)
        {
            _errorProvider.SetError(_txtResetPassword, "Mật khẩu mới phải có tối thiểu 6 ký tự.");
            ok = false;
        }

        if (ok && !string.Equals(_txtResetPassword.Text, _txtConfirmResetPassword.Text, StringComparison.Ordinal))
        {
            _errorProvider.SetError(_txtConfirmResetPassword, "Mật khẩu xác nhận không khớp.");
            ok = false;
        }

        if (!ok)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Đặt lại mật khẩu băm PBKDF2 cho tài khoản '{_txtUsername.Text.Trim()}'?",
            "Xác nhận đặt lại mật khẩu",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _authUserService.ResetUserPassword(_selectedUserId.Value, _txtResetPassword.Text);
            _txtResetPassword.Clear();
            _txtConfirmResetPassword.Clear();
            MessageBox.Show("Đặt lại mật khẩu thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string FormatRoleLabel(UserRole role)
    {
        return role switch
        {
            UserRole.Admin => "Admin (Chủ nhà thuốc)",
            UserRole.WarehouseManager => "WarehouseManager (DS Kho)",
            UserRole.Pharmacist => "Pharmacist (DS Bán hàng)",
            _ => role.ToString()
        };
    }
}
