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
public sealed class ImportReceiptForm : Form
{
    private sealed record SupplierOption(int Id, string DisplayName);
    private sealed record DrugOption(int Id, string DrugCode, string DrugName, string DisplayName);
    private sealed record StatusOption(int Value, string Label);

    private sealed record ImportMasterRow(
        int Id,
        string ImportReceiptCode,
        DateTime DocumentDate,
        int SupplierId,
        string SupplierName,
        int LineCount,
        decimal TotalImportAmount,
        DocumentStatus Status,
        string StatusText);

    private sealed record ImportDetailRow(
        int DrugId,
        string DrugCode,
        string DrugName,
        string BatchNumber,
        DateTime ManufactureDate,
        DateTime ExpiryDate,
        int Quantity,
        decimal UnitImportPrice,
        decimal LineTotal);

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
    private DataGridView _dgvImportReceipts = null!;

    private TextBox _txtImportReceiptCode = null!;
    private DateTimePicker _dtpDocumentDate = null!;
    private ComboBox _cboSupplier = null!;
    private TextBox _txtNotes = null!;
    private Label _lblStatus = null!;
    private Label _lblTotalAmount = null!;

    private ComboBox _cboDrug = null!;
    private TextBox _txtBatchNumber = null!;
    private DateTimePicker _dtpManufactureDate = null!;
    private DateTimePicker _dtpExpiryDate = null!;
    private NumericUpDown _nudQuantity = null!;
    private TextBox _txtUnitImportPrice = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private Button _btnClearLine = null!;
    private DataGridView _dgvItems = null!;

    private Button _btnSaveDraft = null!;
    private Button _btnApprove = null!;
    private Button _btnCancel = null!;

    private readonly List<ImportDetailRow> _workingLines = [];
    private Dictionary<int, string> _supplierNames = new();
    private Dictionary<int, DrugOption> _drugOptionsById = new();
    private int? _selectedImportReceiptId;
    private DocumentStatus _currentStatus = DocumentStatus.Draft;
    private (int DrugId, string BatchNumber)? _selectedDetailKey;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public ImportReceiptForm(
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
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _dtpFilterFrom = CreateDatePicker(DateTime.Today.AddMonths(-1), 104);
        _dtpFilterTo = CreateDatePicker(DateTime.Today, 104);
        _cboFilterSupplier = new ComboBox { Width = 165, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus = new ComboBox { Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus.DisplayMember = nameof(StatusOption.Label);
        _cboFilterStatus.ValueMember = nameof(StatusOption.Value);
        _cboFilterStatus.DataSource = new List<StatusOption>
        {
            new(-1, "(Tất cả TT)"),
            new((int)DocumentStatus.Draft, "Nháp (Draft)"),
            new((int)DocumentStatus.Completed, "Đã duyệt"),
            new((int)DocumentStatus.Cancelled, "Đã hủy")
        };

        _btnFilter = new Button { Text = "Lọc", Width = 78 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadImportGrid();

        _btnNewDocument = new Button { Text = "+ Phiếu mới", Width = 108 };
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
            Width = 344,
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

        _dgvImportReceipts = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvImportReceipts);
        ConfigureMasterColumns();
        _dgvImportReceipts.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvImportReceipts.CellFormatting += OnMasterCellFormatting;

        masterCard.Controls.Add(_dgvImportReceipts);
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
        _dgvItems = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvItems);
        ConfigureDetailColumns();
        _dgvItems.SelectionChanged += (_, _) => OnDetailSelectionChanged();
        gridPanel.Controls.Add(_dgvItems);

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
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

        _txtImportReceiptCode = new TextBox { Dock = DockStyle.Fill };
        _dtpDocumentDate = CreateDatePicker(DateTime.Today, 140);
        _dtpDocumentDate.Dock = DockStyle.Fill;
        _cboSupplier = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _txtNotes = new TextBox { Dock = DockStyle.Fill };
        _lblStatus = new Label
        {
            Text = "Nháp (Draft)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary
        };
        _lblTotalAmount = new Label
        {
            Text = UIFormatHelper.FormatCurrency(0m),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UITheme.MonoBoldFont,
            ForeColor = UITheme.Primary
        };

        AddHeaderCell(table, 0, 0, "Mã phiếu (*):", _txtImportReceiptCode);
        AddHeaderCell(table, 2, 0, "Ngày nhập (*):", _dtpDocumentDate);
        AddHeaderCell(table, 0, 1, "Nhà cung cấp (*):", _cboSupplier);
        AddHeaderCell(table, 2, 1, "Trạng thái:", _lblStatus);
        AddHeaderCell(table, 0, 2, "Ghi chú:", _txtNotes);
        AddHeaderCell(table, 2, 2, "Tổng phiếu:", _lblTotalAmount);

        headerPanel.Controls.Add(table);
        headerPanel.Controls.Add(lblHeaderTitle);
        return headerPanel;
    }

    private Panel BuildLineInputPanel()
    {
        var linePanel = new Panel { Dock = DockStyle.Top, Height = 158, Padding = new Padding(0, 6, 0, 4) };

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
            Height = 64,
            AutoSize = true,
            ColumnCount = 6,
            RowCount = 2
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));

        _cboDrug = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _txtBatchNumber = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: LOT2401" };
        _dtpManufactureDate = CreateDatePicker(DateTime.Today.AddMonths(-2), 110);
        _dtpManufactureDate.Dock = DockStyle.Fill;
        _dtpExpiryDate = CreateDatePicker(DateTime.Today.AddYears(1), 110);
        _dtpExpiryDate.Dock = DockStyle.Fill;
        _nudQuantity = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 1_000_000,
            Value = 10,
            TextAlign = HorizontalAlignment.Right
        };
        _txtUnitImportPrice = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right, PlaceholderText = "VNĐ" };

        grid.Controls.Add(new Label { Text = "Thuốc (*)", AutoSize = true, Font = UITheme.SmallFont }, 0, 0);
        grid.Controls.Add(new Label { Text = "Số lô (*)", AutoSize = true, Font = UITheme.SmallFont }, 1, 0);
        grid.Controls.Add(new Label { Text = "Ngày SX (*)", AutoSize = true, Font = UITheme.SmallFont }, 2, 0);
        grid.Controls.Add(new Label { Text = "Hạn SD (*)", AutoSize = true, Font = UITheme.SmallFont }, 3, 0);
        grid.Controls.Add(new Label { Text = "SL nhập (*)", AutoSize = true, Font = UITheme.SmallFont }, 4, 0);
        grid.Controls.Add(new Label { Text = "Đơn giá (*)", AutoSize = true, Font = UITheme.SmallFont }, 5, 0);

        grid.Controls.Add(_cboDrug, 0, 1);
        grid.Controls.Add(_txtBatchNumber, 1, 1);
        grid.Controls.Add(_dtpManufactureDate, 2, 1);
        grid.Controls.Add(_dtpExpiryDate, 3, 1);
        grid.Controls.Add(_nudQuantity, 4, 1);
        grid.Controls.Add(_txtUnitImportPrice, 5, 1);

        var lineButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm dòng", Width = 124 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddDetailLine();

        _btnUpdateLine = new Button { Text = "Cập nhật", Width = 96 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateDetailLine();

        _btnRemoveLine = new Button { Text = "Xóa dòng", Width = 98 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveDetailLine();

        _btnClearLine = new Button { Text = "Làm trống", Width = 104 };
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
        _dgvImportReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.Id), Visible = false });
        _dgvImportReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.ImportReceiptCode), HeaderText = "Mã phiếu", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.DocumentDate), HeaderText = "Ngày lập", FillWeight = 78 };
        UIFormatHelper.ConfigureDateColumn(colDate);
        _dgvImportReceipts.Columns.Add(colDate);

        _dgvImportReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.SupplierName), HeaderText = "Nhà cung cấp", FillWeight = 115 });

        var colLines = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.LineCount), HeaderText = "Dòng", FillWeight = 45 };
        UIFormatHelper.ConfigureIntegerColumn(colLines);
        _dgvImportReceipts.Columns.Add(colLines);

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.TotalImportAmount), HeaderText = "Tổng tiền", FillWeight = 95 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvImportReceipts.Columns.Add(colTotal);

        _dgvImportReceipts.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportMasterRow.StatusText), HeaderText = "Trạng thái", FillWeight = 72 });
        UITheme.EnableStatusBadgeColumn(_dgvImportReceipts, nameof(ImportMasterRow.StatusText));
    }

    private void ConfigureDetailColumns()
    {
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 75 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 145 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.BatchNumber), HeaderText = "Số lô", FillWeight = 85 });

        var colManufactureDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.ManufactureDate), HeaderText = "NSX", FillWeight = 75 };
        UIFormatHelper.ConfigureDateColumn(colManufactureDate);
        _dgvItems.Columns.Add(colManufactureDate);

        var colExpiryDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.ExpiryDate), HeaderText = "HSD", FillWeight = 75 };
        UIFormatHelper.ConfigureDateColumn(colExpiryDate);
        _dgvItems.Columns.Add(colExpiryDate);

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.Quantity), HeaderText = "SL", FillWeight = 55 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvItems.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.UnitImportPrice), HeaderText = "Đơn giá nhập", FillWeight = 90 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvItems.Columns.Add(colPrice);

        var colSub = new DataGridViewTextBoxColumn { DataPropertyName = nameof(ImportDetailRow.LineTotal), HeaderText = "Thành tiền", FillWeight = 100 };
        UIFormatHelper.ConfigureCurrencyColumn(colSub);
        _dgvItems.Columns.Add(colSub);
    }

    private void LoadReferenceData()
    {
        try
        {
            IReadOnlyList<Supplier> allSuppliers = _catalogService.GetSuppliers(includeInactive: true);
            _supplierNames = allSuppliers.ToDictionary(s => s.Id, s => s.SupplierName);

            var filterOptions = new List<SupplierOption> { new(0, "(Tất cả nhà cung cấp)") };
            filterOptions.AddRange(allSuppliers.Select(s => new SupplierOption(s.Id, $"{s.SupplierCode} - {s.SupplierName}")));
            _cboFilterSupplier.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboFilterSupplier.ValueMember = nameof(SupplierOption.Id);
            _cboFilterSupplier.DataSource = filterOptions;

            var activeSupplierOptions = allSuppliers
                .Where(s => s.IsActive)
                .Select(s => new SupplierOption(s.Id, $"{s.SupplierCode} - {s.SupplierName}"))
                .ToList();
            _cboSupplier.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboSupplier.ValueMember = nameof(SupplierOption.Id);
            _cboSupplier.DataSource = activeSupplierOptions;

            IReadOnlyList<DrugSummaryDto> allDrugs = _catalogService.SearchDrugs(includeInactive: true);
            var drugList = allDrugs
                .Select(d => new DrugOption(d.DrugId, d.DrugCode, d.DrugName, $"{d.DrugCode} - {d.DrugName} ({d.Unit})"))
                .ToList();
            _drugOptionsById = drugList.ToDictionary(d => d.Id);

            var activeDrugList = allDrugs
                .Where(d => d.IsActive)
                .Select(d => new DrugOption(d.DrugId, d.DrugCode, d.DrugName, $"{d.DrugCode} - {d.DrugName} ({d.Unit})"))
                .ToList();
            _cboDrug.DisplayMember = nameof(DrugOption.DisplayName);
            _cboDrug.ValueMember = nameof(DrugOption.Id);
            _cboDrug.DataSource = activeDrugList;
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

            IReadOnlyList<ImportReceipt> docs = _procurementService.GetImports(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date.AddDays(1).AddSeconds(-1),
                supplierId: supplierId,
                status: status);

            var rows = docs.Select(d => new ImportMasterRow(
                Id: d.Id,
                ImportReceiptCode: d.ImportReceiptCode,
                DocumentDate: d.DocumentDate,
                SupplierId: d.SupplierId,
                SupplierName: _supplierNames.TryGetValue(d.SupplierId, out string? name) ? name : $"NCC #{d.SupplierId}",
                LineCount: d.Items.Count,
                TotalImportAmount: d.CalculateTotalAmount(),
                Status: d.Status,
                StatusText: FormatDocumentStatus(d.Status))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvImportReceipts.DataSource = new BindingList<ImportMasterRow>(rows);
                if (selectId.HasValue)
                {
                    SelectMasterRowById(selectId.Value);
                }
                else
                {
                    _dgvImportReceipts.ClearSelection();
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
        foreach (DataGridViewRow gridRow in _dgvImportReceipts.Rows)
        {
            if (gridRow.DataBoundItem is ImportMasterRow row && row.Id == id)
            {
                gridRow.Selected = true;
                _dgvImportReceipts.CurrentCell = gridRow.Cells[1];
                return;
            }
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvImportReceipts.CurrentRow?.DataBoundItem is not ImportMasterRow row)
        {
            return;
        }

        try
        {
            ImportReceipt? doc = _procurementService.GetImportById(row.Id);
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

    private void BindDocumentToEditor(ImportReceipt doc)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedImportReceiptId = doc.Id;
        _currentStatus = doc.Status;

        _txtImportReceiptCode.Text = doc.ImportReceiptCode;
        _txtImportReceiptCode.ReadOnly = true;
        _dtpDocumentDate.Value = doc.DocumentDate;
        _cboSupplier.SelectedValue = doc.SupplierId;
        _txtNotes.Text = doc.Notes ?? string.Empty;

        _workingLines.Clear();
        foreach (ImportReceiptItem line in doc.Items)
        {
            (string drugCode, string drugName) = _drugOptionsById.TryGetValue(line.DrugId, out DrugOption? drug)
                ? (drug.DrugCode, drug.DrugName)
                : ($"#{line.DrugId}", $"Thuốc #{line.DrugId}");

            _workingLines.Add(new ImportDetailRow(
                DrugId: line.DrugId,
                DrugCode: drugCode,
                DrugName: drugName,
                BatchNumber: line.BatchNumber,
                ManufactureDate: line.ManufactureDate,
                ExpiryDate: line.ExpiryDate,
                Quantity: line.Quantity,
                UnitImportPrice: line.UnitImportPrice,
                LineTotal: line.LineTotal));
        }

        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void StartNewDocument()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedImportReceiptId = null;
        _currentStatus = DocumentStatus.Draft;

        _txtImportReceiptCode.Text = $"PN-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtImportReceiptCode.ReadOnly = false;
        _dtpDocumentDate.Value = DateTime.Today;
        if (_cboSupplier.Items.Count > 0)
        {
            _cboSupplier.SelectedIndex = 0;
        }

        _txtNotes.Text = string.Empty;
        _workingLines.Clear();
        RefreshDetailGrid();
        ClearLineInputs();
        UpdateStatusAndPermissions();
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvItems.CurrentRow?.DataBoundItem is not ImportDetailRow row)
        {
            return;
        }

        _selectedDetailKey = (row.DrugId, row.BatchNumber);
        _cboDrug.SelectedValue = row.DrugId;
        _txtBatchNumber.Text = row.BatchNumber;
        _dtpManufactureDate.Value = row.ManufactureDate;
        _dtpExpiryDate.Value = row.ExpiryDate;
        _nudQuantity.Value = Math.Clamp(row.Quantity, (int)_nudQuantity.Minimum, (int)_nudQuantity.Maximum);
        _txtUnitImportPrice.Text = UIFormatHelper.FormatCurrencyPlain(row.UnitImportPrice);
        UpdateStatusAndPermissions();
    }

    private void AddDetailLine()
    {
        if (!TryValidateLineInput(out ImportDetailRow? newRow) || newRow is null)
        {
            return;
        }

        bool duplicate = _workingLines.Any(x =>
            x.DrugId == newRow.DrugId && string.Equals(x.BatchNumber, newRow.BatchNumber, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            _errorProvider.SetError(_txtBatchNumber, $"Thuốc và số lô '{newRow.BatchNumber}' đã tồn tại trong phiếu.");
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
            x.DrugId == _selectedDetailKey.Value.DrugId
            && string.Equals(x.BatchNumber, _selectedDetailKey.Value.BatchNumber, StringComparison.OrdinalIgnoreCase));
        if (targetIndex < 0)
        {
            return;
        }

        bool duplicate = _workingLines.Where((_, idx) => idx != targetIndex).Any(x =>
            x.DrugId == updated.DrugId && string.Equals(x.BatchNumber, updated.BatchNumber, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            _errorProvider.SetError(_txtBatchNumber, $"Số lô '{updated.BatchNumber}' bị trùng trên dòng khác.");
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
            x.DrugId == _selectedDetailKey.Value.DrugId
            && string.Equals(x.BatchNumber, _selectedDetailKey.Value.BatchNumber, StringComparison.OrdinalIgnoreCase));

        if (removed > 0)
        {
            RefreshDetailGrid();
            ClearLineInputs();
        }
    }

    private void ClearLineInputs()
    {
        _selectedDetailKey = null;
        if (_cboDrug.Items.Count > 0)
        {
            _cboDrug.SelectedIndex = 0;
        }

        _txtBatchNumber.Text = string.Empty;
        _dtpManufactureDate.Value = DateTime.Today.AddMonths(-2);
        _dtpExpiryDate.Value = DateTime.Today.AddYears(1);
        _nudQuantity.Value = 10;
        _txtUnitImportPrice.Text = string.Empty;
        _errorProvider.SetError(_txtBatchNumber, string.Empty);
        _errorProvider.SetError(_dtpExpiryDate, string.Empty);
        _errorProvider.SetError(_nudQuantity, string.Empty);
        _errorProvider.SetError(_txtUnitImportPrice, string.Empty);
        UpdateStatusAndPermissions();
    }

    private bool TryValidateLineInput(out ImportDetailRow? row)
    {
        row = null;
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = FormValidationHelper.RequireComboSelected(_errorProvider, _cboDrug, "thuốc")
            & FormValidationHelper.RequireNotEmpty(_errorProvider, _txtBatchNumber, "Số lô")
            & FormValidationHelper.RequirePositiveInt(_errorProvider, _nudQuantity, "Số lượng nhập", out int quantity)
            & FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtUnitImportPrice, "Đơn giá nhập", out decimal unitImportPrice);

        DateTime manufactureDate = _dtpManufactureDate.Value.Date;
        DateTime expiryDate = _dtpExpiryDate.Value.Date;
        DateTime importDate = _dtpDocumentDate.Value.Date;

        if (expiryDate <= manufactureDate)
        {
            _errorProvider.SetError(_dtpExpiryDate, "Hạn sử dụng phải lớn hơn ngày sản xuất (BR01).");
            valid = false;
        }
        else if (expiryDate <= importDate.AddDays(ImportReceiptItem.MinimumImportShelfLifeDays))
        {
            _errorProvider.SetError(
                _dtpExpiryDate,
                $"Hạn sử dụng phải lớn hơn ngày nhập tối thiểu {ImportReceiptItem.MinimumImportShelfLifeDays} ngày (BR01).");
            valid = false;
        }

        if (!valid || _cboDrug.SelectedValue is not int drugId || !_drugOptionsById.TryGetValue(drugId, out DrugOption? drug))
        {
            return false;
        }

        string batchNumber = _txtBatchNumber.Text.Trim();
        decimal lineTotal = quantity * unitImportPrice;
        row = new ImportDetailRow(drugId, drug.DrugCode, drug.DrugName, batchNumber, manufactureDate, expiryDate, quantity, unitImportPrice, lineTotal);
        return true;
    }

    private void RefreshDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvItems.DataSource = new BindingList<ImportDetailRow>([.. _workingLines]);
            _dgvItems.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        decimal totalAmount = 0m;
        foreach (ImportDetailRow item in _workingLines)
        {
            totalAmount += item.LineTotal;
        }

        _lblTotalAmount.Text = UIFormatHelper.FormatCurrency(totalAmount);
    }

    private void SaveDraft()
    {
        if (!TryPersistDraft(showSuccessMessage: true))
        {
            return;
        }

        LoadImportGrid(_selectedImportReceiptId);
    }

    private bool TryPersistDraft(bool showSuccessMessage)
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validHeader = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtImportReceiptCode, "Mã phiếu nhập")
            & FormValidationHelper.RequireComboSelected(_errorProvider, _cboSupplier, "nhà cung cấp");

        if (!validHeader || _cboSupplier.SelectedValue is not int supplierId)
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
            var doc = new ImportReceipt(
                importReceiptCode: _txtImportReceiptCode.Text,
                documentDate: _dtpDocumentDate.Value.Date,
                supplierId: supplierId,
                createdByUserId: userId,
                status: DocumentStatus.Draft,
                notes: _txtNotes.Text,
                id: _selectedImportReceiptId ?? 0);

            foreach (ImportDetailRow line in _workingLines)
            {
                doc.AddLineItem(line.DrugId, line.BatchNumber, line.ManufactureDate, line.ExpiryDate, line.Quantity, line.UnitImportPrice);
            }

            if (_selectedImportReceiptId is null)
            {
                int newId = _procurementService.CreateDraft(doc);
                _selectedImportReceiptId = newId;
                _currentStatus = DocumentStatus.Draft;
                _txtImportReceiptCode.ReadOnly = true;
                if (showSuccessMessage)
                {
                    MessageBox.Show($"Đã lưu phiếu nhập nháp '{doc.ImportReceiptCode}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                _procurementService.UpdateDraft(doc);
                if (showSuccessMessage)
                {
                    MessageBox.Show($"Đã cập nhật phiếu nhập nháp '{doc.ImportReceiptCode}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        if (_selectedImportReceiptId is null || _currentStatus == DocumentStatus.Draft)
        {
            if (!TryPersistDraft(showSuccessMessage: false))
            {
                return;
            }
        }

        if (_selectedImportReceiptId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận duyệt nhập kho phiếu '{_txtImportReceiptCode.Text}'? Hệ thống sẽ sinh lô FEFO và tăng công nợ nhà cung cấp.",
            "Xác nhận duyệt nhập kho",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            IReadOnlyList<DrugBatch> batches = _procurementService.ApproveImport(_selectedImportReceiptId.Value);
            MessageBox.Show(
                $"Duyệt phiếu '{_txtImportReceiptCode.Text}' thành công. Đã tạo {batches.Count} lô thuốc khả dụng.",
                "Duyệt nhập kho",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadImportGrid(_selectedImportReceiptId);
            ImportReceipt? refreshed = _procurementService.GetImportById(_selectedImportReceiptId.Value);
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
        if (_selectedImportReceiptId is null)
        {
            return;
        }

        DialogResult confirm = MessageBox.Show(
            $"Xác nhận hủy phiếu nhập '{_txtImportReceiptCode.Text}'?",
            "Xác nhận hủy phiếu",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _procurementService.CancelImport(_selectedImportReceiptId.Value, _txtNotes.Text);
            MessageBox.Show($"Đã hủy phiếu nhập '{_txtImportReceiptCode.Text}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadImportGrid(_selectedImportReceiptId);
            ImportReceipt? refreshed = _procurementService.GetImportById(_selectedImportReceiptId.Value);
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
        _lblStatus.Text = FormatDocumentStatus(_currentStatus);
        _lblStatus.ForeColor = _currentStatus switch
        {
            DocumentStatus.Completed => UITheme.Success,
            DocumentStatus.Cancelled => UITheme.Danger,
            _ => UITheme.Primary
        };

        bool canWrite = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.WarehouseManager);
        bool isDraft = _currentStatus == DocumentStatus.Draft;
        bool editableDraft = canWrite && isDraft;

        _txtImportReceiptCode.ReadOnly = !editableDraft || _selectedImportReceiptId.HasValue;
        _dtpDocumentDate.Enabled = editableDraft;
        _cboSupplier.Enabled = editableDraft;
        _txtNotes.ReadOnly = !editableDraft;

        _cboDrug.Enabled = editableDraft;
        _txtBatchNumber.ReadOnly = !editableDraft;
        _dtpManufactureDate.Enabled = editableDraft;
        _dtpExpiryDate.Enabled = editableDraft;
        _nudQuantity.Enabled = editableDraft;
        _txtUnitImportPrice.ReadOnly = !editableDraft;

        _btnAddLine.Enabled = editableDraft;
        _btnUpdateLine.Enabled = editableDraft && _selectedDetailKey is not null;
        _btnRemoveLine.Enabled = editableDraft && _selectedDetailKey is not null;
        _btnClearLine.Enabled = editableDraft;

        _btnNewDocument.Enabled = canWrite;
        _btnSaveDraft.Enabled = editableDraft;
        _btnApprove.Enabled = editableDraft;
        _btnCancel.Enabled = canWrite && _selectedImportReceiptId.HasValue && _currentStatus != DocumentStatus.Cancelled;
    }

    private void OnMasterCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvImportReceipts.Rows.Count)
        {
            return;
        }

        if (_dgvImportReceipts.Rows[e.RowIndex].DataBoundItem is not ImportMasterRow row || e.CellStyle is null)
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
        DocumentStatus.Draft => "Nháp (Draft)",
        DocumentStatus.Completed => "Đã duyệt (Completed)",
        DocumentStatus.Cancelled => "Đã hủy (Cancelled)",
        _ => status.ToString()
    };
}
