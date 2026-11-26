using System.ComponentModel;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Nghiệp vụ Tiếp nhận &amp; Quản lý Đơn thuốc Bác sĩ (Rx) [Master-Detail #3] (UC06, BR06, BR07).
/// 0 SQL trong Form, chỉ gọi PrescriptionService / CustomerService / IInventoryQueryService (lọc IsPrescriptionOnly = true).
/// </summary>
public sealed class frm_nv_DonThuocRx : Form
{
    private sealed record CustomerOption(int Id, string MaKhachHang, string HoTen, string? TienSuDiUng, string DisplayName);
    private sealed record RxDrugOption(int Id, string MaThuoc, string TenThuoc, string HoatChat, string DonViTinh, int TongTon, string DisplayName);
    private sealed record StatusOption(int? Value, string Label);

    private sealed record PrescriptionMasterRow(
        int Id,
        string MaDonThuoc,
        int KhachHangId,
        string TenKhachHang,
        string BacSiKeDon,
        string CoSoYTe,
        DateTime NgayKeDon,
        DateTime NgayHetHanDon,
        int SoDongThuoc,
        PrescriptionStatus TrangThaiValue,
        string TrangThai);

    private sealed record PrescriptionDetailRow(
        int ThuocId,
        string MaThuoc,
        string TenThuoc,
        string HoatChat,
        string DonViTinh,
        int SoLuongKe,
        string LieuDung,
        string GhiChuCachDung);

    private readonly PrescriptionService _prescriptionService;
    private readonly CustomerService _customerService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterStatus = null!;
    private TextBox _txtFilterKeyword = null!;
    private Button _btnFilter = null!;
    private Button _btnNewDocument = null!;
    private DataGridView _dgvDonThuoc = null!;

    private TextBox _txtMaDonThuoc = null!;
    private ComboBox _cboKhachHang = null!;
    private Label _lblAllergyWarning = null!;
    private TextBox _txtBacSi = null!;
    private TextBox _txtCoSoYTe = null!;
    private TextBox _txtChanDoan = null!;
    private DateTimePicker _dtpNgayKeDon = null!;
    private TextBox _txtNgayHetHan = null!;
    private TextBox _txtGhiChu = null!;
    private Label _lblTrangThai = null!;

    private ComboBox _cboThuocRx = null!;
    private NumericUpDown _nudSoLuongKe = null!;
    private TextBox _txtLieuDung = null!;
    private TextBox _txtCachDung = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvChiTiet = null!;
    private Label _lblDetailSummary = null!;

    private Button _btnSavePrescription = null!;
    private Button _btnMarkExpired = null!;
    private Button _btnCancelPrescription = null!;

    private readonly List<PrescriptionDetailRow> _workingLines = [];
    private Dictionary<int, CustomerOption> _customerOptionsById = new();
    private Dictionary<int, RxDrugOption> _rxDrugsById = new();
    private int? _selectedDonThuocId;
    private PrescriptionStatus _selectedStatus = PrescriptionStatus.Pending;
    private int? _selectedDetailDrugId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public frm_nv_DonThuocRx(
        PrescriptionService prescriptionService,
        CustomerService customerService,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(prescriptionService);
        ArgumentNullException.ThrowIfNull(customerService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _prescriptionService = prescriptionService;
        _customerService = customerService;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        LoadReferenceData();
        StartNewPrescription();
        LoadPrescriptionGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Tiếp nhận & Quản lý Đơn thuốc Bác sĩ Rx (UC06 — BR06)";
        MinimumSize = new Size(1120, 680);

        Panel filterCard = BuildFilterPanel();
        var contentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        Panel masterCard = BuildMasterListCard();
        Panel editorCard = BuildMasterDetailEditorCard();
        var spacer = new Panel { Dock = DockStyle.Left, Width = 10 };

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
            Height = 64,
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

        _dtpFilterFrom = CreateDatePicker(DateTime.Today.AddMonths(-3), 108);
        _dtpFilterTo = CreateDatePicker(DateTime.Today.AddDays(1), 108);

        _cboFilterStatus = new ComboBox
        {
            Width = 152,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(StatusOption.Label),
            ValueMember = nameof(StatusOption.Value),
            DataSource = new List<StatusOption>
            {
                new(null, "Tất cả trạng thái"),
                new((int)PrescriptionStatus.Pending, "Chờ cấp phát (Pending)"),
                new((int)PrescriptionStatus.Fulfilled, "Đã cấp phát (Fulfilled)"),
                new((int)PrescriptionStatus.Expired, "Hết hạn (Expired)"),
                new((int)PrescriptionStatus.Cancelled, "Đã hủy (Cancelled)")
            }
        };

        _txtFilterKeyword = new TextBox { Width = 180, PlaceholderText = "Mã đơn, bác sĩ, chẩn đoán..." };
        _txtFilterKeyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadPrescriptionGrid();
            }
        };

        _btnFilter = new Button { Text = "Lọc đơn Rx", Width = 98 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadPrescriptionGrid();

        _btnNewDocument = new Button { Text = "+ Lập đơn Rx mới", Width = 136 };
        UITheme.StyleSecondaryButton(_btnNewDocument);
        _btnNewDocument.Click += (_, _) => StartNewPrescription();

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_dtpFilterFrom);
        flow.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        flow.Controls.Add(_dtpFilterTo);
        flow.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        flow.Controls.Add(_cboFilterStatus);
        flow.Controls.Add(_txtFilterKeyword);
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
            Width = 445,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(masterCard);

        var lblHeader = new Label
        {
            Text = "DANH SÁCH ĐƠN THUỐC BÁC SĨ (RX)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _dgvDonThuoc = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvDonThuoc);

        _dgvDonThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.Id), Visible = false });
        _dgvDonThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.MaDonThuoc), HeaderText = "Mã đơn", FillWeight = 90 });
        _dgvDonThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.TenKhachHang), HeaderText = "Khách hàng", FillWeight = 110 });
        _dgvDonThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.BacSiKeDon), HeaderText = "Bác sĩ", FillWeight = 95 });

        var colIssue = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.NgayKeDon), HeaderText = "Ngày kê", FillWeight = 76 };
        UIFormatHelper.ConfigureDateColumn(colIssue);
        _dgvDonThuoc.Columns.Add(colIssue);

        var colExp = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.NgayHetHanDon), HeaderText = "Hạn đơn", FillWeight = 76 };
        UIFormatHelper.ConfigureDateColumn(colExp);
        _dgvDonThuoc.Columns.Add(colExp);

        _dgvDonThuoc.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 78 });

        _dgvDonThuoc.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvDonThuoc.RowPrePaint += OnMasterRowPrePaint;

        masterCard.Controls.Add(_dgvDonThuoc);
        masterCard.Controls.Add(lblHeader);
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

        // 1. Header section
        var headerGroup = new Panel { Dock = DockStyle.Top, Height = 205 };
        var lblHeaderTitle = new Label
        {
            Text = "THÔNG TIN ĐƠN THUỐC RX (HIỆU LỰC TỐI ĐA 5 NGÀY — BR06)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 26
        };

        var headerTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            AutoSize = true
        };
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _txtMaDonThuoc = new TextBox { Dock = DockStyle.Fill };
        _cboKhachHang = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboKhachHang.SelectedIndexChanged += (_, _) => UpdateCustomerAllergyBanner();

        _txtBacSi = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "BS. Nguyễn Văn A" };
        _txtCoSoYTe = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "BV Bạch Mai / PK Đa khoa..." };
        _txtChanDoan = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Chẩn đoán bệnh..." };

        _dtpNgayKeDon = CreateDatePicker(DateTime.Today, 120);
        _dtpNgayKeDon.Dock = DockStyle.Fill;
        _dtpNgayKeDon.ValueChanged += (_, _) => UpdateExpiryPreview();

        _txtNgayHetHan = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = UITheme.Background
        };

        _txtGhiChu = new TextBox { Dock = DockStyle.Fill };
        _lblTrangThai = new Label
        {
            Text = "Lập mới (Pending)",
            AutoSize = true,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã đơn (*):", _txtMaDonThuoc, "Khách hàng (*):", _cboKhachHang);
        AddHeaderRow(headerTable, 1, "Bác sĩ (*):", _txtBacSi, "Cơ sở y tế (*):", _txtCoSoYTe);
        AddHeaderRow(headerTable, 2, "Ngày kê (*):", _dtpNgayKeDon, "Hạn đơn (+5 ngày):", _txtNgayHetHan);
        AddHeaderRow(headerTable, 3, "Chẩn đoán (*):", _txtChanDoan, "Trạng thái:", _lblTrangThai);
        AddHeaderRow(headerTable, 4, "Ghi chú:", _txtGhiChu, string.Empty, new Label { AutoSize = true });

        _lblAllergyWarning = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Danger,
            BackColor = UITheme.LowStockRowBackground,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            Visible = false
        };

        headerGroup.Controls.Add(_lblAllergyWarning);
        headerGroup.Controls.Add(headerTable);
        headerGroup.Controls.Add(lblHeaderTitle);

        // 2. Detail line editor bar
        var linePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 112,
            Padding = new Padding(0, 6, 0, 6)
        };

        var lblDetailTitle = new Label
        {
            Text = "CHI TIẾT THUỐC KÊ ĐƠN (CHỈ LỌC THUỐC RX — IsPrescriptionOnly = true)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 22
        };

        var lineTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            AutoSize = true
        };
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        _cboThuocRx = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _nudSoLuongKe = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 10_000,
            Value = 10,
            TextAlign = HorizontalAlignment.Right
        };
        _txtLieuDung = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: Uống 1 viên x 2 lần/ngày sau ăn" };
        _txtCachDung = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Ghi chú thêm (tùy chọn)" };

        AddHeaderRow(lineTable, 0, "Thuốc Rx (*):", _cboThuocRx, "SL kê (*):", _nudSoLuongKe);
        AddHeaderRow(lineTable, 1, "Liều dùng (*):", _txtLieuDung, "Cách dùng:", _txtCachDung);

        var lineButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm thuốc", Width = 112, Height = 30 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddLineItem();

        _btnUpdateLine = new Button { Text = "Cập nhật dòng", Width = 116, Height = 30 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateSelectedLineItem();

        _btnRemoveLine = new Button { Text = "Xóa dòng", Width = 92, Height = 30 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveSelectedLineItem();

        lineButtons.Controls.Add(_btnAddLine);
        lineButtons.Controls.Add(_btnUpdateLine);
        lineButtons.Controls.Add(_btnRemoveLine);

        linePanel.Controls.Add(lineButtons);
        linePanel.Controls.Add(lineTable);
        linePanel.Controls.Add(lblDetailTitle);

        // 3. Footer actions
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            Padding = new Padding(0, 8, 0, 0)
        };

        _lblDetailSummary = new Label
        {
            Dock = DockStyle.Left,
            Width = 280,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Số dòng Rx: 0 | Tổng SL kê: 0"
        };

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 420,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _btnSavePrescription = new Button { Text = "Lưu đơn thuốc Rx", Width = 148 };
        UITheme.StylePrimaryButton(_btnSavePrescription);
        _btnSavePrescription.Click += (_, _) => SavePrescription();

        _btnMarkExpired = new Button { Text = "Đánh dấu hết hạn", Width = 136, Enabled = false };
        UITheme.StyleSecondaryButton(_btnMarkExpired);
        _btnMarkExpired.Click += (_, _) => MarkSelectedExpired();

        _btnCancelPrescription = new Button { Text = "Hủy đơn Rx", Width = 110, Enabled = false };
        UITheme.StyleDangerButton(_btnCancelPrescription);
        _btnCancelPrescription.Click += (_, _) => CancelSelectedPrescription();

        actionFlow.Controls.Add(_btnSavePrescription);
        actionFlow.Controls.Add(_btnCancelPrescription);
        actionFlow.Controls.Add(_btnMarkExpired);

        footerPanel.Controls.Add(_lblDetailSummary);
        footerPanel.Controls.Add(actionFlow);

        // 4. Detail DataGridView
        _dgvChiTiet = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvChiTiet);

        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.ThuocId), Visible = false });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 72 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.TenThuoc), HeaderText = "Tên thuốc Rx", FillWeight = 135 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.HoatChat), HeaderText = "Hoạt chất", FillWeight = 105 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.DonViTinh), HeaderText = "ĐVT", FillWeight = 55 });

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.SoLuongKe), HeaderText = "SL kê", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvChiTiet.Columns.Add(colQty);

        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.LieuDung), HeaderText = "Liều dùng", FillWeight = 140 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.GhiChuCachDung), HeaderText = "Cách dùng", FillWeight = 100 });

        _dgvChiTiet.SelectionChanged += (_, _) => OnDetailSelectionChanged();

        editorCard.Controls.Add(_dgvChiTiet);
        editorCard.Controls.Add(footerPanel);
        editorCard.Controls.Add(linePanel);
        editorCard.Controls.Add(headerGroup);
        return editorCard;
    }

    private static DateTimePicker CreateDatePicker(DateTime value, int width)
    {
        return new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = value,
            Width = width
        };
    }

    private static void AddHeaderRow(
        TableLayoutPanel table,
        int rowIndex,
        string label1,
        Control input1,
        string label2,
        Control input2)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var l1 = new Label { Text = label1, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 5, 4, 5) };
        var l2 = new Label { Text = label2, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(10, 5, 4, 5) };
        input1.Margin = new Padding(0, 3, 12, 3);
        input2.Margin = new Padding(0, 3, 12, 3);

        table.Controls.Add(l1, 0, rowIndex);
        table.Controls.Add(input1, 1, rowIndex);
        table.Controls.Add(l2, 2, rowIndex);
        table.Controls.Add(input2, 3, rowIndex);
    }

    private void LoadReferenceData()
    {
        try
        {
            IReadOnlyList<KhachHang> customers = _customerService.Search(isActive: true);
            List<CustomerOption> customerOptions = customers
                .Select(c => new CustomerOption(
                    c.Id,
                    c.MaKhachHang,
                    c.HoTen,
                    c.TienSuDiUng,
                    $"[{c.MaKhachHang}] {c.HoTen}{(string.IsNullOrWhiteSpace(c.SoDienThoai) ? string.Empty : $" - {c.SoDienThoai}")}"))
                .ToList();

            _customerOptionsById = customerOptions.ToDictionary(x => x.Id);
            _cboKhachHang.DisplayMember = nameof(CustomerOption.DisplayName);
            _cboKhachHang.ValueMember = nameof(CustomerOption.Id);
            _cboKhachHang.DataSource = customerOptions;

            // Chỉ lọc thuốc kê đơn (IsPrescriptionOnly = true) qua IInventoryQueryService (ISP TV1↔TV2)
            IReadOnlyList<ThuocSummaryDto> rxDrugs = _inventoryQueryService.SearchAvailableDrugs(isPrescriptionOnly: true);
            List<RxDrugOption> drugOptions = rxDrugs
                .Select(d => new RxDrugOption(
                    d.ThuocId,
                    d.MaThuoc,
                    d.TenThuoc,
                    d.HoatChat,
                    d.DonViTinh,
                    d.TongTonKhaDung,
                    $"[{d.MaThuoc}] {d.TenThuoc} ({d.HoatChat}) | Tồn: {UIFormatHelper.FormatNumber(d.TongTonKhaDung)}"))
                .ToList();

            _rxDrugsById = drugOptions.ToDictionary(x => x.Id);
            _cboThuocRx.DisplayMember = nameof(RxDrugOption.DisplayName);
            _cboThuocRx.ValueMember = nameof(RxDrugOption.Id);
            _cboThuocRx.DataSource = drugOptions;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadPrescriptionGrid()
    {
        try
        {
            PrescriptionStatus? statusFilter = _cboFilterStatus.SelectedItem is StatusOption { Value: int statusVal }
                ? (PrescriptionStatus)statusVal
                : null;

            IReadOnlyList<DonThuoc> list = _prescriptionService.Search(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                trangThai: statusFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = list.Select(dt => new PrescriptionMasterRow(
                Id: dt.Id,
                MaDonThuoc: dt.MaDonThuoc,
                KhachHangId: dt.KhachHangId,
                TenKhachHang: _customerOptionsById.TryGetValue(dt.KhachHangId, out var c) ? c.HoTen : $"KH #{dt.KhachHangId}",
                BacSiKeDon: dt.BacSiKeDon,
                CoSoYTe: dt.CoSoYTe,
                NgayKeDon: dt.NgayKeDon,
                NgayHetHanDon: dt.NgayHetHanDon,
                SoDongThuoc: dt.ChiTiet.Count,
                TrangThaiValue: dt.TrangThaiDon,
                TrangThai: FormatStatusLabel(dt.TrangThaiDon))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvDonThuoc.DataSource = new BindingList<PrescriptionMasterRow>(rows);
                _dgvDonThuoc.ClearSelection();
            }
            finally
            {
                _isBindingMaster = false;
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void StartNewPrescription()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedDonThuocId = null;
        _selectedStatus = PrescriptionStatus.Pending;
        _selectedDetailDrugId = null;
        _workingLines.Clear();

        _txtMaDonThuoc.Text = $"DT-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtBacSi.Text = string.Empty;
        _txtCoSoYTe.Text = string.Empty;
        _txtChanDoan.Text = string.Empty;
        _dtpNgayKeDon.Value = DateTime.Today;
        _txtGhiChu.Text = string.Empty;
        _nudSoLuongKe.Value = 10;
        _txtLieuDung.Text = string.Empty;
        _txtCachDung.Text = string.Empty;

        _lblTrangThai.Text = "Lập mới (Pending)";
        _lblTrangThai.ForeColor = UITheme.Primary;

        UpdateExpiryPreview();
        UpdateCustomerAllergyBanner();
        BindDetailGrid();
        UpdateEditorState();
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvDonThuoc.CurrentRow?.DataBoundItem is not PrescriptionMasterRow masterRow)
        {
            return;
        }

        try
        {
            DonThuoc? doc = _prescriptionService.GetById(masterRow.Id);
            if (doc is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);
            _selectedDonThuocId = doc.Id;
            _selectedStatus = doc.TrangThaiDon;
            _selectedDetailDrugId = null;

            _txtMaDonThuoc.Text = doc.MaDonThuoc;
            SelectCustomerOption(doc.KhachHangId);
            _txtBacSi.Text = doc.BacSiKeDon;
            _txtCoSoYTe.Text = doc.CoSoYTe;
            _txtChanDoan.Text = doc.ChanDoan;
            _dtpNgayKeDon.Value = doc.NgayKeDon;
            _txtNgayHetHan.Text = UIFormatHelper.FormatDate(doc.NgayHetHanDon);
            _txtGhiChu.Text = doc.GhiChu ?? string.Empty;

            _lblTrangThai.Text = FormatStatusLabel(doc.TrangThaiDon);
            _lblTrangThai.ForeColor = doc.TrangThaiDon switch
            {
                PrescriptionStatus.Pending => UITheme.Primary,
                PrescriptionStatus.Fulfilled => UITheme.Success,
                _ => UITheme.Danger
            };

            _workingLines.Clear();
            foreach (ChiTietDonThuoc line in doc.ChiTiet)
            {
                RxDrugOption? drug = _rxDrugsById.GetValueOrDefault(line.ThuocId);
                ThuocSummaryDto? fallback = drug is null ? _inventoryQueryService.GetDrugInfo(line.ThuocId) : null;

                _workingLines.Add(new PrescriptionDetailRow(
                    ThuocId: line.ThuocId,
                    MaThuoc: drug?.MaThuoc ?? fallback?.MaThuoc ?? $"TH{line.ThuocId:D3}",
                    TenThuoc: drug?.TenThuoc ?? fallback?.TenThuoc ?? $"Thuốc #{line.ThuocId}",
                    HoatChat: drug?.HoatChat ?? fallback?.HoatChat ?? string.Empty,
                    DonViTinh: drug?.DonViTinh ?? fallback?.DonViTinh ?? string.Empty,
                    SoLuongKe: line.SoLuongKe,
                    LieuDung: line.LieuDung,
                    GhiChuCachDung: line.GhiChuCachDung ?? string.Empty));
            }

            UpdateCustomerAllergyBanner();
            BindDetailGrid();
            UpdateEditorState();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnMasterRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvDonThuoc.Rows.Count)
        {
            return;
        }

        if (_dgvDonThuoc.Rows[e.RowIndex].DataBoundItem is not PrescriptionMasterRow row)
        {
            return;
        }

        if (row.TrangThaiValue is PrescriptionStatus.Expired or PrescriptionStatus.Cancelled)
        {
            _dgvDonThuoc.Rows[e.RowIndex].DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FEE2E2");
        }
        else if (row.TrangThaiValue == PrescriptionStatus.Pending && DateTime.Today > row.NgayHetHanDon.Date)
        {
            _dgvDonThuoc.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvChiTiet.CurrentRow?.DataBoundItem is not PrescriptionDetailRow row)
        {
            return;
        }

        _selectedDetailDrugId = row.ThuocId;
        SelectRxDrugOption(row.ThuocId);
        _nudSoLuongKe.Value = Math.Clamp(row.SoLuongKe, (int)_nudSoLuongKe.Minimum, (int)_nudSoLuongKe.Maximum);
        _txtLieuDung.Text = row.LieuDung;
        _txtCachDung.Text = row.GhiChuCachDung;
    }

    private void AddLineItem()
    {
        if (_selectedDonThuocId.HasValue)
        {
            return;
        }

        if (!ValidateDetailLineLayer1(out RxDrugOption? drug, out int qty))
        {
            return;
        }

        if (_workingLines.Any(x => x.ThuocId == drug!.Id))
        {
            MessageBox.Show($"Thuốc '{drug!.TenThuoc}' đã có trong đơn. Hãy dùng nút 'Cập nhật dòng'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _workingLines.Add(new PrescriptionDetailRow(
            ThuocId: drug!.Id,
            MaThuoc: drug.MaThuoc,
            TenThuoc: drug.TenThuoc,
            HoatChat: drug.HoatChat,
            DonViTinh: drug.DonViTinh,
            SoLuongKe: qty,
            LieuDung: _txtLieuDung.Text.Trim(),
            GhiChuCachDung: _txtCachDung.Text.Trim()));

        _txtLieuDung.Clear();
        _txtCachDung.Clear();
        BindDetailGrid();
    }

    private void UpdateSelectedLineItem()
    {
        if (_selectedDonThuocId.HasValue || !_selectedDetailDrugId.HasValue)
        {
            return;
        }

        if (!ValidateDetailLineLayer1(out RxDrugOption? drug, out int qty))
        {
            return;
        }

        int index = _workingLines.FindIndex(x => x.ThuocId == _selectedDetailDrugId.Value);
        if (index < 0)
        {
            return;
        }

        if (drug!.Id != _selectedDetailDrugId.Value && _workingLines.Any(x => x.ThuocId == drug.Id))
        {
            MessageBox.Show($"Thuốc '{drug.TenThuoc}' đã tồn tại ở dòng khác.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _workingLines[index] = new PrescriptionDetailRow(
            ThuocId: drug.Id,
            MaThuoc: drug.MaThuoc,
            TenThuoc: drug.TenThuoc,
            HoatChat: drug.HoatChat,
            DonViTinh: drug.DonViTinh,
            SoLuongKe: qty,
            LieuDung: _txtLieuDung.Text.Trim(),
            GhiChuCachDung: _txtCachDung.Text.Trim());

        BindDetailGrid();
    }

    private void RemoveSelectedLineItem()
    {
        if (_selectedDonThuocId.HasValue || !_selectedDetailDrugId.HasValue)
        {
            return;
        }

        _workingLines.RemoveAll(x => x.ThuocId == _selectedDetailDrugId.Value);
        _selectedDetailDrugId = null;
        BindDetailGrid();
    }

    private void SavePrescription()
    {
        if (_selectedDonThuocId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool ok = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaDonThuoc, "Mã đơn thuốc");
        ok &= FormValidationHelper.RequireComboSelected(_errorProvider, _cboKhachHang, "khách hàng");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtBacSi, "Tên bác sĩ kê đơn");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtCoSoYTe, "Cơ sở y tế");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtChanDoan, "Chẩn đoán");

        if (!ok)
        {
            return;
        }

        if (_workingLines.Count == 0)
        {
            MessageBox.Show("Đơn thuốc Rx phải có ít nhất một dòng thuốc kê đơn.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_cboKhachHang.SelectedItem is not CustomerOption selectedCustomer)
        {
            return;
        }

        var items = _workingLines
            .Select(line => new PrescriptionItemInput(line.ThuocId, line.SoLuongKe, line.LieuDung, line.GhiChuCachDung))
            .ToList();

        try
        {
            DonThuoc created = _prescriptionService.CreatePrescription(
                maDonThuoc: _txtMaDonThuoc.Text.Trim(),
                khachHangId: selectedCustomer.Id,
                bacSiKeDon: _txtBacSi.Text.Trim(),
                coSoYTe: _txtCoSoYTe.Text.Trim(),
                chanDoan: _txtChanDoan.Text.Trim(),
                ngayKeDon: _dtpNgayKeDon.Value.Date,
                items: items,
                ghiChu: _txtGhiChu.Text.Trim());

            MessageBox.Show(
                $"Đã tiếp nhận đơn thuốc Rx '{created.MaDonThuoc}' (hạn hiệu lực đến {UIFormatHelper.FormatDate(created.NgayHetHanDon)}).",
                "Thành công",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadPrescriptionGrid();
            StartNewPrescription();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ (BR06/BR07)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MarkSelectedExpired()
    {
        if (!_selectedDonThuocId.HasValue)
        {
            return;
        }

        try
        {
            DonThuoc updated = _prescriptionService.MarkExpiredIfOverdue(_selectedDonThuocId.Value, DateTime.Now);
            MessageBox.Show($"Đã đánh dấu đơn '{updated.MaDonThuoc}' hết hạn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadPrescriptionGrid();
            StartNewPrescription();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CancelSelectedPrescription()
    {
        if (!_selectedDonThuocId.HasValue)
        {
            return;
        }

        string? reason = PromptReason("Hủy đơn thuốc Rx", "Nhập lý do hủy đơn thuốc:");
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        try
        {
            DonThuoc updated = _prescriptionService.CancelPrescription(_selectedDonThuocId.Value, reason);
            MessageBox.Show($"Đã hủy đơn thuốc Rx '{updated.MaDonThuoc}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadPrescriptionGrid();
            StartNewPrescription();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private bool ValidateDetailLineLayer1(out RxDrugOption? drug, out int qty)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        drug = _cboThuocRx.SelectedItem as RxDrugOption;
        bool ok = drug is not null;
        if (!ok)
        {
            _errorProvider.SetError(_cboThuocRx, "Vui lòng chọn thuốc Rx.");
        }

        ok &= FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuongKe, "Số lượng kê", out qty);
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtLieuDung, "Liều dùng");
        return ok;
    }

    private void BindDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvChiTiet.DataSource = new BindingList<PrescriptionDetailRow>(_workingLines.ToList());
            _dgvChiTiet.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        int totalQty = _workingLines.Sum(x => x.SoLuongKe);
        _lblDetailSummary.Text = $"Số dòng Rx: {UIFormatHelper.FormatNumber(_workingLines.Count)} | Tổng SL kê: {UIFormatHelper.FormatNumber(totalQty)}";
    }

    private void UpdateExpiryPreview()
    {
        DateTime expiry = _dtpNgayKeDon.Value.Date.AddDays(DonThuoc.DefaultValidityDays);
        _txtNgayHetHan.Text = UIFormatHelper.FormatDate(expiry);
    }

    private void UpdateCustomerAllergyBanner()
    {
        if (_cboKhachHang.SelectedItem is CustomerOption c && !string.IsNullOrWhiteSpace(c.TienSuDiUng))
        {
            _lblAllergyWarning.Text = $"CẢNH BÁO DỊ ỨNG (BR07) — {c.HoTen}: {c.TienSuDiUng}";
            _lblAllergyWarning.Visible = true;
        }
        else
        {
            _lblAllergyWarning.Visible = false;
        }
    }

    private void UpdateEditorState()
    {
        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.Pharmacist);
        bool isNewMode = !_selectedDonThuocId.HasValue;
        bool isPendingExisting = _selectedDonThuocId.HasValue && _selectedStatus == PrescriptionStatus.Pending;

        _txtMaDonThuoc.ReadOnly = !isNewMode;
        _cboKhachHang.Enabled = isNewMode;
        _txtBacSi.ReadOnly = !isNewMode;
        _txtCoSoYTe.ReadOnly = !isNewMode;
        _txtChanDoan.ReadOnly = !isNewMode;
        _dtpNgayKeDon.Enabled = isNewMode;
        _txtGhiChu.ReadOnly = !isNewMode;

        _cboThuocRx.Enabled = isNewMode && canWrite;
        _nudSoLuongKe.Enabled = isNewMode && canWrite;
        _txtLieuDung.Enabled = isNewMode && canWrite;
        _txtCachDung.Enabled = isNewMode && canWrite;
        _btnAddLine.Enabled = isNewMode && canWrite;
        _btnUpdateLine.Enabled = isNewMode && canWrite;
        _btnRemoveLine.Enabled = isNewMode && canWrite;

        _btnSavePrescription.Enabled = isNewMode && canWrite;
        _btnMarkExpired.Enabled = isPendingExisting && canWrite;
        _btnCancelPrescription.Enabled = isPendingExisting && canWrite;
    }

    private void SelectCustomerOption(int khachHangId)
    {
        for (int i = 0; i < _cboKhachHang.Items.Count; i++)
        {
            if (_cboKhachHang.Items[i] is CustomerOption opt && opt.Id == khachHangId)
            {
                _cboKhachHang.SelectedIndex = i;
                return;
            }
        }
    }

    private void SelectRxDrugOption(int thuocId)
    {
        for (int i = 0; i < _cboThuocRx.Items.Count; i++)
        {
            if (_cboThuocRx.Items[i] is RxDrugOption opt && opt.Id == thuocId)
            {
                _cboThuocRx.SelectedIndex = i;
                return;
            }
        }
    }

    private static string FormatStatusLabel(PrescriptionStatus status)
    {
        return status switch
        {
            PrescriptionStatus.Pending => "Chờ cấp phát",
            PrescriptionStatus.Fulfilled => "Đã cấp phát",
            PrescriptionStatus.Expired => "Quá hạn",
            PrescriptionStatus.Cancelled => "Đã hủy",
            _ => status.ToString()
        };
    }

    private static string? PromptReason(string title, string promptText)
    {
        using var dialog = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(420, 150)
        };
        UITheme.ApplyFormStyle(dialog);

        var lbl = new Label { Text = promptText, Dock = DockStyle.Top, Height = 26, Padding = new Padding(12, 8, 12, 0) };
        var txt = new TextBox { Left = 14, Top = 38, Width = 390 };
        var btnOk = new Button { Text = "Xác nhận", Left = 206, Top = 96, Width = 96, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Hủy bỏ", Left = 308, Top = 96, Width = 96, DialogResult = DialogResult.Cancel };
        UITheme.StylePrimaryButton(btnOk);
        UITheme.StyleSecondaryButton(btnCancel);

        dialog.Controls.AddRange([lbl, txt, btnOk, btnCancel]);
        dialog.AcceptButton = btnOk;
        dialog.CancelButton = btnCancel;

        return dialog.ShowDialog() == DialogResult.OK ? txt.Text.Trim() : null;
    }
}
