using System.ComponentModel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Danh mục Thuốc &amp; Nhóm thuốc (UC01) — Lọc đa tiêu chí &amp; Validation 2 lớp.
/// </summary>
public sealed class frm_dm_Thuoc : Form
{
    private sealed record GroupOption(int Id, string Name);

    private sealed record DrugGridRow(
        int ThuocId,
        string MaThuoc,
        string TenThuoc,
        int NhomThuocId,
        string TenNhom,
        string HoatChat,
        string DonViTinh,
        decimal GiaBanNiemYet,
        int TongTonKhaDung,
        int DinhMucTonToiThieu,
        bool IsPrescriptionOnly,
        string LoaiThuoc,
        bool IsActive,
        string TrangThai);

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
    private DataGridView _dgvThuoc = null!;

    private TextBox _txtMaThuoc = null!;
    private TextBox _txtTenThuoc = null!;
    private ComboBox _cboNhomThuoc = null!;
    private Button _btnAddGroup = null!;
    private TextBox _txtHoatChat = null!;
    private TextBox _txtDonViTinh = null!;
    private TextBox _txtGiaBan = null!;
    private NumericUpDown _nudDinhMuc = null!;
    private CheckBox _chkIsRx = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleActive = null!;

    private int? _selectedThuocId;
    private bool _selectedIsActive = true;
    private Dictionary<int, string> _groupNames = new();

    public frm_dm_Thuoc(CatalogService catalogService, ICurrentUserContext userContext)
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
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterPanel);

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

        _dgvThuoc = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvThuoc);
        ConfigureColumns();
        _dgvThuoc.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _dgvThuoc.CellFormatting += OnGridCellFormatting;
        gridCard.Controls.Add(_dgvThuoc);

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

        _txtMaThuoc = new TextBox { Dock = DockStyle.Fill };
        _txtTenThuoc = new TextBox { Dock = DockStyle.Fill };

        var groupRow = new Panel { Dock = DockStyle.Fill, Height = 28 };
        _cboNhomThuoc = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _btnAddGroup = new Button { Text = "+ Nhóm", Dock = DockStyle.Right, Width = 68, Height = 26 };
        UITheme.StyleSecondaryButton(_btnAddGroup);
        _btnAddGroup.Click += (_, _) => OpenQuickAddGroupDialog();
        groupRow.Controls.Add(_cboNhomThuoc);
        groupRow.Controls.Add(_btnAddGroup);

        _txtHoatChat = new TextBox { Dock = DockStyle.Fill };
        _txtDonViTinh = new TextBox { Dock = DockStyle.Fill };
        _txtGiaBan = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
        _nudDinhMuc = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100000, Value = 10 };
        _chkIsRx = new CheckBox { Text = "Thuốc bán theo đơn bác sĩ (Rx)", AutoSize = true };
        _lblStatus = new Label { Text = "Trạng thái: Thêm mới", AutoSize = true, ForeColor = UITheme.Primary, Font = UITheme.BoldFont };

        AddRow(table, 0, "Mã thuốc (*):", _txtMaThuoc);
        AddRow(table, 1, "Tên thuốc (*):", _txtTenThuoc);
        AddRow(table, 2, "Nhóm thuốc (*):", groupRow);
        AddRow(table, 3, "Hoạt chất (*):", _txtHoatChat);
        AddRow(table, 4, "Đơn vị tính (*):", _txtDonViTinh);
        AddRow(table, 5, "Giá bán (*):", _txtGiaBan);
        AddRow(table, 6, "Định mức tối thiểu:", _nudDinhMuc);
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
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.ThuocId), Visible = false });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 140 });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.TenNhom), HeaderText = "Nhóm thuốc", FillWeight = 100 });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.HoatChat), HeaderText = "Hoạt chất", FillWeight = 110 });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DonViTinh), HeaderText = "ĐVT", FillWeight = 55 });

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.GiaBanNiemYet), HeaderText = "Giá niêm yết", FillWeight = 85 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvThuoc.Columns.Add(colPrice);

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.TongTonKhaDung), HeaderText = "Tồn khả dụng", FillWeight = 75 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvThuoc.Columns.Add(colStock);

        var colMin = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.DinhMucTonToiThieu), HeaderText = "Định mức", FillWeight = 65 };
        UIFormatHelper.ConfigureIntegerColumn(colMin);
        _dgvThuoc.Columns.Add(colMin);

        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.LoaiThuoc), HeaderText = "Loại", FillWeight = 55 });
        _dgvThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DrugGridRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 80 });
    }

    private void ApplyRolePermissions()
    {
        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        _btnSave.Enabled = canWrite;
        _btnAddGroup.Enabled = canWrite;
        _btnToggleActive.Enabled = canWrite && _selectedThuocId.HasValue;
    }

    private void LoadGroupsAndDrugs()
    {
        try
        {
            IReadOnlyList<NhomThuoc> groups = _catalogService.GetAllGroups(includeInactive: false);
            _groupNames = groups.ToDictionary(g => g.Id, g => g.TenNhom);

            var filterOptions = new List<GroupOption> { new(0, "(Tất cả nhóm)") };
            filterOptions.AddRange(groups.Select(g => new GroupOption(g.Id, g.TenNhom)));

            _cboFilterGroup.DisplayMember = nameof(GroupOption.Name);
            _cboFilterGroup.ValueMember = nameof(GroupOption.Id);
            _cboFilterGroup.DataSource = filterOptions;

            var editOptions = groups.Select(g => new GroupOption(g.Id, g.TenNhom)).ToList();
            _cboNhomThuoc.DisplayMember = nameof(GroupOption.Name);
            _cboNhomThuoc.ValueMember = nameof(GroupOption.Id);
            _cboNhomThuoc.DataSource = editOptions;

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

            IReadOnlyList<ThuocSummaryDto> drugs = _catalogService.SearchDrugs(
                keyword: _txtSearch.Text,
                nhomThuocId: selectedGroupId,
                isPrescriptionOnly: isRx,
                onlyBelowMinimum: _chkOnlyBelowMin.Checked,
                includeInactive: _chkIncludeInactive.Checked);

            var rows = drugs.Select(d => new DrugGridRow(
                ThuocId: d.ThuocId,
                MaThuoc: d.MaThuoc,
                TenThuoc: d.TenThuoc,
                NhomThuocId: d.NhomThuocId,
                TenNhom: _groupNames.TryGetValue(d.NhomThuocId, out string? gName) ? gName : $"#{d.NhomThuocId}",
                HoatChat: d.HoatChat,
                DonViTinh: d.DonViTinh,
                GiaBanNiemYet: d.GiaBanNiemYet,
                TongTonKhaDung: d.TongTonKhaDung,
                DinhMucTonToiThieu: d.DinhMucTonToiThieu,
                IsPrescriptionOnly: d.IsPrescriptionOnly,
                LoaiThuoc: d.IsPrescriptionOnly ? "Rx" : "OTC",
                IsActive: d.IsActive,
                TrangThai: d.IsActive ? "Đang bán" : "Ngừng KD")).ToList();

            _dgvThuoc.DataSource = new BindingList<DrugGridRow>(rows);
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
        if (_dgvThuoc.CurrentRow?.DataBoundItem is not DrugGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedThuocId = row.ThuocId;
        _selectedIsActive = row.IsActive;

        _txtMaThuoc.Text = row.MaThuoc;
        _txtMaThuoc.ReadOnly = true;
        _txtTenThuoc.Text = row.TenThuoc;
        _cboNhomThuoc.SelectedValue = row.NhomThuocId;
        _txtHoatChat.Text = row.HoatChat;
        _txtDonViTinh.Text = row.DonViTinh;
        _txtGiaBan.Text = UIFormatHelper.FormatCurrencyPlain(row.GiaBanNiemYet);
        _nudDinhMuc.Value = Math.Clamp(row.DinhMucTonToiThieu, (int)_nudDinhMuc.Minimum, (int)_nudDinhMuc.Maximum);
        _chkIsRx.Checked = row.IsPrescriptionOnly;
        _lblStatus.Text = row.IsActive ? "Trạng thái: Đang kinh doanh" : "Trạng thái: Ngừng kinh doanh (Khóa mềm)";
        _lblStatus.ForeColor = row.IsActive ? UITheme.Success : UITheme.Danger;
        _btnToggleActive.Text = row.IsActive ? "Ngừng kinh doanh" : "Kích hoạt lại";
        ApplyRolePermissions();
    }

    private void OnGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvThuoc.Rows.Count)
        {
            return;
        }

        if (_dgvThuoc.Rows[e.RowIndex].DataBoundItem is not DrugGridRow row || e.CellStyle is null)
        {
            return;
        }

        if (!row.IsActive)
        {
            e.CellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.TongTonKhaDung <= row.DinhMucTonToiThieu)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void ClearEditor()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedThuocId = null;
        _selectedIsActive = true;
        _txtMaThuoc.Text = string.Empty;
        _txtMaThuoc.ReadOnly = false;
        _txtTenThuoc.Text = string.Empty;
        if (_cboNhomThuoc.Items.Count > 0)
        {
            _cboNhomThuoc.SelectedIndex = 0;
        }

        _txtHoatChat.Text = string.Empty;
        _txtDonViTinh.Text = string.Empty;
        _txtGiaBan.Text = string.Empty;
        _nudDinhMuc.Value = 10;
        _chkIsRx.Checked = false;
        _lblStatus.Text = "Trạng thái: Thêm mới";
        _lblStatus.ForeColor = UITheme.Primary;
        _btnToggleActive.Text = "Ngừng kinh doanh";
        ApplyRolePermissions();
    }

    private void SaveDrug()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaThuoc, "Mã thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtTenThuoc, "Tên thuốc")
            & FormValidationHelper.RequireComboSelected(_errorProvider, _cboNhomThuoc, "nhóm thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtHoatChat, "Hoạt chất")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDonViTinh, "Đơn vị tính")
            & FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtGiaBan, "Giá bán niêm yết", out decimal giaBan)
            & FormValidationHelper.RequireNonNegativeInt(_errorProvider, _nudDinhMuc, "Định mức tối thiểu", out int dinhMuc);

        if (!valid || _cboNhomThuoc.SelectedValue is not int nhomId)
        {
            return;
        }

        try
        {
            if (_selectedThuocId is null)
            {
                var drug = new Thuoc(
                    maThuoc: _txtMaThuoc.Text,
                    tenThuoc: _txtTenThuoc.Text,
                    nhomThuocId: nhomId,
                    hoatChat: _txtHoatChat.Text,
                    donViTinh: _txtDonViTinh.Text,
                    giaBanNiemYet: giaBan,
                    dinhMucTonToiThieu: dinhMuc,
                    isPrescriptionOnly: _chkIsRx.Checked);

                _catalogService.CreateDrug(drug);
                MessageBox.Show("Thêm thuốc mới thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _catalogService.UpdateDrug(
                    thuocId: _selectedThuocId.Value,
                    tenThuoc: _txtTenThuoc.Text,
                    nhomThuocId: nhomId,
                    hoatChat: _txtHoatChat.Text,
                    donViTinh: _txtDonViTinh.Text,
                    giaBanNiemYet: giaBan,
                    dinhMucTonToiThieu: dinhMuc,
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
        if (_selectedThuocId is null)
        {
            return;
        }

        bool nextState = !_selectedIsActive;
        string actionName = nextState ? "kích hoạt lại" : "khóa mềm (ngừng kinh doanh)";
        DialogResult confirm = MessageBox.Show(
            $"Xác nhận {actionName} thuốc '{_txtTenThuoc.Text}'? Dữ liệu lô và hóa đơn lịch sử vẫn được bảo toàn.",
            "Xác nhận",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _catalogService.SetDrugActiveState(_selectedThuocId.Value, nextState);
            LoadDrugGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể đổi trạng thái", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenQuickAddGroupDialog()
    {
        using var dialog = new Form
        {
            Text = "Thêm Nhóm thuốc mới",
            Size = new Size(380, 230),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false
        };
        UITheme.ApplyFormStyle(dialog);

        var err = new ErrorProvider { ContainerControl = dialog };
        var txtMa = new TextBox { Left = 120, Top = 20, Width = 220 };
        var txtTen = new TextBox { Left = 120, Top = 56, Width = 220 };
        var txtMoTa = new TextBox { Left = 120, Top = 92, Width = 220 };
        var btnOk = new Button { Text = "Lưu nhóm", Left = 150, Top = 140, Width = 95 };
        var btnCancel = new Button { Text = "Đóng", Left = 250, Top = 140, Width = 90 };
        UITheme.StylePrimaryButton(btnOk);
        UITheme.StyleSecondaryButton(btnCancel);

        dialog.Controls.Add(new Label { Text = "Mã nhóm (*):", Left = 20, Top = 23, AutoSize = true });
        dialog.Controls.Add(txtMa);
        dialog.Controls.Add(new Label { Text = "Tên nhóm (*):", Left = 20, Top = 59, AutoSize = true });
        dialog.Controls.Add(txtTen);
        dialog.Controls.Add(new Label { Text = "Mô tả:", Left = 20, Top = 95, AutoSize = true });
        dialog.Controls.Add(txtMoTa);
        dialog.Controls.Add(btnOk);
        dialog.Controls.Add(btnCancel);

        btnCancel.Click += (_, _) => dialog.DialogResult = DialogResult.Cancel;
        btnOk.Click += (_, _) =>
        {
            bool valid = FormValidationHelper.RequireNotEmpty(err, txtMa, "Mã nhóm")
                & FormValidationHelper.RequireNotEmpty(err, txtTen, "Tên nhóm");
            if (!valid)
            {
                return;
            }

            try
            {
                var group = new NhomThuoc(txtMa.Text, txtTen.Text, txtMoTa.Text);
                _catalogService.CreateGroup(group);
                dialog.DialogResult = DialogResult.OK;
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Lỗi tạo nhóm thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadGroupsAndDrugs();
        }
    }
}
