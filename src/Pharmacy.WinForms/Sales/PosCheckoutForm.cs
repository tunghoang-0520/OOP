using System.ComponentModel;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Patterns;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Events;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Nghiệp vụ Bán thuốc POS &amp; Quản lý Hóa đơn [Master-Detail #4] (UC07, UC08, BR06–BR10).
/// - 0 SQL, 0 tính chiết khấu cứng trong Form: nạp ĐỘNG ComboBox chiến lược từ DiscountStrategyResolver.GetAllStrategies() (Live OCP).
/// - Thanh toán gọi PharmacyCheckoutFacade.CompleteSale; Hủy HĐ gọi PharmacyCheckoutFacade.CancelInvoice (ACID xuyên PH TV2→TV1).
/// - Đăng ký IPharmacyEventBus và BẮT BUỘC Unsubscribe trong OnFormClosing chống memory leak.
/// </summary>
public sealed class PosCheckoutForm : Form,
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IPharmacyEventObserver<InvoiceCancelledEvent>
{
    private sealed record CustomerOption(int? Id, string DisplayName, string? AllergyHistory, CustomerTier? Tier, int Points);
    private sealed record PrescriptionOption(int? Id, string DisplayName);
    private sealed record PaymentOption(PaymentMethod Value, string Label);
    private sealed record StatusFilterOption(int? Value, string Label);
    private sealed record ChannelFilterOption(bool? Value, string Label);

    private sealed record DrugSaleOption(
        int Id,
        string DrugCode,
        string DrugName,
        string ActiveIngredient,
        string Unit,
        decimal ListPrice,
        int TotalAvailableStock,
        bool IsPrescriptionOnly,
        string DisplayName);

    private sealed record InvoiceMasterRow(
        int Id,
        string InvoiceCode,
        DateTime DocumentDate,
        string SalesChannel,
        decimal TotalAmount,
        DocumentStatus StatusValue,
        string StatusText);

    private sealed record InvoiceDetailRow(
        int DrugId,
        string DrugCode,
        string DrugName,
        string ActiveIngredient,
        string DrugCategory,
        string FefoBatchInfo,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal);

    private readonly PharmacyCheckoutFacade _checkoutFacade;
    private readonly SalesService _salesService;
    private readonly CustomerService _customerService;
    private readonly PrescriptionService _prescriptionService;
    private readonly IInventoryQueryService _inventoryQueryService;
    private readonly DiscountStrategyResolver _discountStrategyResolver;
    private readonly IPharmacyEventBus _eventBus;
    private readonly ICurrentUserContext _userContext;
    private readonly ClinicalSafetyAdvisor? _clinicalSafetyAdvisor;
    private readonly ErrorProvider _errorProvider;

    private DateTimePicker _dtpFilterFrom = null!;
    private DateTimePicker _dtpFilterTo = null!;
    private ComboBox _cboFilterStatus = null!;
    private ComboBox _cboFilterChannel = null!;
    private TextBox _txtFilterKeyword = null!;
    private Button _btnFilter = null!;
    private Button _btnNewInvoice = null!;
    private DataGridView _dgvInvoices = null!;

    private TextBox _txtInvoiceCode = null!;
    private ComboBox _cboCustomer = null!;
    private ComboBox _cboPrescription = null!;
    private ComboBox _cboDiscountStrategy = null!;
    private ComboBox _cboPaymentMethod = null!;
    private TextBox _txtNotes = null!;
    private Label _lblInvoiceStatus = null!;
    private Label _lblAllergyBanner = null!;

    private ComboBox _cboDrug = null!;
    private NumericUpDown _nudQuantity = null!;
    private TextBox _txtUnitPricePreview = null!;
    private TextBox _txtAvailableStock = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvItems = null!;

    private Label _lblSubtotal = null!;
    private Label _lblDiscountAmount = null!;
    private Label _lblTotalAmount = null!;
    private Label _lblEstimatedPoints = null!;
    private Button _btnCheckout = null!;
    private Button _btnCancelInvoice = null!;

    private readonly List<InvoiceDetailRow> _cartLines = [];
    private Dictionary<int, DrugSaleOption> _drugsById = new();
    private int? _selectedInvoiceId;
    private DocumentStatus _selectedInvoiceStatus = DocumentStatus.Draft;
    private int? _selectedCartDrugId;
    private bool _isBindingMaster;
    private bool _isBindingDetails;
    private bool _isSubscribed;

    public PosCheckoutForm(
        PharmacyCheckoutFacade checkoutFacade,
        SalesService salesService,
        CustomerService customerService,
        PrescriptionService prescriptionService,
        IInventoryQueryService inventoryQueryService,
        DiscountStrategyResolver discountStrategyResolver,
        IPharmacyEventBus eventBus,
        ICurrentUserContext userContext,
        ClinicalSafetyAdvisor? clinicalSafetyAdvisor = null)
    {
        ArgumentNullException.ThrowIfNull(checkoutFacade);
        ArgumentNullException.ThrowIfNull(salesService);
        ArgumentNullException.ThrowIfNull(customerService);
        ArgumentNullException.ThrowIfNull(prescriptionService);
        ArgumentNullException.ThrowIfNull(inventoryQueryService);
        ArgumentNullException.ThrowIfNull(discountStrategyResolver);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(userContext);

        _checkoutFacade = checkoutFacade;
        _salesService = salesService;
        _customerService = customerService;
        _prescriptionService = prescriptionService;
        _inventoryQueryService = inventoryQueryService;
        _discountStrategyResolver = discountStrategyResolver;
        _eventBus = eventBus;
        _userContext = userContext;
        _clinicalSafetyAdvisor = clinicalSafetyAdvisor;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        SubscribeEventBus();
        LoadReferenceData();
        StartNewInvoice();
        LoadInvoiceHistoryGrid();
    }

    private void SubscribeEventBus()
    {
        if (_isSubscribed)
        {
            return;
        }

        _eventBus.Subscribe<InvoiceCompletedEvent>(this);
        _eventBus.Subscribe<InvoiceCancelledEvent>(this);
        _isSubscribed = true;
    }

    void IPharmacyEventObserver<InvoiceCompletedEvent>.Handle(InvoiceCompletedEvent domainEvent)
    {
        ScheduleUiRefresh();
    }

    void IPharmacyEventObserver<InvoiceCancelledEvent>.Handle(InvoiceCancelledEvent domainEvent)
    {
        ScheduleUiRefresh();
    }

    private void ScheduleUiRefresh()
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        void RefreshAction()
        {
            if (IsDisposed)
            {
                return;
            }

            LoadAvailableDrugsOnly();
            LoadInvoiceHistoryGrid();
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(RefreshAction));
        }
        else
        {
            RefreshAction();
        }
    }

    private void UnsubscribeEventBus()
    {
        if (_isSubscribed)
        {
            _eventBus.Unsubscribe<InvoiceCompletedEvent>(this);
            _eventBus.Unsubscribe<InvoiceCancelledEvent>(this);
            _isSubscribed = false;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnsubscribeEventBus();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnsubscribeEventBus();
            _errorProvider.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Bán thuốc POS & Quản lý Hóa đơn (UC07 / UC08 — FEFO & Strategy)";
        MinimumSize = new Size(1160, 700);

        Panel filterCard = BuildFilterPanel();
        var contentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        Panel masterCard = BuildMasterListCard();
        Panel posCard = BuildPosEditorCard();
        var spacer = new Panel { Dock = DockStyle.Left, Width = 10 };

        contentPanel.Controls.Add(posCard);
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

        _dtpFilterFrom = CreateDatePicker(DateTime.Today.AddMonths(-3), 106);
        _dtpFilterTo = CreateDatePicker(DateTime.Today, 106);

        _cboFilterStatus = new ComboBox
        {
            Width = 132,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(StatusFilterOption.Label),
            ValueMember = nameof(StatusFilterOption.Value),
            DataSource = new List<StatusFilterOption>
            {
                new(null, "Mọi trạng thái"),
                new((int)DocumentStatus.Completed, "Hoàn tất"),
                new((int)DocumentStatus.Draft, "Nháp"),
                new((int)DocumentStatus.Cancelled, "Đã hủy")
            }
        };

        _cboFilterChannel = new ComboBox
        {
            Width = 112,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(ChannelFilterOption.Label),
            ValueMember = nameof(ChannelFilterOption.Value),
            DataSource = new List<ChannelFilterOption>
            {
                new(null, "OTC & Rx"),
                new(false, "Chỉ OTC"),
                new(true, "Chỉ Rx")
            }
        };

        _txtFilterKeyword = new TextBox { Width = 135, PlaceholderText = "Mã HĐ, tên KH, SĐT..." };
        _txtFilterKeyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadInvoiceHistoryGrid();
            }
        };

        _btnFilter = new Button { Text = "Lọc HĐ", Width = 80 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadInvoiceHistoryGrid();

        _btnNewInvoice = new Button { Text = "+ HĐ mới", Width = 108 };
        UITheme.StyleSecondaryButton(_btnNewInvoice);
        _btnNewInvoice.Click += (_, _) => StartNewInvoice();

        flow.Controls.Add(new Label { Text = "Từ:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_dtpFilterFrom);
        flow.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Margin = new Padding(6, 7, 4, 0) });
        flow.Controls.Add(_dtpFilterTo);
        flow.Controls.Add(_cboFilterStatus);
        flow.Controls.Add(_cboFilterChannel);
        flow.Controls.Add(_txtFilterKeyword);
        flow.Controls.Add(_btnFilter);
        flow.Controls.Add(_btnNewInvoice);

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

        var lblHeader = new Label
        {
            Text = "LỊCH SỬ HÓA ĐƠN BÁN THUỐC",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _dgvInvoices = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvInvoices);

        _dgvInvoices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.Id), Visible = false });
        _dgvInvoices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.InvoiceCode), HeaderText = "Mã HĐ", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.DocumentDate), HeaderText = "Ngày lập", FillWeight = 100 };
        UIFormatHelper.ConfigureDateTimeColumn(colDate);
        _dgvInvoices.Columns.Add(colDate);

        _dgvInvoices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.SalesChannel), HeaderText = "Loại", FillWeight = 48 });

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.TotalAmount), HeaderText = "Thanh toán", FillWeight = 90 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvInvoices.Columns.Add(colTotal);

        _dgvInvoices.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.StatusText), HeaderText = "TT", FillWeight = 66 });
        UITheme.EnableStatusBadgeColumn(_dgvInvoices, nameof(InvoiceMasterRow.SalesChannel), nameof(InvoiceMasterRow.StatusText));

        _dgvInvoices.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvInvoices.RowPrePaint += OnMasterRowPrePaint;

        masterCard.Controls.Add(_dgvInvoices);
        masterCard.Controls.Add(lblHeader);
        return masterCard;
    }

    private Panel BuildPosEditorCard()
    {
        var posCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };
        UITheme.StyleCardPanel(posCard);

        // 1. Header section
        var headerGroup = new Panel { Dock = DockStyle.Top, Height = 196 };
        var lblHeaderTitle = new Label
        {
            Text = "LẬP HÓA ĐƠN BÁN THUỐC POS (TỰ ĐỘNG PHÂN BỔ LÔ FEFO TỪ TV1)",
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
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _txtInvoiceCode = new TextBox { Dock = DockStyle.Fill };

        _cboCustomer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboCustomer.SelectedIndexChanged += (_, _) => OnCustomerChanged();

        _cboPrescription = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };

        // Nạp ĐỘNG danh sách chiến lược (4 Strategy OCP + CTKM đang hiệu lực từ danh mục dbo.Promotion)
        _cboDiscountStrategy = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(IDiscountStrategy.DisplayName),
            ValueMember = nameof(IDiscountStrategy.Code),
            DataSource = _discountStrategyResolver.GetAllStrategiesWithCatalogPromotions().ToList()
        };
        _cboDiscountStrategy.SelectedIndexChanged += (_, _) => RecalculateDynamicTotals();

        _cboPaymentMethod = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(PaymentOption.Label),
            ValueMember = nameof(PaymentOption.Value),
            DataSource = new List<PaymentOption>
            {
                new(PaymentMethod.Cash, "Tiền mặt (Cash)"),
                new(PaymentMethod.BankTransfer, "Chuyển khoản (BankTransfer)"),
                new(PaymentMethod.Card, "Thẻ ngân hàng (Card)")
            }
        };

        _txtNotes = new TextBox { Dock = DockStyle.Fill };
        _lblInvoiceStatus = new Label
        {
            Text = "Đơn mới (Draft)",
            AutoSize = true,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã hóa đơn (*):", _txtInvoiceCode, "Khách hàng:", _cboCustomer);
        AddHeaderRow(headerTable, 1, "Đơn thuốc Rx:", _cboPrescription, "Chiến lược GG:", _cboDiscountStrategy);
        AddHeaderRow(headerTable, 2, "Thanh toán:", _cboPaymentMethod, "Trạng thái:", _lblInvoiceStatus);
        AddHeaderRow(headerTable, 3, "Ghi chú:", _txtNotes, string.Empty, new Label { AutoSize = true });

        _lblAllergyBanner = new Label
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

        headerGroup.Controls.Add(_lblAllergyBanner);
        headerGroup.Controls.Add(headerTable);
        headerGroup.Controls.Add(lblHeaderTitle);

        // 2. Cart line editor
        var linePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 120,
            Padding = new Padding(0, 6, 0, 6)
        };

        var lblLineTitle = new Label
        {
            Text = "CHI TIẾT GIỎ HÀNG THUỐC (TRA CỨU TỒN KHẢ DỤNG QUA IInventoryQueryService)",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 22
        };

        var lineTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 6,
            AutoSize = true
        };
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74));
        lineTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        _cboDrug = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboDrug.SelectedIndexChanged += (_, _) => UpdateSelectedDrugPreview();

        _nudQuantity = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 10_000,
            Value = 1,
            TextAlign = HorizontalAlignment.Right
        };

        _txtUnitPricePreview = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            TextAlign = HorizontalAlignment.Right,
            BackColor = UITheme.Background
        };

        _txtAvailableStock = new TextBox
        {
            Width = 100,
            ReadOnly = true,
            TextAlign = HorizontalAlignment.Right,
            BackColor = UITheme.Background,
            Margin = new Padding(4, 3, 8, 3)
        };

        lineTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lineTable.Controls.Add(new Label { Text = "Thuốc (*):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 4) }, 0, 0);
        lineTable.Controls.Add(_cboDrug, 1, 0);
        lineTable.Controls.Add(new Label { Text = "SL (*):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 4) }, 2, 0);
        lineTable.Controls.Add(_nudQuantity, 3, 0);
        lineTable.Controls.Add(new Label { Text = "Đơn giá:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 4) }, 4, 0);
        lineTable.Controls.Add(_txtUnitPricePreview, 5, 0);

        var lineButtonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm thuốc", Width = 126, Height = 30 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddCartLine();

        _btnUpdateLine = new Button { Text = "Cập nhật SL", Width = 114, Height = 30 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateSelectedCartLine();

        _btnRemoveLine = new Button { Text = "Xóa dòng", Width = 98, Height = 30 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveSelectedCartLine();

        lineButtonBar.Controls.Add(_btnAddLine);
        lineButtonBar.Controls.Add(_btnUpdateLine);
        lineButtonBar.Controls.Add(_btnRemoveLine);
        lineButtonBar.Controls.Add(new Label { Text = "Tồn khả dụng:", AutoSize = true, Margin = new Padding(12, 7, 2, 0) });
        lineButtonBar.Controls.Add(_txtAvailableStock);

        linePanel.Controls.Add(lineButtonBar);
        linePanel.Controls.Add(lineTable);
        linePanel.Controls.Add(lblLineTitle);

        // 3. Totals & Checkout Footer (Mint POS Callout per Stitch DESIGN.md)
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 112,
            Padding = new Padding(12, 10, 12, 8),
            BackColor = UITheme.SuccessSoft
        };
        UITheme.StyleMintCalloutPanel(footerPanel);

        var totalsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        totalsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106));
        totalsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        totalsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
        totalsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
        totalsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        totalsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        _lblSubtotal = CreateAmountLabel("0 VNĐ", UITheme.MonoFont, UITheme.TextPrimary);
        _lblDiscountAmount = CreateAmountLabel("0 VNĐ", UITheme.MonoFont, UITheme.Success);
        _lblTotalAmount = CreateAmountLabel("0 VNĐ", UITheme.CurrencyPosFont, UITheme.Primary);
        _lblEstimatedPoints = CreateAmountLabel("0 điểm", UITheme.SmallFont, UITheme.TextSecondary);

        totalsTable.Controls.Add(new Label { Text = "Tạm tính:", AutoSize = true }, 0, 0);
        totalsTable.Controls.Add(_lblSubtotal, 1, 0);
        totalsTable.Controls.Add(new Label { Text = "Giảm giá:", AutoSize = true }, 0, 1);
        totalsTable.Controls.Add(_lblDiscountAmount, 1, 1);
        totalsTable.Controls.Add(new Label { Text = "Tổng cộng:", AutoSize = true, Font = UITheme.BoldFont, Padding = new Padding(0, 5, 0, 0) }, 0, 2);
        totalsTable.Controls.Add(_lblTotalAmount, 1, 2);
        totalsTable.Controls.Add(new Label { Text = "Điểm cộng:", AutoSize = true, Font = UITheme.SmallFont, ForeColor = UITheme.TextMuted }, 0, 3);
        totalsTable.Controls.Add(_lblEstimatedPoints, 1, 3);

        var checkoutFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 258,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent,
            Padding = new Padding(6, 24, 0, 0)
        };

        _btnCheckout = new Button { Text = "Thanh toán", Width = 136, Height = 40 };
        UITheme.StylePrimaryButton(_btnCheckout);
        _btnCheckout.Click += (_, _) => ExecuteCheckout();

        _btnCancelInvoice = new Button { Text = "Hủy HĐ", Width = 104, Height = 40, Enabled = false };
        UITheme.StyleDangerButton(_btnCancelInvoice);
        _btnCancelInvoice.Click += (_, _) => ExecuteCancelInvoice();

        checkoutFlow.Controls.Add(_btnCheckout);
        checkoutFlow.Controls.Add(_btnCancelInvoice);

        footerPanel.Controls.Add(totalsTable);
        footerPanel.Controls.Add(checkoutFlow);

        // 4. Cart / Detail DataGridView
        _dgvItems = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvItems);

        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.DrugId), Visible = false });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 68 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 135 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.ActiveIngredient), HeaderText = "Hoạt chất", FillWeight = 100 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.DrugCategory), HeaderText = "Loại", FillWeight = 48 });
        _dgvItems.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.FefoBatchInfo), HeaderText = "Lô FEFO", FillWeight = 90 });

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.Quantity), HeaderText = "SL", FillWeight = 52 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvItems.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.UnitPrice), HeaderText = "Đơn giá bán", FillWeight = 88 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvItems.Columns.Add(colPrice);

        var colLineTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.LineTotal), HeaderText = "Thành tiền", FillWeight = 96 };
        UIFormatHelper.ConfigureCurrencyColumn(colLineTotal);
        _dgvItems.Columns.Add(colLineTotal);
        UITheme.EnableStatusBadgeColumn(_dgvItems, nameof(InvoiceDetailRow.DrugCategory));

        _dgvItems.SelectionChanged += (_, _) => OnDetailSelectionChanged();

        posCard.Controls.Add(_dgvItems);
        posCard.Controls.Add(footerPanel);
        posCard.Controls.Add(linePanel);
        posCard.Controls.Add(headerGroup);
        return posCard;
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

    private static Label CreateAmountLabel(string text, Font font, Color color)
    {
        return new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight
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
            var customerOptions = new List<CustomerOption>
            {
                new(null, "(Khách vãng lai — OTC không tích điểm)", null, null, 0)
            };
            customerOptions.AddRange(customers.Select(c => new CustomerOption(
                c.Id,
                $"[{c.CustomerCode}] {c.FullName} ({c.MemberTier} - {UIFormatHelper.FormatNumber(c.LoyaltyPoints)}đ)",
                c.AllergyHistory,
                c.MemberTier,
                c.LoyaltyPoints)));

            _cboCustomer.DisplayMember = nameof(CustomerOption.DisplayName);
            _cboCustomer.ValueMember = nameof(CustomerOption.Id);
            _cboCustomer.DataSource = customerOptions;

            LoadAvailableDrugsOnly();
            LoadAvailableDiscountStrategies();
            LoadValidPrescriptionsForSelectedCustomer();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadAvailableDiscountStrategies()
    {
        try
        {
            string? selectedCode = (_cboDiscountStrategy.SelectedItem as IDiscountStrategy)?.Code;
            List<IDiscountStrategy> strategies = _salesService.GetAvailableDiscountStrategies(DateTime.Now).ToList();

            _cboDiscountStrategy.DisplayMember = nameof(IDiscountStrategy.DisplayName);
            _cboDiscountStrategy.ValueMember = nameof(IDiscountStrategy.Code);
            _cboDiscountStrategy.DataSource = strategies;

            if (!string.IsNullOrWhiteSpace(selectedCode))
            {
                SelectStrategyByCode(selectedCode);
            }
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadAvailableDrugsOnly()
    {
        try
        {
            IReadOnlyList<DrugSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
            List<DrugSaleOption> drugOptions = drugs.Select(d => new DrugSaleOption(
                d.DrugId,
                d.DrugCode,
                d.DrugName,
                d.ActiveIngredient,
                d.Unit,
                d.ListPrice,
                d.TotalAvailableStock,
                d.IsPrescriptionOnly,
                $"[{d.DrugCode}] {d.DrugName} ({(d.IsPrescriptionOnly ? "Rx" : "OTC")}) | {UIFormatHelper.FormatCurrencyPlain(d.ListPrice)}đ | Tồn: {UIFormatHelper.FormatNumber(d.TotalAvailableStock)}")).ToList();

            _drugsById = drugOptions.ToDictionary(x => x.Id);
            _cboDrug.DisplayMember = nameof(DrugSaleOption.DisplayName);
            _cboDrug.ValueMember = nameof(DrugSaleOption.Id);
            _cboDrug.DataSource = drugOptions;
            UpdateSelectedDrugPreview();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadValidPrescriptionsForSelectedCustomer()
    {
        var options = new List<PrescriptionOption>
        {
            new(null, "(Không gắn đơn thuốc Rx)")
        };

        if (_cboCustomer.SelectedItem is CustomerOption { Id: int customerId })
        {
            try
            {
                IReadOnlyList<Prescription> validRx = _prescriptionService.GetValidPendingForCustomer(customerId, DateTime.Now);
                options.AddRange(validRx.Select(rx => new PrescriptionOption(
                    rx.Id,
                    $"{rx.PrescriptionCode} | BS: {rx.PrescribingDoctor} (Hạn: {UIFormatHelper.FormatDate(rx.ExpiryDate)})")));
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        _cboPrescription.DisplayMember = nameof(PrescriptionOption.DisplayName);
        _cboPrescription.ValueMember = nameof(PrescriptionOption.Id);
        _cboPrescription.DataSource = options;
    }

    private void LoadInvoiceHistoryGrid()
    {
        try
        {
            DocumentStatus? statusFilter = _cboFilterStatus.SelectedItem is StatusFilterOption { Value: int s }
                ? (DocumentStatus)s
                : null;
            bool? rxFilter = _cboFilterChannel.SelectedItem is ChannelFilterOption ch ? ch.Value : null;

            IReadOnlyList<Invoice> invoices = _salesService.SearchInvoices(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                status: statusFilter,
                isPrescriptionSale: rxFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = invoices.Select(inv => new InvoiceMasterRow(
                Id: inv.Id,
                InvoiceCode: inv.InvoiceCode,
                DocumentDate: inv.DocumentDate,
                SalesChannel: inv.PrescriptionId.HasValue ? "Rx" : "OTC",
                TotalAmount: inv.TotalAmount,
                StatusValue: inv.Status,
                StatusText: FormatInvoiceStatus(inv.Status))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvInvoices.DataSource = new BindingList<InvoiceMasterRow>(rows);
                _dgvInvoices.ClearSelection();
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

    private void StartNewInvoice()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        _selectedInvoiceId = null;
        _selectedInvoiceStatus = DocumentStatus.Draft;
        _selectedCartDrugId = null;
        _cartLines.Clear();

        _txtInvoiceCode.Text = $"HD-{DateTime.Now:yyyyMMdd-HHmmss}";
        if (_cboCustomer.Items.Count > 0)
        {
            _cboCustomer.SelectedIndex = 0;
        }

        if (_cboDiscountStrategy.Items.Count > 0)
        {
            _cboDiscountStrategy.SelectedIndex = 0;
        }

        if (_cboPaymentMethod.Items.Count > 0)
        {
            _cboPaymentMethod.SelectedIndex = 0;
        }

        _txtNotes.Text = string.Empty;
        _nudQuantity.Value = 1;
        _lblInvoiceStatus.Text = "Đơn mới (Draft)";
        _lblInvoiceStatus.ForeColor = UITheme.Primary;

        LoadValidPrescriptionsForSelectedCustomer();
        BindDetailGrid();
        RecalculateDynamicTotals();
        UpdateEditorMode();
    }

    /// <summary>
    /// Nạp sẵn thông tin khách hàng, ghi chú đối chiếu và thuốc đổi mới khi chuyển từ màn hình Đổi trả (4.3) sang POS (4.2).
    /// </summary>
    public void PrepareExchangeOrder(int? customerId, string exchangeNote, int? replacementDrugId = null, int replacementQuantity = 1)
    {
        StartNewInvoice();
        SelectCustomerById(customerId);
        LoadValidPrescriptionsForSelectedCustomer();
        _txtNotes.Text = exchangeNote ?? string.Empty;

        if (replacementDrugId.HasValue && _drugsById.TryGetValue(replacementDrugId.Value, out DrugSaleOption? drug))
        {
            int qty = Math.Max(1, replacementQuantity);
            _cartLines.Add(new InvoiceDetailRow(
                DrugId: drug.Id,
                DrugCode: drug.DrugCode,
                DrugName: drug.DrugName,
                ActiveIngredient: drug.ActiveIngredient,
                DrugCategory: drug.IsPrescriptionOnly ? "Rx" : "OTC",
                FefoBatchInfo: "Tự động FEFO",
                Quantity: qty,
                UnitPrice: drug.ListPrice,
                LineTotal: qty * drug.ListPrice));
            BindDetailGrid();
        }

        RecalculateDynamicTotals();
    }

    private void OnCustomerChanged()
    {
        if (_selectedInvoiceId.HasValue)
        {
            return;
        }

        LoadValidPrescriptionsForSelectedCustomer();
        RecalculateDynamicTotals();
    }

    private void UpdateSelectedDrugPreview()
    {
        if (_cboDrug.SelectedItem is DrugSaleOption drug)
        {
            _txtUnitPricePreview.Text = UIFormatHelper.FormatCurrency(drug.ListPrice);
            _txtAvailableStock.Text = UIFormatHelper.FormatNumber(drug.TotalAvailableStock);
        }
        else
        {
            _txtUnitPricePreview.Text = "0 VNĐ";
            _txtAvailableStock.Text = "0";
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvInvoices.CurrentRow?.DataBoundItem is not InvoiceMasterRow masterRow)
        {
            return;
        }

        try
        {
            Invoice? invoice = _salesService.GetById(masterRow.Id);
            if (invoice is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);

            _selectedInvoiceId = invoice.Id;
            _selectedInvoiceStatus = invoice.Status;
            _selectedCartDrugId = null;

            _txtInvoiceCode.Text = invoice.InvoiceCode;
            SelectCustomerById(invoice.CustomerId);
            SelectStrategyByCode(invoice.DiscountStrategyCode);
            SelectPaymentMethod(invoice.PaymentMethod);
            _txtNotes.Text = invoice.Status == DocumentStatus.Cancelled && !string.IsNullOrWhiteSpace(invoice.CancelReason)
                ? $"[ĐÃ HỦY] {invoice.CancelReason}"
                : invoice.Notes ?? string.Empty;

            _lblInvoiceStatus.Text = FormatInvoiceStatus(invoice.Status);
            _lblInvoiceStatus.ForeColor = invoice.Status switch
            {
                DocumentStatus.Completed => UITheme.Success,
                DocumentStatus.Cancelled => UITheme.Danger,
                _ => UITheme.Primary
            };

            _cartLines.Clear();
            foreach (InvoiceItem line in invoice.Items)
            {
                DrugSaleOption? drug = _drugsById.GetValueOrDefault(line.DrugId);
                DrugSummaryDto? fallback = drug is null ? _inventoryQueryService.GetDrugInfo(line.DrugId) : null;

                _cartLines.Add(new InvoiceDetailRow(
                    DrugId: line.DrugId,
                    DrugCode: drug?.DrugCode ?? fallback?.DrugCode ?? $"TH{line.DrugId:D3}",
                    DrugName: drug?.DrugName ?? fallback?.DrugName ?? $"Thuốc #{line.DrugId}",
                    ActiveIngredient: drug?.ActiveIngredient ?? fallback?.ActiveIngredient ?? string.Empty,
                    DrugCategory: (drug?.IsPrescriptionOnly ?? fallback?.IsPrescriptionOnly ?? false) ? "Rx" : "OTC",
                    FefoBatchInfo: $"Lô #{line.BatchId}",
                    Quantity: line.Quantity,
                    UnitPrice: line.HistoricalUnitPrice,
                    LineTotal: line.LineTotal));
            }

            BindDetailGrid();
            _lblSubtotal.Text = UIFormatHelper.FormatCurrency(invoice.Subtotal);
            _lblDiscountAmount.Text = $"-{UIFormatHelper.FormatCurrency(invoice.DiscountAmount)}";
            _lblTotalAmount.Text = UIFormatHelper.FormatCurrency(invoice.TotalAmount);
            _lblEstimatedPoints.Text = $"+{UIFormatHelper.FormatNumber(invoice.EarnedPoints)} điểm";

            UpdateEditorMode();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnMasterRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvInvoices.Rows.Count)
        {
            return;
        }

        if (_dgvInvoices.Rows[e.RowIndex].DataBoundItem is InvoiceMasterRow row && row.StatusValue == DocumentStatus.Cancelled)
        {
            _dgvInvoices.Rows[e.RowIndex].DefaultCellStyle.BackColor = UITheme.DangerRowBackground;
            _dgvInvoices.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvItems.CurrentRow?.DataBoundItem is not InvoiceDetailRow row)
        {
            return;
        }

        _selectedCartDrugId = row.DrugId;
        SelectDrugById(row.DrugId);
        _nudQuantity.Value = Math.Clamp(row.Quantity, (int)_nudQuantity.Minimum, (int)_nudQuantity.Maximum);
    }

    private void AddCartLine()
    {
        if (_selectedInvoiceId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        if (_cboDrug.SelectedItem is not DrugSaleOption drug)
        {
            _errorProvider.SetError(_cboDrug, "Vui lòng chọn thuốc cần bán.");
            return;
        }

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudQuantity, "Số lượng", out int qty))
        {
            return;
        }

        int existingIndex = _cartLines.FindIndex(x => x.DrugId == drug.Id);
        if (existingIndex >= 0)
        {
            InvoiceDetailRow current = _cartLines[existingIndex];
            int newQty = current.Quantity + qty;
            _cartLines[existingIndex] = current with
            {
                Quantity = newQty,
                LineTotal = newQty * current.UnitPrice
            };
        }
        else
        {
            _cartLines.Add(new InvoiceDetailRow(
                DrugId: drug.Id,
                DrugCode: drug.DrugCode,
                DrugName: drug.DrugName,
                ActiveIngredient: drug.ActiveIngredient,
                DrugCategory: drug.IsPrescriptionOnly ? "Rx" : "OTC",
                FefoBatchInfo: "Tự phân bổ FEFO",
                Quantity: qty,
                UnitPrice: drug.ListPrice,
                LineTotal: qty * drug.ListPrice));
        }

        _nudQuantity.Value = 1;
        BindDetailGrid();
        RecalculateDynamicTotals();
    }

    private void UpdateSelectedCartLine()
    {
        if (_selectedInvoiceId.HasValue || !_selectedCartDrugId.HasValue)
        {
            return;
        }

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudQuantity, "Số lượng", out int qty))
        {
            return;
        }

        int index = _cartLines.FindIndex(x => x.DrugId == _selectedCartDrugId.Value);
        if (index < 0)
        {
            return;
        }

        InvoiceDetailRow current = _cartLines[index];
        _cartLines[index] = current with
        {
            Quantity = qty,
            LineTotal = qty * current.UnitPrice
        };

        BindDetailGrid();
        RecalculateDynamicTotals();
    }

    private void RemoveSelectedCartLine()
    {
        if (_selectedInvoiceId.HasValue || !_selectedCartDrugId.HasValue)
        {
            return;
        }

        _cartLines.RemoveAll(x => x.DrugId == _selectedCartDrugId.Value);
        _selectedCartDrugId = null;
        BindDetailGrid();
        RecalculateDynamicTotals();
    }

    private void RecalculateDynamicTotals()
    {
        if (_selectedInvoiceId.HasValue)
        {
            return;
        }

        decimal subtotal = _cartLines.Sum(x => x.LineTotal);
        string? strategyCode = (_cboDiscountStrategy.SelectedItem as IDiscountStrategy)?.Code;
        int? customerId = (_cboCustomer.SelectedItem as CustomerOption)?.Id;

        try
        {
            DiscountPreviewResult preview = _salesService.PreviewDiscount(subtotal, strategyCode, customerId);
            _lblSubtotal.Text = UIFormatHelper.FormatCurrency(preview.Subtotal);
            _lblDiscountAmount.Text = $"-{UIFormatHelper.FormatCurrency(preview.DiscountAmount)}";
            _lblTotalAmount.Text = UIFormatHelper.FormatCurrency(preview.TotalAmount);
            _lblEstimatedPoints.Text = $"+{UIFormatHelper.FormatNumber(preview.EstimatedPoints)} điểm";
        }
        catch (PharmacyDomainException ex)
        {
            _lblSubtotal.Text = UIFormatHelper.FormatCurrency(subtotal);
            _lblDiscountAmount.Text = "0 VNĐ";
            _lblTotalAmount.Text = UIFormatHelper.FormatCurrency(subtotal);
            _lblEstimatedPoints.Text = ex.Message;
        }

        RefreshClinicalSafetyBanner();
    }

    private ClinicalSafetyReport EvaluateCurrentCartSafety()
    {
        if (_clinicalSafetyAdvisor is null || _cartLines.Count == 0)
        {
            return new ClinicalSafetyReport(Array.Empty<ClinicalSafetyWarning>());
        }

        int? customerId = (_cboCustomer.SelectedItem as CustomerOption)?.Id;
        List<int> drugIds = _cartLines.Select(x => x.DrugId).Distinct().ToList();
        return _clinicalSafetyAdvisor.EvaluateCart(drugIds, customerId);
    }

    private void RefreshClinicalSafetyBanner()
    {
        if (_selectedInvoiceId.HasValue)
        {
            _lblAllergyBanner.Visible = false;
            return;
        }

        try
        {
            ClinicalSafetyReport report = EvaluateCurrentCartSafety();
            if (report.HasCritical)
            {
                ClinicalSafetyWarning top = report.Warnings[0];
                _lblAllergyBanner.Text = $"LÂM SÀNG NGHIÊM TRỌNG ({report.Warnings.Count}): {top.Title}";
                _lblAllergyBanner.BackColor = UITheme.DangerSoft;
                _lblAllergyBanner.ForeColor = UITheme.Danger;
                _lblAllergyBanner.Visible = true;
                return;
            }

            if (report.HasWarnings)
            {
                ClinicalSafetyWarning top = report.Warnings[0];
                _lblAllergyBanner.Text = $"LƯU Ý LÂM SÀNG ({report.Warnings.Count}): {top.Title} — {top.Recommendation}";
                _lblAllergyBanner.BackColor = UITheme.WarningSoft;
                _lblAllergyBanner.ForeColor = UITheme.WarningText;
                _lblAllergyBanner.Visible = true;
                return;
            }
        }
        catch (PharmacyDomainException ex)
        {
            _lblAllergyBanner.Text = $"Không thể kiểm tra lâm sàng: {ex.Message}";
            _lblAllergyBanner.BackColor = UITheme.LowStockRowBackground;
            _lblAllergyBanner.ForeColor = UITheme.Warning;
            _lblAllergyBanner.Visible = true;
            return;
        }

        if (_cboCustomer.SelectedItem is CustomerOption c && !string.IsNullOrWhiteSpace(c.AllergyHistory))
        {
            _lblAllergyBanner.Text = $"CẢNH BÁO DỊ ỨNG (BR07+): {c.AllergyHistory}";
            _lblAllergyBanner.BackColor = UITheme.LowStockRowBackground;
            _lblAllergyBanner.ForeColor = UITheme.Danger;
            _lblAllergyBanner.Visible = true;
        }
        else
        {
            _lblAllergyBanner.Visible = false;
        }
    }

    private void ExecuteCheckout()
    {
        if (_selectedInvoiceId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        if (!FormValidationHelper.RequireNotEmpty(_errorProvider, _txtInvoiceCode, "Mã hóa đơn"))
        {
            return;
        }

        if (_cartLines.Count == 0)
        {
            MessageBox.Show("Giỏ hàng trống. Vui lòng thêm ít nhất một dòng thuốc trước khi thanh toán.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int? customerId = (_cboCustomer.SelectedItem as CustomerOption)?.Id;
        int? prescriptionId = (_cboPrescription.SelectedItem as PrescriptionOption)?.Id;
        string? strategyCode = (_cboDiscountStrategy.SelectedItem as IDiscountStrategy)?.Code;
        PaymentMethod paymentMethod = _cboPaymentMethod.SelectedItem is PaymentOption pay ? pay.Value : PaymentMethod.Cash;

        var saleRequest = new CompleteSaleRequest(
            InvoiceCode: _txtInvoiceCode.Text.Trim(),
            Items: _cartLines.Select(x => new SaleItemRequest(x.DrugId, x.Quantity)).ToList(),
            CustomerId: customerId,
            PrescriptionId: prescriptionId,
            DiscountStrategyCode: strategyCode,
            PaymentMethod: paymentMethod,
            Notes: _txtNotes.Text.Trim(),
            SaleDate: DateTime.Now);

        try
        {
            ClinicalSafetyReport safetyReport = EvaluateCurrentCartSafety();
            List<ClinicalSafetyWarning> advisoryWarnings = safetyReport.Warnings
                .Where(w => w.Severity >= ClinicalWarningSeverity.Warning
                    && !w.Category.Contains("Dị ứng", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (advisoryWarnings.Count > 0)
            {
                string warningSummary = string.Join(
                    "\n\n",
                    advisoryWarnings.Take(3).Select(w => $"• [{w.Category}] {w.Title}\n  → {w.Recommendation}"));

                DialogResult confirm = MessageBox.Show(
                    $"Phát hiện {advisoryWarnings.Count} cảnh báo an toàn lâm sàng (BR11) trên giỏ hàng:\n\n{warningSummary}\n\n" +
                    "Dược sĩ đã tư vấn rõ cho bệnh nhân và vẫn muốn tiếp tục thanh toán?",
                    "Trợ lý An toàn Lâm sàng (BR11)",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (confirm != DialogResult.Yes)
                {
                    return;
                }
            }

            CompleteSaleResult result = _checkoutFacade.CompleteSale(saleRequest);

            string tierMessage = result.PreviousTier.HasValue && result.CurrentTier.HasValue && result.PreviousTier != result.CurrentTier
                ? $"\nKhách hàng thăng hạng: {result.PreviousTier} → {result.CurrentTier}!"
                : string.Empty;

            MessageBox.Show(
                $"Thanh toán thành công hóa đơn '{result.Invoice.InvoiceCode}'!\n" +
                $"• Số dòng lô FEFO đã xuất: {result.Invoice.Items.Count}\n" +
                $"• Tổng thanh toán: {UIFormatHelper.FormatCurrency(result.Invoice.TotalAmount)}\n" +
                $"• Điểm tích lũy cộng: +{UIFormatHelper.FormatNumber(result.PointsEarned)} điểm{tierMessage}",
                "Xuất hóa đơn thành công",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadReferenceData();
            StartNewInvoice();
            LoadInvoiceHistoryGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ (BR03/BR06/BR07/BR08)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExecuteCancelInvoice()
    {
        if (!_selectedInvoiceId.HasValue)
        {
            return;
        }

        string? reason = PromptCancellationReason();
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        try
        {
            Invoice cancelled = _checkoutFacade.CancelInvoice(_selectedInvoiceId.Value, reason, DateTime.Now);
            MessageBox.Show(
                $"Đã hủy hóa đơn '{cancelled.InvoiceCode}' thành công.\n" +
                "Tồn kho từng lô FEFO (TV1) và điểm tích lũy khách hàng đã được hoàn trả nguyên tử.",
                "Hủy hóa đơn thành công",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadReferenceData();
            StartNewInvoice();
            LoadInvoiceHistoryGrid();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Từ chối hủy hóa đơn (BR09 / RBAC)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BindDetailGrid()
    {
        _isBindingDetails = true;
        try
        {
            _dgvItems.DataSource = new BindingList<InvoiceDetailRow>(_cartLines.ToList());
            _dgvItems.ClearSelection();
        }
        finally
        {
            _isBindingDetails = false;
        }
    }

    private void UpdateEditorMode()
    {
        bool canSell = RoleGuard.HasAnyRole(_userContext, UserRole.Admin, UserRole.Pharmacist);
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        bool isNewMode = !_selectedInvoiceId.HasValue;

        _txtInvoiceCode.ReadOnly = !isNewMode;
        _cboCustomer.Enabled = isNewMode && canSell;
        _cboPrescription.Enabled = isNewMode && canSell;
        _cboDiscountStrategy.Enabled = isNewMode && canSell;
        _cboPaymentMethod.Enabled = isNewMode && canSell;
        _txtNotes.ReadOnly = !isNewMode;

        _cboDrug.Enabled = isNewMode && canSell;
        _nudQuantity.Enabled = isNewMode && canSell;
        _btnAddLine.Enabled = isNewMode && canSell;
        _btnUpdateLine.Enabled = isNewMode && canSell;
        _btnRemoveLine.Enabled = isNewMode && canSell;

        _btnCheckout.Enabled = isNewMode && canSell;
        _btnCancelInvoice.Enabled = !isNewMode && _selectedInvoiceStatus != DocumentStatus.Cancelled && isAdmin;
    }

    private void SelectCustomerById(int? customerId)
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

    private void SelectStrategyByCode(string code)
    {
        for (int i = 0; i < _cboDiscountStrategy.Items.Count; i++)
        {
            if (_cboDiscountStrategy.Items[i] is IDiscountStrategy s
                && string.Equals(s.Code, code, StringComparison.OrdinalIgnoreCase))
            {
                _cboDiscountStrategy.SelectedIndex = i;
                return;
            }
        }
    }

    private void SelectPaymentMethod(PaymentMethod method)
    {
        for (int i = 0; i < _cboPaymentMethod.Items.Count; i++)
        {
            if (_cboPaymentMethod.Items[i] is PaymentOption p && p.Value == method)
            {
                _cboPaymentMethod.SelectedIndex = i;
                return;
            }
        }
    }

    private void SelectDrugById(int drugId)
    {
        for (int i = 0; i < _cboDrug.Items.Count; i++)
        {
            if (_cboDrug.Items[i] is DrugSaleOption d && d.Id == drugId)
            {
                _cboDrug.SelectedIndex = i;
                return;
            }
        }
    }

    private static string FormatInvoiceStatus(DocumentStatus status)
    {
        return status switch
        {
            DocumentStatus.Draft => "Nháp",
            DocumentStatus.Completed => "Hoàn tất",
            DocumentStatus.Cancelled => "Đã hủy",
            _ => status.ToString()
        };
    }

    private static string? PromptCancellationReason()
    {
        using var dialog = new Form
        {
            Text = "Xác nhận Hủy Hóa đơn (Admin — BR09)",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(440, 155)
        };
        UITheme.ApplyFormStyle(dialog);

        var lbl = new Label
        {
            Text = "Nhập lý do hủy hóa đơn (hệ thống sẽ hoàn kho FEFO TV1 & trừ điểm KH):",
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(12, 8, 12, 0)
        };
        var txt = new TextBox { Left = 14, Top = 42, Width = 410 };
        var btnOk = new Button { Text = "Xác nhận hủy", Left = 206, Top = 98, Width = 112, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Đóng", Left = 324, Top = 98, Width = 100, DialogResult = DialogResult.Cancel };
        UITheme.StyleDangerButton(btnOk);
        UITheme.StyleSecondaryButton(btnCancel);

        dialog.Controls.AddRange([lbl, txt, btnOk, btnCancel]);
        dialog.AcceptButton = btnOk;
        dialog.CancelButton = btnCancel;

        return dialog.ShowDialog() == DialogResult.OK ? txt.Text.Trim() : null;
    }
}
