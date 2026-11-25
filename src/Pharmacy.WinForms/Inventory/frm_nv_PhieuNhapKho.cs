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
/// Form Nghiệp vụ Phiếu nhập kho Master-Detail #1 (UC02, BR01, BR02).
/// Hỗ trợ thêm/sửa/xóa dòng chi tiết lô nhập, tính tổng phiếu động tức thì và duyệt sinh lô FEFO.
/// </summary>
public sealed class frm_nv_PhieuNhapKho : Form
{
    private sealed record SupplierOption(int Id, string DisplayName);
    private sealed record DrugOption(int Id, string MaThuoc, string TenThuoc, string DisplayName);
    private sealed record StatusOption(int Value, string Label);

    private sealed record ImportMasterRow(
        int Id,
        string MaPhieuNhap,
        DateTime NgayLap,
        int NhaCungCapId,
        string TenNCC,
        int SoDong,
        decimal TongTienNhap,
        DocumentStatus TrangThaiValue,
        string TrangThai);

    private sealed record ImportDetailRow(
        int ThuocId,
        string MaThuoc,
        string TenThuoc,
        string SoLo,
        DateTime NgaySanXuat,
        DateTime HanSuDung,
        int SoLuong,
        decimal DonGiaNhap,
        decimal ThanhTien);

    private readonly ProcurementService _procurementService;
    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterSupplier = null!;
    private ComboBox _cboFilterStatus = null!;
    private Button _btnFilter = null!;
    private Button _btnNewDocument = null!;
    private DataGridView _dgvPhieuNhap = null!;

    private TextBox _txtMaPhieuNhap = null!;
    private DateTimePicker _dtpNgayLap = null!;
    private ComboBox _cboNhaCungCap = null!;
    private TextBox _txtGhiChu = null!;
    private Label _lblTrangThai = null!;
    private Label _lblTongTien = null!;

    private ComboBox _cboThuoc = null!;
    private TextBox _txtSoLo = null!;
    private DateTimePicker _dtpNgaySanXuat = null!;
    private DateTimePicker _dtpHanSuDung = null!;
    private NumericUpDown _nudSoLuong = null!;
    private TextBox _txtDonGiaNhap = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private Button _btnClearLine = null!;
    private DataGridView _dgvChiTiet = null!;

    private Button _btnSaveDraft = null!;
    private Button _btnApprove = null!;
    private Button _btnCancel = null!;

    private readonly List<ImportDetailRow> _workingLines = [];
    private Dictionary<int, string> _supplierNames = new();
    private Dictionary<int, DrugOption> _drugOptionsById = new();
    private int? _selectedPhieuNhapId;
    private DocumentStatus _currentStatus = DocumentStatus.Draft;
    private (int ThuocId, string SoLo)? _selectedDetailKey;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public frm_nv_PhieuNhapKho(
        ProcurementService procurementService,
        CatalogService catalogService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(procurementService);
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(userContext);

        _procurementService = procurementService;
        _catalogService = catalogService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        LoadReferenceData();
        StartNewDocument();
        LoadImportGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Quản lý Phiếu nhập kho thuốc (UC02)";
        MinimumSize = new Size(1120, 680);

        Panel filterCard = BuildFilterPanel();
        Panel contentPanel = new() { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        Panel masterCard = BuildMasterListCard();
        Panel editorCard = BuildMasterDetailEditorCard();
        Panel spacer = new() { Dock = DockStyle.Left, Width = 10 };

        contentPanel.Controls.Add(editorCard);
        contentPanel.Controls.Add(spacer);
        contentPanel.Controls.Add(masterCard);

        Controls.Add(contentPanel);
        Controls.Add(filterCard);
    }

    private Panel BuildFilterPanel()
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpFilterFrom = CreateDatePicker(DateTime.Today.AddMonths(-1), 110);
        _dtpFilterTo = CreateDatePicker(DateTime.Today, 110);
        _cboFilterSupplier = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus.DisplayMember = nameof(StatusOption.Label);
        _cboFilterStatus.ValueMember = nameof(StatusOption.Value);
        _cboFilterStatus.DataSource = new List<StatusOption>
        {
            new(-1, "(Tất cả trạng thái)"),
            new((int)DocumentStatus.Draft, "Nháp (Draft)"),
            new((int)DocumentStatus.Completed, "Đã duyệt"),
            new((int)DocumentStatus.Cancelled, "Đã hủy")
        };

        _btnFilter = new Button { Text = "Lọc phiếu", Width = 96 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadImportGrid();

        _btnNewDocument = new Button { Text = "+ Phiếu mới", Width = 112 };
        UITheme.StyleSecondaryButton(_btnNewDocument);
        _btnNewDocument.Click += (_, _) => StartNewDocument();

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpFilterFrom);
        flow.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_dtpFilterTo);
        flow.Controls.Add(new Label { Text = "NCC:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboFilterSupplier);
        flow.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboFilterStatus);
        flow.Controls.Add(_btnFilter);
        flow.Controls.Add(_btnNewDocument);

        filterCard.Controls.Add(flow);
        return filterCard;
    }

    private Panel BuildMasterListCard()
    {
        var masterCard = new Panel
        {
            Dock = DockStyle.Left,
            Width = 435,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(masterCard);

        var lblTitle = new Label
        {
            Text = "DANH SÁCH PHIẾU NHẬP KHO",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _dgvPhieuNhap = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvPhieuNhap);
        ConfigureMasterColumns();
        _dgvPhieuNhap.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvPhieuNhap.CellFormatting += OnMasterCellFormatting;

        masterCard.Controls.Add(_dgvPhieuNhap);
        masterCard.Controls.Add(lblTitle);
        return masterCard;
    }

    private Panel BuildMasterDetailEditorCard()
    {
        var editorCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        UITheme.StyleCardPanel(editorCard);

        Panel headerPanel = BuildHeaderEditorPanel();
        Panel lineInputPanel = BuildLineInputPanel();
        Panel actionFooter = BuildActionFooterPanel();

        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 6) };
        _dgvChiTiet = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvChiTiet);
        ConfigureDetailColumns();
        _dgvChiTiet.SelectionChanged += (_, _) => OnDetailSelectionChanged();
        gridPanel.Controls.Add(_dgvChiTiet);

        editorCard.Controls.Add(gridPanel);
        editorCard.Controls.Add(actionFooter);
        editorCard.Controls.Add(lineInputPanel);
        editorCard.Controls.Add(headerPanel);
        return editorCard;
    }

    private Panel BuildHeaderEditorPanel()
    {
        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 122 };

        var lblHeaderTitle = new Label
        {
            Text = "THÔNG TIN CHỨNG TỪ NHẬP KHO",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 26
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        _txtMaPhieuNhap = new TextBox { Dock = DockStyle.Fill };
        _dtpNgayLap = CreateDatePicker(DateTime.Today, 140);
        _dtpNgayLap.Dock = DockStyle.Fill;
        _cboNhaCungCap = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _txtGhiChu = new TextBox { Dock = DockStyle.Fill };
        _lblTrangThai = new Label
        {
            Text = "Nháp (Draft)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary
        };
        _lblTongTien = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.SectionFont,
            ForeColor = UITheme.PrimaryDark
        };

        AddHeaderCell(table, 0, 0, "Mã phiếu (*):", _txtMaPhieuNhap);
        AddHeaderCell(table, 2, 0, "Ngày nhập (*):", _dtpNgayLap);
        AddHeaderCell(table, 0, 1, "Nhà cung cấp (*):", _cboNhaCungCap);
        AddHeaderCell(table, 2, 1, "Trạng thái:", _lblTrangThai);
        AddHeaderCell(table, 0, 2, "Ghi chú:", _txtGhiChu);
        AddHeaderCell(table, 2, 2, "Tổng phiếu:", _lblTongTien);

        headerPanel.Controls.Add(table);
        headerPanel.Controls.Add(lblHeaderTitle);
        return headerPanel;
    }

    private Panel BuildLineInputPanel()
    {
        var linePanel = new Panel { Dock = DockStyle.Top, Height = 128, Padding = new Padding(0, 6, 0, 4) };

        var lblSection = new Label
        {
            Text = "CHI TIẾT LÔ THUỐC NHẬP (BR01: HSD > NSX & HSD > Ngày nhập + 30 ngày)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 22
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 62,
            ColumnCount = 6,
            RowCount = 2
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));

        _cboThuoc = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _txtSoLo = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: LOT2401" };
        _dtpNgaySanXuat = CreateDatePicker(DateTime.Today.AddMonths(-2), 110);
        _dtpNgaySanXuat.Dock = DockStyle.Fill;
        _dtpHanSuDung = CreateDatePicker(DateTime.Today.AddYears(1), 110);
        _dtpHanSuDung.Dock = DockStyle.Fill;
        _nudSoLuong = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 1_000_000,
            Value = 10,
            TextAlign = HorizontalAlignment.Right
        };
        _txtDonGiaNhap = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right, PlaceholderText = "VNĐ" };

        grid.Controls.Add(new Label { Text = "Thuốc (*)", AutoSize = true, Font = UITheme.SmallFont }, 0, 0);
        grid.Controls.Add(new Label { Text = "Số lô (*)", AutoSize = true, Font = UITheme.SmallFont }, 1, 0);
        grid.Controls.Add(new Label { Text = "Ngày SX (*)", AutoSize = true, Font = UITheme.SmallFont }, 2, 0);
        grid.Controls.Add(new Label { Text = "Hạn sử dụng (*)", AutoSize = true, Font = UITheme.SmallFont }, 3, 0);
        grid.Controls.Add(new Label { Text = "SL nhập (*)", AutoSize = true, Font = UITheme.SmallFont }, 4, 0);
        grid.Controls.Add(new Label { Text = "Đơn giá nhập (*)", AutoSize = true, Font = UITheme.SmallFont }, 5, 0);

        grid.Controls.Add(_cboThuoc, 0, 1);
        grid.Controls.Add(_txtSoLo, 1, 1);
        grid.Controls.Add(_dtpNgaySanXuat, 2, 1);
        grid.Controls.Add(_dtpHanSuDung, 3, 1);
        grid.Controls.Add(_nudSoLuong, 4, 1);
        grid.Controls.Add(_txtDonGiaNhap, 5, 1);

        var lineButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm dòng", Width = 112 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddDetailLine();

        _btnUpdateLine = new Button { Text = "Cập nhật dòng", Width = 120 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateDetailLine();

        _btnRemoveLine = new Button { Text = "Xóa dòng", Width = 96 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveDetailLine();

        _btnClearLine = new Button { Text = "Làm trống dòng", Width = 118 };
        UITheme.StyleSecondaryButton(_btnClearLine);
        _btnClearLine.Click += (_, _) => ClearLineInputs();

        lineButtons.Controls.Add(_btnAddLine);
        lineButtons.Controls.Add(_btnUpdateLine);
        lineButtons.Controls.Add(_btnRemoveLine);
        lineButtons.Controls.Add(_btnClearLine);

        linePanel.Controls.Add(lineButtons);
        linePanel.Controls.Add(grid);
        linePanel.Controls.Add(lblSection);
        return linePanel;
    }

    private Panel BuildActionFooterPanel()
    {
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };

        _btnCancel = new Button { Text = "Hủy phiếu", Width = 115 };
        UITheme.StyleDangerButton(_btnCancel);
        _btnCancel.Click += (_, _) => CancelSelectedImport();

        _btnApprove = new Button { Text = "Duyệt nhập kho", Width = 145 };
        UITheme.StylePrimaryButton(_btnApprove);
        _btnApprove.Click += (_, _) => ApproveImport();

        _btnSaveDraft = new Button { Text = "Lưu nháp", Width = 115 };
        UITheme.StyleSecondaryButton(_btnSaveDraft);
        _btnSaveDraft.Click += (_, _) => SaveDraft();

        footer.Controls.Add(_btnCancel);
        footer.Controls.Add(_btnApprove);
        footer.Controls.Add(_btnSaveDraft);
        return footer;
    }

    private static DateTimePicker CreateDatePicker(DateTime initialValue, int width)
    {
        return new DateTimePicker
        {
            Width = width,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = initialValue
        };
    }

    private static void AddHeaderCell(TableLayoutPanel table, int colLabel, int row, string labelText, Control input)
    {
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(4, 6, 4, 4)
        };
        input.Margin = new Padding(0, 3, 8, 3);
        table.Controls.Add(lbl, colLabel, row);
        table.Controls.Add(input, colLabel + 1, row);
    }

    private void ConfigureMasterColumns()
    {
        _dgvPhieuNhap.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.Id), Visible = false });
        _dgvPhieuNhap.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.MaPhieuNhap), HeaderText = "Mã phiếu", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.NgayLap), HeaderText = "Ngày lập", FillWeight = 78 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvPhieuNhap.Columns.Add(colDate);

        _dgvPhieuNhap.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.TenNCC), HeaderText = "Nhà cung cấp", FillWeight = 115 });

        var colLines = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.SoDong), HeaderText = "Dòng", FillWeight = 45 };
        UIFormatHelper.ConfigureIntegerColumn(colLines);
        _dgvPhieuNhap.Columns.Add(colLines);

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.TongTienNhap), HeaderText = "Tổng tiền", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvPhieuNhap.Columns.Add(colTotal);

        _dgvPhieuNhap.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 72 });
    }

    private void ConfigureDetailColumns()
    {
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 145 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.SoLo), HeaderText = "Số lô", FillWeight = 85 });

        var colNsx = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.NgaySanXuat), HeaderText = "NSX", FillWeight = 75 };
        UIFormatHelper.ConfigureDateColumn(colNsx);
        _dgvChiTiet.Columns.Add(colNsx);

        var colHsd = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.HanSuDung), HeaderText = "HSD", FillWeight = 75 };
        UIFormatHelper.ConfigureDateColumn(colHsd);
        _dgvChiTiet.Columns.Add(colHsd);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.SoLuong), HeaderText = "SL", FillWeight = 55 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvChiTiet.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.DonGiaNhap), HeaderText = "Đơn giá nhập", FillWeight = 90 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvChiTiet.Columns.Add(colPrice);

        var colSub = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.ThanhTien), HeaderText = "Thành tiền", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colSub);
        _dgvChiTiet.Columns.Add(colSub);
    }

    private void LoadReferenceData()
    {
        try
        {
            IReadOnlyList<NhaCungCap> allSuppliers = _catalogService.GetSuppliers(includeInactive: true);
            _supplierNames = allSuppliers.ToDictionary(s => s.Id, s => s.TenNCC);

            var filterOptions = new List<SupplierOption> { new(0, "(Tất cả nhà cung cấp)") };
            filterOptions.AddRange(allSuppliers.Select(s => new SupplierOption(s.Id, $"{s.MaNCC} - {s.TenNCC}")));
            _cboFilterSupplier.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboFilterSupplier.ValueMember = nameof(SupplierOption.Id);
            _cboFilterSupplier.DataSource = filterOptions;

            var activeSupplierOptions = allSuppliers
                .Where(s => s.IsActive)
                .Select(s => new SupplierOption(s.Id, $"{s.MaNCC} - {s.TenNCC}"))
                .ToList();
            _cboNhaCungCap.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboNhaCungCap.ValueMember = nameof(SupplierOption.Id);
            _cboNhaCungCap.DataSource = activeSupplierOptions;

            IReadOnlyList<ThuocSummaryDto> allDrugs = _catalogService.SearchDrugs(includeInactive: true);
            var drugList = allDrugs
                .Select(d => new DrugOption(d.ThuocId, d.MaThuoc, d.TenThuoc, $"{d.MaThuoc} - {d.TenThuoc} ({d.DonViTinh})"))
                .ToList();
            _drugOptionsById = drugList.ToDictionary(d => d.Id);

            var activeDrugList = allDrugs
                .Where(d => d.IsActive)
                .Select(d => new DrugOption(d.ThuocId, d.MaThuoc, d.TenThuoc, $"{d.MaThuoc} - {d.TenThuoc} ({d.DonViTinh})"))
                .ToList();
            _cboThuoc.DisplayMember = nameof(DrugOption.DisplayName);
            _cboThuoc.ValueMember = nameof(DrugOption.Id);
            _cboThuoc.DataSource = activeDrugList;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp danh mục nhập kho", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadImportGrid(int? selectId = null)
    {
        try
        {
            int? supplierId = _cboFilterSupplier.SelectedValue is int sid && sid > 0 ? sid : null;
            DocumentStatus? status = _cboFilterStatus.SelectedValue is int st && st >= 0 ? (DocumentStatus)st : null;

            IReadOnlyList<PhieuNhap> docs = _procurementService.GetImports(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date.AddDays(1).AddSeconds(-1),
                nhaCungCapId: supplierId,
                trangThai: status);

            var rows = docs.Select(d => new ImportMasterRow(
                Id: d.Id,
                MaPhieuNhap: d.MaPhieuNhap,
                NgayLap: d.NgayLap,
                NhaCungCapId: d.NhaCungCapId,
                TenNCC: _supplierNames.TryGetValue(d.NhaCungCapId, out string? name) ? name : $"NCC #{d.NhaCungCapId}",
                SoDong: d.ChiTiet.Count,
                TongTienNhap: d.CalculateTotalAmount(),
                TrangThaiValue: d.TrangThai,
                TrangThai: FormatDocumentStatus(d.TrangThai))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvPhieuNhap.DataSource = new BindingList<ImportMasterRow>(rows);
                if (selectId.HasValue)
                {
                    SelectMasterRowById(selectId.Value);
                }
                else
                {
                    _dgvPhieuNhap.ClearSelection();
                }
            }
            finally
            {
                _isBindingMaster = false;
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tải danh sách phiếu nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelectMasterRowById(int id)
    {
        foreach (DataGridViewRow gridRow in _dgvPhieuNhap.Rows)
        {
            if (gridRow.DataBoundItem is ImportMasterRow row && row.Id == id)
            {
                gridRow.Selected = true;
                _dgvPhieuNhap.CurrentCell = gridRow.Cells[1];
                return;
            }
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvPhieuNhap.CurrentRow?.DataBoundItem is not ImportMasterRow row)
        {
            return;
        }

        try
        {
            PhieuNhap? doc = _procurementService.GetImportById(row.Id);
            if (doc is null)
            {
                return;
            }

            BindDocumentToEditor(doc);
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp chi tiết phiếu nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BindDocumentToEditor(PhieuNhap doc)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedPhieuNhapId = doc.Id;
        _currentStatus = doc.TrangThai;

        _txtMaPhieuNhap.Text = doc.MaPhieuNhap;
        _txtMaPhieuNhap.ReadOnly = true;
        _dtpNgayLap.Value = doc.NgayLap;
        _cboNhaCungCap.SelectedValue = doc.NhaCungCapId;
        _txtGhiChu.Text = doc.GhiChu ?? string.Empty;

        _workingLines.Clear();
        foreach (ChiTietPhieuNhap line in doc.ChiTiet)
        {
            (string maThuoc, string tenThuoc) = _drugOptionsById.TryGetValue(line.ThuocId, out DrugOption? drug)
                ? (drug.MaThuoc, drug.TenThuoc)
                : ($"#{line.ThuocId}", $"Thuốc #{line.ThuocId}");

            _workingLines.Add(new ImportDetailRow(
                ThuocId: line.ThuocId,
                MaThuoc: maThuoc,
                TenThuoc: tenThuoc,
                SoLo: line.SoLo,
                NgaySanXuat: line.NgaySanXuat,
                HanSuDung: line.HanSuDung,
                SoLuong: line.SoLuong,
                DonGiaNhap: line.DonGiaNhap,
                ThanhTien: line.ThanhTien));
        }

        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void StartNewDocument()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedPhieuNhapId = null;
        _currentStatus = DocumentStatus.Draft;

        _txtMaPhieuNhap.Text = $"PN-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtMaPhieuNhap.ReadOnly = false;
        _dtpNgayLap.Value = DateTime.Today;
        if (_cboNhaCungCap.Items.Count > 0)
        {
            _cboNhaCungCap.SelectedIndex = 0;
        }

        _txtGhiChu.Text = string.Empty;
        _workingLines.Clear();
        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvChiTiet.CurrentRow?.DataBoundItem is not ImportDetailRow row)
        {
            return;
        }

        _selectedDetailKey = (row.ThuocId, row.SoLo);
        _cboThuoc.SelectedValue = row.ThuocId;
        _txtSoLo.Text = row.SoLo;
        _dtpNgaySanXuat.Value = row.NgaySanXuat;
        _dtpHanSuDung.Value = row.HanSuDung;
        _nudSoLuong.Value = Math.Clamp(row.SoLuong, (int)_nudSoLuong.Minimum, (int)_nudSoLuong.Maximum);
        _txtDonGiaNhap.Text = UIFormatHelper.FormatCurrencyPlain(row.DonGiaNhap);
        UpdateStatusAndPermissions();
    }

    private void AddDetailLine()
    {
        if (!TryValidateLineInput(out ImportDetailRow? newRow) || newRow is null)
        {
            return;
        }

        bool duplicate = _workingLines.Any(x =>
            x.ThuocId == newRow.ThuocId && string.Equals(x.SoLo, newRow.SoLo, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            _errorProvider.SetError(_txtSoLo, $"Thuốc và số lô '{newRow.SoLo}' đã tồn tại trong phiếu.");
            return;
        }

        _workingLines.Add(newRow);
        RefreshDetailGrid();
        ClearLineInputs();
    }

    private void UpdateDetailLine()
    {
        if (_selectedDetailKey is null)
        {
            MessageBox.Show("Vui lòng chọn một dòng chi tiết cần sửa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!TryValidateLineInput(out ImportDetailRow? updated) || updated is null)
        {
            return;
        }

        int targetIndex = _workingLines.FindIndex(x =>
            x.ThuocId == _selectedDetailKey.Value.ThuocId
            && string.Equals(x.SoLo, _selectedDetailKey.Value.SoLo, StringComparison.OrdinalIgnoreCase));
        if (targetIndex < 0)
        {
            return;
        }

        bool duplicate = _workingLines.Where((_, idx) => idx != targetIndex).Any(x =>
            x.ThuocId == updated.ThuocId && string.Equals(x.SoLo, updated.SoLo, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            _errorProvider.SetError(_txtSoLo, $"Số lô '{updated.SoLo}' bị trùng trên dòng khác.");
            return;
        }

        _workingLines[targetIndex] = updated;
        RefreshDetailGrid();
        ClearLineInputs();
    }

    private void RemoveDetailLine()
    {
        if (_selectedDetailKey is null)
        {
            MessageBox.Show("Vui lòng chọn một dòng chi tiết để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int removed = _workingLines.RemoveAll(x =>
            x.ThuocId == _selectedDetailKey.Value.ThuocId
            && string.Equals(x.SoLo, _selectedDetailKey.Value.SoLo, StringComparison.OrdinalIgnoreCase));

        if (removed > 0)
        {
            RefreshDetailGrid();
            ClearLineInputs();
        }
    }

    private void ClearLineInputs()
    {
        _selectedDetailKey = null;
        if (_cboThuoc.Items.Count > 0)
        {
            _cboThuoc.SelectedIndex = 0;
        }

        _txtSoLo.Text = string.Empty;
        _dtpNgaySanXuat.Value = DateTime.Today.AddMonths(-2);
        _dtpHanSuDung.Value = DateTime.Today.AddYears(1);
        _nudSoLuong.Value = 10;
        _txtDonGiaNhap.Text = string.Empty;
        _errorProvider.SetError(_txtSoLo, string.Empty);
        _errorProvider.SetError(_dtpHanSuDung, string.Empty);
        _errorProvider.SetError(_nudSoLuong, string.Empty);
        _errorProvider.SetError(_txtDonGiaNhap, string.Empty);
        UpdateStatusAndPermissions();
    }

    private bool TryValidateLineInput(out ImportDetailRow? row)
    {
        row = null;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireComboSelected(_errorProvider, _cboThuoc, "thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtSoLo, "Số lô")
            & FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuong, "Số lượng nhập", out int soLuong)
            & FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtDonGiaNhap, "Đơn giá nhập", out decimal donGia);

        DateTime nsx = _dtpNgaySanXuat.Value.Date;
        DateTime hsd = _dtpHanSuDung.Value.Date;
        DateTime ngayNhap = _dtpNgayLap.Value.Date;

        if (hsd <= nsx)
        {
            _errorProvider.SetError(_dtpHanSuDung, "Hạn sử dụng phải lớn hơn ngày sản xuất (BR01).");
            valid = false;
        }
        else if (hsd <= ngayNhap.AddDays(ChiTietPhieuNhap.MinimumImportShelfLifeDays))
        {
            _errorProvider.SetError(
                _dtpHanSuDung,
                $"Hạn sử dụng phải lớn hơn ngày nhập tối thiểu {ChiTietPhieuNhap.MinimumImportShelfLifeDays} ngày (BR01).");
            valid = false;
        }

        if (!valid || _cboThuoc.SelectedValue is not int thuocId || !_drugOptionsById.TryGetValue(thuocId, out DrugOption? drug))
        {
            return false;
        }

        string soLo = _txtSoLo.Text.Trim();
        decimal thanhTien = soLuong * donGia;
        row = new ImportDetailRow(thuocId, drug.MaThuoc, drug.TenThuoc, soLo, nsx, hsd, soLuong, donGia, thanhTien);
        return true;
    }

    private void RefreshDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvChiTiet.DataSource = new BindingList<ImportDetailRow>([.. _workingLines]);
            _dgvChiTiet.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        decimal totalAmount = 0m;
        foreach (ImportDetailRow item in _workingLines)
        {
            totalAmount += item.ThanhTien;
        }

        _lblTongTien.Text = UIFormatHelper.FormatCurrency(totalAmount);
    }

    private void SaveDraft()
    {
        if (!TryPersistDraft(showSuccessMessage: true))
        {
            return;
        }

        LoadImportGrid(_selectedPhieuNhapId);
    }

    private bool TryPersistDraft(bool showSuccessMessage)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validHeader = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaPhieuNhap, "Mã phiếu nhập")
            & FormValidationHelper.RequireComboSelected(_errorProvider, _cboNhaCungCap, "nhà cung cấp");

        if (!validHeader || _cboNhaCungCap.SelectedValue is not int supplierId)
        {
            return false;
        }

        if (_workingLines.Count == 0)
        {
            MessageBox.Show("Phiếu nhập phải có ít nhất 1 dòng chi tiết thuốc.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        try
        {
            int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
            var doc = new PhieuNhap(
                maPhieuNhap: _txtMaPhieuNhap.Text,
                ngayLap: _dtpNgayLap.Value.Date,
                nhaCungCapId: supplierId,
                nguoiLapId: userId,
                trangThai: DocumentStatus.Draft,
                ghiChu: _txtGhiChu.Text,
                id: _selectedPhieuNhapId ?? 0);

            foreach (ImportDetailRow line in _workingLines)
            {
                doc.AddLineItem(line.ThuocId, line.SoLo, line.NgaySanXuat, line.HanSuDung, line.SoLuong, line.DonGiaNhap);
            }

            if (_selectedPhieuNhapId is null)
            {
                int newId = _procurementService.CreateDraft(doc);
                _selectedPhieuNhapId = newId;
                _currentStatus = DocumentStatus.Draft;
                _txtMaPhieuNhap.ReadOnly = true;
                if (showSuccessMessage)
                {
                    MessageBox.Show($"Đã lưu phiếu nhập nháp '{doc.MaPhieuNhap}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                _procurementService.UpdateDraft(doc);
                if (showSuccessMessage)
                {
                    MessageBox.Show($"Đã cập nhật phiếu nhập nháp '{doc.MaPhieuNhap}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            UpdateStatusAndPermissions();
            return true;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Không thể lưu phiếu nhập", MessageBoxButtons.OK, icon);
            return false;
        }
    }

    private void ApproveImport()
    {
        if (_selectedPhieuNhapId is null || _currentStatus == DocumentStatus.Draft)
        {
            if (!TryPersistDraft(showSuccessMessage: false))
            {
                return;
            }
        }

        if (_selectedPhieuNhapId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận duyệt nhập kho phiếu '{_txtMaPhieuNhap.Text}'? Hệ thống sẽ sinh lô FEFO và tăng công nợ nhà cung cấp.",
            "Xác nhận duyệt nhập kho",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            IReadOnlyList<LoThuoc> batches = _procurementService.ApproveImport(_selectedPhieuNhapId.Value);
            MessageBox.Show(
                $"Duyệt phiếu '{_txtMaPhieuNhap.Text}' thành công. Đã tạo {batches.Count} lô thuốc khả dụng.",
                "Duyệt nhập kho",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadImportGrid(_selectedPhieuNhapId);
            PhieuNhap? refreshed = _procurementService.GetImportById(_selectedPhieuNhapId.Value);
            if (refreshed is not null)
            {
                BindDocumentToEditor(refreshed);
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Không thể duyệt nhập kho", MessageBoxButtons.OK, icon);
        }
    }

    private void CancelSelectedImport()
    {
        if (_selectedPhieuNhapId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận hủy phiếu nhập '{_txtMaPhieuNhap.Text}'?",
            "Xác nhận hủy phiếu",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _procurementService.CancelImport(_selectedPhieuNhapId.Value, _txtGhiChu.Text);
            MessageBox.Show($"Đã hủy phiếu nhập '{_txtMaPhieuNhap.Text}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadImportGrid(_selectedPhieuNhapId);
            PhieuNhap? refreshed = _procurementService.GetImportById(_selectedPhieuNhapId.Value);
            if (refreshed is not null)
            {
                BindDocumentToEditor(refreshed);
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Không thể hủy phiếu nhập", MessageBoxButtons.OK, icon);
        }
    }

    private void UpdateStatusAndPermissions()
    {
        _lblTrangThai.Text = FormatDocumentStatus(_currentStatus);
        _lblTrangThai.ForeColor = _currentStatus switch
        {
            DocumentStatus.Completed => UITheme.Success,
            DocumentStatus.Cancelled => UITheme.Danger,
            _ => UITheme.Primary
        };

        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        bool isDraft = _currentStatus == DocumentStatus.Draft;
        bool editableDraft = canWrite && isDraft;

        _txtMaPhieuNhap.ReadOnly = !editableDraft || _selectedPhieuNhapId.HasValue;
        _dtpNgayLap.Enabled = editableDraft;
        _cboNhaCungCap.Enabled = editableDraft;
        _txtGhiChu.ReadOnly = !editableDraft;

        _cboThuoc.Enabled = editableDraft;
        _txtSoLo.ReadOnly = !editableDraft;
        _dtpNgaySanXuat.Enabled = editableDraft;
        _dtpHanSuDung.Enabled = editableDraft;
        _nudSoLuong.Enabled = editableDraft;
        _txtDonGiaNhap.ReadOnly = !editableDraft;

        _btnAddLine.Enabled = editableDraft;
        _btnUpdateLine.Enabled = editableDraft && _selectedDetailKey is not null;
        _btnRemoveLine.Enabled = editableDraft && _selectedDetailKey is not null;
        _btnClearLine.Enabled = editableDraft;

        _btnNewDocument.Enabled = canWrite;
        _btnSaveDraft.Enabled = editableDraft;
        _btnApprove.Enabled = editableDraft;
        _btnCancel.Enabled = canWrite && _selectedPhieuNhapId.HasValue && _currentStatus != DocumentStatus.Cancelled;
    }

    private void OnMasterCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvPhieuNhap.Rows.Count)
        {
            return;
        }

        if (_dgvPhieuNhap.Rows[e.RowIndex].DataBoundItem is not ImportMasterRow row || e.CellStyle is null)
        {
            return;
        }

        if (row.TrangThaiValue == DocumentStatus.Cancelled)
        {
            e.CellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.TrangThaiValue == DocumentStatus.Draft)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private static string FormatDocumentStatus(DocumentStatus status) => status switch
    {
        DocumentStatus.Draft => "Nháp (Draft)",
        DocumentStatus.Completed => "Đã duyệt (Completed)",
        DocumentStatus.Cancelled => "Đã hủy (Cancelled)",
        _ => status.ToString()
    };
}
