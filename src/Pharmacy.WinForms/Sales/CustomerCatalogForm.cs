using System.ComponentModel;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Danh mục Khách hàng &amp; Theo dõi Dị ứng / Điểm tích lũy (UC06, BR07, BR10).
/// Đồng bộ 100% UITheme, UIFormatHelper và Validation 2 lớp (ErrorProvider + Domain/Service), 0 SQL trong Form.
/// </summary>
public sealed class CustomerCatalogForm : Form
{
    private sealed record TierFilterOption(int? Value, string Label);

    private sealed record CustomerGridRow(
        int Id,
        string CustomerCode,
        string FullName,
        string PhoneNumber,
        string Email,
        string Address,
        DateTime? DateOfBirth,
        CustomerTier MemberTierValue,
        string MemberTier,
        int LoyaltyPoints,
        string AllergyHistory,
        bool IsActive,
        string StatusText);

    private readonly CustomerService _customerService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtSearch = null!;
    private ComboBox _cboFilterTier = null!;
    private CheckBox _chkIncludeInactive = null!;
    private Button _btnSearch = null!;
    private Button _btnResetFilter = null!;
    private Label _lblSummary = null!;
    private DataGridView _dgvCustomers = null!;

    private TextBox _txtCustomerCode = null!;
    private TextBox _txtFullName = null!;
    private TextBox _txtPhoneNumber = null!;
    private TextBox _txtEmail = null!;
    private DateTimePicker _dtpDateOfBirth = null!;
    private TextBox _txtAddress = null!;
    private TextBox _txtAllergyHistory = null!;
    private TextBox _txtLoyaltyPoints = null!;
    private TextBox _txtMemberTier = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleActive = null!;

    private int? _selectedCustomerId;
    private bool _selectedIsActive = true;
    private bool _suppressSelectionChanged;

    public CustomerCatalogForm(CustomerService customerService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(customerService);
        ArgumentNullException.ThrowIfNull(userContext);

        _customerService = customerService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadCustomerGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Danh mục Khách hàng, Dị ứng (BR07) & Điểm tích lũy (BR10)";
        MinimumSize = new Size(1020, 600);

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

        _txtSearch = new TextBox { Width = 240, PlaceholderText = "Tìm mã KH, họ tên, SĐT, dị ứng..." };
        _txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadCustomerGrid();
            }
        };

        _cboFilterTier = new ComboBox
        {
            Width = 148,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TierFilterOption.Label),
            ValueMember = nameof(TierFilterOption.Value),
            DataSource = new List<TierFilterOption>
            {
                new(null, "Tất cả hạng"),
                new((int)CustomerTier.Standard, "Standard (< 100đ)"),
                new((int)CustomerTier.Silver, "Silver (100–499đ)"),
                new((int)CustomerTier.Gold, "Gold (500–999đ)"),
                new((int)CustomerTier.VIP, "VIP (≥ 1.000đ)")
            }
        };

        _chkIncludeInactive = new CheckBox
        {
            Text = "Hiện KH đã khóa",
            AutoSize = true,
            Margin = new Padding(8, 7, 8, 0)
        };

        _btnSearch = new Button { Text = "Tìm kiếm", Width = 96 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadCustomerGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 84 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) =>
        {
            _txtSearch.Text = string.Empty;
            _cboFilterTier.SelectedIndex = 0;
            _chkIncludeInactive.Checked = false;
            LoadCustomerGrid();
        };

        flow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_txtSearch);
        flow.Controls.Add(new Label { Text = "Hạng TV:", AutoSize = true, Margin = new Padding(10, 7, 4, 0) });
        flow.Controls.Add(_cboFilterTier);
        flow.Controls.Add(_chkIncludeInactive);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnResetFilter);
        filterPanel.Controls.Add(flow);

        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        var detailCard = new Panel
        {
            Dock = DockStyle.Right,
            Width = 396,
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
            Text = "Tổng số khách hàng: 0"
        };

        _dgvCustomers = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvCustomers);
        ConfigureColumns();
        _dgvCustomers.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _dgvCustomers.RowPrePaint += OnGridRowPrePaint;

        gridCard.Controls.Add(_dgvCustomers);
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
            Text = "THÔNG TIN KHÁCH HÀNG",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 30
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 10)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtCustomerCode = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: KH013" };
        _txtFullName = new TextBox { Dock = DockStyle.Fill };
        _txtPhoneNumber = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "8–15 chữ số" };
        _txtEmail = new TextBox { Dock = DockStyle.Fill };

        _dtpDateOfBirth = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            ShowCheckBox = true,
            Checked = false,
            Value = DateTime.Today.AddYears(-25)
        };

        _txtAddress = new TextBox { Dock = DockStyle.Fill };
        _txtAllergyHistory = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 56,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "VD: Penicillin, Aspirin (để trống nếu không)"
        };

        _txtLoyaltyPoints = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = UITheme.MonoBoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = HorizontalAlignment.Right,
            Text = "0",
            BackColor = UITheme.SurfaceLow
        };

        _txtMemberTier = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Text = CustomerTier.Standard.ToString(),
            BackColor = UITheme.Background
        };

        _lblStatus = new Label
        {
            Text = "Thêm mới khách hàng",
            AutoSize = true,
            ForeColor = UITheme.Primary,
            Font = UITheme.BoldFont
        };

        AddRow(table, 0, "Mã KH (*):", _txtCustomerCode);
        AddRow(table, 1, "Họ tên (*):", _txtFullName);
        AddRow(table, 2, "Số điện thoại:", _txtPhoneNumber);
        AddRow(table, 3, "Email:", _txtEmail);
        AddRow(table, 4, "Ngày sinh:", _dtpDateOfBirth);
        AddRow(table, 5, "Địa chỉ:", _txtAddress);
        AddRow(table, 6, "Tiền sử dị ứng:", _txtAllergyHistory);
        AddRow(table, 7, "Điểm tích lũy:", _txtLoyaltyPoints);
        AddRow(table, 8, "Hạng thành viên:", _txtMemberTier);
        AddRow(table, 9, "Trạng thái:", _lblStatus);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 86,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _btnNew = new Button { Text = "Nhập mới", Width = 104 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => ClearEditor();

        _btnSave = new Button { Text = "Lưu KH", Width = 110 };
        UITheme.StylePrimaryButton(_btnSave);
        _btnSave.Click += (_, _) => SaveCustomer();

        _btnToggleActive = new Button { Text = "Khóa KH", Width = 136, Enabled = false };
        UITheme.StyleDangerButton(_btnToggleActive);
        _btnToggleActive.Click += (_, _) => ToggleActiveState();

        btnPanel.Controls.Add(_btnNew);
        btnPanel.Controls.Add(_btnSave);
        btnPanel.Controls.Add(_btnToggleActive);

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
        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.Id), Visible = false });
        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.CustomerCode), HeaderText = "Mã KH", FillWeight = 68 });
        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.FullName), HeaderText = "Họ tên", FillWeight = 130 });
        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.PhoneNumber), HeaderText = "SĐT", FillWeight = 88 });

        var colBirth = new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.DateOfBirth), HeaderText = "Ngày sinh", FillWeight = 82 };
        UIFormatHelper.ConfigureDateColumn(colBirth);
        _dgvCustomers.Columns.Add(colBirth);

        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.MemberTier), HeaderText = "Hạng", FillWeight = 72 });

        var colPoints = new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.LoyaltyPoints), HeaderText = "Điểm", FillWeight = 65 };
        UIFormatHelper.ConfigureIntegerColumn(colPoints);
        _dgvCustomers.Columns.Add(colPoints);

        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.AllergyHistory), HeaderText = "Tiền sử dị ứng (BR07)", FillWeight = 135 });
        _dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(CustomerGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 78 });
        UITheme.EnableStatusBadgeColumn(_dgvCustomers, nameof(CustomerGridRow.MemberTier), nameof(CustomerGridRow.StatusText));
    }

    private void ApplyRolePermissions()
    {
        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.Pharmacist);
        _btnNew.Enabled = canWrite;
        _btnSave.Enabled = canWrite;
        _btnToggleActive.Enabled = canWrite && _selectedCustomerId.HasValue;
    }

    private void LoadCustomerGrid()
    {
        try
        {
            CustomerTier? filterTier = _cboFilterTier.SelectedItem is TierFilterOption { Value: int tierVal }
                ? (CustomerTier)tierVal
                : null;
            bool? isActiveFilter = _chkIncludeInactive.Checked ? null : true;

            IReadOnlyList<Customer> customers = _customerService.Search(
                keyword: _txtSearch.Text,
                memberTier: filterTier,
                isActive: isActiveFilter);

            var rows = customers.Select(c => new CustomerGridRow(
                Id: c.Id,
                CustomerCode: c.CustomerCode,
                FullName: c.FullName,
                PhoneNumber: c.PhoneNumber ?? string.Empty,
                Email: c.Email ?? string.Empty,
                Address: c.Address ?? string.Empty,
                DateOfBirth: c.DateOfBirth,
                MemberTierValue: c.MemberTier,
                MemberTier: c.MemberTier.ToString(),
                LoyaltyPoints: c.LoyaltyPoints,
                AllergyHistory: c.AllergyHistory ?? string.Empty,
                IsActive: c.IsActive,
                StatusText: c.IsActive ? "Hoạt động" : "Đã khóa")).ToList();

            int allergyCount = rows.Count(r => !string.IsNullOrWhiteSpace(r.AllergyHistory));
            _lblSummary.Text = $"Tổng: {UIFormatHelper.FormatNumber(rows.Count)} khách hàng | Có tiền sử dị ứng (BR07): {UIFormatHelper.FormatNumber(allergyCount)}";

            _suppressSelectionChanged = true;
            try
            {
                _dgvCustomers.DataSource = new BindingList<CustomerGridRow>(rows);
                _dgvCustomers.ClearSelection();
            }
            finally
            {
                _suppressSelectionChanged = false;
            }

            ClearEditor();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnGridRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvCustomers.Rows.Count)
        {
            return;
        }

        if (_dgvCustomers.Rows[e.RowIndex].DataBoundItem is not CustomerGridRow row)
        {
            return;
        }

        if (!row.IsActive)
        {
            _dgvCustomers.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.SurfaceLow;
            _dgvCustomers.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (!string.IsNullOrWhiteSpace(row.AllergyHistory))
        {
            _dgvCustomers.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_suppressSelectionChanged || _dgvCustomers.CurrentRow?.DataBoundItem is not CustomerGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedCustomerId = row.Id;
        _selectedIsActive = row.IsActive;

        _txtCustomerCode.Text = row.CustomerCode;
        _txtCustomerCode.ReadOnly = true;
        _txtCustomerCode.BackColor = UITheme.Background;

        _txtFullName.Text = row.FullName;
        _txtPhoneNumber.Text = row.PhoneNumber;
        _txtEmail.Text = row.Email;

        if (row.DateOfBirth.HasValue)
        {
            _dtpDateOfBirth.Value = row.DateOfBirth.Value;
            _dtpDateOfBirth.Checked = true;
        }
        else
        {
            _dtpDateOfBirth.Checked = false;
        }

        _txtAddress.Text = row.Address;
        _txtAllergyHistory.Text = row.AllergyHistory;
        _txtLoyaltyPoints.Text = UIFormatHelper.FormatNumber(row.LoyaltyPoints);
        _txtMemberTier.Text = row.MemberTier;

        _lblStatus.Text = $"Đang sửa: {row.CustomerCode} ({row.StatusText})";
        _lblStatus.ForeColor = row.IsActive ? UITheme.Primary : UITheme.Danger;

        _btnToggleActive.Text = row.IsActive ? "Khóa KH" : "Kích hoạt lại";
        ApplyRolePermissions();
    }

    private void ClearEditor()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedCustomerId = null;
        _selectedIsActive = true;

        _txtCustomerCode.Text = string.Empty;
        _txtCustomerCode.ReadOnly = false;
        _txtCustomerCode.BackColor = UITheme.Surface;

        _txtFullName.Text = string.Empty;
        _txtPhoneNumber.Text = string.Empty;
        _txtEmail.Text = string.Empty;
        _dtpDateOfBirth.Checked = false;
        _txtAddress.Text = string.Empty;
        _txtAllergyHistory.Text = string.Empty;
        _txtLoyaltyPoints.Text = "0";
        _txtMemberTier.Text = CustomerTier.Standard.ToString();

        _lblStatus.Text = "Thêm mới khách hàng";
        _lblStatus.ForeColor = UITheme.Primary;

        _btnToggleActive.Text = "Khóa KH";
        ApplyRolePermissions();
    }

    private bool ValidateLayer1()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool ok = true;
        if (!_selectedCustomerId.HasValue)
        {
            ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtCustomerCode, "Mã khách hàng");
        }

        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtFullName, "Họ tên khách hàng");
        ok &= FormValidationHelper.ValidateOptionalPhone(_errorProvider, _txtPhoneNumber);
        ok &= FormValidationHelper.ValidateOptionalEmail(_errorProvider, _txtEmail);

        if (_dtpDateOfBirth.Checked && _dtpDateOfBirth.Value.Date > DateTime.Today)
        {
            _errorProvider.SetError(_dtpDateOfBirth, "Ngày sinh không được lớn hơn ngày hiện tại.");
            ok = false;
        }

        return ok;
    }

    private void SaveCustomer()
    {
        if (!ValidateLayer1())
        {
            return;
        }

        DateTime? birthDate = _dtpDateOfBirth.Checked ? _dtpDateOfBirth.Value.Date : null;

        try
        {
            if (!_selectedCustomerId.HasValue)
            {
                _customerService.CreateCustomer(
                    customerCode: _txtCustomerCode.Text.Trim(),
                    fullName: _txtFullName.Text.Trim(),
                    phoneNumber: _txtPhoneNumber.Text.Trim(),
                    email: _txtEmail.Text.Trim(),
                    address: _txtAddress.Text.Trim(),
                    dateOfBirth: birthDate,
                    allergyHistory: _txtAllergyHistory.Text.Trim());

                MessageBox.Show("Thêm mới khách hàng thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _customerService.UpdateCustomer(
                    customerId: _selectedCustomerId.Value,
                    fullName: _txtFullName.Text.Trim(),
                    phoneNumber: _txtPhoneNumber.Text.Trim(),
                    email: _txtEmail.Text.Trim(),
                    address: _txtAddress.Text.Trim(),
                    dateOfBirth: birthDate,
                    allergyHistory: _txtAllergyHistory.Text.Trim());

                MessageBox.Show("Cập nhật thông tin khách hàng thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadCustomerGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ToggleActiveState()
    {
        if (!_selectedCustomerId.HasValue)
        {
            return;
        }

        bool nextState = !_selectedIsActive;
        string actionText = nextState ? "kích hoạt lại" : "khóa theo dõi";
        DialogResult confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn {actionText} khách hàng '{_txtFullName.Text.Trim()}' ({_txtCustomerCode.Text.Trim()})?",
            "Xác nhận",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _customerService.SetCustomerActive(_selectedCustomerId.Value, nextState);
            MessageBox.Show(
                nextState ? "Đã kích hoạt lại khách hàng." : "Đã khóa trạng thái hoạt động khách hàng.",
                "Thông báo",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            LoadCustomerGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
