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
public sealed class PrescriptionForm : Form
{
    private sealed record CustomerOption(int Id, string CustomerCode, string FullName, string? AllergyHistory, string DisplayName);
    private sealed record RxDrugOption(int Id, string DrugCode, string DrugName, string ActiveIngredient, string Unit, int TotalStock, string DisplayName);
    private sealed record StatusOption(int? Value, string Label);

    private sealed record PrescriptionMasterRow(
        int Id,
        string PrescriptionCode,
        int CustomerId,
        string CustomerName,
        string PrescribingDoctor,
        string MedicalFacility,
        DateTime PrescriptionDate,
        DateTime ExpiryDate,
        int ItemCount,
        PrescriptionStatus StatusValue,
        string StatusText);

    private sealed record PrescriptionDetailRow(
        int DrugId,
        string DrugCode,
        string DrugName,
        string ActiveIngredient,
        string Unit,
        int PrescribedQuantity,
        string Dosage,
        string UsageInstructions);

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
    private DataGridView _dgvPrescriptions = null!;

    private TextBox _txtPrescriptionCode = null!;
    private ComboBox _cboCustomer = null!;
    private Label _lblAllergyWarning = null!;
    private TextBox _txtPrescribingDoctor = null!;
    private TextBox _txtMedicalFacility = null!;
    private TextBox _txtDiagnosis = null!;
    private DateTimePicker _dtpPrescriptionDate = null!;
    private TextBox _txtExpiryDate = null!;
    private TextBox _txtNotes = null!;
    private Label _lblStatus = null!;

    private ComboBox _cboRxDrug = null!;
    private NumericUpDown _nudPrescribedQuantity = null!;
    private TextBox _txtDosage = null!;
    private TextBox _txtUsageInstructions = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvItems = null!;
    private Label _lblDetailSummary = null!;

    private Button _btnSavePrescription = null!;
    private Button _btnMarkExpired = null!;
    private Button _btnCancelPrescription = null!;

    private readonly List<PrescriptionDetailRow> _workingLines = [];
    private Dictionary<int, CustomerOption> _customerOptionsById = new();
    private Dictionary<int, RxDrugOption> _rxDrugsById = new();
    private int? _selectedPrescriptionId;
    private PrescriptionStatus _selectedStatus = PrescriptionStatus.Pending;
    private int? _selectedDetailDrugId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;

    public PrescriptionForm(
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
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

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
            Width = 350,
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

        _dgvPrescriptions = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvPrescriptions);

        _dgvPrescriptions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.Id), Visible = false });
        _dgvPrescriptions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.PrescriptionCode), HeaderText = "Mã đơn", FillWeight = 90 });
        _dgvPrescriptions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.CustomerName), HeaderText = "Khách hàng", FillWeight = 110 });
        _dgvPrescriptions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.PrescribingDoctor), HeaderText = "Bác sĩ", FillWeight = 95 });

        var colIssue = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.PrescriptionDate), HeaderText = "Ngày kê", FillWeight = 76 };
        UIFormatHelper.ConfigureDateColumn(colIssue);
        _dgvPrescriptions.Columns.Add(colIssue);

        var colExp = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.ExpiryDate), HeaderText = "Hạn đơn", FillWeight = 76 };
        UIFormatHelper.ConfigureDateColumn(colExp);
        _dgvPrescriptions.Columns.Add(colExp);

        _dgvPrescriptions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionMasterRow.StatusText), HeaderText = "Trạng thái", FillWeight = 78 });
        UITheme.EnableStatusBadgeColumn(_dgvPrescriptions, nameof(PrescriptionMasterRow.StatusText));

        _dgvPrescriptions.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvPrescriptions.RowPrePaint += OnMasterRowPrePaint;

        masterCard.Controls.Add(_dgvPrescriptions);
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

        _txtPrescriptionCode = new TextBox { Dock = DockStyle.Fill };
        _cboCustomer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboCustomer.SelectedIndexChanged += (_, _) => UpdateCustomerAllergyBanner();

        _txtPrescribingDoctor = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "BS. Nguyễn Văn A" };
        _txtMedicalFacility = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "BV Bạch Mai / PK Đa khoa..." };
        _txtDiagnosis = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Chẩn đoán bệnh..." };

        _dtpPrescriptionDate = CreateDatePicker(DateTime.Today, 120);
        _dtpPrescriptionDate.Dock = DockStyle.Fill;
        _dtpPrescriptionDate.ValueChanged += (_, _) => UpdateExpiryPreview();

        _txtExpiryDate = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = UITheme.Background
        };

        _txtNotes = new TextBox { Dock = DockStyle.Fill };
        _lblStatus = new Label
        {
            Text = "Lập mới (Pending)",
            AutoSize = true,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã đơn (*):", _txtPrescriptionCode, "Khách hàng (*):", _cboCustomer);
        AddHeaderRow(headerTable, 1, "Bác sĩ (*):", _txtPrescribingDoctor, "Cơ sở y tế (*):", _txtMedicalFacility);
        AddHeaderRow(headerTable, 2, "Ngày kê (*):", _dtpPrescriptionDate, "Hạn đơn (+5 ngày):", _txtExpiryDate);
        AddHeaderRow(headerTable, 3, "Chẩn đoán (*):", _txtDiagnosis, "Trạng thái:", _lblStatus);
        AddHeaderRow(headerTable, 4, "Ghi chú:", _txtNotes, string.Empty, new Label { AutoSize = true });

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
            Height = 132,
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

        _cboRxDrug = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _nudPrescribedQuantity = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 10_000,
            Value = 10,
            TextAlign = HorizontalAlignment.Right
        };
        _txtDosage = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "VD: Uống 1 viên x 2 lần/ngày sau ăn" };
        _txtUsageInstructions = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Ghi chú thêm (tùy chọn)" };

        AddHeaderRow(lineTable, 0, "Thuốc Rx (*):", _cboRxDrug, "SL kê (*):", _nudPrescribedQuantity);
        AddHeaderRow(lineTable, 1, "Liều dùng (*):", _txtDosage, "Cách dùng:", _txtUsageInstructions);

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
        _dgvItems = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvItems);

        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.DrugId), Visible = false });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 72 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.DrugName), HeaderText = "Tên thuốc Rx", FillWeight = 135 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.ActiveIngredient), HeaderText = "Hoạt chất", FillWeight = 105 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.Unit), HeaderText = "ĐVT", FillWeight = 55 });

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.PrescribedQuantity), HeaderText = "SL kê", FillWeight = 62 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvItems.Columns.Add(colQty);

        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.Dosage), HeaderText = "Liều dùng", FillWeight = 140 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PrescriptionDetailRow.UsageInstructions), HeaderText = "Cách dùng", FillWeight = 100 });

        _dgvItems.SelectionChanged += (_, _) => OnDetailSelectionChanged();

        editorCard.Controls.Add(_dgvItems);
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
            IReadOnlyList<Customer> customers = _customerService.Search(isActive: true);
            List<CustomerOption> customerOptions = customers
                .Select(c => new CustomerOption(
                    c.Id,
                    c.CustomerCode,
                    c.FullName,
                    c.AllergyHistory,
                    $"[{c.CustomerCode}] {c.FullName}{(string.IsNullOrWhiteSpace(c.PhoneNumber) ? string.Empty : $" - {c.PhoneNumber}")}"))
                .ToList();

            _customerOptionsById = customerOptions.ToDictionary(x => x.Id);
            _cboCustomer.DisplayMember = nameof(CustomerOption.DisplayName);
            _cboCustomer.ValueMember = nameof(CustomerOption.Id);
            _cboCustomer.DataSource = customerOptions;

            // Chỉ lọc thuốc kê đơn (IsPrescriptionOnly = true) qua IInventoryQueryService (ISP TV1↔TV2)
            IReadOnlyList<DrugSummaryDto> rxDrugs = _inventoryQueryService.SearchAvailableDrugs(isPrescriptionOnly: true);
            List<RxDrugOption> drugOptions = rxDrugs
                .Select(d => new RxDrugOption(
                    d.DrugId,
                    d.DrugCode,
                    d.DrugName,
                    d.ActiveIngredient,
                    d.Unit,
                    d.TotalAvailableStock,
                    $"[{d.DrugCode}] {d.DrugName} ({d.ActiveIngredient}) | Tồn: {UIFormatHelper.FormatNumber(d.TotalAvailableStock)}"))
                .ToList();

            _rxDrugsById = drugOptions.ToDictionary(x => x.Id);
            _cboRxDrug.DisplayMember = nameof(RxDrugOption.DisplayName);
            _cboRxDrug.ValueMember = nameof(RxDrugOption.Id);
            _cboRxDrug.DataSource = drugOptions;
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

            IReadOnlyList<Prescription> list = _prescriptionService.Search(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                status: statusFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = list.Select(rx => new PrescriptionMasterRow(
                Id: rx.Id,
                PrescriptionCode: rx.PrescriptionCode,
                CustomerId: rx.CustomerId,
                CustomerName: _customerOptionsById.TryGetValue(rx.CustomerId, out var c) ? c.FullName : $"KH #{rx.CustomerId}",
                PrescribingDoctor: rx.PrescribingDoctor,
                MedicalFacility: rx.MedicalFacility,
                PrescriptionDate: rx.PrescriptionDate,
                ExpiryDate: rx.ExpiryDate,
                ItemCount: rx.Items.Count,
                StatusValue: rx.PrescriptionStatus,
                StatusText: FormatStatusLabel(rx.PrescriptionStatus))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvPrescriptions.DataSource = new BindingList<PrescriptionMasterRow>(rows);
                _dgvPrescriptions.ClearSelection();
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

        _selectedPrescriptionId = null;
        _selectedStatus = PrescriptionStatus.Pending;
        _selectedDetailDrugId = null;
        _workingLines.Clear();

        _txtPrescriptionCode.Text = $"DT-{DateTime.Now:yyyyMMdd-HHmmss}";
        _txtPrescribingDoctor.Text = string.Empty;
        _txtMedicalFacility.Text = string.Empty;
        _txtDiagnosis.Text = string.Empty;
        _dtpPrescriptionDate.Value = DateTime.Today;
        _txtNotes.Text = string.Empty;
        _nudPrescribedQuantity.Value = 10;
        _txtDosage.Text = string.Empty;
        _txtUsageInstructions.Text = string.Empty;

        _lblStatus.Text = "Lập mới (Pending)";
        _lblStatus.ForeColor = UITheme.Primary;

        UpdateExpiryPreview();
        UpdateCustomerAllergyBanner();
        BindDetailGrid();
        UpdateEditorState();
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvPrescriptions.CurrentRow?.DataBoundItem is not PrescriptionMasterRow masterRow)
        {
            return;
        }

        try
        {
            Prescription? doc = _prescriptionService.GetById(masterRow.Id);
            if (doc is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);
            _selectedPrescriptionId = doc.Id;
            _selectedStatus = doc.PrescriptionStatus;
            _selectedDetailDrugId = null;

            _txtPrescriptionCode.Text = doc.PrescriptionCode;
            SelectCustomerOption(doc.CustomerId);
            _txtPrescribingDoctor.Text = doc.PrescribingDoctor;
            _txtMedicalFacility.Text = doc.MedicalFacility;
            _txtDiagnosis.Text = doc.Diagnosis;
            _dtpPrescriptionDate.Value = doc.PrescriptionDate;
            _txtExpiryDate.Text = UIFormatHelper.FormatDate(doc.ExpiryDate);
            _txtNotes.Text = doc.Notes ?? string.Empty;

            _lblStatus.Text = FormatStatusLabel(doc.PrescriptionStatus);
            _lblStatus.ForeColor = doc.PrescriptionStatus switch
            {
                PrescriptionStatus.Pending => UITheme.Primary,
                PrescriptionStatus.Fulfilled => UITheme.Success,
                _ => UITheme.Danger
            };

            _workingLines.Clear();
            foreach (PrescriptionItem line in doc.Items)
            {
                RxDrugOption? drug = _rxDrugsById.GetValueOrDefault(line.DrugId);
                DrugSummaryDto? fallback = drug is null ? _inventoryQueryService.GetDrugInfo(line.DrugId) : null;

                _workingLines.Add(new PrescriptionDetailRow(
                    DrugId: line.DrugId,
                    DrugCode: drug?.DrugCode ?? fallback?.DrugCode ?? $"TH{line.DrugId:D3}",
                    DrugName: drug?.DrugName ?? fallback?.DrugName ?? $"Thuốc #{line.DrugId}",
                    ActiveIngredient: drug?.ActiveIngredient ?? fallback?.ActiveIngredient ?? string.Empty,
                    Unit: drug?.Unit ?? fallback?.Unit ?? string.Empty,
                    PrescribedQuantity: line.PrescribedQuantity,
                    Dosage: line.Dosage,
                    UsageInstructions: line.UsageInstructions ?? string.Empty));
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
        if (e.RowIndex < 0 || e.RowIndex >= _dgvPrescriptions.Rows.Count)
        {
            return;
        }

        if (_dgvPrescriptions.Rows[e.RowIndex].DataBoundItem is not PrescriptionMasterRow row)
        {
            return;
        }

        if (row.StatusValue is PrescriptionStatus.Expired or PrescriptionStatus.Cancelled)
        {
            _dgvPrescriptions.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.DangerRowBackground;
        }
        else if (row.StatusValue == PrescriptionStatus.Pending && DateTime.Today > row.ExpiryDate.Date)
        {
            _dgvPrescriptions.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.LowStockRowBackground;
        }
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvItems.CurrentRow?.DataBoundItem is not PrescriptionDetailRow row)
        {
            return;
        }

        _selectedDetailDrugId = row.DrugId;
        SelectRxDrugOption(row.DrugId);
        _nudPrescribedQuantity.Value = Math.Clamp(row.PrescribedQuantity, (int)_nudPrescribedQuantity.Minimum, (int)_nudPrescribedQuantity.Maximum);
        _txtDosage.Text = row.Dosage;
        _txtUsageInstructions.Text = row.UsageInstructions;
    }

    private void AddLineItem()
    {
        if (_selectedPrescriptionId.HasValue && _selectedStatus != PrescriptionStatus.Pending)
        {
            return;
        }

        if (!ValidateDetailLineLayer1(out RxDrugOption? drug, out int qty))
        {
            return;
        }

        if (_workingLines.Any(x => x.DrugId == drug!.Id))
        {
            MessageBox.Show($"Thuốc '{drug!.DrugName}' đã có trong đơn. Hãy dùng nút 'Cập nhật dòng'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _workingLines.Add(new PrescriptionDetailRow(
            DrugId: drug!.Id,
            DrugCode: drug.DrugCode,
            DrugName: drug.DrugName,
            ActiveIngredient: drug.ActiveIngredient,
            Unit: drug.Unit,
            PrescribedQuantity: qty,
            Dosage: _txtDosage.Text.Trim(),
            UsageInstructions: _txtUsageInstructions.Text.Trim()));

        _txtDosage.Clear();
        _txtUsageInstructions.Clear();
        BindDetailGrid();
    }

    private void UpdateSelectedLineItem()
    {
        if ((_selectedPrescriptionId.HasValue && _selectedStatus != PrescriptionStatus.Pending) || !_selectedDetailDrugId.HasValue)
        {
            return;
        }

        if (!ValidateDetailLineLayer1(out RxDrugOption? drug, out int qty))
        {
            return;
        }

        int index = _workingLines.FindIndex(x => x.DrugId == _selectedDetailDrugId.Value);
        if (index < 0)
        {
            return;
        }

        if (drug!.Id != _selectedDetailDrugId.Value && _workingLines.Any(x => x.DrugId == drug.Id))
        {
            MessageBox.Show($"Thuốc '{drug.DrugName}' đã tồn tại ở dòng khác.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _workingLines[index] = new PrescriptionDetailRow(
            DrugId: drug.Id,
            DrugCode: drug.DrugCode,
            DrugName: drug.DrugName,
            ActiveIngredient: drug.ActiveIngredient,
            Unit: drug.Unit,
            PrescribedQuantity: qty,
            Dosage: _txtDosage.Text.Trim(),
            UsageInstructions: _txtUsageInstructions.Text.Trim());

        BindDetailGrid();
    }

    private void RemoveSelectedLineItem()
    {
        if ((_selectedPrescriptionId.HasValue && _selectedStatus != PrescriptionStatus.Pending) || !_selectedDetailDrugId.HasValue)
        {
            return;
        }

        _workingLines.RemoveAll(x => x.DrugId == _selectedDetailDrugId.Value);
        _selectedDetailDrugId = null;
        BindDetailGrid();
    }

    private void SavePrescription()
    {
        if (_selectedPrescriptionId.HasValue && _selectedStatus != PrescriptionStatus.Pending)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool ok = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPrescriptionCode, "Mã đơn thuốc");
        ok &= FormValidationHelper.RequireComboSelected(_errorProvider, _cboCustomer, "khách hàng");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPrescribingDoctor, "Tên bác sĩ kê đơn");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMedicalFacility, "Cơ sở y tế");
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDiagnosis, "Chẩn đoán");

        if (!ok)
        {
            return;
        }

        if (_workingLines.Count == 0)
        {
            MessageBox.Show("Đơn thuốc Rx phải có ít nhất một dòng thuốc kê đơn.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_cboCustomer.SelectedItem is not CustomerOption selectedCustomer)
        {
            return;
        }

        var items = _workingLines
            .Select(line => new PrescriptionItemInput(line.DrugId, line.PrescribedQuantity, line.Dosage, line.UsageInstructions))
            .ToList();

        try
        {
            if (!_selectedPrescriptionId.HasValue)
            {
                Prescription created = _prescriptionService.CreatePrescription(
                    prescriptionCode: _txtPrescriptionCode.Text.Trim(),
                    customerId: selectedCustomer.Id,
                    prescribingDoctor: _txtPrescribingDoctor.Text.Trim(),
                    medicalFacility: _txtMedicalFacility.Text.Trim(),
                    diagnosis: _txtDiagnosis.Text.Trim(),
                    prescriptionDate: _dtpPrescriptionDate.Value.Date,
                    items: items,
                    notes: _txtNotes.Text.Trim());

                MessageBox.Show(
                    $"Đã tiếp nhận đơn thuốc Rx '{created.PrescriptionCode}' (hạn hiệu lực đến {UIFormatHelper.FormatDate(created.ExpiryDate)}).",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                Prescription updated = _prescriptionService.UpdatePrescription(
                    prescriptionId: _selectedPrescriptionId.Value,
                    prescribingDoctor: _txtPrescribingDoctor.Text.Trim(),
                    medicalFacility: _txtMedicalFacility.Text.Trim(),
                    diagnosis: _txtDiagnosis.Text.Trim(),
                    prescriptionDate: _dtpPrescriptionDate.Value.Date,
                    items: items,
                    notes: _txtNotes.Text.Trim());

                MessageBox.Show(
                    $"Đã cập nhật đơn thuốc Rx '{updated.PrescriptionCode}' (hạn hiệu lực đến {UIFormatHelper.FormatDate(updated.ExpiryDate)}).",
                    "Cập nhật thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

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
        if (!_selectedPrescriptionId.HasValue)
        {
            return;
        }

        try
        {
            Prescription updated = _prescriptionService.MarkExpiredIfOverdue(_selectedPrescriptionId.Value, DateTime.Now);
            MessageBox.Show($"Đã đánh dấu đơn '{updated.PrescriptionCode}' hết hạn.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        if (!_selectedPrescriptionId.HasValue)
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
            Prescription updated = _prescriptionService.CancelPrescription(_selectedPrescriptionId.Value, reason);
            MessageBox.Show($"Đã hủy đơn thuốc Rx '{updated.PrescriptionCode}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        drug = _cboRxDrug.SelectedItem as RxDrugOption;
        bool ok = drug is not null;
        if (!ok)
        {
            _errorProvider.SetError(_cboRxDrug, "Vui lòng chọn thuốc Rx.");
        }

        ok &= FormValidationHelper.RequirePositiveInt(_errorProvider, _nudPrescribedQuantity, "Số lượng kê", out qty);
        ok &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtDosage, "Liều dùng");
        return ok;
    }

    private void BindDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvItems.DataSource = new BindingList<PrescriptionDetailRow>(_workingLines.ToList());
            _dgvItems.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }

        int totalQty = _workingLines.Sum(x => x.PrescribedQuantity);
        _lblDetailSummary.Text = $"Số dòng Rx: {UIFormatHelper.FormatNumber(_workingLines.Count)} | Tổng SL kê: {UIFormatHelper.FormatNumber(totalQty)}";
    }

    private void UpdateExpiryPreview()
    {
        DateTime expiry = _dtpPrescriptionDate.Value.Date.AddDays(Prescription.DefaultValidityDays);
        _txtExpiryDate.Text = UIFormatHelper.FormatDate(expiry);
    }

    private void UpdateCustomerAllergyBanner()
    {
        if (_cboCustomer.SelectedItem is CustomerOption c && !string.IsNullOrWhiteSpace(c.AllergyHistory))
        {
            _lblAllergyWarning.Text = $"CẢNH BÁO DỊ ỨNG (BR07) — {c.FullName}: {c.AllergyHistory}";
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
        bool isNewMode = !_selectedPrescriptionId.HasValue;
        bool isPendingExisting = _selectedPrescriptionId.HasValue && _selectedStatus == PrescriptionStatus.Pending;
        bool canEdit = (isNewMode || isPendingExisting) && canWrite;

        _txtPrescriptionCode.ReadOnly = !isNewMode;
        _cboCustomer.Enabled = isNewMode;
        _txtPrescribingDoctor.ReadOnly = !canEdit;
        _txtMedicalFacility.ReadOnly = !canEdit;
        _txtDiagnosis.ReadOnly = !canEdit;
        _dtpPrescriptionDate.Enabled = canEdit;
        _txtNotes.ReadOnly = !canEdit;

        _cboRxDrug.Enabled = canEdit;
        _nudPrescribedQuantity.Enabled = canEdit;
        _txtDosage.Enabled = canEdit;
        _txtUsageInstructions.Enabled = canEdit;
        _btnAddLine.Enabled = canEdit;
        _btnUpdateLine.Enabled = canEdit;
        _btnRemoveLine.Enabled = canEdit;

        _btnSavePrescription.Text = isPendingExisting ? "Cập nhật đơn Rx" : "Lưu đơn thuốc Rx";
        _btnSavePrescription.Enabled = canEdit;
        _btnMarkExpired.Enabled = isPendingExisting && canWrite;
        _btnCancelPrescription.Enabled = isPendingExisting && canWrite;
    }

    private void SelectCustomerOption(int customerId)
    {
        for (int i = 0; i < _cboCustomer.Items.Count; i++)
        {
            if (_cboCustomer.Items[i] is CustomerOption opt && opt.Id == customerId)
            {
                _cboCustomer.SelectedIndex = i;
                return;
            }
        }
    }

    private void SelectRxDrugOption(int drugId)
    {
        for (int i = 0; i < _cboRxDrug.Items.Count; i++)
        {
            if (_cboRxDrug.Items[i] is RxDrugOption opt && opt.Id == drugId)
            {
                _cboRxDrug.SelectedIndex = i;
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
