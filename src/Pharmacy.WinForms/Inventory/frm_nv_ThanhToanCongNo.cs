using System.ComponentModel;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Thanh toán Công nợ Nhà cung cấp (Mục 3.4 BFD.pdf — BR13).
/// Validation 2 lớp: ErrorProvider ở UI &amp; Domain/Service ACID Transaction.
/// </summary>
public sealed class frm_nv_ThanhToanCongNo : Form
{
    private sealed record SupplierOption(int Id, string DisplayName, decimal CurrentDebt);
    private sealed record StatusOption(int Value, string Label);
    private sealed record PaymentMethodOption(PaymentMethod Value, string Label);

    private sealed record PaymentGridRow(
        int Id,
        string PaymentCode,
        DateTime PaymentDate,
        int SupplierId,
        string SupplierDisplay,
        decimal PaymentAmount,
        string PaymentMethodText,
        string ReferenceNumber,
        DocumentStatus Status,
        string StatusText,
        string Notes);

    private readonly SupplierDebtPaymentService _paymentService;
    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFrom = null!;
    private DateTimePicker _dtpTo = null!;
    private ComboBox _cboFilterSupplier = null!;
    private ComboBox _cboFilterStatus = null!;
    private Button _btnFilter = null!;
    private Button _btnResetFilter = null!;
    private Label _lblSummary = null!;
    private DataGridView _dgvPayments = null!;

    private TextBox _txtPaymentCode = null!;
    private DateTimePicker _dtpPaymentDate = null!;
    private ComboBox _cboSupplier = null!;
    private TextBox _txtCurrentDebt = null!;
    private TextBox _txtPaymentAmount = null!;
    private Button _btnPayFull = null!;
    private ComboBox _cboPaymentMethod = null!;
    private TextBox _txtReferenceNumber = null!;
    private TextBox _txtNotes = null!;
    private Label _lblSelectedStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSubmitPayment = null!;
    private Button _btnCancelPayment = null!;

    private Dictionary<int, NhaCungCap> _suppliersById = new();
    private int? _selectedPaymentId;
    private DocumentStatus _selectedStatus = DocumentStatus.Draft;

    public frm_nv_ThanhToanCongNo(
        SupplierDebtPaymentService paymentService,
        CatalogService catalogService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(paymentService);
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(userContext);

        _paymentService = paymentService;
        _catalogService = catalogService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadSuppliers();
        LoadPaymentGrid();
        PrepareNewPayment();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Thanh toán Công nợ Nhà cung cấp";
        MinimumSize = new Size(1060, 620);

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

        _dtpFrom = CreateDatePicker(DateTime.Today.AddMonths(-3), 110);
        _dtpTo = CreateDatePicker(DateTime.Today, 110);
        _cboFilterSupplier = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboFilterStatus.DisplayMember = nameof(StatusOption.Label);
        _cboFilterStatus.ValueMember = nameof(StatusOption.Value);
        _cboFilterStatus.DataSource = new List<StatusOption>
        {
            new(-1, "(Tất cả trạng thái)"),
            new((int)DocumentStatus.Completed, "Completed (Đã chi)"),
            new((int)DocumentStatus.Cancelled, "Cancelled (Đã hủy)")
        };

        _btnFilter = new Button { Text = "Lọc", Width = 80 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadPaymentGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 80 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) =>
        {
            _dtpFrom.Value = DateTime.Today.AddMonths(-3);
            _dtpTo.Value = DateTime.Today;
            if (_cboFilterSupplier.Items.Count > 0)
            {
                _cboFilterSupplier.SelectedIndex = 0;
            }
            _cboFilterStatus.SelectedIndex = 0;
            LoadPaymentGrid();
        };

        flow.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_dtpFrom);
        flow.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_dtpTo);
        flow.Controls.Add(new Label { Text = "NCC:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboFilterSupplier);
        flow.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Margin = new Padding(8, 6, 4, 0) });
        flow.Controls.Add(_cboFilterStatus);
        flow.Controls.Add(_btnFilter);
        flow.Controls.Add(_btnResetFilter);
        filterCard.Controls.Add(flow);

        var summaryPanel = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(4, 6, 4, 4) };
        _lblSummary = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.PrimaryDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        summaryPanel.Controls.Add(_lblSummary);

        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

        var detailCard = new Panel { Dock = DockStyle.Right, Width = 395, Padding = new Padding(14) };
        UITheme.StyleCardPanel(detailCard);
        BuildEditorPanel(detailCard);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        UITheme.StyleCardPanel(gridCard);

        _dgvPayments = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvPayments);
        ConfigureColumns();
        _dgvPayments.SelectionChanged += (_, _) => OnGridSelectionChanged();
        gridCard.Controls.Add(_dgvPayments);

        mainPanel.Controls.Add(gridCard);
        mainPanel.Controls.Add(detailCard);

        Controls.Add(mainPanel);
        Controls.Add(summaryPanel);
        Controls.Add(filterCard);
    }

    private void BuildEditorPanel(Panel container)
    {
        var lblHeader = new Label
        {
            Text = "LẬP PHIẾU THANH TOÁN CÔNG NỢ (BR13)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        var formTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 6)
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtPaymentCode = new TextBox { Dock = DockStyle.Fill };
        _dtpPaymentDate = CreateDatePicker(DateTime.Now, 180);
        _dtpPaymentDate.Dock = DockStyle.Fill;

        _cboSupplier = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboSupplier.SelectedIndexChanged += (_, _) => UpdateSupplierDebtDisplay();

        _txtCurrentDebt = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = UITheme.SurfaceLow,
            Font = UITheme.MonoBoldFont,
            ForeColor = UITheme.Danger,
            TextAlign = HorizontalAlignment.Right
        };

        var amountPanel = new Panel { Dock = DockStyle.Fill, Height = 30 };
        _txtPaymentAmount = new TextBox { Dock = DockStyle.Fill, Font = UITheme.MonoBoldFont, TextAlign = HorizontalAlignment.Right, PlaceholderText = "Nhập số tiền chi (VNĐ)..." };
        _btnPayFull = new Button { Text = "Trả hết", Dock = DockStyle.Right, Width = 72 };
        UITheme.StyleSecondaryButton(_btnPayFull);
        _btnPayFull.Height = 28;
        _btnPayFull.Click += (_, _) => FillFullDebt();
        amountPanel.Controls.Add(_txtPaymentAmount);
        amountPanel.Controls.Add(_btnPayFull);

        _cboPaymentMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboPaymentMethod.DisplayMember = nameof(PaymentMethodOption.Label);
        _cboPaymentMethod.ValueMember = nameof(PaymentMethodOption.Value);
        _cboPaymentMethod.DataSource = new List<PaymentMethodOption>
        {
            new(PaymentMethod.BankTransfer, "Chuyển khoản ngân hàng"),
            new(PaymentMethod.Cash, "Tiền mặt"),
            new(PaymentMethod.Card, "Thẻ / Ủy nhiệm chi")
        };

        _txtReferenceNumber = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Số UNC / Phiếu chi..." };
        _txtNotes = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };
        _lblSelectedStatus = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            TextAlign = ContentAlignment.MiddleLeft
        };

        AddFormRow(formTable, 0, "Mã phiếu chi (*):", _txtPaymentCode);
        AddFormRow(formTable, 1, "Ngày chi (*):", _dtpPaymentDate);
        AddFormRow(formTable, 2, "Nhà cung cấp (*):", _cboSupplier);
        AddFormRow(formTable, 3, "Công nợ hiện tại:", _txtCurrentDebt);
        AddFormRow(formTable, 4, "Số tiền trả (*):", amountPanel);
        AddFormRow(formTable, 5, "Phương thức (*):", _cboPaymentMethod);
        AddFormRow(formTable, 6, "Số tham chiếu:", _txtReferenceNumber);
        AddFormRow(formTable, 7, "Ghi chú:", _txtNotes);
        AddFormRow(formTable, 8, "Trạng thái:", _lblSelectedStatus);

        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 86,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 6, 0, 0)
        };

        _btnNew = new Button { Text = "Tạo phiếu mới", Width = 114 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => PrepareNewPayment();

        _btnSubmitPayment = new Button { Text = "Xác nhận thanh toán", Width = 158 };
        UITheme.StylePrimaryButton(_btnSubmitPayment);
        _btnSubmitPayment.Click += (_, _) => SubmitPayment();

        _btnCancelPayment = new Button { Text = "Hủy phiếu chi (Admin)", Width = 165 };
        UITheme.StyleDangerButton(_btnCancelPayment);
        _btnCancelPayment.Click += (_, _) => CancelSelectedPayment();

        buttonBar.Controls.Add(_btnNew);
        buttonBar.Controls.Add(_btnSubmitPayment);
        buttonBar.Controls.Add(_btnCancelPayment);

        container.Controls.Add(buttonBar);
        container.Controls.Add(formTable);
        container.Controls.Add(lblHeader);
    }

    private void ConfigureColumns()
    {
        _dgvPayments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.PaymentCode), HeaderText = "Mã phiếu chi", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.PaymentDate), HeaderText = "Ngày chi", FillWeight = 95 };
        UIFormatHelper.ConfigureDateTimeColumn(colDate);
        _dgvPayments.Columns.Add(colDate);

        _dgvPayments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.SupplierDisplay), HeaderText = "Nhà cung cấp", FillWeight = 165 });

        var colAmount = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.PaymentAmount), HeaderText = "Số tiền chi", FillWeight = 105 };
        UIFormatHelper.ConfigureCurrencyColumn(colAmount);
        _dgvPayments.Columns.Add(colAmount);

        _dgvPayments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.PaymentMethodText), HeaderText = "Phương thức", FillWeight = 90 });
        _dgvPayments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.ReferenceNumber), HeaderText = "Tham chiếu", FillWeight = 90 });
        _dgvPayments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PaymentGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 80 });
        UITheme.EnableStatusBadgeColumn(_dgvPayments, nameof(PaymentGridRow.StatusText));
    }

    private void ApplyRolePermissions()
    {
        bool canPay = _userContext.Role is UserRole.Admin or UserRole.WarehouseManager;
        bool canCancel = _userContext.Role == UserRole.Admin;

        _btnNew.Enabled = canPay;
        _btnSubmitPayment.Enabled = canPay;
        _btnCancelPayment.Visible = canCancel;
    }

    private void LoadSuppliers()
    {
        try
        {
            IReadOnlyList<NhaCungCap> allSuppliers = _catalogService.GetSuppliers(includeInactive: true);
            _suppliersById = allSuppliers.ToDictionary(s => s.Id);

            var filterOptions = new List<SupplierOption> { new(0, "(Tất cả nhà cung cấp)", 0m) };
            filterOptions.AddRange(allSuppliers.Select(s => new SupplierOption(s.Id, $"{s.SupplierCode} - {s.SupplierName}", s.CurrentDebt)));

            int? currentFilterId = _cboFilterSupplier.SelectedValue as int?;
            _cboFilterSupplier.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboFilterSupplier.ValueMember = nameof(SupplierOption.Id);
            _cboFilterSupplier.DataSource = filterOptions;
            if (currentFilterId.HasValue && filterOptions.Any(o => o.Id == currentFilterId.Value))
            {
                _cboFilterSupplier.SelectedValue = currentFilterId.Value;
            }

            var activeOptions = allSuppliers
                .Where(s => s.IsActive)
                .Select(s => new SupplierOption(s.Id, $"{s.SupplierCode} - {s.SupplierName} (Nợ: {UIFormatHelper.FormatCurrencyPlain(s.CurrentDebt)})", s.CurrentDebt))
                .ToList();

            int? selectedSupplierId = _cboSupplier.SelectedValue as int?;
            _cboSupplier.DisplayMember = nameof(SupplierOption.DisplayName);
            _cboSupplier.ValueMember = nameof(SupplierOption.Id);
            _cboSupplier.DataSource = activeOptions;
            if (selectedSupplierId.HasValue && activeOptions.Any(o => o.Id == selectedSupplierId.Value))
            {
                _cboSupplier.SelectedValue = selectedSupplierId.Value;
            }

            UpdateSupplierDebtDisplay();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp nhà cung cấp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadPaymentGrid()
    {
        _errorProvider.SetError(_dtpTo, string.Empty);

        DateTime fromDate = _dtpFrom.Value.Date;
        DateTime toDate = _dtpTo.Value.Date;
        if (toDate < fromDate)
        {
            _errorProvider.SetError(_dtpTo, "Ngày kết thúc phải >= ngày bắt đầu.");
            return;
        }

        try
        {
            int? supplierId = _cboFilterSupplier.SelectedValue is int sid && sid > 0 ? sid : null;
            DocumentStatus? status = _cboFilterStatus.SelectedValue is int st && st >= 0 ? (DocumentStatus)st : null;

            IReadOnlyList<PhieuThanhToanCongNo> payments = _paymentService.GetPayments(
                fromDate: fromDate,
                toDate: toDate.AddDays(1).AddSeconds(-1),
                supplierId: supplierId,
                status: status);

            var rows = payments.Select(p =>
            {
                string supplierName = _suppliersById.TryGetValue(p.SupplierId, out NhaCungCap? supplier)
                    ? $"{supplier.SupplierCode} - {supplier.SupplierName}"
                    : $"NCC #{p.SupplierId}";

                return new PaymentGridRow(
                    p.Id,
                    p.PaymentCode,
                    p.PaymentDate,
                    p.SupplierId,
                    supplierName,
                    p.PaymentAmount,
                    FormatPaymentMethod(p.PaymentMethod),
                    p.ReferenceNumber ?? string.Empty,
                    p.Status,
                    p.Status.ToString(),
                    p.Notes ?? string.Empty);
            }).ToList();

            _dgvPayments.DataSource = new BindingList<PaymentGridRow>(rows);

            int completedCount = rows.Count(r => r.Status == DocumentStatus.Completed);
            decimal totalCompleted = rows
                .Where(r => r.Status == DocumentStatus.Completed)
                .Sum(r => r.PaymentAmount);
            decimal totalDebtRemaining = _suppliersById.Values.Sum(s => s.CurrentDebt);

            _lblSummary.Text =
                $"Số phiếu chi hoàn tất: {UIFormatHelper.FormatNumber(completedCount)} | " +
                $"Tổng đã chi trong kỳ: {UIFormatHelper.FormatCurrency(totalCompleted)} | " +
                $"Tổng công nợ NCC còn lại: {UIFormatHelper.FormatCurrency(totalDebtRemaining)}";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp danh sách thanh toán công nợ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_dgvPayments.CurrentRow?.DataBoundItem is not PaymentGridRow row)
        {
            return;
        }

        _selectedPaymentId = row.Id;
        _selectedStatus = row.Status;

        _txtPaymentCode.Text = row.PaymentCode;
        _dtpPaymentDate.Value = row.PaymentDate;
        _cboSupplier.SelectedValue = row.SupplierId;
        _txtPaymentAmount.Text = UIFormatHelper.FormatCurrencyPlain(row.PaymentAmount);
        _txtReferenceNumber.Text = row.ReferenceNumber;
        _txtNotes.Text = row.Notes;
        _lblSelectedStatus.Text = row.StatusText;

        _txtPaymentCode.ReadOnly = true;
        _btnSubmitPayment.Enabled = false;
        _btnCancelPayment.Enabled = _userContext.Role == UserRole.Admin && row.Status == DocumentStatus.Completed;
    }

    private void PrepareNewPayment()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedPaymentId = null;
        _selectedStatus = DocumentStatus.Draft;

        _txtPaymentCode.ReadOnly = false;
        _txtPaymentCode.Text = $"PCN-{DateTime.Now:yyyyMMdd-HHmmss}";
        _dtpPaymentDate.Value = DateTime.Now;
        _txtPaymentAmount.Text = string.Empty;
        _txtReferenceNumber.Text = string.Empty;
        _txtNotes.Text = string.Empty;
        _lblSelectedStatus.Text = "Phiếu mới (Chưa xác nhận)";

        bool canPay = _userContext.Role is UserRole.Admin or UserRole.WarehouseManager;
        _btnSubmitPayment.Enabled = canPay;
        _btnCancelPayment.Enabled = false;
        UpdateSupplierDebtDisplay();
    }

    private void UpdateSupplierDebtDisplay()
    {
        if (_cboSupplier.SelectedItem is SupplierOption opt)
        {
            _txtCurrentDebt.Text = UIFormatHelper.FormatCurrency(opt.CurrentDebt);
        }
        else
        {
            _txtCurrentDebt.Text = UIFormatHelper.FormatCurrency(0m);
        }
    }

    private void FillFullDebt()
    {
        if (_cboSupplier.SelectedItem is SupplierOption opt && opt.CurrentDebt > 0m)
        {
            _txtPaymentAmount.Text = UIFormatHelper.FormatCurrencyPlain(opt.CurrentDebt);
        }
    }

    private void SubmitPayment()
    {
        if (_selectedPaymentId.HasValue)
        {
            PrepareNewPayment();
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool validCode = FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPaymentCode, "Mã phiếu chi");
        bool validSupplier = FormValidationHelper.RequireComboSelected(_errorProvider, _cboSupplier, "Nhà cung cấp");
        bool validAmount = FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtPaymentAmount, "Số tiền thanh toán", out decimal amount);

        if (!validCode || !validSupplier || !validAmount)
        {
            return;
        }

        if (_cboSupplier.SelectedItem is not SupplierOption supplier)
        {
            _errorProvider.SetError(_cboSupplier, "Vui lòng chọn nhà cung cấp hợp lệ.");
            return;
        }

        if (amount > supplier.CurrentDebt)
        {
            _errorProvider.SetError(_txtPaymentAmount, $"Số tiền chi không được vượt công nợ hiện tại ({UIFormatHelper.FormatCurrency(supplier.CurrentDebt)}).");
            return;
        }

        PaymentMethod method = _cboPaymentMethod.SelectedValue is PaymentMethod pm
            ? pm
            : PaymentMethod.BankTransfer;

        try
        {
            PhieuThanhToanCongNo created = _paymentService.PaySupplierDebt(
                paymentCode: _txtPaymentCode.Text.Trim(),
                supplierId: supplier.Id,
                paymentAmount: amount,
                paymentMethod: method,
                referenceNumber: _txtReferenceNumber.Text,
                notes: _txtNotes.Text,
                paymentDate: _dtpPaymentDate.Value);

            MessageBox.Show(
                $"Đã lập phiếu chi {created.PaymentCode} thanh toán {UIFormatHelper.FormatCurrency(created.PaymentAmount)} thành công.",
                "Thanh toán công nợ NCC",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadSuppliers();
            LoadPaymentGrid();
            PrepareNewPayment();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể thanh toán công nợ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CancelSelectedPayment()
    {
        if (!_selectedPaymentId.HasValue || _selectedStatus != DocumentStatus.Completed)
        {
            return;
        }

        string reason = string.IsNullOrWhiteSpace(_txtNotes.Text)
            ? "Hủy phiếu chi công nợ do sai sót chứng từ"
            : _txtNotes.Text.Trim();

        DialogResult confirm = MessageBox.Show(
            "Xác nhận hủy phiếu thanh toán công nợ này (trong hạn 24h) và hoàn lại dư nợ cho Nhà cung cấp?",
            "Xác nhận hủy phiếu chi (Admin)",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            PhieuThanhToanCongNo cancelled = _paymentService.CancelPayment(_selectedPaymentId.Value, reason);
            MessageBox.Show(
                $"Đã hủy phiếu {cancelled.PaymentCode} và hoàn lại {UIFormatHelper.FormatCurrency(cancelled.PaymentAmount)} vào công nợ NCC.",
                "Hủy phiếu chi thành công",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadSuppliers();
            LoadPaymentGrid();
            PrepareNewPayment();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Không thể hủy phiếu chi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string FormatPaymentMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.BankTransfer => "Chuyển khoản",
        PaymentMethod.Card => "Thẻ / UNC",
        _ => method.ToString()
    };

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

    private static void AddFormRow(TableLayoutPanel table, int rowIndex, string labelText, Control input)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 6, 7)
        };
        input.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }
}
