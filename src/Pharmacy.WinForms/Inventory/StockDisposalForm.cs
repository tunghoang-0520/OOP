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
/// Tự nạp HistoricalCostPrice theo lô, tính tổng giá trị thiệt hại tức thì và phân quyền RBAC rõ ràng.
/// </summary>
public sealed class StockDisposalForm : Form
{
    private sealed record BatchOption(
        int BatchId,
        string DrugCode,
        string DrugName,
        string BatchNumber,
        DateTime ExpiryDate,
        int QuantityOnHand,
        decimal HistoricalCostPrice,
        string DisplayName);

    private sealed record StatusOption(int Value, string Label);

    private sealed record DisposalMasterRow(
        int Id,
        string DisposalReceiptCode,
        DateTime DocumentDate,
        string DisposalReason,
        int BatchCount,
        decimal TotalLossAmount,
        DocumentStatus Status,
        string StatusText,
        DateTime? ApprovedAt);

    private sealed record DisposalDetailRow(
        int BatchId,
        string DrugCode,
        string DrugName,
        string BatchNumber,
        DateTime? ExpiryDate,
        int DisposedQuantity,
        decimal HistoricalCostPrice,
        decimal LossAmount);

    private sealed class StockCountGridRow
    {
        public int BatchId { get; init; }
        public string DrugCode { get; init; } = string.Empty;
        public string DrugName { get; init; } = string.Empty;
        public string BatchNumber { get; init; } = string.Empty;
        public DateTime ExpiryDate { get; init; }
        public int BookQuantity { get; init; }
        public int ActualQuantity { get; set; }
        public decimal HistoricalCostPrice { get; init; }
        public bool IsExpired { get; set; }
        public int VarianceQuantity => ActualQuantity - BookQuantity;
        public int SuggestedDisposalQuantity => IsExpired
            ? BookQuantity
            : (VarianceQuantity < 0 ? -VarianceQuantity : 0);
        public decimal ShortageLossValue => SuggestedDisposalQuantity * HistoricalCostPrice;
        public string StatusLabel => IsExpired
            ? "Hết hạn (cần hủy)"
            : VarianceQuantity < 0
                ? "Thiếu hụt / hỏng"
                : VarianceQuantity > 0
                    ? "Thừa kiểm kê"
                    : "Khớp sổ sách";
        public string Note { get; set; } = string.Empty;
    }

    private readonly StockDisposalService _disposalService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TabControl _tabControl = null!;

    // Tab 1: Kiểm kê tồn kho theo lô (BFD 3.3)
    private DateTimePicker _dtpCountRefDate = null!;
    private CheckBox _chkOnlyVarianceOrExpired = null!;
    private Button _btnReloadStockCount = null!;
    private Button _btnEvaluateStockCount = null!;
    private Button _btnTransferToDisposal = null!;
    private Label _lblStockCountSummary = null!;
    private DataGridView _dgvStockCount = null!;
    private readonly List<StockCountGridRow> _stockCountRows = [];

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterStatus = null!;
    private Button _btnFilter = null!;
    private Button _btnNewDocument = null!;
    private DataGridView _dgvDisposalReceipts = null!;

    private TextBox _txtDisposalReceiptCode = null!;
    private DateTimePicker _dtpDocumentDate = null!;
    private TextBox _txtReason = null!;
    private TextBox _txtNotes = null!;
    private Label _lblStatus = null!;
    private Label _lblTotalLoss = null!;
    private Label _lblRbacHint = null!;

    private ComboBox _cboBatch = null!;
    private Label _lblCurrentStock = null!;
    private Label _lblHistoricalCost = null!;
    private NumericUpDown _nudDisposedQuantity = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private Button _btnClearLine = null!;
    private DataGridView _dgvItems = null!;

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

    public StockDisposalForm(StockDisposalService disposalService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(disposalService);
        ArgumentNullException.ThrowIfNull(userContext);

        _disposalService = disposalService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        LoadDisposableBatches();
        LoadStockCountSheet();
        StartNewDocument();
        LoadDisposalGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Kiểm kê & Xuất hủy lô thuốc (UC03 — BFD 3.3, BR04)";
        MinimumSize = new Size(1120, 680);

        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont
        };
        UITheme.StyleTabControl(_tabControl);

        var tabStockCount = new TabPage("1. Kiểm kê Tồn kho theo Lô (Đối chiếu thực tế)")
        {
            BackColor = UITheme.Background,
            Padding = new Padding(8)
        };
        tabStockCount.Controls.Add(BuildStockCountTabContent());

        var tabDisposal = new TabPage("2. Biên bản Xuất hủy thuốc (BR04 — Admin duyệt)")
        {
            BackColor = UITheme.Background,
            Padding = new Padding(8)
        };

        Panel filterCard = BuildFilterPanel();
        Panel contentPanel = new() { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        Panel masterCard = BuildMasterListCard();
        Panel editorCard = BuildEditorCard();
        Panel spacer = new() { Dock = DockStyle.Left, Width = 10 };

        contentPanel.Controls.Add(editorCard);
        contentPanel.Controls.Add(spacer);
        contentPanel.Controls.Add(masterCard);

        tabDisposal.Controls.Add(contentPanel);
        tabDisposal.Controls.Add(filterCard);

        _tabControl.TabPages.Add(tabStockCount);
        _tabControl.TabPages.Add(tabDisposal);
        Controls.Add(_tabControl);
    }

    private Panel BuildStockCountTabContent()
    {
        var container = new Panel { Dock = DockStyle.Fill, BackColor = UITheme.Background };

        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(toolbar);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpCountRefDate = CreateDatePicker(DateTime.Today, 112);
        _dtpCountRefDate.ValueChanged += (_, _) => RecalculateStockCountSummary();

        _chkOnlyVarianceOrExpired = new CheckBox
        {
            Text = "Chỉ hiện lô lệch / hết hạn",
            AutoSize = true,
            Margin = new Padding(8, 7, 8, 0)
        };
        _chkOnlyVarianceOrExpired.CheckedChanged += (_, _) => BindStockCountGrid();

        _btnReloadStockCount = new Button { Text = "Nạp tồn sổ sách", Width = 126 };
        UITheme.StyleSecondaryButton(_btnReloadStockCount);
        _btnReloadStockCount.Click += (_, _) => LoadStockCountSheet();

        _btnEvaluateStockCount = new Button { Text = "Đánh giá chênh lệch", Width = 148 };
        UITheme.StyleSecondaryButton(_btnEvaluateStockCount);
        _btnEvaluateStockCount.Click += (_, _) => RecalculateStockCountSummary(showDialog: true);

        _btnTransferToDisposal = new Button { Text = "Chuyển sang Phiếu Xuất hủy →", Width = 216 };
        UITheme.StylePrimaryButton(_btnTransferToDisposal);
        _btnTransferToDisposal.Click += (_, _) => TransferDiscrepanciesToDisposalDraft();

        flow.Controls.Add(new Label { Text = "Ngày kiểm kê:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_dtpCountRefDate);
        flow.Controls.Add(_chkOnlyVarianceOrExpired);
        flow.Controls.Add(_btnReloadStockCount);
        flow.Controls.Add(_btnEvaluateStockCount);
        flow.Controls.Add(_btnTransferToDisposal);
        toolbar.Controls.Add(flow);

        var summaryPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(summaryPanel);

        _lblStockCountSummary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Nhập số lượng 'Tồn thực tế' trực tiếp trên lưới để đối chiếu chênh lệch với tồn sổ sách."
        };
        summaryPanel.Controls.Add(_lblStockCountSummary);

        var gridCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(gridCard);

        _dgvStockCount = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvStockCount);
        _dgvStockCount.ReadOnly = false;
        _dgvStockCount.EditMode = DataGridViewEditMode.EditOnEnter;
        ConfigureStockCountColumns();
        _dgvStockCount.CellEndEdit += OnStockCountCellEndEdit;
        _dgvStockCount.DataError += OnStockCountDataError;
        _dgvStockCount.RowPrePaint += OnStockCountRowPrePaint;

        gridCard.Controls.Add(_dgvStockCount);

        var topGap = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UITheme.Background };
        var midGap = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = UITheme.Background };

        container.Controls.Add(gridCard);
        container.Controls.Add(midGap);
        container.Controls.Add(summaryPanel);
        container.Controls.Add(topGap);
        container.Controls.Add(toolbar);
        return container;
    }

    private void ConfigureStockCountColumns()
    {
        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.BatchId), Visible = false, ReadOnly = true });
        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 66, ReadOnly = true });
        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 135, ReadOnly = true });
        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.BatchNumber), HeaderText = "Số lô", FillWeight = 86, ReadOnly = true });

        var colExp = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.ExpiryDate), HeaderText = "HSD", FillWeight = 76, ReadOnly = true };
        UIFormatHelper.ConfigureDateColumn(colExp);
        _dgvStockCount.Columns.Add(colExp);

        var colBook = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.BookQuantity), HeaderText = "Tồn sổ sách", FillWeight = 74, ReadOnly = true };
        UIFormatHelper.ConfigureIntegerColumn(colBook);
        _dgvStockCount.Columns.Add(colBook);

        var colActual = new DataGridViewTextBoxColumn
        {
            Name = "ActualQuantityCol",
            DataPropertyName = nameof(StockCountGridRow.ActualQuantity),
            HeaderText = "Tồn thực tế (*)",
            FillWeight = 82,
            ReadOnly = false
        };
        UIFormatHelper.ConfigureIntegerColumn(colActual);
        colActual.DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FEFCE8");
        colActual.DefaultCellStyle.Font = UITheme.BoldFont;
        _dgvStockCount.Columns.Add(colActual);

        var colVar = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.VarianceQuantity), HeaderText = "Chênh lệch", FillWeight = 70, ReadOnly = true };
        UIFormatHelper.ConfigureIntegerColumn(colVar);
        _dgvStockCount.Columns.Add(colVar);

        var colSuggest = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.SuggestedDisposalQuantity), HeaderText = "Đề xuất hủy", FillWeight = 74, ReadOnly = true };
        UIFormatHelper.ConfigureIntegerColumn(colSuggest);
        _dgvStockCount.Columns.Add(colSuggest);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.HistoricalCostPrice), HeaderText = "Giá vốn", FillWeight = 80, ReadOnly = true };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        _dgvStockCount.Columns.Add(colCost);

        var colLoss = new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.ShortageLossValue), HeaderText = "Thiệt hại dự kiến", FillWeight = 96, ReadOnly = true };
        UIFormatHelper.ConfigureCurrencyColumn(colLoss);
        _dgvStockCount.Columns.Add(colLoss);

        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StockCountGridRow.StatusLabel), HeaderText = "Kết luận", FillWeight = 104, ReadOnly = true });
        _dgvStockCount.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "NoteCol",
            DataPropertyName = nameof(StockCountGridRow.Note),
            HeaderText = "Ghi chú kiểm kê",
            FillWeight = 120,
            ReadOnly = false
        });
        UITheme.EnableStatusBadgeColumn(_dgvStockCount, nameof(StockCountGridRow.StatusLabel));
    }

    private void LoadStockCountSheet()
    {
        try
        {
            DateTime refDate = _dtpCountRefDate.Value.Date;
            IReadOnlyList<StockBatchReportRow> batches = _disposalService.GetDisposableBatches();
            _stockCountRows.Clear();
            foreach (StockBatchReportRow b in batches)
            {
                _stockCountRows.Add(new StockCountGridRow
                {
                    BatchId = b.BatchId,
                    DrugCode = b.DrugCode,
                    DrugName = b.DrugName,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    BookQuantity = b.QuantityOnHand,
                    ActualQuantity = b.QuantityOnHand,
                    HistoricalCostPrice = b.HistoricalCostPrice,
                    IsExpired = b.ExpiryDate.Date <= refDate,
                    Note = b.ExpiryDate.Date <= refDate ? "Hết hạn sử dụng" : string.Empty
                });
            }

            BindStockCountGrid();
            RecalculateStockCountSummary();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp bảng kiểm kê", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BindStockCountGrid()
    {
        DateTime refDate = _dtpCountRefDate.Value.Date;
        foreach (StockCountGridRow r in _stockCountRows)
        {
            r.IsExpired = r.ExpiryDate.Date <= refDate;
        }

        List<StockCountGridRow> display = _chkOnlyVarianceOrExpired.Checked
            ? _stockCountRows.Where(r => r.IsExpired || r.VarianceQuantity != 0).ToList()
            : [.. _stockCountRows];

        _dgvStockCount.DataSource = new BindingList<StockCountGridRow>(display);
    }

    private void OnStockCountCellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvStockCount.Rows.Count)
        {
            return;
        }

        if (_dgvStockCount.Rows[e.RowIndex].DataBoundItem is StockCountGridRow row && row.ActualQuantity < 0)
        {
            MessageBox.Show("Tồn thực tế không được âm. Hệ thống đặt lại bằng 0.", "Dữ liệu kiểm kê", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            row.ActualQuantity = 0;
        }

        _dgvStockCount.InvalidateRow(e.RowIndex);
        RecalculateStockCountSummary();
    }

    private void OnStockCountDataError(object? sender, DataGridViewDataErrorEventArgs e)
    {
        e.ThrowException = false;
        MessageBox.Show("Vui lòng nhập số nguyên không âm cho cột 'Tồn thực tế'.", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void OnStockCountRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvStockCount.Rows.Count)
        {
            return;
        }

        if (_dgvStockCount.Rows[e.RowIndex].DataBoundItem is not StockCountGridRow row)
        {
            return;
        }

        if (row.IsExpired || row.VarianceQuantity < 0)
        {
            _dgvStockCount.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.DangerRowBackground;
        }
        else if (row.VarianceQuantity > 0)
        {
            _dgvStockCount.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private StockCountEvaluationResult? RecalculateStockCountSummary(bool showDialog = false)
    {
        if (_stockCountRows.Count == 0)
        {
            _lblStockCountSummary.Text = "Không có lô thuốc còn tồn để kiểm kê.";
            return null;
        }

        try
        {
            DateTime refDate = _dtpCountRefDate.Value.Date;
            foreach (StockCountGridRow r in _stockCountRows)
            {
                r.IsExpired = r.ExpiryDate.Date <= refDate;
            }

            List<StockCountLineInput> inputs = _stockCountRows
                .Select(r => new StockCountLineInput(r.BatchId, r.ActualQuantity, r.Note))
                .ToList();

            StockCountEvaluationResult eval = _disposalService.EvaluateStockCount(inputs, refDate);
            _lblStockCountSummary.Text =
                $"Kiểm kê {eval.TotalCountedBatches} lô (Mốc {UIFormatHelper.FormatDate(eval.ReferenceDate)}) | " +
                $"Khớp: {eval.MatchedBatchCount} | Thiếu/hỏng: {eval.ShortageBatchCount} ({eval.TotalShortageUnits} ĐVT) | " +
                $"Thừa: {eval.SurplusBatchCount} | Hết hạn: {eval.ExpiredBatchCount} | " +
                $"Thiệt hại dự kiến: {UIFormatHelper.FormatCurrency(eval.TotalShortageLossValue)}";

            _dgvStockCount.Refresh();

            if (showDialog)
            {
                MessageBox.Show(
                    $"Kết quả đánh giá kiểm kê ngày {UIFormatHelper.FormatDate(eval.ReferenceDate)}:\n" +
                    $"• Tổng số lô kiểm kê: {eval.TotalCountedBatches}\n" +
                    $"• Khớp sổ sách: {eval.MatchedBatchCount} lô\n" +
                    $"• Thiếu hụt / hư hỏng: {eval.ShortageBatchCount} lô ({eval.TotalShortageUnits} ĐVT)\n" +
                    $"• Thừa kiểm kê: {eval.SurplusBatchCount} lô\n" +
                    $"• Hết hạn sử dụng: {eval.ExpiredBatchCount} lô\n" +
                    $"• Tổng giá trị đề xuất xuất hủy: {UIFormatHelper.FormatCurrency(eval.TotalShortageLossValue)}",
                    "Đánh giá kiểm kê tồn kho (3.3)",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return eval;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi đánh giá kiểm kê", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }
    }

    private void TransferDiscrepanciesToDisposalDraft()
    {
        StockCountEvaluationResult? eval = RecalculateStockCountSummary();
        if (eval is null)
        {
            return;
        }

        List<StockCountDiscrepancyItem> toDispose = eval.Items
            .Where(i => i.SuggestedDisposalQuantity > 0)
            .ToList();

        if (toDispose.Count == 0)
        {
            MessageBox.Show(
                "Không có lô thuốc nào bị thiếu hụt hoặc hết hạn cần lập phiếu xuất hủy.",
                "Kiểm kê kho khớp sổ sách",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        StartNewDocument();
        _dtpDocumentDate.Value = eval.ReferenceDate;
        _txtReason.Text = $"Kiểm kê định kỳ ngày {UIFormatHelper.FormatDate(eval.ReferenceDate)} — xuất hủy lô hết hạn / hao hụt kiểm kê";
        _txtNotes.Text = $"Sinh tự động từ bảng kiểm kê ({toDispose.Count} lô, thiệt hại dự kiến {UIFormatHelper.FormatCurrency(eval.TotalShortageLossValue)}).";

        foreach (StockCountDiscrepancyItem item in toDispose)
        {
            _workingLines.Add(new DisposalDetailRow(
                BatchId: item.BatchId,
                DrugCode: item.DrugCode,
                DrugName: item.DrugName,
                BatchNumber: item.BatchNumber,
                ExpiryDate: item.ExpiryDate,
                DisposedQuantity: item.SuggestedDisposalQuantity,
                HistoricalCostPrice: item.HistoricalCostPrice,
                LossAmount: item.ShortageLossValue));
        }

        RefreshDetailGrid();
        UpdateStatusAndPermissions();
        _tabControl.SelectedIndex = 1;

        MessageBox.Show(
            $"Đã chuyển {toDispose.Count} lô hết hạn / thiếu hụt sang Biên bản Xuất hủy nháp.\nHãy kiểm tra lại chi tiết, nhấn 'Lưu nháp' và trình Admin phê duyệt (BR04).",
            "Đã tạo nháp xuất hủy từ kiểm kê",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private Panel BuildFilterPanel()
    {
        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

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
            Width = 350,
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

        _dgvDisposalReceipts = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvDisposalReceipts);
        ConfigureMasterColumns();
        _dgvDisposalReceipts.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvDisposalReceipts.CellFormatting += OnMasterCellFormatting;

        masterCard.Controls.Add(_dgvDisposalReceipts);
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
        _dgvItems = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvItems);
        ConfigureDetailColumns();
        _dgvItems.SelectionChanged += (_, _) => OnDetailSelectionChanged();
        gridPanel.Controls.Add(_dgvItems);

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

        _txtDisposalReceiptCode = new TextBox { Dock = DockStyle.Fill };
        _dtpDocumentDate = CreateDatePicker(DateTime.Today, 140);
        _dtpDocumentDate.Dock = DockStyle.Fill;
        _txtReason = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: Thuốc hết hạn sử dụng / Hư hỏng bảo quản" };
        _txtNotes = new TextBox { Dock = DockStyle.Fill };
        _lblStatus = new Label
        {
            Text = "Nháp (Draft)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary
        };
        _lblTotalLoss = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Danger
        };

        AddHeaderCell(table, 0, 0, "Mã phiếu (*):", _txtDisposalReceiptCode);
        AddHeaderCell(table, 2, 0, "Ngày lập (*):", _dtpDocumentDate);
        AddHeaderCell(table, 0, 1, "Lý do hủy (*):", _txtReason);
        AddHeaderCell(table, 2, 1, "Trạng thái:", _lblStatus);
        AddHeaderCell(table, 0, 2, "Ghi chú:", _txtNotes);
        AddHeaderCell(table, 2, 2, "Tổng thiệt hại:", _lblTotalLoss);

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
        var linePanel = new Panel { Dock = DockStyle.Top, Height = 142, Padding = new Padding(0, 6, 0, 4) };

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

        _cboBatch = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboBatch.SelectedIndexChanged += (_, _) => OnSelectedBatchChanged();

        _lblCurrentStock = new Label
        {
            Text = "0",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = UITheme.BoldFont,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UITheme.Background
        };

        _lblHistoricalCost = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = UITheme.BoldFont,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UITheme.Background
        };

        _nudDisposedQuantity = new NumericUpDown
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

        grid.Controls.Add(_cboBatch, 0, 1);
        grid.Controls.Add(_lblCurrentStock, 1, 1);
        grid.Controls.Add(_lblHistoricalCost, 2, 1);
        grid.Controls.Add(_nudDisposedQuantity, 3, 1);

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
        _dgvDisposalReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.Id), Visible = false });
        _dgvDisposalReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.DisposalReceiptCode), HeaderText = "Mã phiếu", FillWeight = 90 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.DocumentDate), HeaderText = "Ngày lập", FillWeight = 74 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvDisposalReceipts.Columns.Add(colDate);

        _dgvDisposalReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.DisposalReason), HeaderText = "Lý do hủy", FillWeight = 115 });

        var colCount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.BatchCount), HeaderText = "Lô", FillWeight = 40 };
        UIFormatHelper.ConfigureIntegerColumn(colCount);
        _dgvDisposalReceipts.Columns.Add(colCount);

        var colLoss = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.TotalLossAmount), HeaderText = "Thiệt hại", FillWeight = 92 };
        UIFormatHelper.ConfigureCurrencyColumn(colLoss);
        _dgvDisposalReceipts.Columns.Add(colLoss);

        _dgvDisposalReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.StatusText), HeaderText = "Trạng thái", FillWeight = 72 });
        UITheme.EnableStatusBadgeColumn(_dgvDisposalReceipts, nameof(DisposalMasterRow.StatusText));

        var colApproved = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalMasterRow.ApprovedAt), HeaderText = "Ngày duyệt", FillWeight = 85 };
        UIFormatHelper.ConfigureDateTimeColumn(colApproved);
        _dgvDisposalReceipts.Columns.Add(colApproved);
    }

    private void ConfigureDetailColumns()
    {
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 150 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.BatchNumber), HeaderText = "Số lô", FillWeight = 85 });

        var colExpiryDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.ExpiryDate), HeaderText = "HSD", FillWeight = 78 };
        UIFormatHelper.ConfigureDateColumn(colExpiryDate);
        _dgvItems.Columns.Add(colExpiryDate);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.DisposedQuantity), HeaderText = "SL hủy", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvItems.Columns.Add(colQty);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.HistoricalCostPrice), HeaderText = "Giá vốn lịch sử", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        _dgvItems.Columns.Add(colCost);

        var colLoss = new DataGridViewTextBoxColumn { DataPropertyName = nameof(DisposalDetailRow.LossAmount), HeaderText = "Giá trị thiệt hại", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colLoss);
        _dgvItems.Columns.Add(colLoss);
    }

    private void LoadDisposableBatches()
    {
        try
        {
            IReadOnlyList<StockBatchReportRow> batches = _disposalService.GetDisposableBatches();
            DateTime today = DateTime.Today;

            var options = batches.Select(b =>
            {
                string tag = b.ExpiryDate.Date <= today ? "[HẾT HẠN] " : string.Empty;
                string display = $"{tag}[{b.BatchNumber}] {b.DrugName} | HSD: {UIFormatHelper.FormatDate(b.ExpiryDate)} | Tồn: {UIFormatHelper.FormatNumber(b.QuantityOnHand)} | Vốn: {UIFormatHelper.FormatCurrencyPlain(b.HistoricalCostPrice)}";
                return new BatchOption(b.BatchId, b.DrugCode, b.DrugName, b.BatchNumber, b.ExpiryDate, b.QuantityOnHand, b.HistoricalCostPrice, display);
            }).ToList();

            _batchLookupById = options.ToDictionary(b => b.BatchId);
            _cboBatch.DisplayMember = nameof(BatchOption.DisplayName);
            _cboBatch.ValueMember = nameof(BatchOption.BatchId);
            _cboBatch.DataSource = options;
            OnSelectedBatchChanged();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp danh sách lô thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnSelectedBatchChanged()
    {
        if (_cboBatch.SelectedItem is not BatchOption batch)
        {
            _lblCurrentStock.Text = "0";
            _lblHistoricalCost.Text = UIFormatHelper.FormatCurrency(0m);
            return;
        }

        _lblCurrentStock.Text = UIFormatHelper.FormatNumber(batch.QuantityOnHand);
        _lblHistoricalCost.Text = UIFormatHelper.FormatCurrency(batch.HistoricalCostPrice);
        if (_selectedDetailBatchId is null || _selectedDetailBatchId.Value != batch.BatchId)
        {
            _nudDisposedQuantity.Value = Math.Clamp(batch.QuantityOnHand, (int)_nudDisposedQuantity.Minimum, (int)_nudDisposedQuantity.Maximum);
        }
    }

    private void LoadDisposalGrid(int? selectId = null)
    {
        try
        {
            DocumentStatus? status = _cboFilterStatus.SelectedValue is int st && st >= 0 ? (DocumentStatus)st : null;
            IReadOnlyList<DisposalReceipt> docs = _disposalService.GetDisposals(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date.AddDays(1).AddSeconds(-1),
                status: status);

            var rows = docs.Select(d => new DisposalMasterRow(
                Id: d.Id,
                DisposalReceiptCode: d.DisposalReceiptCode,
                DocumentDate: d.DocumentDate,
                DisposalReason: d.DisposalReason,
                BatchCount: d.Items.Count,
                TotalLossAmount: d.CalculateTotalAmount(),
                Status: d.Status,
                StatusText: FormatDocumentStatus(d.Status),
                ApprovedAt: d.ApprovedAt)).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvDisposalReceipts.DataSource = new BindingList<DisposalMasterRow>(rows);
                if (selectId.HasValue)
                {
                    SelectMasterRowById(selectId.Value);
                }
                else
                {
                    _dgvDisposalReceipts.ClearSelection();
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
        foreach (DataGridViewRow gridRow in _dgvDisposalReceipts.Rows)
        {
            if (gridRow.DataBoundItem is DisposalMasterRow row && row.Id == id)
            {
                gridRow.Selected = true;
                _dgvDisposalReceipts.CurrentCell = gridRow.Cells[1];
                return;
            }
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvDisposalReceipts.CurrentRow?.DataBoundItem is not DisposalMasterRow row)
        {
            return;
        }

        try
        {
            DisposalReceipt? doc = _disposalService.GetDisposalById(row.Id);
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

    private void BindDocumentToEditor(DisposalReceipt doc)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedDisposalId = doc.Id;
        _currentStatus = doc.Status;

        _txtDisposalReceiptCode.Text = doc.DisposalReceiptCode;
        _txtDisposalReceiptCode.ReadOnly = true;
        _dtpDocumentDate.Value = doc.DocumentDate;
        _txtReason.Text = doc.DisposalReason;
        _txtNotes.Text = doc.Notes ?? string.Empty;

        _workingLines.Clear();
        foreach (DisposalReceiptItem line in doc.Items)
        {
            if (_batchLookupById.TryGetValue(line.BatchId, out BatchOption? batch))
            {
                _workingLines.Add(new DisposalDetailRow(
                    line.BatchId,
                    batch.DrugCode,
                    batch.DrugName,
                    batch.BatchNumber,
                    batch.ExpiryDate,
                    line.DisposedQuantity,
                    line.HistoricalCostPrice,
                    line.LossAmount));
            }
            else
            {
                _workingLines.Add(new DisposalDetailRow(
                    line.BatchId,
                    $"#{line.BatchId}",
                    $"Lô thuốc #{line.BatchId} (đã xuất hủy)",
                    $"LOT#{line.BatchId}",
                    null,
                    line.DisposedQuantity,
                    line.HistoricalCostPrice,
                    line.LossAmount));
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

        _txtDisposalReceiptCode.Text = $"PXH-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtDisposalReceiptCode.ReadOnly = false;
        _dtpDocumentDate.Value = DateTime.Today;
        _txtReason.Text = string.Empty;
        _txtNotes.Text = string.Empty;

        _workingLines.Clear();
        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvItems.CurrentRow?.DataBoundItem is not DisposalDetailRow row)
        {
            return;
        }

        _selectedDetailBatchId = row.BatchId;
        if (_batchLookupById.ContainsKey(row.BatchId))
        {
            _cboBatch.SelectedValue = row.BatchId;
        }

        _nudDisposedQuantity.Value = Math.Clamp(row.DisposedQuantity, (int)_nudDisposedQuantity.Minimum, (int)_nudDisposedQuantity.Maximum);
        UpdateStatusAndPermissions();
    }

    private void AddDetailLine()
    {
        if (!TryValidateLineInput(out DisposalDetailRow? row) || row is null)
        {
            return;
        }

        if (_workingLines.Any(x => x.BatchId == row.BatchId))
        {
            _errorProvider.SetError(_cboBatch, $"Lô '{row.BatchNumber}' đã có trong phiếu xuất hủy.");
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

        int targetIndex = _workingLines.FindIndex(x => x.BatchId == _selectedDetailBatchId.Value);
        if (targetIndex < 0)
        {
            return;
        }

        bool duplicate = _workingLines.Where((_, idx) => idx != targetIndex).Any(x => x.BatchId == updated.BatchId);
        if (duplicate)
        {
            _errorProvider.SetError(_cboBatch, $"Lô '{updated.BatchNumber}' bị trùng trên dòng khác.");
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

        int removed = _workingLines.RemoveAll(x => x.BatchId == _selectedDetailBatchId.Value);
        if (removed > 0)
        {
            RefreshDetailGrid();
            ClearLineInputs();
        }
    }

    private void ClearLineInputs()
    {
        _selectedDetailBatchId = null;
        if (_cboBatch.Items.Count > 0)
        {
            _cboBatch.SelectedIndex = 0;
        }

        OnSelectedBatchChanged();
        _errorProvider.SetError(_cboBatch, string.Empty);
        _errorProvider.SetError(_nudDisposedQuantity, string.Empty);
        UpdateStatusAndPermissions();
    }

    private bool TryValidateLineInput(out DisposalDetailRow? row)
    {
        row = null;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireComboSelected(_errorProvider, _cboBatch, "lô thuốc")
            & FormValidationHelper.RequirePositiveInt(_errorProvider, _nudDisposedQuantity, "Số lượng xuất hủy", out int disposedQuantity);

        if (!valid || _cboBatch.SelectedValue is not int batchId || !_batchLookupById.TryGetValue(batchId, out BatchOption? batch))
        {
            return false;
        }

        if (disposedQuantity > batch.QuantityOnHand)
        {
            _errorProvider.SetError(_nudDisposedQuantity, $"Số lượng hủy ({disposedQuantity}) không được vượt tồn lô ({batch.QuantityOnHand}).");
            return false;
        }

        decimal lossAmount = disposedQuantity * batch.HistoricalCostPrice;
        row = new DisposalDetailRow(
            batch.BatchId,
            batch.DrugCode,
            batch.DrugName,
            batch.BatchNumber,
            batch.ExpiryDate,
            disposedQuantity,
            batch.HistoricalCostPrice,
            lossAmount);
        return true;
    }

    private void RefreshDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvItems.DataSource = new BindingList<DisposalDetailRow>([.. _workingLines]);
            _dgvItems.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        decimal totalLoss = 0m;
        foreach (DisposalDetailRow item in _workingLines)
        {
            totalLoss += item.LossAmount;
        }

        _lblTotalLoss.Text = UIFormatHelper.FormatCurrency(totalLoss);
    }

    private void SaveDraft()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validHeader = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDisposalReceiptCode, "Mã phiếu xuất hủy")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtReason, "Lý do xuất hủy");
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
            var doc = new DisposalReceipt(
                disposalReceiptCode: _txtDisposalReceiptCode.Text,
                documentDate: _dtpDocumentDate.Value.Date,
                createdByUserId: userId,
                disposalReason: _txtReason.Text,
                status: DocumentStatus.Draft,
                notes: _txtNotes.Text,
                id: _selectedDisposalId ?? 0);

            foreach (DisposalDetailRow line in _workingLines)
            {
                doc.AddLineItem(line.BatchId, line.DisposedQuantity, line.HistoricalCostPrice);
            }

            if (_selectedDisposalId is null)
            {
                _selectedDisposalId = _disposalService.CreateDraft(doc);
                _currentStatus = DocumentStatus.Draft;
                _txtDisposalReceiptCode.ReadOnly = true;
                MessageBox.Show($"Đã lập phiếu xuất hủy nháp '{doc.DisposalReceiptCode}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _disposalService.UpdateDraft(doc);
                MessageBox.Show($"Đã cập nhật phiếu xuất hủy nháp '{doc.DisposalReceiptCode}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            $"Xác nhận duyệt xuất hủy phiếu '{_txtDisposalReceiptCode.Text}'? Tồn lô sẽ bị trừ vĩnh viễn.",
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
            MessageBox.Show($"Đã duyệt xuất hủy phiếu '{_txtDisposalReceiptCode.Text}' thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadDisposableBatches();
            LoadStockCountSheet();
            LoadDisposalGrid(_selectedDisposalId);
            DisposalReceipt? refreshed = _disposalService.GetDisposalById(_selectedDisposalId.Value);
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
            $"Xác nhận hủy bỏ phiếu nháp '{_txtDisposalReceiptCode.Text}'?",
            "Xác nhận hủy nháp",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _disposalService.CancelDraft(_selectedDisposalId.Value, _txtNotes.Text);
            MessageBox.Show($"Đã hủy phiếu xuất hủy '{_txtDisposalReceiptCode.Text}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadDisposalGrid(_selectedDisposalId);
            DisposalReceipt? refreshed = _disposalService.GetDisposalById(_selectedDisposalId.Value);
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
        _lblStatus.Text = FormatDocumentStatus(_currentStatus);
        _lblStatus.ForeColor = _currentStatus switch
        {
            DocumentStatus.Completed => UITheme.Success,
            DocumentStatus.Cancelled => UITheme.Danger,
            _ => UITheme.Primary
        };

        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        bool isDraft = _currentStatus == DocumentStatus.Draft;
        bool editableDraft = canWrite && isDraft;

        _txtDisposalReceiptCode.ReadOnly = !editableDraft || _selectedDisposalId.HasValue;
        _dtpDocumentDate.Enabled = editableDraft;
        _txtReason.ReadOnly = !editableDraft;
        _txtNotes.ReadOnly = !editableDraft;

        _cboBatch.Enabled = editableDraft;
        _nudDisposedQuantity.Enabled = editableDraft;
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
        if (e.RowIndex < 0 || e.RowIndex >= _dgvDisposalReceipts.Rows.Count)
        {
            return;
        }

        if (_dgvDisposalReceipts.Rows[e.RowIndex].DataBoundItem is not DisposalMasterRow row || e.CellStyle is null)
        {
            return;
        }

        if (row.Status == DocumentStatus.Cancelled)
        {
            e.CellStyle.ForeColor = UITheme.TextMuted;
        }
        else if (row.Status == DocumentStatus.Draft)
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
