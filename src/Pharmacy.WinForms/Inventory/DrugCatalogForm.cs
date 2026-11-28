using System.ComponentModel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;
using Pharmacy.WinForms.Shell;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Danh mục Thuốc &amp; Nhóm thuốc (UC01) — Lọc đa tiêu chí &amp; Validation 2 lớp.
/// </summary>
public sealed class DrugCatalogForm : Form, ISearchableModule
{
    private sealed record GroupOption(int Id, string Name);

    private sealed record DrugGridRow(
        int DrugId,
        string DrugCode,
        string DrugName,
        int DrugGroupId,
        string GroupName,
        string ActiveIngredient,
        string Unit,
        decimal ListPrice,
        int TotalAvailableStock,
        int MinimumStockLevel,
        bool IsPrescriptionOnly,
        string DrugType,
        bool IsActive,
        string StatusText);

    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtSearch = null!;
    private ComboBox _cboFilterGroup = null!;
    private ComboBox _cboFilterRx = null!;
    private CheckBox _chkOnlyBelowMin = null!;
    private CheckBox _chkIncludeInactive = null!;
    private Button _btnSearch = null!;
    private Button _btnResetFilter = null!;
    private DataGridView _dgvDrugs = null!;

    private TextBox _txtDrugCode = null!;
    private TextBox _txtDrugName = null!;
    private ComboBox _cboDrugGroup = null!;
    private Button _btnAddGroup = null!;
    private TextBox _txtActiveIngredient = null!;
    private TextBox _txtUnit = null!;
    private TextBox _txtListPrice = null!;
    private NumericUpDown _nudMinStock = null!;
    private CheckBox _chkIsRx = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleActive = null!;

    private int? _selectedDrugId;
    private bool _selectedIsActive = true;
    private Dictionary<int, string> _groupNames = new();

    public DrugCatalogForm(CatalogService catalogService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(userContext);

        _catalogService = catalogService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadGroupsAndDrugs();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Danh mục Thuốc & Nhóm thuốc";
        MinimumSize = new Size(1020, 620);

        var filterPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterPanel);

        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _txtSearch = new TextBox { Width = 210, PlaceholderText = "Tìm mã, tên thuốc, hoạt chất..." };
        _cboFilterGroup = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterRx = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterRx.Items.AddRange(["Tất cả phân loại", "Thuốc kê đơn (Rx)", "Không kê đơn (OTC)"]);
        _cboFilterRx.SelectedIndex = 0;

        _chkOnlyBelowMin = new CheckBox { Text = "Tồn ≤ định mức", AutoSize = true, Margin = new Padding(6, 6, 6, 0) };
        _chkIncludeInactive = new CheckBox { Text = "Hiện đã khóa", AutoSize = true, Margin = new Padding(6, 6, 6, 0) };

        _btnSearch = new Button { Text = "Tìm kiếm", Width = 96 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadDrugGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 84 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) => ResetFilters();

        filterFlow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        filterFlow.Controls.Add(_txtSearch);
        filterFlow.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        filterFlow.Controls.Add(_cboFilterGroup);
        filterFlow.Controls.Add(_cboFilterRx);
        filterFlow.Controls.Add(_chkOnlyBelowMin);
        filterFlow.Controls.Add(_chkIncludeInactive);
        filterFlow.Controls.Add(_btnSearch);
        filterFlow.Controls.Add(_btnResetFilter);
        filterPanel.Controls.Add(filterFlow);

        var mainSplit = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 10, 0, 0)
        };

        var detailCard = new Panel
        {
            Dock = DockStyle.Right,
            Width = 375,
            Padding = new Padding(14)
        };
        UITheme.StyleCardPanel(detailCard);
        BuildDetailEditor(detailCard);

        var gridCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(gridCard);

        _dgvDrugs = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvDrugs);
        ConfigureColumns();
        _dgvDrugs.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _dgvDrugs.CellFormatting += OnGridCellFormatting;
        gridCard.Controls.Add(_dgvDrugs);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 10 };
        mainSplit.Controls.Add(gridCard);
        mainSplit.Controls.Add(spacer);
        mainSplit.Controls.Add(detailCard);

        Controls.Add(mainSplit);
        Controls.Add(filterPanel);
    }

    private void BuildDetailEditor(Panel container)
    {
        var lblTitle = new Label
        {
            Text = "THÔNG TIN THUỐC CHI TIẾT",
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

        _txtDrugCode = new TextBox { Dock = DockStyle.Fill };
        _txtDrugName = new TextBox { Dock = DockStyle.Fill };

        var groupRow = new Panel { Dock = DockStyle.Fill, Height = 28 };
        _cboDrugGroup = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _btnAddGroup = new Button { Text = "QL Nhóm", Dock = DockStyle.Right, Width = 78, Height = 26 };
        UITheme.StyleSecondaryButton(_btnAddGroup);
        _btnAddGroup.Click += (_, _) => OpenManageGroupsDialog();
        groupRow.Controls.Add(_cboDrugGroup);
        groupRow.Controls.Add(_btnAddGroup);

        _txtActiveIngredient = new TextBox { Dock = DockStyle.Fill };
        _txtUnit = new TextBox { Dock = DockStyle.Fill };
        _txtListPrice = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
        _nudMinStock = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100000, Value = 10 };
        _chkIsRx = new CheckBox { Text = "Thuốc bán theo đơn bác sĩ (Rx)", AutoSize = true };
        _lblStatus = new Label { Text = "Trạng thái: Thêm mới", AutoSize = true, ForeColor = UITheme.Primary, Font = UITheme.BoldFont };

        AddRow(table, 0, "Mã thuốc (*):", _txtDrugCode);
        AddRow(table, 1, "Tên thuốc (*):", _txtDrugName);
        AddRow(table, 2, "Nhóm thuốc (*):", groupRow);
        AddRow(table, 3, "Hoạt chất (*):", _txtActiveIngredient);
        AddRow(table, 4, "Đơn vị tính (*):", _txtUnit);
        AddRow(table, 5, "Giá bán (*):", _txtListPrice);
        AddRow(table, 6, "Định mức tối thiểu:", _nudMinStock);
        AddRow(table, 7, "Phân loại:", _chkIsRx);
        AddRow(table, 8, "Trạng thái:", _lblStatus);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 84,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _btnNew = new Button { Text = "Nhập mới", Width = 105 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => ClearEditor();

        _btnSave = new Button { Text = "Lưu thuốc", Width = 115 };
        UITheme.StylePrimaryButton(_btnSave);
        _btnSave.Click += (_, _) => SaveDrug();

        _btnToggleActive = new Button { Text = "Ngừng kinh doanh", Width = 145, Enabled = false };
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
        input.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }

    private void ConfigureColumns()
    {
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DrugId), Visible = false });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 140 });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.GroupName), HeaderText = "Nhóm thuốc", FillWeight = 100 });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.ActiveIngredient), HeaderText = "Hoạt chất", FillWeight = 110 });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.Unit), HeaderText = "ĐVT", FillWeight = 55 });

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.ListPrice), HeaderText = "Giá niêm yết", FillWeight = 85 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvDrugs.Columns.Add(colPrice);

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.TotalAvailableStock), HeaderText = "Tồn khả dụng", FillWeight = 75 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvDrugs.Columns.Add(colStock);

        var colMin = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.MinimumStockLevel), HeaderText = "Định mức", FillWeight = 65 };
        UIFormatHelper.ConfigureIntegerColumn(colMin);
        _dgvDrugs.Columns.Add(colMin);

        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DrugType), HeaderText = "Loại", FillWeight = 55 });
        _dgvDrugs.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 80 });
        UITheme.EnableStatusBadgeColumn(_dgvDrugs, nameof(DrugGridRow.DrugType), nameof(DrugGridRow.StatusText));
    }

    public void ApplySearchKeyword(string keyword)
    {
        _txtSearch.Text = keyword ?? string.Empty;
        LoadDrugGrid();
    }

    private void ApplyRolePermissions()
    {
        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _btnSave.Enabled = canWrite;
        _btnAddGroup.Enabled = canWrite;
        _btnToggleActive.Enabled = canWrite && _selectedDrugId.HasValue;
    }

    private void LoadGroupsAndDrugs()
    {
        try
        {
            IReadOnlyList<DrugCategory> groups = _catalogService.GetAllGroups(includeInactive: false);
            _groupNames = groups.ToDictionary(g => g.Id, g => g.GroupName);

            var filterOptions = new List<GroupOption> { new(0, "(Tất cả nhóm)") };
            filterOptions.AddRange(groups.Select(g => new GroupOption(g.Id, g.GroupName)));

            _cboFilterGroup.DisplayMember = nameof(GroupOption.Name);
            _cboFilterGroup.ValueMember = nameof(GroupOption.Id);
            _cboFilterGroup.DataSource = filterOptions;

            var editOptions = groups.Select(g => new GroupOption(g.Id, g.GroupName)).ToList();
            _cboDrugGroup.DisplayMember = nameof(GroupOption.Name);
            _cboDrugGroup.ValueMember = nameof(GroupOption.Id);
            _cboDrugGroup.DataSource = editOptions;

            LoadDrugGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp danh mục thuốc", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadDrugGrid()
    {
        try
        {
            int? selectedGroupId = _cboFilterGroup.SelectedValue is int gid && gid > 0 ? gid : null;
            bool? isRx = _cboFilterRx.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            IReadOnlyList<DrugSummaryDto> drugs = _catalogService.SearchDrugs(
                keyword: _txtSearch.Text,
                drugGroupId: selectedGroupId,
                isPrescriptionOnly: isRx,
                onlyBelowMinimum: _chkOnlyBelowMin.Checked,
                includeInactive: _chkIncludeInactive.Checked);

            var rows = drugs.Select(d => new DrugGridRow(
                DrugId: d.DrugId,
                DrugCode: d.DrugCode,
                DrugName: d.DrugName,
                DrugGroupId: d.DrugGroupId,
                GroupName: _groupNames.TryGetValue(d.DrugGroupId, out string? gName) ? gName : $"#{d.DrugGroupId}",
                ActiveIngredient: d.ActiveIngredient,
                Unit: d.Unit,
                ListPrice: d.ListPrice,
                TotalAvailableStock: d.TotalAvailableStock,
                MinimumStockLevel: d.MinimumStockLevel,
                IsPrescriptionOnly: d.IsPrescriptionOnly,
                DrugType: d.IsPrescriptionOnly ? "Rx" : "OTC",
                IsActive: d.IsActive,
                StatusText: d.IsActive ? "Đang bán" : "Ngừng KD")).ToList();

            _dgvDrugs.DataSource = new BindingList<DrugGridRow>(rows);
            ClearEditor();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tìm kiếm thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResetFilters()
    {
        _txtSearch.Text = string.Empty;
        if (_cboFilterGroup.Items.Count > 0)
        {
            _cboFilterGroup.SelectedIndex = 0;
        }

        _cboFilterRx.SelectedIndex = 0;
        _chkOnlyBelowMin.Checked = false;
        _chkIncludeInactive.Checked = false;
        LoadDrugGrid();
    }

    private void OnGridSelectionChanged()
    {
        if (_dgvDrugs.CurrentRow?.DataBoundItem is not DrugGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedDrugId = row.DrugId;
        _selectedIsActive = row.IsActive;

        _txtDrugCode.Text = row.DrugCode;
        _txtDrugCode.ReadOnly = true;
        _txtDrugName.Text = row.DrugName;
        _cboDrugGroup.SelectedValue = row.DrugGroupId;
        _txtActiveIngredient.Text = row.ActiveIngredient;
        _txtUnit.Text = row.Unit;
        _txtListPrice.Text = UIFormatHelper.FormatCurrencyPlain(row.ListPrice);
        _nudMinStock.Value = Math.Clamp(row.MinimumStockLevel, (int)_nudMinStock.Minimum, (int)_nudMinStock.Maximum);
        _chkIsRx.Checked = row.IsPrescriptionOnly;
        _lblStatus.Text = row.IsActive ? "Trạng thái: Đang kinh doanh" : "Trạng thái: Ngừng kinh doanh (Khóa mềm)";
        _lblStatus.ForeColor = row.IsActive ? UITheme.Success : UITheme.Danger;
        _btnToggleActive.Text = row.IsActive ? "Ngừng kinh doanh" : "Kích hoạt lại";
        ApplyRolePermissions();
    }

    private void OnGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvDrugs.Rows.Count)
        {
            return;
        }

        if (_dgvDrugs.Rows[e.RowIndex].DataBoundItem is not DrugGridRow row || e.CellStyle is null)
        {
            return;
        }

        if (!row.IsActive)
        {
            e.CellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.TotalAvailableStock <= row.MinimumStockLevel)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void ClearEditor()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedDrugId = null;
        _selectedIsActive = true;
        _txtDrugCode.Text = string.Empty;
        _txtDrugCode.ReadOnly = false;
        _txtDrugName.Text = string.Empty;
        if (_cboDrugGroup.Items.Count > 0)
        {
            _cboDrugGroup.SelectedIndex = 0;
        }

        _txtActiveIngredient.Text = string.Empty;
        _txtUnit.Text = string.Empty;
        _txtListPrice.Text = string.Empty;
        _nudMinStock.Value = 10;
        _chkIsRx.Checked = false;
        _lblStatus.Text = "Trạng thái: Thêm mới";
        _lblStatus.ForeColor = UITheme.Primary;
        _btnToggleActive.Text = "Ngừng kinh doanh";
        ApplyRolePermissions();
    }

    private void SaveDrug()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDrugCode, "Mã thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDrugName, "Tên thuốc")
            & FormValidationHelper.RequireComboSelected(_errorProvider, _cboDrugGroup, "nhóm thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtActiveIngredient, "Hoạt chất")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtUnit, "Đơn vị tính")
            & FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtListPrice, "Giá bán niêm yết", out decimal listPrice)
            & FormValidationHelper.RequireNonNegativeInt(_errorProvider, _nudMinStock, "Định mức tối thiểu", out int minStockLevel);

        if (!valid || _cboDrugGroup.SelectedValue is not int drugGroupId)
        {
            return;
        }

        try
        {
            if (_selectedDrugId is null)
            {
                var drug = new Drug(
                    drugCode: _txtDrugCode.Text,
                    drugName: _txtDrugName.Text,
                    drugGroupId: drugGroupId,
                    activeIngredient: _txtActiveIngredient.Text,
                    unit: _txtUnit.Text,
                    listPrice: listPrice,
                    minimumStockLevel: minStockLevel,
                    isPrescriptionOnly: _chkIsRx.Checked);

                _catalogService.CreateDrug(drug);
                MessageBox.Show("Thêm thuốc mới thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _catalogService.UpdateDrug(
                    drugId: _selectedDrugId.Value,
                    drugName: _txtDrugName.Text,
                    drugGroupId: drugGroupId,
                    activeIngredient: _txtActiveIngredient.Text,
                    unit: _txtUnit.Text,
                    listPrice: listPrice,
                    minimumStockLevel: minStockLevel,
                    isPrescriptionOnly: _chkIsRx.Checked);

                MessageBox.Show("Cập nhật thông tin thuốc thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadDrugGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Vi phạm quy tắc / dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ToggleActiveState()
    {
        if (_selectedDrugId is null)
        {
            return;
        }

        bool nextState = !_selectedIsActive;
        string actionName = nextState ? "kích hoạt lại" : "khóa mềm (ngừng kinh doanh)";
        DialogResult confirm = MessageBox.Show(
            $"Xác nhận {actionName} thuốc '{_txtDrugName.Text}'? Dữ liệu lô và hóa đơn lịch sử vẫn được bảo toàn.",
            "Xác nhận",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _catalogService.SetDrugActiveState(_selectedDrugId.Value, nextState);
            LoadDrugGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể đổi trạng thái", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenManageGroupsDialog()
    {
        using var dialog = new Form
        {
            Text = "Quản lý Nhóm thuốc (Thêm / Sửa / Khóa mềm)",
            Size = new Size(760, 440),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false
        };
        UITheme.ApplyFormStyle(dialog);

        var err = new ErrorProvider { ContainerControl = dialog };
        int? selectedGroupId = null;
        bool selectedIsActive = true;
        bool changed = false;

        var dgvGroups = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(dgvGroups);
        dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugCategory.Id), Visible = false });
        dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugCategory.GroupCode), HeaderText = "Mã nhóm", FillWeight = 70 });
        dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugCategory.GroupName), HeaderText = "Tên nhóm thuốc", FillWeight = 140 });
        dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugCategory.Description), HeaderText = "Mô tả", FillWeight = 160 });
        dgvGroups.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = nameof(DrugCategory.IsActive), HeaderText = "Hoạt động", FillWeight = 62 });

        var editorPanel = new Panel { Dock = DockStyle.Right, Width = 290, Padding = new Padding(12) };
        UITheme.StyleCardPanel(editorPanel);

        var txtGroupCode = new TextBox { Left = 14, Top = 36, Width = 258 };
        var txtGroupName = new TextBox { Left = 14, Top = 90, Width = 258 };
        var txtDescription = new TextBox { Left = 14, Top = 144, Width = 258, Height = 58, Multiline = true };
        var lblState = new Label { Left = 14, Top = 212, Width = 258, Font = UITheme.BoldFont, ForeColor = UITheme.Primary, Text = "Chế độ: Thêm nhóm mới" };

        var btnNew = new Button { Text = "Nhập mới", Left = 14, Top = 246, Width = 80 };
        var btnSave = new Button { Text = "Lưu nhóm", Left = 100, Top = 246, Width = 86 };
        var btnToggle = new Button { Text = "Khóa", Left = 192, Top = 246, Width = 80, Enabled = false };
        var btnClose = new Button { Text = "Đóng", Left = 192, Top = 342, Width = 80 };

        UITheme.StyleSecondaryButton(btnNew);
        UITheme.StylePrimaryButton(btnSave);
        UITheme.StyleDangerButton(btnToggle);
        UITheme.StyleSecondaryButton(btnClose);

        editorPanel.Controls.AddRange(new Control[]
        {
            new Label { Text = "Mã nhóm (*):", Left = 14, Top = 16, AutoSize = true },
            txtGroupCode,
            new Label { Text = "Tên nhóm (*):", Left = 14, Top = 70, AutoSize = true },
            txtGroupName,
            new Label { Text = "Mô tả:", Left = 14, Top = 124, AutoSize = true },
            txtDescription,
            lblState,
            btnNew,
            btnSave,
            btnToggle,
            btnClose
        });

        void ClearGroupEditor()
        {
            err.Clear();
            selectedGroupId = null;
            selectedIsActive = true;
            txtGroupCode.Text = string.Empty;
            txtGroupCode.ReadOnly = false;
            txtGroupName.Text = string.Empty;
            txtDescription.Text = string.Empty;
            lblState.Text = "Chế độ: Thêm nhóm mới";
            lblState.ForeColor = UITheme.Primary;
            btnToggle.Text = "Khóa";
            btnToggle.Enabled = false;
        }

        void ReloadGroups()
        {
            IReadOnlyList<DrugCategory> all = _catalogService.GetAllGroups(includeInactive: true);
            dgvGroups.DataSource = new BindingList<DrugCategory>(all.ToList());
            dgvGroups.ClearSelection();
            ClearGroupEditor();
        }

        dgvGroups.SelectionChanged += (_, _) =>
        {
            if (dgvGroups.CurrentRow?.DataBoundItem is not DrugCategory g)
            {
                return;
            }

            err.Clear();
            selectedGroupId = g.Id;
            selectedIsActive = g.IsActive;
            txtGroupCode.Text = g.GroupCode;
            txtGroupCode.ReadOnly = true;
            txtGroupName.Text = g.GroupName;
            txtDescription.Text = g.Description ?? string.Empty;
            lblState.Text = g.IsActive ? $"Đang sửa: {g.GroupCode} (Hoạt động)" : $"Đang sửa: {g.GroupCode} (Đã khóa)";
            lblState.ForeColor = g.IsActive ? UITheme.Success : UITheme.Danger;
            btnToggle.Text = g.IsActive ? "Khóa" : "Mở khóa";
            btnToggle.Enabled = true;
        };

        btnNew.Click += (_, _) => ClearGroupEditor();
        btnClose.Click += (_, _) => dialog.Close();

        btnSave.Click += (_, _) =>
        {
            err.Clear();
            bool valid = FormValidationHelper.RequireNotEmpty(err, txtGroupName, "Tên nhóm");
            if (selectedGroupId is null)
            {
                valid &= FormValidationHelper.RequireNotEmpty(err, txtGroupCode, "Mã nhóm");
            }

            if (!valid)
            {
                return;
            }

            try
            {
                if (selectedGroupId is null)
                {
                    var group = new DrugCategory(txtGroupCode.Text, txtGroupName.Text, txtDescription.Text);
                    _catalogService.CreateGroup(group);
                    MessageBox.Show("Thêm nhóm thuốc mới thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    _catalogService.UpdateGroup(selectedGroupId.Value, txtGroupName.Text, txtDescription.Text);
                    MessageBox.Show("Cập nhật nhóm thuốc thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                changed = true;
                ReloadGroups();
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Lỗi lưu nhóm thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        btnToggle.Click += (_, _) =>
        {
            if (selectedGroupId is null)
            {
                return;
            }

            bool nextState = !selectedIsActive;
            try
            {
                _catalogService.SetGroupActiveState(selectedGroupId.Value, nextState);
                changed = true;
                ReloadGroups();
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Lỗi đổi trạng thái nhóm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        gridHost.Controls.Add(dgvGroups);

        dialog.Controls.Add(gridHost);
        dialog.Controls.Add(editorPanel);
        ReloadGroups();
        dialog.ShowDialog(this);

        if (changed)
        {
            LoadGroupsAndDrugs();
        }
    }
}
