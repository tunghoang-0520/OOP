using System.ComponentModel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Nghiệp vụ Kiểm kê &amp; Xuất hủy lô thuốc Master-Detail #2 (UC03, BR04 — chỉ Admin được duyệt).
/// Tự nạp DonGiaVonLichSu theo lô, tính tổng giá trị thiệt hại tức thì và phân quyền RBAC rõ ràng.
/// </summary>
public sealed class frm_nv_KiemKeXuatHuy : Form
{
    private sealed record BatchOption(
        int LoThuocId,
        string MaThuoc,
        string TenThuoc,
        string SoLo,
        DateTime HanSuDung,
        int SoLuongTon,
        decimal GiaNhapLichSu,
        string DisplayName);

    private sealed record StatusOption(int Value, string Label);

    private sealed record DisposalMasterRow(
        int Id,
        string MaPhieuXuatHuy,
        DateTime NgayLap,
        string LyDoHuy,
        int SoLo,
        decimal TongGiaTriThietHai,
        DocumentStatus TrangThaiValue,
        string TrangThai,
        DateTime? NgayDuyet);

    private sealed record DisposalDetailRow(
        int LoThuocId,
        string MaThuoc,
        string TenThuoc,
        string SoLo,
        DateTime? HanSuDung,
        int SoLuongHuy,
        decimal DonGiaVonLichSu,
        decimal GiaTriThietHai);

    private readonly StockDisposalService _disposalService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterStatus = null!;
    private Button _btnFilter = null!;
    private Button _btnNewDocument = null!;
    private DataGridView _dgvPhieuXuatHuy = null!;

    private TextBox _txtMaPhieu = null!;
    private DateTimePicker _dtpNgayLap = null!;
    private TextBox _txtLyDoHuy = null!;
    private TextBox _txtGhiChu = null!;
    private Label _lblTrangThai = null!;
    private Label _lblTongThietHai = null!;
    private Label _lblRbacHint = null!;

    private ComboBox _cboLoThuoc = null!;
    private Label _lblTonHienTai = null!;
    private Label _lblGiaVonLichSu = null!;
    private NumericUpDown _nudSoLuongHuy = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private Button _btnClearLine = null!;
    private DataGridView _dgvChiTiet = null!;

    private Button _btnSaveDraft = null!;
    private Button _btnApprove = null!;
    private Button _btnCancelDraft = null!;

    private readonly List<DisposalDetailRow> _workingLines = [];
    private Dictionary<int, BatchOption> _batchLookupById = new();
    private int? _selectedDisposalId;
    private DocumentStatus _currentStatus = DocumentStatus.Draft;
    private int? _selectedDetailBatchId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public frm_nv_KiemKeXuatHuy(StockDisposalService disposalService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(disposalService);
        ArgumentNullException.ThrowIfNull(userContext);

        _disposalService = disposalService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        LoadDisposableBatches();
        StartNewDocument();
        LoadDisposalGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Kiểm kê & Xuất hủy lô thuốc (UC03 — BR04)";
        MinimumSize = new Size(1120, 680);

        Panel filterCard = BuildFilterPanel();
        Panel contentPanel = new() { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        Panel masterCard = BuildMasterListCard();
        Panel editorCard = BuildEditorCard();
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

        _dtpFilterFrom = CreateDatePicker(DateTime.Today.AddMonths(-2), 115);
        _dtpFilterTo = CreateDatePicker(DateTime.Today, 115);
        _cboFilterStatus = new ComboBox { Width = 165, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus.DisplayMember = nameof(StatusOption.Label);
        _cboFilterStatus.ValueMember = nameof(StatusOption.Value);
        _cboFilterStatus.DataSource = new List<StatusOption>
        {
            new(-1, "(Tất cả trạng thái)"),
            new((int)DocumentStatus.Draft, "Nháp (Chờ Admin duyệt)"),
            new((int)DocumentStatus.Completed, "Đã duyệt xuất hủy"),
            new((int)DocumentStatus.Cancelled, "Đã hủy phiếu")
        };

        _btnFilter = new Button { Text = "Lọc phiếu", Width = 98 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadDisposalGrid();

        _btnNewDocument = new Button { Text = "+ Lập phiếu hủy", Width = 132 };
        UITheme.StyleSecondaryButton(_btnNewDocument);
        _btnNewDocument.Click += (_, _) => StartNewDocument();

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpFilterFrom);
        flow.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_dtpFilterTo);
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
            Width = 445,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(masterCard);

        var lblTitle = new Label
        {
            Text = "DANH SÁCH PHIẾU XUẤT HỦY",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _dgvPhieuXuatHuy = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvPhieuXuatHuy);
        ConfigureMasterColumns();
        _dgvPhieuXuatHuy.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvPhieuXuatHuy.CellFormatting += OnMasterCellFormatting;

        masterCard.Controls.Add(_dgvPhieuXuatHuy);
        masterCard.Controls.Add(lblTitle);
        return masterCard;
    }

    private Panel BuildEditorCard()
    {
        var editorCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        UITheme.StyleCardPanel(editorCard);

        Panel headerPanel = BuildHeaderEditorPanel();
        Panel lineInputPanel = BuildLineInputPanel();
        Panel footerPanel = BuildActionFooterPanel();

        var gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 6) };
        _dgvChiTiet = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvChiTiet);
        ConfigureDetailColumns();
        _dgvChiTiet.SelectionChanged += (_, _) => OnDetailSelectionChanged();
        gridPanel.Controls.Add(_dgvChiTiet);

        editorCard.Controls.Add(gridPanel);
        editorCard.Controls.Add(footerPanel);
        editorCard.Controls.Add(lineInputPanel);
        editorCard.Controls.Add(headerPanel);
        return editorCard;
    }

    private Panel BuildHeaderEditorPanel()
    {
        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 152 };

        var lblTitle = new Label
        {
            Text = "THÔNG TIN BIÊN BẢN KIỂM KÊ & XUẤT HỦY",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 26
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            ColumnCount = 4,
            RowCount = 3
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        _txtMaPhieu = new TextBox { Dock = DockStyle.Fill };
        _dtpNgayLap = CreateDatePicker(DateTime.Today, 140);
        _dtpNgayLap.Dock = DockStyle.Fill;
        _txtLyDoHuy = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: Thuốc hết hạn sử dụng / Hư hỏng bảo quản" };
        _txtGhiChu = new TextBox { Dock = DockStyle.Fill };
        _lblTrangThai = new Label
        {
            Text = "Nháp (Draft)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary
        };
        _lblTongThietHai = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Danger
        };

        AddHeaderCell(table, 0, 0, "Mã phiếu (*):", _txtMaPhieu);
        AddHeaderCell(table, 2, 0, "Ngày lập (*):", _dtpNgayLap);
        AddHeaderCell(table, 0, 1, "Lý do hủy (*):", _txtLyDoHuy);
        AddHeaderCell(table, 2, 1, "Trạng thái:", _lblTrangThai);
        AddHeaderCell(table, 0, 2, "Ghi chú:", _txtGhiChu);
        AddHeaderCell(table, 2, 2, "Tổng thiệt hại:", _lblTongThietHai);

        _lblRbacHint = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            Font = UITheme.SmallFont,
            ForeColor = UITheme.Warning,
            TextAlign = ContentAlignment.MiddleLeft
        };

        headerPanel.Controls.Add(_lblRbacHint);
        headerPanel.Controls.Add(table);
        headerPanel.Controls.Add(lblTitle);
        return headerPanel;
    }

    private Panel BuildLineInputPanel()
    {
        var linePanel = new Panel { Dock = DockStyle.Top, Height = 126, Padding = new Padding(0, 6, 0, 4) };

        var lblSection = new Label
        {
            Text = "CHI TIẾT LÔ THUỐC XUẤT HỦY (Tự nạp đơn giá vốn lịch sử theo lô)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 22
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 60,
            ColumnCount = 4,
            RowCount = 2
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));

        _cboLoThuoc = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboLoThuoc.SelectedIndexChanged += (_, _) => OnSelectedBatchChanged();

        _lblTonHienTai = new Label
        {
            Text = "0",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = UITheme.BoldFont,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UITheme.Background
        };

        _lblGiaVonLichSu = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = UITheme.BoldFont,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UITheme.Background
        };

        _nudSoLuongHuy = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 1_000_000,
            Value = 1,
            TextAlign = HorizontalAlignment.Right
        };

        grid.Controls.Add(new Label { Text = "Lô thuốc cần hủy (*)", AutoSize = true, Font = UITheme.SmallFont }, 0, 0);
        grid.Controls.Add(new Label { Text = "Tồn lô", AutoSize = true, Font = UITheme.SmallFont }, 1, 0);
        grid.Controls.Add(new Label { Text = "Giá vốn lịch sử", AutoSize = true, Font = UITheme.SmallFont }, 2, 0);
        grid.Controls.Add(new Label { Text = "SL xuất hủy (*)", AutoSize = true, Font = UITheme.SmallFont }, 3, 0);

        grid.Controls.Add(_cboLoThuoc, 0, 1);
        grid.Controls.Add(_lblTonHienTai, 1, 1);
        grid.Controls.Add(_lblGiaVonLichSu, 2, 1);
        grid.Controls.Add(_nudSoLuongHuy, 3, 1);

        var lineButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm lô", Width = 104 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddDetailLine();

        _btnUpdateLine = new Button { Text = "Cập nhật SL", Width = 112 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateDetailLine();

        _btnRemoveLine = new Button { Text = "Xóa lô", Width = 92 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveDetailLine();

        _btnClearLine = new Button { Text = "Làm trống", Width = 98 };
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

        _btnCancelDraft = new Button { Text = "Hủy nháp", Width = 110 };
        UITheme.StyleDangerButton(_btnCancelDraft);
        _btnCancelDraft.Click += (_, _) => CancelSelectedDraft();

        _btnApprove = new Button { Text = "Duyệt xuất hủy (Admin)", Width = 185 };
        UITheme.StylePrimaryButton(_btnApprove);
        _btnApprove.Click += (_, _) => ApproveSelectedDisposal();

        _btnSaveDraft = new Button { Text = "Lưu nháp", Width = 115 };
        UITheme.StyleSecondaryButton(_btnSaveDraft);
        _btnSaveDraft.Click += (_, _) => SaveDraft();

        footer.Controls.Add(_btnCancelDraft);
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
        _dgvPhieuXuatHuy.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.Id), Visible = false });
        _dgvPhieuXuatHuy.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.MaPhieuXuatHuy), HeaderText = "Mã phiếu", FillWeight = 90 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.NgayLap), HeaderText = "Ngày lập", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvPhieuXuatHuy.Columns.Add(colDate);

        _dgvPhieuXuatHuy.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.LyDoHuy), HeaderText = "Lý do hủy", FillWeight = 115 });

        var colCount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.SoLo), HeaderText = "Lô", FillWeight = 40 };
        UIFormatHelper.ConfigureIntegerColumn(colCount);
        _dgvPhieuXuatHuy.Columns.Add(colCount);

        var colLoss = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.TongGiaTriThietHai), HeaderText = "Thiệt hại", FillWeight = 92 };
        UIFormatHelper.ConfigureCurrencyColumn(colLoss);
        _dgvPhieuXuatHuy.Columns.Add(colLoss);

        _dgvPhieuXuatHuy.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.TrangThai), HeaderText = "Trạng thái", FillWeight = 72 });

        var colApproved = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.NgayDuyet), HeaderText = "Ngày duyệt", FillWeight = 85 };
        UIFormatHelper.ConfigureDateTimeColumn(colApproved);
        _dgvPhieuXuatHuy.Columns.Add(colApproved);
    }

    private void ConfigureDetailColumns()
    {
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 150 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.SoLo), HeaderText = "Số lô", FillWeight = 85 });

        var colHsd = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.HanSuDung), HeaderText = "HSD", FillWeight = 78 };
        UIFormatHelper.ConfigureDateColumn(colHsd);
        _dgvChiTiet.Columns.Add(colHsd);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.SoLuongHuy), HeaderText = "SL hủy", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvChiTiet.Columns.Add(colQty);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.DonGiaVonLichSu), HeaderText = "Giá vốn lịch sử", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        _dgvChiTiet.Columns.Add(colCost);

        var colLoss = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.GiaTriThietHai), HeaderText = "Giá trị thiệt hại", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colLoss);
        _dgvChiTiet.Columns.Add(colLoss);
    }

    private void LoadDisposableBatches()
    {
        try
        {
            IReadOnlyList<StockBatchReportRow> batches = _disposalService.GetDisposableBatches();
            DateTime today = DateTime.Today;

            var options = batches.Select(b =>
            {
                string tag = b.HanSuDung.Date <= today ? "[HẾT HẠN] " : string.Empty;
                string display = $"{tag}[{b.SoLo}] {b.TenThuoc} | HSD: {UIFormatHelper.FormatDate(b.HanSuDung)} | Tồn: {UIFormatHelper.FormatNumber(b.SoLuongTon)} | Vốn: {UIFormatHelper.FormatCurrencyPlain(b.GiaNhapLichSu)}";
                return new BatchOption(b.LoThuocId, b.MaThuoc, b.TenThuoc, b.SoLo, b.HanSuDung, b.SoLuongTon, b.GiaNhapLichSu, display);
            }).ToList();

            _batchLookupById = options.ToDictionary(b => b.LoThuocId);
            _cboLoThuoc.DisplayMember = nameof(BatchOption.DisplayName);
            _cboLoThuoc.ValueMember = nameof(BatchOption.LoThuocId);
            _cboLoThuoc.DataSource = options;
            OnSelectedBatchChanged();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp danh sách lô thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnSelectedBatchChanged()
    {
        if (_cboLoThuoc.SelectedItem is not BatchOption batch)
        {
            _lblTonHienTai.Text = "0";
            _lblGiaVonLichSu.Text = UIFormatHelper.FormatCurrency(0m);
            return;
        }

        _lblTonHienTai.Text = UIFormatHelper.FormatNumber(batch.SoLuongTon);
        _lblGiaVonLichSu.Text = UIFormatHelper.FormatCurrency(batch.GiaNhapLichSu);
        if (_selectedDetailBatchId is null || _selectedDetailBatchId.Value != batch.LoThuocId)
        {
            _nudSoLuongHuy.Value = Math.Clamp(batch.SoLuongTon, (int)_nudSoLuongHuy.Minimum, (int)_nudSoLuongHuy.Maximum);
        }
    }

    private void LoadDisposalGrid(int? selectId = null)
    {
        try
        {
            DocumentStatus? status = _cboFilterStatus.SelectedValue is int st && st >= 0 ? (DocumentStatus)st : null;
            IReadOnlyList<PhieuXuatHuy> docs = _disposalService.GetDisposals(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date.AddDays(1).AddSeconds(-1),
                trangThai: status);

            var rows = docs.Select(d => new DisposalMasterRow(
                Id: d.Id,
                MaPhieuXuatHuy: d.MaPhieuXuatHuy,
                NgayLap: d.NgayLap,
                LyDoHuy: d.LyDoHuy,
                SoLo: d.ChiTiet.Count,
                TongGiaTriThietHai: d.CalculateTotalAmount(),
                TrangThaiValue: d.TrangThai,
                TrangThai: FormatDocumentStatus(d.TrangThai),
                NgayDuyet: d.NgayDuyet)).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvPhieuXuatHuy.DataSource = new BindingList<DisposalMasterRow>(rows);
                if (selectId.HasValue)
                {
                    SelectMasterRowById(selectId.Value);
                }
                else
                {
                    _dgvPhieuXuatHuy.ClearSelection();
                }
            }
            finally
            {
                _isBindingMaster = false;
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tải danh sách xuất hủy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelectMasterRowById(int id)
    {
        foreach (DataGridViewRow gridRow in _dgvPhieuXuatHuy.Rows)
        {
            if (gridRow.DataBoundItem is DisposalMasterRow row && row.Id == id)
            {
                gridRow.Selected = true;
                _dgvPhieuXuatHuy.CurrentCell = gridRow.Cells[1];
                return;
            }
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvPhieuXuatHuy.CurrentRow?.DataBoundItem is not DisposalMasterRow row)
        {
            return;
        }

        try
        {
            PhieuXuatHuy? doc = _disposalService.GetDisposalById(row.Id);
            if (doc is null)
            {
                return;
            }

            BindDocumentToEditor(doc);
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp chi tiết xuất hủy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BindDocumentToEditor(PhieuXuatHuy doc)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedDisposalId = doc.Id;
        _currentStatus = doc.TrangThai;

        _txtMaPhieu.Text = doc.MaPhieuXuatHuy;
        _txtMaPhieu.ReadOnly = true;
        _dtpNgayLap.Value = doc.NgayLap;
        _txtLyDoHuy.Text = doc.LyDoHuy;
        _txtGhiChu.Text = doc.GhiChu ?? string.Empty;

        _workingLines.Clear();
        foreach (ChiTietXuatHuy line in doc.ChiTiet)
        {
            if (_batchLookupById.TryGetValue(line.LoThuocId, out BatchOption? batch))
            {
                _workingLines.Add(new DisposalDetailRow(
                    line.LoThuocId,
                    batch.MaThuoc,
                    batch.TenThuoc,
                    batch.SoLo,
                    batch.HanSuDung,
                    line.SoLuongHuy,
                    line.DonGiaVonLichSu,
                    line.GiaTriThietHai));
            }
            else
            {
                _workingLines.Add(new DisposalDetailRow(
                    line.LoThuocId,
                    $"#{line.LoThuocId}",
                    $"Lô thuốc #{line.LoThuocId} (đã xuất hủy)",
                    $"LOT#{line.LoThuocId}",
                    null,
                    line.SoLuongHuy,
                    line.DonGiaVonLichSu,
                    line.GiaTriThietHai));
            }
        }

        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void StartNewDocument()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedDisposalId = null;
        _currentStatus = DocumentStatus.Draft;

        _txtMaPhieu.Text = $"PXH-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtMaPhieu.ReadOnly = false;
        _dtpNgayLap.Value = DateTime.Today;
        _txtLyDoHuy.Text = string.Empty;
        _txtGhiChu.Text = string.Empty;

        _workingLines.Clear();
        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvChiTiet.CurrentRow?.DataBoundItem is not DisposalDetailRow row)
        {
            return;
        }

        _selectedDetailBatchId = row.LoThuocId;
        if (_batchLookupById.ContainsKey(row.LoThuocId))
        {
            _cboLoThuoc.SelectedValue = row.LoThuocId;
        }

        _nudSoLuongHuy.Value = Math.Clamp(row.SoLuongHuy, (int)_nudSoLuongHuy.Minimum, (int)_nudSoLuongHuy.Maximum);
        UpdateStatusAndPermissions();
    }

    private void AddDetailLine()
    {
        if (!TryValidateLineInput(out DisposalDetailRow? row) || row is null)
        {
            return;
        }

        if (_workingLines.Any(x => x.LoThuocId == row.LoThuocId))
        {
            _errorProvider.SetError(_cboLoThuoc, $"Lô '{row.SoLo}' đã có trong phiếu xuất hủy.");
            return;
        }

        _workingLines.Add(row);
        RefreshDetailGrid();
        ClearLineInputs();
    }

    private void UpdateDetailLine()
    {
        if (_selectedDetailBatchId is null)
        {
            MessageBox.Show("Vui lòng chọn một lô chi tiết cần sửa số lượng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!TryValidateLineInput(out DisposalDetailRow? updated) || updated is null)
        {
            return;
        }

        int targetIndex = _workingLines.FindIndex(x => x.LoThuocId == _selectedDetailBatchId.Value);
        if (targetIndex < 0)
        {
            return;
        }

        bool duplicate = _workingLines.Where((_, idx) => idx != targetIndex).Any(x => x.LoThuocId == updated.LoThuocId);
        if (duplicate)
        {
            _errorProvider.SetError(_cboLoThuoc, $"Lô '{updated.SoLo}' bị trùng trên dòng khác.");
            return;
        }

        _workingLines[targetIndex] = updated;
        RefreshDetailGrid();
        ClearLineInputs();
    }

    private void RemoveDetailLine()
    {
        if (_selectedDetailBatchId is null)
        {
            MessageBox.Show("Vui lòng chọn một dòng lô để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int removed = _workingLines.RemoveAll(x => x.LoThuocId == _selectedDetailBatchId.Value);
        if (removed > 0)
        {
            RefreshDetailGrid();
            ClearLineInputs();
        }
    }

    private void ClearLineInputs()
    {
        _selectedDetailBatchId = null;
        if (_cboLoThuoc.Items.Count > 0)
        {
            _cboLoThuoc.SelectedIndex = 0;
        }

        OnSelectedBatchChanged();
        _errorProvider.SetError(_cboLoThuoc, string.Empty);
        _errorProvider.SetError(_nudSoLuongHuy, string.Empty);
        UpdateStatusAndPermissions();
    }

    private bool TryValidateLineInput(out DisposalDetailRow? row)
    {
        row = null;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireComboSelected(_errorProvider, _cboLoThuoc, "lô thuốc")
            & FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuongHuy, "Số lượng xuất hủy", out int soLuongHuy);

        if (!valid || _cboLoThuoc.SelectedValue is not int loThuocId || !_batchLookupById.TryGetValue(loThuocId, out BatchOption? batch))
        {
            return false;
        }

        if (soLuongHuy > batch.SoLuongTon)
        {
            _errorProvider.SetError(_nudSoLuongHuy, $"Số lượng hủy ({soLuongHuy}) không được vượt tồn lô ({batch.SoLuongTon}).");
            return false;
        }

        decimal giaTriThietHai = soLuongHuy * batch.GiaNhapLichSu;
        row = new DisposalDetailRow(
            batch.LoThuocId,
            batch.MaThuoc,
            batch.TenThuoc,
            batch.SoLo,
            batch.HanSuDung,
            soLuongHuy,
            batch.GiaNhapLichSu,
            giaTriThietHai);
        return true;
    }

    private void RefreshDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvChiTiet.DataSource = new BindingList<DisposalDetailRow>([.. _workingLines]);
            _dgvChiTiet.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        decimal totalLoss = 0m;
        foreach (DisposalDetailRow item in _workingLines)
        {
            totalLoss += item.GiaTriThietHai;
        }

        _lblTongThietHai.Text = UIFormatHelper.FormatCurrency(totalLoss);
    }

    private void SaveDraft()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validHeader = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaPhieu, "Mã phiếu xuất hủy")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtLyDoHuy, "Lý do xuất hủy");
        if (!validHeader)
        {
            return;
        }

        if (_workingLines.Count == 0)
        {
            MessageBox.Show("Phiếu xuất hủy phải chọn ít nhất 1 lô thuốc.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            int userId = RoleGuard.RequireAuthenticatedUserId(_userContext);
            var doc = new PhieuXuatHuy(
                maPhieuXuatHuy: _txtMaPhieu.Text,
                ngayLap: _dtpNgayLap.Value.Date,
                nguoiLapId: userId,
                lyDoHuy: _txtLyDoHuy.Text,
                trangThai: DocumentStatus.Draft,
                ghiChu: _txtGhiChu.Text,
                id: _selectedDisposalId ?? 0);

            foreach (DisposalDetailRow line in _workingLines)
            {
                doc.AddLineItem(line.LoThuocId, line.SoLuongHuy, line.DonGiaVonLichSu);
            }

            if (_selectedDisposalId is null)
            {
                _selectedDisposalId = _disposalService.CreateDraft(doc);
                _currentStatus = DocumentStatus.Draft;
                _txtMaPhieu.ReadOnly = true;
                MessageBox.Show($"Đã lập phiếu xuất hủy nháp '{doc.MaPhieuXuatHuy}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _disposalService.UpdateDraft(doc);
                MessageBox.Show($"Đã cập nhật phiếu xuất hủy nháp '{doc.MaPhieuXuatHuy}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadDisposalGrid(_selectedDisposalId);
            UpdateStatusAndPermissions();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Không thể lưu phiếu xuất hủy", MessageBoxButtons.OK, icon);
        }
    }

    private void ApproveSelectedDisposal()
    {
        if (_selectedDisposalId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận duyệt xuất hủy phiếu '{_txtMaPhieu.Text}'? Tồn lô sẽ bị trừ vĩnh viễn.",
            "Xác nhận duyệt xuất hủy (Admin)",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _disposalService.ApproveDisposal(_selectedDisposalId.Value);
            MessageBox.Show($"Đã duyệt xuất hủy phiếu '{_txtMaPhieu.Text}' thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadDisposableBatches();
            LoadDisposalGrid(_selectedDisposalId);
            PhieuXuatHuy? refreshed = _disposalService.GetDisposalById(_selectedDisposalId.Value);
            if (refreshed is not null)
            {
                BindDocumentToEditor(refreshed);
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Từ chối / Lỗi duyệt xuất hủy", MessageBoxButtons.OK, icon);
        }
    }

    private void CancelSelectedDraft()
    {
        if (_selectedDisposalId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận hủy bỏ phiếu nháp '{_txtMaPhieu.Text}'?",
            "Xác nhận hủy nháp",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _disposalService.CancelDraft(_selectedDisposalId.Value, _txtGhiChu.Text);
            MessageBox.Show($"Đã hủy phiếu xuất hủy '{_txtMaPhieu.Text}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadDisposalGrid(_selectedDisposalId);
            PhieuXuatHuy? refreshed = _disposalService.GetDisposalById(_selectedDisposalId.Value);
            if (refreshed is not null)
            {
                BindDocumentToEditor(refreshed);
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBoxIcon icon = ex is UnauthorizedAccessDomainException ? MessageBoxIcon.Stop : MessageBoxIcon.Warning;
            MessageBox.Show(ex.Message, "Không thể hủy phiếu", MessageBoxButtons.OK, icon);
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
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        bool isDraft = _currentStatus == DocumentStatus.Draft;
        bool editableDraft = canWrite && isDraft;

        _txtMaPhieu.ReadOnly = !editableDraft || _selectedDisposalId.HasValue;
        _dtpNgayLap.Enabled = editableDraft;
        _txtLyDoHuy.ReadOnly = !editableDraft;
        _txtGhiChu.ReadOnly = !editableDraft;

        _cboLoThuoc.Enabled = editableDraft;
        _nudSoLuongHuy.Enabled = editableDraft;
        _btnAddLine.Enabled = editableDraft;
        _btnUpdateLine.Enabled = editableDraft && _selectedDetailBatchId is not null;
        _btnRemoveLine.Enabled = editableDraft && _selectedDetailBatchId is not null;
        _btnClearLine.Enabled = editableDraft;

        _btnNewDocument.Enabled = canWrite;
        _btnSaveDraft.Enabled = editableDraft;
        _btnCancelDraft.Enabled = editableDraft && _selectedDisposalId.HasValue;
        _btnApprove.Enabled = isAdmin && isDraft && _selectedDisposalId.HasValue;

        if (_userContext.IsAuthenticated && !isAdmin)
        {
            _lblRbacHint.Text = "Lưu ý RBAC (BR04): Tài khoản Kho chỉ lập/sửa/hủy nháp. Chỉ Quản trị viên (Admin) mới có quyền Duyệt xuất hủy.";
            _lblRbacHint.ForeColor = UITheme.Warning;
        }
        else if (isAdmin)
        {
            _lblRbacHint.Text = "Quyền Admin: Được phép lập phiếu và phê duyệt xuất hủy chính thức (BR04).";
            _lblRbacHint.ForeColor = UITheme.Success;
        }
        else
        {
            _lblRbacHint.Text = string.Empty;
        }
    }

    private void OnMasterCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvPhieuXuatHuy.Rows.Count)
        {
            return;
        }

        if (_dgvPhieuXuatHuy.Rows[e.RowIndex].DataBoundItem is not DisposalMasterRow row || e.CellStyle is null)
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
        DocumentStatus.Draft => "Nháp (Chờ duyệt)",
        DocumentStatus.Completed => "Đã duyệt hủy",
        DocumentStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };
}
