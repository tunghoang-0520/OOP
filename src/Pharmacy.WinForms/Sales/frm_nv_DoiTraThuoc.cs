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
/// Form Nghiệp vụ Quản lý Đổi Trả Thuốc [Master-Detail #5] (BFD 4.3, BR15).
/// - 0 SQL trong Form: nạp danh sách hóa đơn gốc Completed trong hạn &lt;= 7 ngày từ SalesService
///   và các dòng còn được phép trả từ ReturnExchangeService.
/// - Hoàn tất đổi trả gọi ReturnExchangeService.CreateAndCompleteReturn (ACID hoàn lô FEFO sang TV1 + trừ điểm KH).
/// </summary>
public sealed class frm_nv_DoiTraThuoc : Form
{
    private sealed record TypeOption(ReturnExchangeType? Value, string Label);
    private sealed record StatusOption(DocumentStatus? Value, string Label);

    private sealed record InvoiceOption(
        int Id,
        string MaHoaDon,
        DateTime NgayLap,
        string DisplayName);

    private sealed record ReturnableLineOption(
        int ThuocId,
        int LoThuocId,
        string MaThuoc,
        string TenThuoc,
        int SoLuongMua,
        int SoLuongDaTra,
        int SoLuongConDuocTra,
        decimal DonGiaHoanLichSu,
        string DisplayName);

    private sealed record ReturnMasterRow(
        int Id,
        string MaPhieuDoiTra,
        DateTime NgayLap,
        int HoaDonGocId,
        string LoaiGiaoDich,
        decimal TongTienHoan,
        DocumentStatus TrangThaiValue,
        string TrangThai);

    private sealed record ReturnDetailRow(
        int ThuocId,
        int LoThuocId,
        string MaThuoc,
        string TenThuoc,
        int SoLuongTra,
        decimal DonGiaHoanLichSu,
        decimal ThanhTienHoan,
        bool CoHoanKho,
        string HoanKhoText);

    private readonly ReturnExchangeService _returnService;
    private readonly SalesService _salesService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterType = null!;
    private ComboBox _cboFilterStatus = null!;
    private TextBox _txtFilterKeyword = null!;
    private Button _btnFilter = null!;
    private Button _btnNewReturn = null!;
    private DataGridView _dgvReturns = null!;

    private TextBox _txtMaPhieu = null!;
    private ComboBox _cboOriginalInvoice = null!;
    private ComboBox _cboReturnType = null!;
    private TextBox _txtLyDo = null!;
    private TextBox _txtGhiChu = null!;
    private Label _lblStatus = null!;

    private ComboBox _cboReturnableLine = null!;
    private NumericUpDown _nudSoLuongTra = null!;
    private CheckBox _chkCoHoanKho = null!;
    private Button _btnAddLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvLines = null!;

    private Label _lblTongTienHoan = null!;
    private Button _btnSubmitReturn = null!;
    private Button _btnCancelReturn = null!;

    private readonly List<ReturnDetailRow> _draftLines = [];
    private Dictionary<int, ThuocSummaryDto> _drugCache = new();
    private int? _selectedReturnId;
    private DocumentStatus _selectedStatus = DocumentStatus.Draft;
    private int? _selectedDetailBatchId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public frm_nv_DoiTraThuoc(
        ReturnExchangeService returnService,
        SalesService salesService,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(returnService);
        ArgumentNullException.ThrowIfNull(salesService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _returnService = returnService;
        _salesService = salesService;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        LoadReferenceData();
        StartNewReturn();
        LoadReturnHistoryGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Quản lý Đổi Trả Thuốc — Master-Detail #5 (BFD 4.3, BR15)";
        MinimumSize = new Size(1120, 660);

        // 1. Filter bar
        var filterBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(filterBar);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpFilterFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = new DateTime(2026, 9, 1),
            Width = 104
        };
        _dtpFilterTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = DateTime.Today.AddDays(1),
            Width = 104
        };

        _cboFilterType = new ComboBox
        {
            Width = 112,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TypeOption.Label),
            ValueMember = nameof(TypeOption.Value),
            DataSource = new List<TypeOption>
            {
                new(null, "Tất cả loại"),
                new(ReturnExchangeType.TraHang, "Trả hàng"),
                new(ReturnExchangeType.DoiHang, "Đổi hàng")
            }
        };

        _cboFilterStatus = new ComboBox
        {
            Width = 116,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(StatusOption.Label),
            ValueMember = nameof(StatusOption.Value),
            DataSource = new List<StatusOption>
            {
                new(null, "Mọi trạng thái"),
                new(DocumentStatus.Completed, "Hoàn tất"),
                new(DocumentStatus.Draft, "Nháp"),
                new(DocumentStatus.Cancelled, "Đã hủy")
            }
        };

        _txtFilterKeyword = new TextBox { Width = 170, PlaceholderText = "Mã phiếu, HĐ gốc, lý do..." };
        _btnFilter = new Button { Text = "Lọc", Width = 72 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadReturnHistoryGrid();

        _btnNewReturn = new Button { Text = "+ Lập phiếu đổi trả", Width = 152 };
        UITheme.StylePrimaryButton(_btnNewReturn);
        _btnNewReturn.Click += (_, _) => StartNewReturn();

        flow.Controls.AddRange(new Control[]
        {
            new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 7, 2, 0) },
            _dtpFilterFrom,
            new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(6, 7, 2, 0) },
            _dtpFilterTo,
            _cboFilterType,
            _cboFilterStatus,
            _txtFilterKeyword,
            _btnFilter,
            _btnNewReturn
        });
        filterBar.Controls.Add(flow);

        // 2. Main SplitContainer
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 430,
            Padding = new Padding(0, 10, 0, 0)
        };

        split.Panel1.Controls.Add(BuildMasterHistoryCard());
        split.Panel2.Controls.Add(BuildDetailEditorCard());

        Controls.Add(split);
        Controls.Add(filterBar);
    }

    private Panel BuildMasterHistoryCard()
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(card);

        var lblHeader = new Label
        {
            Text = "DANH SÁCH PHIẾU ĐỔI TRẢ",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 26
        };

        _dgvReturns = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvReturns);

        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.MaPhieuDoiTra), HeaderText = "Mã phiếu", FillWeight = 110 });
        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.NgayLap), HeaderText = "Ngày lập", FillWeight = 95 };
        UIFormatHelper.ConfigureDateTimeColumn(colDate);
        _dgvReturns.Columns.Add(colDate);
        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.LoaiGiaoDich), HeaderText = "Loại", FillWeight = 68 });
        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.TongTienHoan), HeaderText = "Tiền hoàn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvReturns.Columns.Add(colTotal);
        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.TrangThai), HeaderText = "TT", FillWeight = 72 });

        _dgvReturns.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvReturns.RowPrePaint += OnMasterRowPrePaint;

        card.Controls.Add(_dgvReturns);
        card.Controls.Add(lblHeader);
        return card;
    }

    private Panel BuildDetailEditorCard()
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        UITheme.StyleCardPanel(card);

        // Header
        var headerGroup = new Panel { Dock = DockStyle.Top, Height = 166 };
        var lblTitle = new Label
        {
            Text = "LẬP PHIẾU ĐỔI TRẢ THUỐC (BR15: HÓA ĐƠN COMPLETED ≤ 7 NGÀY, ACID HOÀN LÔ TV1)",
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
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _txtMaPhieu = new TextBox { Dock = DockStyle.Fill, MaxLength = 30 };

        _cboOriginalInvoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboOriginalInvoice.SelectedIndexChanged += (_, _) => OnOriginalInvoiceChanged();

        _cboReturnType = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TypeOption.Label),
            ValueMember = nameof(TypeOption.Value),
            DataSource = new List<TypeOption>
            {
                new(ReturnExchangeType.TraHang, "Trả hàng hoàn tiền"),
                new(ReturnExchangeType.DoiHang, "Đổi hàng")
            }
        };

        _txtLyDo = new TextBox { Dock = DockStyle.Fill, MaxLength = 300, PlaceholderText = "Bắt buộc nhập lý do đổi trả..." };
        _txtGhiChu = new TextBox { Dock = DockStyle.Fill, MaxLength = 400 };
        _lblStatus = new Label
        {
            Text = "Phiếu mới (Draft)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã phiếu (*):", _txtMaPhieu, "Loại GD (*):", _cboReturnType);
        AddHeaderRow(headerTable, 1, "Hóa đơn gốc (*):", _cboOriginalInvoice, "Trạng thái:", _lblStatus);
        AddHeaderRow(headerTable, 2, "Lý do (*):", _txtLyDo, "Ghi chú:", _txtGhiChu);

        headerGroup.Controls.Add(headerTable);
        headerGroup.Controls.Add(lblTitle);

        // Line editor
        var linePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            Padding = new Padding(0, 6, 0, 6)
        };

        var lblLinesTitle = new Label
        {
            Text = "CHỌN DÒNG THUỐC TRÊN HÓA ĐƠN GỐC (TỰ ĐỘNG TRỪ SL ĐÃ TRẢ TRƯỚC ĐÓ)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 22
        };

        var lineFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _cboReturnableLine = new ComboBox
        {
            Width = 370,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(0, 4, 8, 0)
        };
        _cboReturnableLine.SelectedIndexChanged += (_, _) => OnSelectedReturnableLineChanged();

        _nudSoLuongTra = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 9999,
            Value = 1,
            Width = 68,
            Margin = new Padding(4, 4, 8, 0)
        };

        _chkCoHoanKho = new CheckBox
        {
            Text = "Hoàn tồn về đúng lô TV1",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(4, 7, 8, 0)
        };

        lineFlow.Controls.AddRange(new Control[]
        {
            _cboReturnableLine,
            new Label { Text = "SL trả:", AutoSize = true, Margin = new Padding(0, 7, 2, 0) },
            _nudSoLuongTra,
            _chkCoHoanKho
        });

        var lineBtnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _btnAddLine = new Button { Text = "+ Thêm dòng trả", Width = 130, Height = 28 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddDraftReturnLine();

        _btnRemoveLine = new Button { Text = "Xóa dòng chọn", Width = 118, Height = 28 };
        UITheme.StyleSecondaryButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveSelectedDraftLine();

        lineBtnFlow.Controls.Add(_btnAddLine);
        lineBtnFlow.Controls.Add(_btnRemoveLine);

        linePanel.Controls.Add(lineBtnFlow);
        linePanel.Controls.Add(lineFlow);
        linePanel.Controls.Add(lblLinesTitle);

        // Detail grid
        _dgvLines = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvLines);

        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 165 });
        var colBatch = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.LoThuocId), HeaderText = "Lô #", FillWeight = 58 };
        UIFormatHelper.ConfigureIntegerColumn(colBatch);
        _dgvLines.Columns.Add(colBatch);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.SoLuongTra), HeaderText = "SL trả", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvLines.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.DonGiaHoanLichSu), HeaderText = "Đơn giá hoàn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvLines.Columns.Add(colPrice);

        var colSub = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.ThanhTienHoan), HeaderText = "Thành tiền", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colSub);
        _dgvLines.Columns.Add(colSub);

        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.HoanKhoText), HeaderText = "Hoàn kho", FillWeight = 75 });
        _dgvLines.SelectionChanged += (_, _) =>
        {
            if (!_isBindingDetails && _dgvLines.CurrentRow?.DataBoundItem is ReturnDetailRow row)
            {
                _selectedDetailBatchId = row.LoThuocId;
            }
        };

        // Footer
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(0, 10, 0, 0)
        };

        _lblTongTienHoan = new Label
        {
            Text = "TỔNG TIỀN HOÀN: 0 VNĐ",
            Font = UITheme.HeaderFont,
            ForeColor = UITheme.Danger,
            Dock = DockStyle.Left,
            Width = 340,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 330,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _btnSubmitReturn = new Button { Text = "Hoàn tất Đổi trả (ACID)", Width = 182 };
        UITheme.StylePrimaryButton(_btnSubmitReturn);
        _btnSubmitReturn.Click += (_, _) => ExecuteSubmitReturn();

        _btnCancelReturn = new Button { Text = "Hủy phiếu (Admin)", Width = 138, Enabled = false };
        UITheme.StyleDangerButton(_btnCancelReturn);
        _btnCancelReturn.Click += (_, _) => ExecuteCancelReturn();

        actionFlow.Controls.Add(_btnSubmitReturn);
        actionFlow.Controls.Add(_btnCancelReturn);

        footerPanel.Controls.Add(_lblTongTienHoan);
        footerPanel.Controls.Add(actionFlow);

        card.Controls.Add(_dgvLines);
        card.Controls.Add(linePanel);
        card.Controls.Add(headerGroup);
        card.Controls.Add(footerPanel);
        return card;
    }

    private void LoadReferenceData()
    {
        try
        {
            IReadOnlyList<ThuocSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
            _drugCache = drugs.ToDictionary(d => d.ThuocId);

            // Nạp hóa đơn Completed trong vòng 7 ngày gần nhất (cùng hóa đơn gần đây để kiểm tra BR15)
            DateTime cutoff = DateTime.Today.AddDays(-PhieuDoiTra.MaxReturnWindowDays);
            IReadOnlyList<HoaDon> recentCompleted = _salesService.SearchInvoices(
                fromDate: cutoff,
                toDate: DateTime.Today.AddDays(1),
                trangThai: DocumentStatus.Completed);

            var options = recentCompleted.Select(hd => new InvoiceOption(
                Id: hd.Id,
                MaHoaDon: hd.MaHoaDon,
                NgayLap: hd.NgayLap,
                DisplayName: $"{hd.MaHoaDon} | {UIFormatHelper.FormatDateTime(hd.NgayLap)} | {UIFormatHelper.FormatCurrency(hd.TongThanhToan)}")).ToList();

            _cboOriginalInvoice.DisplayMember = nameof(InvoiceOption.DisplayName);
            _cboOriginalInvoice.ValueMember = nameof(InvoiceOption.Id);
            _cboOriginalInvoice.DataSource = options;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadReturnHistoryGrid()
    {
        try
        {
            ReturnExchangeType? typeFilter = _cboFilterType.SelectedItem is TypeOption t ? t.Value : null;
            DocumentStatus? statusFilter = _cboFilterStatus.SelectedItem is StatusOption s ? s.Value : null;

            IReadOnlyList<PhieuDoiTra> list = _returnService.Search(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                loaiGiaoDich: typeFilter,
                trangThai: statusFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = list.Select(p => new ReturnMasterRow(
                Id: p.Id,
                MaPhieuDoiTra: p.MaPhieuDoiTra,
                NgayLap: p.NgayLap,
                HoaDonGocId: p.HoaDonGocId,
                LoaiGiaoDich: p.LoaiGiaoDich == ReturnExchangeType.TraHang ? "Trả hàng" : "Đổi hàng",
                TongTienHoan: p.TongTienHoan,
                TrangThaiValue: p.TrangThai,
                TrangThai: FormatStatus(p.TrangThai))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvReturns.DataSource = new BindingList<ReturnMasterRow>(rows);
                _dgvReturns.ClearSelection();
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

    private void StartNewReturn()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedReturnId = null;
        _selectedStatus = DocumentStatus.Draft;
        _selectedDetailBatchId = null;
        _draftLines.Clear();

        _txtMaPhieu.Text = $"PDT-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtLyDo.Text = string.Empty;
        _txtGhiChu.Text = string.Empty;
        _cboReturnType.SelectedIndex = 0;
        _chkCoHoanKho.Checked = true;
        _lblStatus.Text = "Phiếu mới (Draft)";
        _lblStatus.ForeColor = UITheme.Primary;

        if (_cboOriginalInvoice.Items.Count > 0)
        {
            _cboOriginalInvoice.SelectedIndex = 0;
            LoadReturnableLinesForSelectedInvoice();
        }
        else
        {
            _cboReturnableLine.DataSource = new List<ReturnableLineOption>();
        }

        BindDetailGrid();
        UpdateTotalLabel();
        UpdateEditorMode();
    }

    private void OnOriginalInvoiceChanged()
    {
        if (_selectedReturnId.HasValue)
        {
            return;
        }

        _draftLines.Clear();
        BindDetailGrid();
        UpdateTotalLabel();
        LoadReturnableLinesForSelectedInvoice();
    }

    private void LoadReturnableLinesForSelectedInvoice()
    {
        if (_cboOriginalInvoice.SelectedItem is not InvoiceOption inv)
        {
            _cboReturnableLine.DataSource = new List<ReturnableLineOption>();
            return;
        }

        try
        {
            IReadOnlyList<ReturnableInvoiceLineDto> lines = _returnService.GetReturnableLinesForInvoice(inv.Id);
            var options = new List<ReturnableLineOption>();
            foreach (ReturnableInvoiceLineDto line in lines)
            {
                if (line.SoLuongConDuocTra <= 0)
                {
                    continue;
                }

                ThuocSummaryDto? drug = _drugCache.GetValueOrDefault(line.ThuocId)
                    ?? _inventoryQueryService.GetDrugInfo(line.ThuocId);
                string ma = drug?.MaThuoc ?? $"TH{line.ThuocId:D3}";
                string ten = drug?.TenThuoc ?? $"Thuốc #{line.ThuocId}";

                options.Add(new ReturnableLineOption(
                    ThuocId: line.ThuocId,
                    LoThuocId: line.LoThuocId,
                    MaThuoc: ma,
                    TenThuoc: ten,
                    SoLuongMua: line.SoLuongMua,
                    SoLuongDaTra: line.SoLuongDaTra,
                    SoLuongConDuocTra: line.SoLuongConDuocTra,
                    DonGiaHoanLichSu: line.DonGiaBanLichSu,
                    DisplayName: $"{ma} — {ten} | Lô #{line.LoThuocId} | Mua:{line.SoLuongMua} Đã trả:{line.SoLuongDaTra} Còn:{line.SoLuongConDuocTra} | {UIFormatHelper.FormatCurrencyPlain(line.DonGiaBanLichSu)}đ"));
            }

            _cboReturnableLine.DisplayMember = nameof(ReturnableLineOption.DisplayName);
            _cboReturnableLine.ValueMember = nameof(ReturnableLineOption.LoThuocId);
            _cboReturnableLine.DataSource = options;
            OnSelectedReturnableLineChanged();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnSelectedReturnableLineChanged()
    {
        if (_cboReturnableLine.SelectedItem is ReturnableLineOption opt)
        {
            _nudSoLuongTra.Maximum = Math.Max(1, opt.SoLuongConDuocTra);
            _nudSoLuongTra.Value = 1;
        }
    }

    private void AddDraftReturnLine()
    {
        if (_selectedReturnId.HasValue)
        {
            return;
        }

        if (_cboReturnableLine.SelectedItem is not ReturnableLineOption opt)
        {
            MessageBox.Show("Hóa đơn này không còn dòng thuốc hợp lệ nào để đổi trả.", "Không còn dòng trả", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuongTra, "Số lượng trả", out int qty))
        {
            return;
        }

        int existingIndex = _draftLines.FindIndex(x => x.LoThuocId == opt.LoThuocId);
        int proposedTotal = existingIndex >= 0 ? _draftLines[existingIndex].SoLuongTra + qty : qty;
        if (proposedTotal > opt.SoLuongConDuocTra)
        {
            MessageBox.Show(
                $"Tổng số lượng trả ({proposedTotal}) vượt quá số lượng tối đa còn được phép trả ({opt.SoLuongConDuocTra}) của lô #{opt.LoThuocId} (BR15).",
                "Vượt số lượng mua",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var row = new ReturnDetailRow(
            ThuocId: opt.ThuocId,
            LoThuocId: opt.LoThuocId,
            MaThuoc: opt.MaThuoc,
            TenThuoc: opt.TenThuoc,
            SoLuongTra: proposedTotal,
            DonGiaHoanLichSu: opt.DonGiaHoanLichSu,
            ThanhTienHoan: proposedTotal * opt.DonGiaHoanLichSu,
            CoHoanKho: _chkCoHoanKho.Checked,
            HoanKhoText: _chkCoHoanKho.Checked ? "Có hoàn lô" : "Không hoàn");

        if (existingIndex >= 0)
        {
            _draftLines[existingIndex] = row;
        }
        else
        {
            _draftLines.Add(row);
        }

        BindDetailGrid();
        UpdateTotalLabel();
    }

    private void RemoveSelectedDraftLine()
    {
        if (_selectedReturnId.HasValue || !_selectedDetailBatchId.HasValue)
        {
            return;
        }

        _draftLines.RemoveAll(x => x.LoThuocId == _selectedDetailBatchId.Value);
        _selectedDetailBatchId = null;
        BindDetailGrid();
        UpdateTotalLabel();
    }

    private void ExecuteSubmitReturn()
    {
        if (_selectedReturnId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = true;
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaPhieu, "Mã phiếu đổi trả");
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtLyDo, "Lý do đổi trả");
        if (!valid)
        {
            return;
        }

        if (_cboOriginalInvoice.SelectedItem is not InvoiceOption inv)
        {
            _errorProvider.SetError(_cboOriginalInvoice, "Vui lòng chọn hóa đơn gốc hợp lệ (<= 7 ngày).");
            return;
        }

        if (_draftLines.Count == 0)
        {
            MessageBox.Show("Vui lòng thêm ít nhất một dòng thuốc cần đổi trả.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ReturnExchangeType loai = _cboReturnType.SelectedItem is TypeOption { Value: ReturnExchangeType v }
            ? v
            : ReturnExchangeType.TraHang;

        var request = new CreateReturnExchangeRequest(
            MaPhieuDoiTra: _txtMaPhieu.Text.Trim(),
            HoaDonGocId: inv.Id,
            LoaiGiaoDich: loai,
            LyDo: _txtLyDo.Text.Trim(),
            Items: _draftLines.Select(x => new ReturnExchangeItemRequest(x.ThuocId, x.LoThuocId, x.SoLuongTra, x.CoHoanKho)).ToList(),
            GhiChu: _txtGhiChu.Text.Trim(),
            ReturnDate: DateTime.Now);

        try
        {
            ReturnExchangeResult result = _returnService.CreateAndCompleteReturn(request);
            MessageBox.Show(
                $"Hoàn tất phiếu đổi trả '{result.ReturnDocument.MaPhieuDoiTra}'!\n" +
                $"• Tổng tiền hoàn: {UIFormatHelper.FormatCurrency(result.ReturnDocument.TongTienHoan)}\n" +
                $"• Số lô hoàn tồn kho TV1: {result.RestoredBatchCount}\n" +
                $"• Điểm tích lũy trừ tương ứng: -{UIFormatHelper.FormatNumber(result.PointsDeducted)} điểm",
                "Đổi trả thành công (ACID)",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadReferenceData();
            StartNewReturn();
            LoadReturnHistoryGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ (BR15)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExecuteCancelReturn()
    {
        if (!_selectedReturnId.HasValue)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Admin xác nhận hủy phiếu đổi trả '{_txtMaPhieu.Text}'?",
            "Xác nhận hủy phiếu đổi trả (BR15)",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            PhieuDoiTra cancelled = _returnService.CancelReturn(_selectedReturnId.Value, "Admin hủy phiếu đổi trả trên màn hình quản lý", DateTime.Now);
            MessageBox.Show($"Đã hủy phiếu đổi trả '{cancelled.MaPhieuDoiTra}' thành công.", "Đã hủy", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadReferenceData();
            StartNewReturn();
            LoadReturnHistoryGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Từ chối hủy phiếu (BR15 / RBAC)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvReturns.CurrentRow?.DataBoundItem is not ReturnMasterRow row)
        {
            return;
        }

        try
        {
            PhieuDoiTra? doc = _returnService.GetById(row.Id);
            if (doc is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);
            _selectedReturnId = doc.Id;
            _selectedStatus = doc.TrangThai;

            _txtMaPhieu.Text = doc.MaPhieuDoiTra;
            _txtLyDo.Text = doc.LyDo;
            _txtGhiChu.Text = doc.GhiChu ?? string.Empty;
            _lblStatus.Text = FormatStatus(doc.TrangThai);
            _lblStatus.ForeColor = doc.TrangThai switch
            {
                DocumentStatus.Completed => UITheme.Success,
                DocumentStatus.Cancelled => UITheme.Danger,
                _ => UITheme.Warning
            };

            for (int i = 0; i < _cboReturnType.Items.Count; i++)
            {
                if (_cboReturnType.Items[i] is TypeOption { Value: ReturnExchangeType t } && t == doc.LoaiGiaoDich)
                {
                    _cboReturnType.SelectedIndex = i;
                    break;
                }
            }

            _draftLines.Clear();
            foreach (ChiTietDoiTra line in doc.ChiTiet)
            {
                ThuocSummaryDto? drug = _drugCache.GetValueOrDefault(line.ThuocId)
                    ?? _inventoryQueryService.GetDrugInfo(line.ThuocId);

                _draftLines.Add(new ReturnDetailRow(
                    ThuocId: line.ThuocId,
                    LoThuocId: line.LoThuocId,
                    MaThuoc: drug?.MaThuoc ?? $"TH{line.ThuocId:D3}",
                    TenThuoc: drug?.TenThuoc ?? $"Thuốc #{line.ThuocId}",
                    SoLuongTra: line.SoLuongTra,
                    DonGiaHoanLichSu: line.DonGiaHoanLichSu,
                    ThanhTienHoan: line.ThanhTienHoan,
                    CoHoanKho: line.CoHoanKho,
                    HoanKhoText: line.CoHoanKho ? "Có hoàn lô" : "Không hoàn"));
            }

            BindDetailGrid();
            _lblTongTienHoan.Text = $"TỔNG TIỀN HOÀN: {UIFormatHelper.FormatCurrency(doc.TongTienHoan)}";
            UpdateEditorMode();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnMasterRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvReturns.Rows.Count)
        {
            return;
        }

        if (_dgvReturns.Rows[e.RowIndex].DataBoundItem is not ReturnMasterRow row)
        {
            return;
        }

        if (row.TrangThaiValue == DocumentStatus.Cancelled)
        {
            _dgvReturns.Rows[e.RowIndex].DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FEE2E2");
            _dgvReturns.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.TrangThaiValue == DocumentStatus.Draft)
        {
            _dgvReturns.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void BindDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvLines.DataSource = new BindingList<ReturnDetailRow>(_draftLines.ToList());
            _dgvLines.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }
    }

    private void UpdateTotalLabel()
    {
        decimal total = _draftLines.Sum(x => x.ThanhTienHoan);
        _lblTongTienHoan.Text = $"TỔNG TIỀN HOÀN: {UIFormatHelper.FormatCurrency(total)}";
    }

    private void UpdateEditorMode()
    {
        bool canOperate = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.Pharmacist);
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        bool isNewMode = !_selectedReturnId.HasValue;

        _txtMaPhieu.ReadOnly = !isNewMode;
        _cboOriginalInvoice.Enabled = isNewMode && canOperate;
        _cboReturnType.Enabled = isNewMode && canOperate;
        _txtLyDo.ReadOnly = !isNewMode;
        _txtGhiChu.ReadOnly = !isNewMode;

        _cboReturnableLine.Enabled = isNewMode && canOperate;
        _nudSoLuongTra.Enabled = isNewMode && canOperate;
        _chkCoHoanKho.Enabled = isNewMode && canOperate;
        _btnAddLine.Enabled = isNewMode && canOperate;
        _btnRemoveLine.Enabled = isNewMode && canOperate;

        _btnSubmitReturn.Enabled = isNewMode && canOperate;
        _btnCancelReturn.Enabled = !isNewMode && _selectedStatus != DocumentStatus.Cancelled && isAdmin;
    }

    private static void AddHeaderRow(TableLayoutPanel table, int rowIndex, string l1Text, Control i1, string l2Text, Control i2)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var l1 = new Label { Text = l1Text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 6) };
        var l2 = new Label { Text = l2Text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(10, 6, 4, 6) };
        i1.Margin = new Padding(0, 4, 0, 4);
        i2.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(l1, 0, rowIndex);
        table.Controls.Add(i1, 1, rowIndex);
        table.Controls.Add(l2, 2, rowIndex);
        table.Controls.Add(i2, 3, rowIndex);
    }

    private static string FormatStatus(DocumentStatus status)
    {
        return status switch
        {
            DocumentStatus.Draft => "Nháp",
            DocumentStatus.Completed => "Hoàn tất",
            DocumentStatus.Cancelled => "Đã hủy",
            _ => status.ToString()
        };
    }
}
