using System.ComponentModel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Danh mục Nhà cung cấp &amp; Theo dõi Công nợ (UC01) — Validation 2 lớp.
/// </summary>
public sealed class SupplierCatalogForm : Form
{
    private sealed record SupplierGridRow(
        int Id,
        string SupplierCode,
        string SupplierName,
        string TaxCode,
        string PhoneNumber,
        string Email,
        string Address,
        decimal CurrentDebt,
        bool IsActive,
        string StatusText);

    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtSearch = null!;
    private CheckBox _chkIncludeInactive = null!;
    private Button _btnSearch = null!;
    private Button _btnResetFilter = null!;
    private DataGridView _dgvSuppliers = null!;

    private TextBox _txtSupplierCode = null!;
    private TextBox _txtSupplierName = null!;
    private TextBox _txtTaxCode = null!;
    private TextBox _txtPhoneNumber = null!;
    private TextBox _txtEmail = null!;
    private TextBox _txtAddress = null!;
    private TextBox _txtCurrentDebt = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleActive = null!;

    private int? _selectedSupplierId;
    private bool _selectedIsActive = true;

    public SupplierCatalogForm(CatalogService catalogService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(userContext);

        _catalogService = catalogService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadSupplierGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Danh mục Nhà cung cấp & Công nợ";
        MinimumSize = new Size(980, 580);

        var filterPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterPanel);

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _txtSearch = new TextBox { Width = 260, PlaceholderText = "Tìm mã NCC, tên NCC, SĐT..." };
        _chkIncludeInactive = new CheckBox { Text = "Hiện NCC đã khóa", AutoSize = true, Margin = new Padding(8, 6, 8, 0) };

        _btnSearch = new Button { Text = "Tìm kiếm", Width = 96 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadSupplierGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 84 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) =>
        {
            _txtSearch.Text = string.Empty;
            _chkIncludeInactive.Checked = false;
            LoadSupplierGrid();
        };

        flow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_txtSearch);
        flow.Controls.Add(_chkIncludeInactive);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnResetFilter);
        filterPanel.Controls.Add(flow);

        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        var detailCard = new Panel { Dock = DockStyle.Right, Width = 370, Padding = new Padding(14) };
        UITheme.StyleCardPanel(detailCard);
        BuildDetailEditor(detailCard);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        UITheme.StyleCardPanel(gridCard);

        _dgvSuppliers = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvSuppliers);
        ConfigureColumns();
        _dgvSuppliers.SelectionChanged += (_, _) => OnGridSelectionChanged();
        gridCard.Controls.Add(_dgvSuppliers);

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
            Text = "THÔNG TIN NHÀ CUNG CẤP",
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
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtSupplierCode = new TextBox { Dock = DockStyle.Fill };
        _txtSupplierName = new TextBox { Dock = DockStyle.Fill };
        _txtTaxCode = new TextBox { Dock = DockStyle.Fill };
        _txtPhoneNumber = new TextBox { Dock = DockStyle.Fill };
        _txtEmail = new TextBox { Dock = DockStyle.Fill };
        _txtAddress = new TextBox { Dock = DockStyle.Fill };
        _txtCurrentDebt = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = UITheme.MonoBoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = HorizontalAlignment.Right,
            Text = "0 VNĐ",
            BackColor = UITheme.SurfaceLow
        };
        _lblStatus = new Label { Text = "Trạng thái: Thêm mới", AutoSize = true, ForeColor = UITheme.Primary, Font = UITheme.BoldFont };

        AddRow(table, 0, "Mã NCC (*):", _txtSupplierCode);
        AddRow(table, 1, "Tên NCC (*):", _txtSupplierName);
        AddRow(table, 2, "Mã số thuế:", _txtTaxCode);
        AddRow(table, 3, "Số điện thoại:", _txtPhoneNumber);
        AddRow(table, 4, "Email:", _txtEmail);
        AddRow(table, 5, "Địa chỉ:", _txtAddress);
        AddRow(table, 6, "Công nợ hiện tại:", _txtCurrentDebt);
        AddRow(table, 7, "Trạng thái:", _lblStatus);

        var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 84, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
        _btnNew = new Button { Text = "Nhập mới", Width = 105 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => ClearEditor();

        _btnSave = new Button { Text = "Lưu NCC", Width = 115 };
        UITheme.StylePrimaryButton(_btnSave);
        _btnSave.Click += (_, _) => SaveSupplier();

        _btnToggleActive = new Button { Text = "Ngừng hợp tác", Width = 140, Enabled = false };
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
        var lbl = new Label { Text = labelText, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 6) };
        input.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }

    private void ConfigureColumns()
    {
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.Id), Visible = false });
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.SupplierCode), HeaderText = "Mã NCC", FillWeight = 75 });
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.SupplierName), HeaderText = "Tên nhà cung cấp", FillWeight = 150 });
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.TaxCode), HeaderText = "MST", FillWeight = 85 });
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.PhoneNumber), HeaderText = "SĐT", FillWeight = 90 });
        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.Email), HeaderText = "Email", FillWeight = 110 });

        var colDebt = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.CurrentDebt), HeaderText = "Công nợ (VNĐ)", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colDebt);
        _dgvSuppliers.Columns.Add(colDebt);

        _dgvSuppliers.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SupplierGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 85 });
        UITheme.EnableStatusBadgeColumn(_dgvSuppliers, nameof(SupplierGridRow.StatusText));
    }

    private void ApplyRolePermissions()
    {
        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _btnSave.Enabled = canWrite;
        _btnToggleActive.Enabled = canWrite && _selectedSupplierId.HasValue;
    }

    private void LoadSupplierGrid()
    {
        try
        {
            IReadOnlyList<Supplier> suppliers = _catalogService.GetSuppliers(_txtSearch.Text, _chkIncludeInactive.Checked);
            var rows = suppliers.Select(s => new SupplierGridRow(
                Id: s.Id,
                SupplierCode: s.SupplierCode,
                SupplierName: s.SupplierName,
                TaxCode: s.TaxCode ?? string.Empty,
                PhoneNumber: s.PhoneNumber ?? string.Empty,
                Email: s.Email ?? string.Empty,
                Address: s.Address ?? string.Empty,
                CurrentDebt: s.CurrentDebt,
                IsActive: s.IsActive,
                StatusText: s.IsActive ? "Hoạt động" : "Ngừng HT")).ToList();

            _dgvSuppliers.DataSource = new BindingList<SupplierGridRow>(rows);
            ClearEditor();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp nhà cung cấp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_dgvSuppliers.CurrentRow?.DataBoundItem is not SupplierGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedSupplierId = row.Id;
        _selectedIsActive = row.IsActive;

        _txtSupplierCode.Text = row.SupplierCode;
        _txtSupplierCode.ReadOnly = true;
        _txtSupplierName.Text = row.SupplierName;
        _txtTaxCode.Text = row.TaxCode;
        _txtPhoneNumber.Text = row.PhoneNumber;
        _txtEmail.Text = row.Email;
        _txtAddress.Text = row.Address;
        _txtCurrentDebt.Text = UIFormatHelper.FormatCurrency(row.CurrentDebt);
        _lblStatus.Text = row.IsActive ? "Trạng thái: Đang hợp tác" : "Trạng thái: Ngừng hợp tác";
        _lblStatus.ForeColor = row.IsActive ? UITheme.Success : UITheme.Danger;
        _btnToggleActive.Text = row.IsActive ? "Ngừng hợp tác" : "Kích hoạt lại";
        ApplyRolePermissions();
    }

    private void ClearEditor()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedSupplierId = null;
        _selectedIsActive = true;

        _txtSupplierCode.Text = string.Empty;
        _txtSupplierCode.ReadOnly = false;
        _txtSupplierName.Text = string.Empty;
        _txtTaxCode.Text = string.Empty;
        _txtPhoneNumber.Text = string.Empty;
        _txtEmail.Text = string.Empty;
        _txtAddress.Text = string.Empty;
        _txtCurrentDebt.Text = UIFormatHelper.FormatCurrency(0m);
        _lblStatus.Text = "Trạng thái: Thêm mới";
        _lblStatus.ForeColor = UITheme.Primary;
        _btnToggleActive.Text = "Ngừng hợp tác";
        ApplyRolePermissions();
    }

    private void SaveSupplier()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtSupplierCode, "Mã nhà cung cấp")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtSupplierName, "Tên nhà cung cấp")
            & FormValidationHelper.ValidateOptionalPhone(_errorProvider, _txtPhoneNumber)
            & FormValidationHelper.ValidateOptionalEmail(_errorProvider, _txtEmail);

        if (!valid)
        {
            return;
        }

        try
        {
            if (_selectedSupplierId is null)
            {
                var supplier = new Supplier(
                    supplierCode: _txtSupplierCode.Text,
                    supplierName: _txtSupplierName.Text,
                    taxCode: _txtTaxCode.Text,
                    phoneNumber: _txtPhoneNumber.Text,
                    email: _txtEmail.Text,
                    address: _txtAddress.Text);

                _catalogService.CreateSupplier(supplier);
                MessageBox.Show("Thêm nhà cung cấp thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _catalogService.UpdateSupplier(
                    supplierId: _selectedSupplierId.Value,
                    supplierName: _txtSupplierName.Text,
                    taxCode: _txtTaxCode.Text,
                    phoneNumber: _txtPhoneNumber.Text,
                    email: _txtEmail.Text,
                    address: _txtAddress.Text);

                MessageBox.Show("Cập nhật nhà cung cấp thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadSupplierGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Vi phạm quy tắc / dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ToggleActiveState()
    {
        if (_selectedSupplierId is null)
        {
            return;
        }

        bool nextState = !_selectedIsActive;
        string actionName = nextState ? "kích hoạt lại" : "ngừng hợp tác";
        if (MessageBox.Show($"Xác nhận {actionName} nhà cung cấp '{_txtSupplierName.Text}'?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _catalogService.SetSupplierActiveState(_selectedSupplierId.Value, nextState);
            LoadSupplierGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể đổi trạng thái", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
