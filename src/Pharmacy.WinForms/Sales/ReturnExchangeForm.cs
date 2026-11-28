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
public sealed class ReturnExchangeForm : Form
{
    private sealed record TypeOption(ReturnExchangeType? Value, string Label);
    private sealed record StatusOption(DocumentStatus? Value, string Label);

    private sealed record InvoiceOption(
        int Id,
        string InvoiceCode,
        DateTime DocumentDate,
        string DisplayName);

    private sealed record ReturnableLineOption(
        int DrugId,
        int BatchId,
        string DrugCode,
        string DrugName,
        int PurchasedQuantity,
        int AlreadyReturnedQuantity,
        int RemainingReturnableQuantity,
        decimal HistoricalRefundUnitPrice,
        string DisplayName);

    private sealed record ReturnMasterRow(
        int Id,
        string ReturnDocumentCode,
        DateTime DocumentDate,
        int OriginalInvoiceId,
        string TransactionType,
        decimal TotalRefundAmount,
        DocumentStatus StatusValue,
        string StatusText);

    private sealed record ReturnDetailRow(
        int DrugId,
        int BatchId,
        string DrugCode,
        string DrugName,
        int ReturnedQuantity,
        decimal HistoricalRefundUnitPrice,
        decimal RefundLineTotal,
        bool RestockToInventory,
        string RestockText);

    private sealed record ReplacementDrugOption(
        int? DrugId,
        string DrugCode,
        string DrugName,
        decimal ListPrice,
        int TotalAvailableStock,
        string DisplayName);

    private readonly ReturnExchangeService _returnService;
    private readonly SalesService _salesService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly ICurrentUserContext _userContext;
    private readonly Action<int?, string, int?, int>? _onOpenPosForExchange;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterType = null!;
    private ComboBox _cboFilterStatus = null!;
    private TextBox _txtFilterKeyword = null!;
    private Button _btnFilter = null!;
    private Button _btnNewReturn = null!;
    private DataGridView _dgvReturns = null!;

    private TextBox _txtDocumentCode = null!;
    private ComboBox _cboOriginalInvoice = null!;
    private ComboBox _cboTransactionType = null!;
    private TextBox _txtReason = null!;
    private TextBox _txtNotes = null!;
    private Label _lblStatus = null!;

    private ComboBox _cboReturnableLine = null!;
    private NumericUpDown _nudReturnedQuantity = null!;
    private CheckBox _chkRestockToInventory = null!;
    private Button _btnAddLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvLines = null!;

    private Panel _pnlExchangePreview = null!;
    private ComboBox _cboReplacementDrug = null!;
    private NumericUpDown _nudReplacementQuantity = null!;
    private Label _lblExchangeDiff = null!;

    private Label _lblTotalRefundAmount = null!;
    private Button _btnSubmitReturn = null!;
    private Button _btnCancelReturn = null!;

    private readonly List<ReturnDetailRow> _draftLines = [];
    private Dictionary<int, DrugSummaryDto> _drugCache = new();
    private int? _selectedReturnId;
    private DocumentStatus _selectedStatus = DocumentStatus.Draft;
    private int? _selectedDetailBatchId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public ReturnExchangeForm(
        ReturnExchangeService returnService,
        SalesService salesService,
        IInventoryQueryService inventoryQueryService,
        ICurrentUserContext userContext,
        Action<int?, string, int?, int>? onOpenPosForExchange = null)
    {
        ArgumentNullException.ThrowIfNull(returnService);
        ArgumentNullException.ThrowIfNull(salesService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(userContext);

        _returnService = returnService;
        _salesService = salesService;
        _inventoryQueryService = inventoryQueryService;
        _userContext = userContext;
        _onOpenPosForExchange = onOpenPosForExchange;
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
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterBar);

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
                new(ReturnExchangeType.Return, "Trả hàng"),
                new(ReturnExchangeType.Exchange, "Đổi hàng")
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
            Width = 920,
            Height = 540,
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 350,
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

        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.ReturnDocumentCode), HeaderText = "Mã phiếu", FillWeight = 110 });
        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.DocumentDate), HeaderText = "Ngày lập", FillWeight = 95 };
        UIFormatHelper.ConfigureDateTimeColumn(colDate);
        _dgvReturns.Columns.Add(colDate);
        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.TransactionType), HeaderText = "Loại", FillWeight = 68 });
        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.TotalRefundAmount), HeaderText = "Tiền hoàn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvReturns.Columns.Add(colTotal);
        _dgvReturns.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnMasterRow.StatusText), HeaderText = "TT", FillWeight = 72 });
        UITheme.EnableStatusBadgeColumn(_dgvReturns, nameof(ReturnMasterRow.TransactionType), nameof(ReturnMasterRow.StatusText));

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

        _txtDocumentCode = new TextBox { Dock = DockStyle.Fill, MaxLength = 30 };

        _cboOriginalInvoice = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboOriginalInvoice.SelectedIndexChanged += (_, _) => OnOriginalInvoiceChanged();

        _cboTransactionType = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TypeOption.Label),
            ValueMember = nameof(TypeOption.Value),
            DataSource = new List<TypeOption>
            {
                new(ReturnExchangeType.Return, "Trả hàng hoàn tiền"),
                new(ReturnExchangeType.Exchange, "Đổi hàng sang thuốc mới")
            }
        };
        _cboTransactionType.SelectedIndexChanged += (_, _) => UpdateExchangePreview();

        _txtReason = new TextBox { Dock = DockStyle.Fill, MaxLength = 300, PlaceholderText = "Bắt buộc nhập lý do đổi trả..." };
        _txtNotes = new TextBox { Dock = DockStyle.Fill, MaxLength = 400 };
        _lblStatus = new Label
        {
            Text = "Phiếu mới (Draft)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã phiếu (*):", _txtDocumentCode, "Loại GD (*):", _cboTransactionType);
        AddHeaderRow(headerTable, 1, "Hóa đơn gốc (*):", _cboOriginalInvoice, "Trạng thái:", _lblStatus);
        AddHeaderRow(headerTable, 2, "Lý do (*):", _txtReason, "Ghi chú:", _txtNotes);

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

        _nudReturnedQuantity = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 9999,
            Value = 1,
            Width = 68,
            Margin = new Padding(4, 4, 8, 0)
        };

        _chkRestockToInventory = new CheckBox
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
            _nudReturnedQuantity,
            _chkRestockToInventory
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

        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 165 });
        var colBatch = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.BatchId), HeaderText = "Lô #", FillWeight = 58 };
        UIFormatHelper.ConfigureIntegerColumn(colBatch);
        _dgvLines.Columns.Add(colBatch);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.ReturnedQuantity), HeaderText = "SL trả", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvLines.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.HistoricalRefundUnitPrice), HeaderText = "Đơn giá hoàn", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvLines.Columns.Add(colPrice);

        var colSub = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.RefundLineTotal), HeaderText = "Thành tiền", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colSub);
        _dgvLines.Columns.Add(colSub);

        _dgvLines.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ReturnDetailRow.RestockText), HeaderText = "Hoàn kho", FillWeight = 75 });
        _dgvLines.SelectionChanged += (_, _) =>
        {
            if (!_isBindingDetails && _dgvLines.CurrentRow?.DataBoundItem is ReturnDetailRow row)
            {
                _selectedDetailBatchId = row.BatchId;
            }
        };

        // Exchange replacement preview panel (visible when TransactionType == Exchange)
        _pnlExchangePreview = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            Padding = new Padding(10, 6, 10, 6),
            BackColor = UITheme.SurfaceLow,
            Visible = false
        };
        UITheme.StyleSoftPanel(_pnlExchangePreview);

        var exchangeTopFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 32,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _cboReplacementDrug = new ComboBox
        {
            Width = 340,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4, 2, 8, 0)
        };
        _cboReplacementDrug.SelectedIndexChanged += (_, _) => UpdateExchangePreview();

        _nudReplacementQuantity = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 9999,
            Value = 1,
            Width = 66,
            Margin = new Padding(4, 2, 8, 0)
        };
        _nudReplacementQuantity.ValueChanged += (_, _) => UpdateExchangePreview();

        exchangeTopFlow.Controls.AddRange(new Control[]
        {
            new Label { Text = "Thuốc đổi mới (tùy chọn):", AutoSize = true, Font = UITheme.BoldFont, ForeColor = UITheme.Primary, Margin = new Padding(0, 5, 2, 0) },
            _cboReplacementDrug,
            new Label { Text = "SL đổi:", AutoSize = true, Margin = new Padding(0, 5, 2, 0) },
            _nudReplacementQuantity
        });

        _lblExchangeDiff = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 26,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Chọn thuốc thay thế để tính tiền chênh lệch bù trừ, sau khi hoàn tất có thể mở nhanh POS (4.2)."
        };

        _pnlExchangePreview.Controls.Add(_lblExchangeDiff);
        _pnlExchangePreview.Controls.Add(exchangeTopFlow);

        // Footer
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(0, 10, 0, 0)
        };

        _lblTotalRefundAmount = new Label
        {
            Text = "TỔNG TIỀN HOÀN: 0 VNĐ",
            Font = UITheme.HeaderFont,
            ForeColor = UITheme.Danger,
            Dock = DockStyle.Left,
            Width = 360,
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

        footerPanel.Controls.Add(_lblTotalRefundAmount);
        footerPanel.Controls.Add(actionFlow);

        card.Controls.Add(_dgvLines);
        card.Controls.Add(linePanel);
        card.Controls.Add(headerGroup);
        card.Controls.Add(_pnlExchangePreview);
        card.Controls.Add(footerPanel);
        return card;
    }

    private void LoadReferenceData()
    {
        try
        {
            IReadOnlyList<DrugSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
            _drugCache = drugs.ToDictionary(d => d.DrugId);

            var replacementOptions = new List<ReplacementDrugOption>
            {
                new(null, string.Empty, string.Empty, 0m, 0, "-- Chọn thuốc đổi sau trực tiếp tại POS (4.2) --")
            };
            replacementOptions.AddRange(drugs
                .Where(d => d.IsActive && d.TotalAvailableStock > 0)
                .OrderBy(d => d.DrugCode, StringComparer.OrdinalIgnoreCase)
                .Select(d => new ReplacementDrugOption(
                    d.DrugId,
                    d.DrugCode,
                    d.DrugName,
                    d.ListPrice,
                    d.TotalAvailableStock,
                    $"{d.DrugCode} — {d.DrugName} | {UIFormatHelper.FormatCurrencyPlain(d.ListPrice)}đ (Tồn: {d.TotalAvailableStock})")));

            _cboReplacementDrug.DisplayMember = nameof(ReplacementDrugOption.DisplayName);
            _cboReplacementDrug.ValueMember = nameof(ReplacementDrugOption.DrugId);
            _cboReplacementDrug.DataSource = replacementOptions;

            // Nạp hóa đơn Completed trong vòng 7 ngày gần nhất (cùng hóa đơn gần đây để kiểm tra BR15)
            DateTime cutoff = DateTime.Today.AddDays(-ReturnReceipt.MaxReturnWindowDays);
            IReadOnlyList<Invoice> recentCompleted = _salesService.SearchInvoices(
                fromDate: cutoff,
                toDate: DateTime.Today.AddDays(1),
                status: DocumentStatus.Completed);

            var options = recentCompleted.Select(invoice => new InvoiceOption(
                Id: invoice.Id,
                InvoiceCode: invoice.InvoiceCode,
                DocumentDate: invoice.DocumentDate,
                DisplayName: $"{invoice.InvoiceCode} | {UIFormatHelper.FormatDateTime(invoice.DocumentDate)} | {UIFormatHelper.FormatCurrency(invoice.TotalAmount)}")).ToList();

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

            IReadOnlyList<ReturnReceipt> list = _returnService.Search(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                transactionType: typeFilter,
                status: statusFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = list.Select(doc => new ReturnMasterRow(
                Id: doc.Id,
                ReturnDocumentCode: doc.ReturnDocumentCode,
                DocumentDate: doc.DocumentDate,
                OriginalInvoiceId: doc.OriginalInvoiceId,
                TransactionType: doc.TransactionType == ReturnExchangeType.Return ? "Trả hàng" : "Đổi hàng",
                TotalRefundAmount: doc.TotalRefundAmount,
                StatusValue: doc.Status,
                StatusText: FormatStatus(doc.Status))).ToList();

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

        _txtDocumentCode.Text = $"PDT-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtReason.Text = string.Empty;
        _txtNotes.Text = string.Empty;
        _cboTransactionType.SelectedIndex = 0;
        _chkRestockToInventory.Checked = true;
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
                if (line.RemainingReturnableQuantity <= 0)
                {
                    continue;
                }

                DrugSummaryDto? drug = _drugCache.GetValueOrDefault(line.DrugId)
                    ?? _inventoryQueryService.GetDrugInfo(line.DrugId);
                string drugCode = drug?.DrugCode ?? $"TH{line.DrugId:D3}";
                string drugName = drug?.DrugName ?? $"Thuốc #{line.DrugId}";

                options.Add(new ReturnableLineOption(
                    DrugId: line.DrugId,
                    BatchId: line.BatchId,
                    DrugCode: drugCode,
                    DrugName: drugName,
                    PurchasedQuantity: line.PurchasedQuantity,
                    AlreadyReturnedQuantity: line.AlreadyReturnedQuantity,
                    RemainingReturnableQuantity: line.RemainingReturnableQuantity,
                    HistoricalRefundUnitPrice: line.HistoricalUnitPrice,
                    DisplayName: $"{drugCode} — {drugName} | Lô #{line.BatchId} | Mua:{line.PurchasedQuantity} Đã trả:{line.AlreadyReturnedQuantity} Còn:{line.RemainingReturnableQuantity} | {UIFormatHelper.FormatCurrencyPlain(line.HistoricalUnitPrice)}đ"));
            }

            _cboReturnableLine.DisplayMember = nameof(ReturnableLineOption.DisplayName);
            _cboReturnableLine.ValueMember = nameof(ReturnableLineOption.BatchId);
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
            _nudReturnedQuantity.Maximum = Math.Max(1, opt.RemainingReturnableQuantity);
            _nudReturnedQuantity.Value = 1;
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

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudReturnedQuantity, "Số lượng trả", out int qty))
        {
            return;
        }

        int existingIndex = _draftLines.FindIndex(x => x.BatchId == opt.BatchId);
        int proposedTotal = existingIndex >= 0 ? _draftLines[existingIndex].ReturnedQuantity + qty : qty;
        if (proposedTotal > opt.RemainingReturnableQuantity)
        {
            MessageBox.Show(
                $"Tổng số lượng trả ({proposedTotal}) vượt quá số lượng tối đa còn được phép trả ({opt.RemainingReturnableQuantity}) của lô #{opt.BatchId} (BR15).",
                "Vượt số lượng mua",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var row = new ReturnDetailRow(
            DrugId: opt.DrugId,
            BatchId: opt.BatchId,
            DrugCode: opt.DrugCode,
            DrugName: opt.DrugName,
            ReturnedQuantity: proposedTotal,
            HistoricalRefundUnitPrice: opt.HistoricalRefundUnitPrice,
            RefundLineTotal: proposedTotal * opt.HistoricalRefundUnitPrice,
            RestockToInventory: _chkRestockToInventory.Checked,
            RestockText: _chkRestockToInventory.Checked ? "Có hoàn lô" : "Không hoàn");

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

        _draftLines.RemoveAll(x => x.BatchId == _selectedDetailBatchId.Value);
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
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDocumentCode, "Mã phiếu đổi trả");
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtReason, "Lý do đổi trả");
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

        ReturnExchangeType transactionType = _cboTransactionType.SelectedItem is TypeOption { Value: ReturnExchangeType v }
            ? v
            : ReturnExchangeType.Return;

        var request = new CreateReturnExchangeRequest(
            ReturnDocumentCode: _txtDocumentCode.Text.Trim(),
            OriginalInvoiceId: inv.Id,
            TransactionType: transactionType,
            Reason: _txtReason.Text.Trim(),
            Items: _draftLines.Select(x => new ReturnExchangeItemRequest(x.DrugId, x.BatchId, x.ReturnedQuantity, x.RestockToInventory)).ToList(),
            Notes: _txtNotes.Text.Trim(),
            ReturnDate: DateTime.Now);

        try
        {
            ReturnExchangeResult result = _returnService.CreateAndCompleteReturn(request);

            if (transactionType == ReturnExchangeType.Exchange)
            {
                ReplacementDrugOption? replacement = _cboReplacementDrug.SelectedItem as ReplacementDrugOption;
                int replacementQty = (int)_nudReplacementQuantity.Value;
                decimal creditAmount = result.ReturnDocument.TotalRefundAmount;
                string exchangeSummaryLine = string.Empty;
                if (replacement?.DrugId is not null)
                {
                    decimal newOrderEst = replacement.ListPrice * replacementQty;
                    decimal diff = newOrderEst - creditAmount;
                    string diffText = diff > 0m
                        ? $"Khách cần bù thêm {UIFormatHelper.FormatCurrency(diff)}"
                        : diff < 0m
                            ? $"Hoàn lại cho khách {UIFormatHelper.FormatCurrency(Math.Abs(diff))}"
                            : "Ngang giá (0 VNĐ)";
                    exchangeSummaryLine = $"\n• Thuốc đổi dự kiến: {replacement.DrugCode} {replacement.DrugName} × {replacementQty} ({UIFormatHelper.FormatCurrency(newOrderEst)})\n• Chênh lệch bù trừ: {diffText}";
                }

                string msg =
                    $"Hoàn tất phiếu đổi hàng '{result.ReturnDocument.ReturnDocumentCode}'!\n" +
                    $"• Giá trị quy đổi từ hàng trả: {UIFormatHelper.FormatCurrency(creditAmount)}\n" +
                    $"• Số lô hoàn tồn kho TV1: {result.RestoredBatchCount}\n" +
                    $"• Điểm tích lũy điều chỉnh: -{UIFormatHelper.FormatNumber(result.PointsDeducted)} điểm" +
                    exchangeSummaryLine;

                if (_onOpenPosForExchange is not null)
                {
                    DialogResult openPos = MessageBox.Show(
                        msg + "\n\nBạn có muốn mở ngay màn hình Bán hàng POS (4.2) để lập hóa đơn xuất thuốc đổi mới cho khách hàng này không?",
                        "Đổi hàng thành công (ACID) — Chuyển sang POS",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);

                    if (openPos == DialogResult.Yes)
                    {
                        string posNote = $"Đổi hàng từ phiếu {result.ReturnDocument.ReturnDocumentCode} (Giá trị quy đổi: {UIFormatHelper.FormatCurrency(creditAmount)})";
                        _onOpenPosForExchange(
                            result.ReturnDocument.CustomerId,
                            posNote,
                            replacement?.DrugId,
                            replacementQty);
                        return;
                    }
                }
                else
                {
                    MessageBox.Show(msg, "Đổi hàng thành công (ACID)", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                MessageBox.Show(
                    $"Hoàn tất phiếu trả hàng '{result.ReturnDocument.ReturnDocumentCode}'!\n" +
                    $"• Tổng tiền hoàn: {UIFormatHelper.FormatCurrency(result.ReturnDocument.TotalRefundAmount)}\n" +
                    $"• Số lô hoàn tồn kho TV1: {result.RestoredBatchCount}\n" +
                    $"• Điểm tích lũy trừ tương ứng: -{UIFormatHelper.FormatNumber(result.PointsDeducted)} điểm",
                    "Trả hàng thành công (ACID)",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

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
            $"Admin xác nhận hủy phiếu đổi trả '{_txtDocumentCode.Text}'?",
            "Xác nhận hủy phiếu đổi trả (BR15)",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            ReturnReceipt cancelled = _returnService.CancelReturn(_selectedReturnId.Value, "Admin hủy phiếu đổi trả trên màn hình quản lý", DateTime.Now);
            MessageBox.Show($"Đã hủy phiếu đổi trả '{cancelled.ReturnDocumentCode}' thành công.", "Đã hủy", MessageBoxButtons.OK, MessageBoxIcon.Information);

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
            ReturnReceipt? doc = _returnService.GetById(row.Id);
            if (doc is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);
            _selectedReturnId = doc.Id;
            _selectedStatus = doc.Status;

            _txtDocumentCode.Text = doc.ReturnDocumentCode;
            _txtReason.Text = doc.Reason;
            _txtNotes.Text = doc.Notes ?? string.Empty;
            _lblStatus.Text = FormatStatus(doc.Status);
            _lblStatus.ForeColor = doc.Status switch
            {
                DocumentStatus.Completed => UITheme.Success,
                DocumentStatus.Cancelled => UITheme.Danger,
                _ => UITheme.Warning
            };

            for (int i = 0; i < _cboTransactionType.Items.Count; i++)
            {
                if (_cboTransactionType.Items[i] is TypeOption { Value: ReturnExchangeType t } && t == doc.TransactionType)
                {
                    _cboTransactionType.SelectedIndex = i;
                    break;
                }
            }

            _draftLines.Clear();
            foreach (ReturnReceiptItem line in doc.Items)
            {
                DrugSummaryDto? drug = _drugCache.GetValueOrDefault(line.DrugId)
                    ?? _inventoryQueryService.GetDrugInfo(line.DrugId);

                _draftLines.Add(new ReturnDetailRow(
                    DrugId: line.DrugId,
                    BatchId: line.BatchId,
                    DrugCode: drug?.DrugCode ?? $"TH{line.DrugId:D3}",
                    DrugName: drug?.DrugName ?? $"Thuốc #{line.DrugId}",
                    ReturnedQuantity: line.ReturnedQuantity,
                    HistoricalRefundUnitPrice: line.HistoricalRefundUnitPrice,
                    RefundLineTotal: line.RefundLineTotal,
                    RestockToInventory: line.RestockToInventory,
                    RestockText: line.RestockToInventory ? "Có hoàn lô" : "Không hoàn"));
            }

            BindDetailGrid();
            _lblTotalRefundAmount.Text = $"TỔNG TIỀN HOÀN: {UIFormatHelper.FormatCurrency(doc.TotalRefundAmount)}";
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

        if (row.StatusValue == DocumentStatus.Cancelled)
        {
            _dgvReturns.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.DangerRowBackground;
            _dgvReturns.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.StatusValue == DocumentStatus.Draft)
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
        decimal total = _draftLines.Sum(x => x.RefundLineTotal);
        bool isExchange = _cboTransactionType.SelectedItem is TypeOption { Value: ReturnExchangeType.Exchange };
        _lblTotalRefundAmount.Text = isExchange
            ? $"GIÁ TRỊ QUY ĐỔI: {UIFormatHelper.FormatCurrency(total)}"
            : $"TỔNG TIỀN HOÀN: {UIFormatHelper.FormatCurrency(total)}";
        UpdateExchangePreview();
    }

    private void UpdateExchangePreview()
    {
        if (_pnlExchangePreview is null)
        {
            return;
        }

        bool isExchange = _cboTransactionType.SelectedItem is TypeOption { Value: ReturnExchangeType.Exchange };
        bool isNewMode = !_selectedReturnId.HasValue;
        _pnlExchangePreview.Visible = isExchange && isNewMode;

        decimal returnCredit = _draftLines.Sum(x => x.RefundLineTotal);
        if (isNewMode)
        {
            _lblTotalRefundAmount.Text = isExchange
                ? $"GIÁ TRỊ QUY ĐỔI: {UIFormatHelper.FormatCurrency(returnCredit)}"
                : $"TỔNG TIỀN HOÀN: {UIFormatHelper.FormatCurrency(returnCredit)}";
        }

        if (!isExchange || !isNewMode)
        {
            return;
        }

        if (_cboReplacementDrug.SelectedItem is ReplacementDrugOption { DrugId: not null } rep)
        {
            int qty = (int)_nudReplacementQuantity.Value;
            decimal replacementAmount = rep.ListPrice * qty;
            decimal diff = replacementAmount - returnCredit;
            if (diff > 0m)
            {
                _lblExchangeDiff.Text = $"Thuốc đổi: {UIFormatHelper.FormatCurrency(replacementAmount)}  |  Khách bù thêm: +{UIFormatHelper.FormatCurrency(diff)}";
                _lblExchangeDiff.ForeColor = UITheme.PrimaryDark;
            }
            else if (diff < 0m)
            {
                _lblExchangeDiff.Text = $"Thuốc đổi: {UIFormatHelper.FormatCurrency(replacementAmount)}  |  Hoàn lại cho khách: {UIFormatHelper.FormatCurrency(Math.Abs(diff))}";
                _lblExchangeDiff.ForeColor = UITheme.Danger;
            }
            else
            {
                _lblExchangeDiff.Text = $"Thuốc đổi: {UIFormatHelper.FormatCurrency(replacementAmount)}  |  Ngang giá (Chênh lệch: 0 VNĐ)";
                _lblExchangeDiff.ForeColor = UITheme.Success;
            }
        }
        else
        {
            _lblExchangeDiff.Text = $"Giá trị quy đổi {UIFormatHelper.FormatCurrency(returnCredit)} — Hoàn tất phiếu để mở nhanh POS (4.2) xuất thuốc mới.";
            _lblExchangeDiff.ForeColor = UITheme.TextSecondary;
        }
    }

    private void UpdateEditorMode()
    {
        bool canOperate = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.Pharmacist);
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        bool isNewMode = !_selectedReturnId.HasValue;

        _txtDocumentCode.ReadOnly = !isNewMode;
        _cboOriginalInvoice.Enabled = isNewMode && canOperate;
        _cboTransactionType.Enabled = isNewMode && canOperate;
        _txtReason.ReadOnly = !isNewMode;
        _txtNotes.ReadOnly = !isNewMode;

        _cboReturnableLine.Enabled = isNewMode && canOperate;
        _nudReturnedQuantity.Enabled = isNewMode && canOperate;
        _chkRestockToInventory.Enabled = isNewMode && canOperate;
        _btnAddLine.Enabled = isNewMode && canOperate;
        _btnRemoveLine.Enabled = isNewMode && canOperate;

        _btnSubmitReturn.Enabled = isNewMode && canOperate;
        _btnCancelReturn.Enabled = !isNewMode && _selectedStatus != DocumentStatus.Cancelled && isAdmin;
        UpdateExchangePreview();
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
