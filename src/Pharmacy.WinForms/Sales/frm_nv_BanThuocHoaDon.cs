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
public sealed class frm_nv_BanThuocHoaDon : Form,
    IPharmacyEventObserver<InvoiceCompletedEvent>,
    IPharmacyEventObserver<InvoiceCancelledEvent>
{
    private sealed record CustomerOption(int? Id, string DisplayName, string? TienSuDiUng, CustomerTier? Tier, int Points);
    private sealed record PrescriptionOption(int? Id, string DisplayName);
    private sealed record PaymentOption(PaymentMethod Value, string Label);
    private sealed record StatusFilterOption(int? Value, string Label);
    private sealed record ChannelFilterOption(bool? Value, string Label);

    private sealed record DrugSaleOption(
        int Id,
        string MaThuoc,
        string TenThuoc,
        string HoatChat,
        string DonViTinh,
        decimal GiaBanNiemYet,
        int TongTonKhaDung,
        bool IsPrescriptionOnly,
        string DisplayName);

    private sealed record InvoiceMasterRow(
        int Id,
        string MaHoaDon,
        DateTime NgayLap,
        string KenhBan,
        decimal TongThanhToan,
        DocumentStatus TrangThaiValue,
        string TrangThai);

    private sealed record InvoiceDetailRow(
        int ThuocId,
        string MaThuoc,
        string TenThuoc,
        string HoatChat,
        string LoaiThuoc,
        string LoFefoInfo,
        int SoLuong,
        decimal DonGiaBan,
        decimal ThanhTien);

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
    private DataGridView _dgvHoaDon = null!;

    private TextBox _txtMaHoaDon = null!;
    private ComboBox _cboKhachHang = null!;
    private ComboBox _cboDonThuocRx = null!;
    private ComboBox _cboDiscountStrategy = null!;
    private ComboBox _cboPaymentMethod = null!;
    private TextBox _txtGhiChu = null!;
    private Label _lblInvoiceStatus = null!;
    private Label _lblAllergyBanner = null!;

    private ComboBox _cboThuoc = null!;
    private NumericUpDown _nudSoLuong = null!;
    private TextBox _txtDonGiaPreview = null!;
    private TextBox _txtTonKhaDung = null!;
    private Button _btnAddLine = null!;
    private Button _btnUpdateLine = null!;
    private Button _btnRemoveLine = null!;
    private DataGridView _dgvChiTiet = null!;

    private Label _lblTamTinh = null!;
    private Label _lblGiamGia = null!;
    private Label _lblTongThanhToan = null!;
    private Label _lblDiemDuKien = null!;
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

    public frm_nv_BanThuocHoaDon(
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
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterCard);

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

        _txtFilterKeyword = new TextBox { Width = 165, PlaceholderText = "Mã HĐ, tên KH, SĐT..." };
        _txtFilterKeyword.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadInvoiceHistoryGrid();
            }
        };

        _btnFilter = new Button { Text = "Lọc HĐ", Width = 84 };
        UITheme.StylePrimaryButton(_btnFilter);
        _btnFilter.Click += (_, _) => LoadInvoiceHistoryGrid();

        _btnNewInvoice = new Button { Text = "+ Hóa đơn mới", Width = 124 };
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
            Width = 425,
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

        _dgvHoaDon = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvHoaDon);

        _dgvHoaDon.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.Id), Visible = false });
        _dgvHoaDon.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.MaHoaDon), HeaderText = "Mã HĐ", FillWeight = 95 });

        var colDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.NgayLap), HeaderText = "Ngày lập", FillWeight = 100 };
        UIFormatHelper.ConfigureDateTimeColumn(colDate);
        _dgvHoaDon.Columns.Add(colDate);

        _dgvHoaDon.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.KenhBan), HeaderText = "Loại", FillWeight = 48 });

        var colTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.TongThanhToan), HeaderText = "Thanh toán", FillWeight = 90 };
        UIFormatHelper.ConfigureCurrencyColumn(colTotal);
        _dgvHoaDon.Columns.Add(colTotal);

        _dgvHoaDon.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceMasterRow.TrangThai), HeaderText = "TT", FillWeight = 66 });

        _dgvHoaDon.SelectionChanged += (_, _) => OnMasterSelectionChanged();
        _dgvHoaDon.RowPrePaint += OnMasterRowPrePaint;

        masterCard.Controls.Add(_dgvHoaDon);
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
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _txtMaHoaDon = new TextBox { Dock = DockStyle.Fill };

        _cboKhachHang = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboKhachHang.SelectedIndexChanged += (_, _) => OnCustomerChanged();

        _cboDonThuocRx = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };

        // Nạp ĐỘNG danh sách chiến lược (4 Strategy OCP + CTKM đang hiệu lực từ danh mục dbo.KhuyenMai)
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

        _txtGhiChu = new TextBox { Dock = DockStyle.Fill };
        _lblInvoiceStatus = new Label
        {
            Text = "Đơn mới (Draft)",
            AutoSize = true,
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Anchor = AnchorStyles.Left
        };

        AddHeaderRow(headerTable, 0, "Mã hóa đơn (*):", _txtMaHoaDon, "Khách hàng:", _cboKhachHang);
        AddHeaderRow(headerTable, 1, "Đơn thuốc Rx:", _cboDonThuocRx, "Chiến lược GG:", _cboDiscountStrategy);
        AddHeaderRow(headerTable, 2, "Thanh toán:", _cboPaymentMethod, "Trạng thái:", _lblInvoiceStatus);
        AddHeaderRow(headerTable, 3, "Ghi chú:", _txtGhiChu, string.Empty, new Label { AutoSize = true });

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
            Height = 104,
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

        _cboThuoc = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboThuoc.SelectedIndexChanged += (_, _) => UpdateSelectedDrugPreview();

        _nudSoLuong = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 10_000,
            Value = 1,
            TextAlign = HorizontalAlignment.Right
        };

        _txtDonGiaPreview = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            TextAlign = HorizontalAlignment.Right,
            BackColor = UITheme.Background
        };

        _txtTonKhaDung = new TextBox
        {
            Width = 100,
            ReadOnly = true,
            TextAlign = HorizontalAlignment.Right,
            BackColor = UITheme.Background,
            Margin = new Padding(4, 3, 8, 3)
        };

        lineTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lineTable.Controls.Add(new Label { Text = "Thuốc (*):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 4) }, 0, 0);
        lineTable.Controls.Add(_cboThuoc, 1, 0);
        lineTable.Controls.Add(new Label { Text = "SL (*):", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 4) }, 2, 0);
        lineTable.Controls.Add(_nudSoLuong, 3, 0);
        lineTable.Controls.Add(new Label { Text = "Đơn giá:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 4) }, 4, 0);
        lineTable.Controls.Add(_txtDonGiaPreview, 5, 0);

        var lineButtonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            FlowDirection = FlowDirection.LeftToRight
        };

        _btnAddLine = new Button { Text = "+ Thêm thuốc", Width = 112, Height = 30 };
        UITheme.StylePrimaryButton(_btnAddLine);
        _btnAddLine.Click += (_, _) => AddCartLine();

        _btnUpdateLine = new Button { Text = "Cập nhật SL", Width = 104, Height = 30 };
        UITheme.StyleSecondaryButton(_btnUpdateLine);
        _btnUpdateLine.Click += (_, _) => UpdateSelectedCartLine();

        _btnRemoveLine = new Button { Text = "Xóa dòng", Width = 88, Height = 30 };
        UITheme.StyleDangerButton(_btnRemoveLine);
        _btnRemoveLine.Click += (_, _) => RemoveSelectedCartLine();

        lineButtonBar.Controls.Add(_btnAddLine);
        lineButtonBar.Controls.Add(_btnUpdateLine);
        lineButtonBar.Controls.Add(_btnRemoveLine);
        lineButtonBar.Controls.Add(new Label { Text = "Tồn khả dụng:", AutoSize = true, Margin = new Padding(12, 7, 2, 0) });
        lineButtonBar.Controls.Add(_txtTonKhaDung);

        linePanel.Controls.Add(lineButtonBar);
        linePanel.Controls.Add(lineTable);
        linePanel.Controls.Add(lblLineTitle);

        // 3. Totals & Checkout Footer
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 96,
            Padding = new Padding(8, 8, 8, 4),
            BackColor = UITheme.Background
        };
        UITheme.StyleCardPanel(footerPanel);

        var totalsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 360,
            ColumnCount = 2,
            RowCount = 4
        };
        totalsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        totalsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _lblTamTinh = CreateAmountLabel("0 VNĐ", UITheme.DefaultFont, UITheme.TextPrimary);
        _lblGiamGia = CreateAmountLabel("0 VNĐ", UITheme.DefaultFont, UITheme.Success);
        _lblTongThanhToan = CreateAmountLabel("0 VNĐ", UITheme.SectionFont, UITheme.Primary);
        _lblDiemDuKien = CreateAmountLabel("0 điểm", UITheme.SmallFont, UITheme.TextMuted);

        totalsTable.Controls.Add(new Label { Text = "Tạm tính:", AutoSize = true }, 0, 0);
        totalsTable.Controls.Add(_lblTamTinh, 1, 0);
        totalsTable.Controls.Add(new Label { Text = "Giảm giá (Strategy):", AutoSize = true }, 0, 1);
        totalsTable.Controls.Add(_lblGiamGia, 1, 1);
        totalsTable.Controls.Add(new Label { Text = "TỔNG THANH TOÁN:", AutoSize = true, Font = UITheme.BoldFont }, 0, 2);
        totalsTable.Controls.Add(_lblTongThanhToan, 1, 2);
        totalsTable.Controls.Add(new Label { Text = "Điểm tích lũy (BR10):", AutoSize = true, Font = UITheme.SmallFont, ForeColor = UITheme.TextMuted }, 0, 3);
        totalsTable.Controls.Add(_lblDiemDuKien, 1, 3);

        var checkoutFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 310,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 18, 0, 0)
        };

        _btnCheckout = new Button { Text = "Thanh toán & Xuất HĐ", Width = 166, Height = 40 };
        UITheme.StylePrimaryButton(_btnCheckout);
        _btnCheckout.Click += (_, _) => ExecuteCheckout();

        _btnCancelInvoice = new Button { Text = "Hủy HĐ (Admin)", Width = 128, Height = 40, Enabled = false };
        UITheme.StyleDangerButton(_btnCancelInvoice);
        _btnCancelInvoice.Click += (_, _) => ExecuteCancelInvoice();

        checkoutFlow.Controls.Add(_btnCheckout);
        checkoutFlow.Controls.Add(_btnCancelInvoice);

        footerPanel.Controls.Add(totalsTable);
        footerPanel.Controls.Add(checkoutFlow);

        // 4. Cart / Detail DataGridView
        _dgvChiTiet = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvChiTiet);

        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.ThuocId), Visible = false });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.MaThuoc), HeaderText = "Mã thuốc", FillWeight = 68 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.TenThuoc), HeaderText = "Tên thuốc", FillWeight = 135 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.HoatChat), HeaderText = "Hoạt chất", FillWeight = 100 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.LoaiThuoc), HeaderText = "Loại", FillWeight = 48 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.LoFefoInfo), HeaderText = "Lô FEFO", FillWeight = 90 });

        var colQty = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.SoLuong), HeaderText = "SL", FillWeight = 52 };
        UIFormatHelper.ConfigureIntegerColumn(colQty);
        _dgvChiTiet.Columns.Add(colQty);

        var colPrice = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.DonGiaBan), HeaderText = "Đơn giá bán", FillWeight = 88 };
        UIFormatHelper.ConfigureCurrencyColumn(colPrice);
        _dgvChiTiet.Columns.Add(colPrice);

        var colLineTotal = new DataGridViewTextBoxColumn { DataPropertyName = nameof(InvoiceDetailRow.ThanhTien), HeaderText = "Thành tiền", FillWeight = 96 };
        UIFormatHelper.ConfigureCurrencyColumn(colLineTotal);
        _dgvChiTiet.Columns.Add(colLineTotal);

        _dgvChiTiet.SelectionChanged += (_, _) => OnDetailSelectionChanged();

        posCard.Controls.Add(_dgvChiTiet);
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
            IReadOnlyList<KhachHang> customers = _customerService.Search(isActive: true);
            var customerOptions = new List<CustomerOption>
            {
                new(null, "(Khách vãng lai — OTC không tích điểm)", null, null, 0)
            };
            customerOptions.AddRange(customers.Select(c => new CustomerOption(
                c.Id,
                $"[{c.MaKhachHang}] {c.HoTen} ({c.HangThanhVien} - {UIFormatHelper.FormatNumber(c.DiemTichLuy)}đ)",
                c.TienSuDiUng,
                c.HangThanhVien,
                c.DiemTichLuy)));

            _cboKhachHang.DisplayMember = nameof(CustomerOption.DisplayName);
            _cboKhachHang.ValueMember = nameof(CustomerOption.Id);
            _cboKhachHang.DataSource = customerOptions;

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
            IReadOnlyList<ThuocSummaryDto> drugs = _inventoryQueryService.SearchAvailableDrugs();
            List<DrugSaleOption> drugOptions = drugs.Select(d => new DrugSaleOption(
                d.ThuocId,
                d.MaThuoc,
                d.TenThuoc,
                d.HoatChat,
                d.DonViTinh,
                d.GiaBanNiemYet,
                d.TongTonKhaDung,
                d.IsPrescriptionOnly,
                $"[{d.MaThuoc}] {d.TenThuoc} ({(d.IsPrescriptionOnly ? "Rx" : "OTC")}) | {UIFormatHelper.FormatCurrencyPlain(d.GiaBanNiemYet)}đ | Tồn: {UIFormatHelper.FormatNumber(d.TongTonKhaDung)}")).ToList();

            _drugsById = drugOptions.ToDictionary(x => x.Id);
            _cboThuoc.DisplayMember = nameof(DrugSaleOption.DisplayName);
            _cboThuoc.ValueMember = nameof(DrugSaleOption.Id);
            _cboThuoc.DataSource = drugOptions;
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

        if (_cboKhachHang.SelectedItem is CustomerOption { Id: int khId })
        {
            try
            {
                IReadOnlyList<DonThuoc> validRx = _prescriptionService.GetValidPendingForCustomer(khId, DateTime.Now);
                options.AddRange(validRx.Select(rx => new PrescriptionOption(
                    rx.Id,
                    $"{rx.MaDonThuoc} | BS: {rx.BacSiKeDon} (Hạn: {UIFormatHelper.FormatDate(rx.NgayHetHanDon)})")));
            }
            catch (PharmacyDomainException ex)
            {
                MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        _cboDonThuocRx.DisplayMember = nameof(PrescriptionOption.DisplayName);
        _cboDonThuocRx.ValueMember = nameof(PrescriptionOption.Id);
        _cboDonThuocRx.DataSource = options;
    }

    private void LoadInvoiceHistoryGrid()
    {
        try
        {
            DocumentStatus? statusFilter = _cboFilterStatus.SelectedItem is StatusFilterOption { Value: int s }
                ? (DocumentStatus)s
                : null;
            bool? rxFilter = _cboFilterChannel.SelectedItem is ChannelFilterOption ch ? ch.Value : null;

            IReadOnlyList<HoaDon> invoices = _salesService.SearchInvoices(
                fromDate: _dtpFilterFrom.Value.Date,
                toDate: _dtpFilterTo.Value.Date,
                trangThai: statusFilter,
                isPrescriptionSale: rxFilter,
                keyword: _txtFilterKeyword.Text);

            var rows = invoices.Select(hd => new InvoiceMasterRow(
                Id: hd.Id,
                MaHoaDon: hd.MaHoaDon,
                NgayLap: hd.NgayLap,
                KenhBan: hd.DonThuocId.HasValue ? "Rx" : "OTC",
                TongThanhToan: hd.TongThanhToan,
                TrangThaiValue: hd.TrangThai,
                TrangThai: FormatInvoiceStatus(hd.TrangThai))).ToList();

            _isBindingMaster = true;
            try
            {
                _dgvHoaDon.DataSource = new BindingList<InvoiceMasterRow>(rows);
                _dgvHoaDon.ClearSelection();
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

        _txtMaHoaDon.Text = $"HD-{DateTime.Now:yyyyMMdd-HHmmss}";
        if (_cboKhachHang.Items.Count > 0)
        {
            _cboKhachHang.SelectedIndex = 0;
        }

        if (_cboDiscountStrategy.Items.Count > 0)
        {
            _cboDiscountStrategy.SelectedIndex = 0;
        }

        if (_cboPaymentMethod.Items.Count > 0)
        {
            _cboPaymentMethod.SelectedIndex = 0;
        }

        _txtGhiChu.Text = string.Empty;
        _nudSoLuong.Value = 1;
        _lblInvoiceStatus.Text = "Đơn mới (Draft)";
        _lblInvoiceStatus.ForeColor = UITheme.Primary;

        LoadValidPrescriptionsForSelectedCustomer();
        BindDetailGrid();
        RecalculateDynamicTotals();
        UpdateEditorMode();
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
        if (_cboThuoc.SelectedItem is DrugSaleOption drug)
        {
            _txtDonGiaPreview.Text = UIFormatHelper.FormatCurrency(drug.GiaBanNiemYet);
            _txtTonKhaDung.Text = UIFormatHelper.FormatNumber(drug.TongTonKhaDung);
        }
        else
        {
            _txtDonGiaPreview.Text = "0 VNĐ";
            _txtTonKhaDung.Text = "0";
        }
    }

    private void OnMasterSelectionChanged()
    {
        if (_isBindingMaster || _dgvHoaDon.CurrentRow?.DataBoundItem is not InvoiceMasterRow masterRow)
        {
            return;
        }

        try
        {
            HoaDon? invoice = _salesService.GetById(masterRow.Id);
            if (invoice is null)
            {
                return;
            }

            FormValidationHelper.ClearErrors(_errorProvider, this);

            _selectedInvoiceId = invoice.Id;
            _selectedInvoiceStatus = invoice.TrangThai;
            _selectedCartDrugId = null;

            _txtMaHoaDon.Text = invoice.MaHoaDon;
            SelectCustomerById(invoice.KhachHangId);
            SelectStrategyByCode(invoice.MaChienLuocGiamGia);
            SelectPaymentMethod(invoice.PhuongThucThanhToan);
            _txtGhiChu.Text = invoice.TrangThai == DocumentStatus.Cancelled && !string.IsNullOrWhiteSpace(invoice.LyDoHuy)
                ? $"[ĐÃ HỦY] {invoice.LyDoHuy}"
                : invoice.GhiChu ?? string.Empty;

            _lblInvoiceStatus.Text = FormatInvoiceStatus(invoice.TrangThai);
            _lblInvoiceStatus.ForeColor = invoice.TrangThai switch
            {
                DocumentStatus.Completed => UITheme.Success,
                DocumentStatus.Cancelled => UITheme.Danger,
                _ => UITheme.Primary
            };

            _cartLines.Clear();
            foreach (ChiTietHoaDon line in invoice.ChiTiet)
            {
                DrugSaleOption? drug = _drugsById.GetValueOrDefault(line.ThuocId);
                ThuocSummaryDto? fallback = drug is null ? _inventoryQueryService.GetDrugInfo(line.ThuocId) : null;

                _cartLines.Add(new InvoiceDetailRow(
                    ThuocId: line.ThuocId,
                    MaThuoc: drug?.MaThuoc ?? fallback?.MaThuoc ?? $"TH{line.ThuocId:D3}",
                    TenThuoc: drug?.TenThuoc ?? fallback?.TenThuoc ?? $"Thuốc #{line.ThuocId}",
                    HoatChat: drug?.HoatChat ?? fallback?.HoatChat ?? string.Empty,
                    LoaiThuoc: (drug?.IsPrescriptionOnly ?? fallback?.IsPrescriptionOnly ?? false) ? "Rx" : "OTC",
                    LoFefoInfo: $"Lô #{line.LoThuocId}",
                    SoLuong: line.SoLuong,
                    DonGiaBan: line.DonGiaBanLichSu,
                    ThanhTien: line.ThanhTien));
            }

            BindDetailGrid();
            _lblTamTinh.Text = UIFormatHelper.FormatCurrency(invoice.TamTinh);
            _lblGiamGia.Text = $"-{UIFormatHelper.FormatCurrency(invoice.TienGiamGia)}";
            _lblTongThanhToan.Text = UIFormatHelper.FormatCurrency(invoice.TongThanhToan);
            _lblDiemDuKien.Text = $"+{UIFormatHelper.FormatNumber(invoice.DiemTichLuyCong)} điểm";

            UpdateEditorMode();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnMasterRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvHoaDon.Rows.Count)
        {
            return;
        }

        if (_dgvHoaDon.Rows[e.RowIndex].DataBoundItem is InvoiceMasterRow row && row.TrangThaiValue == DocumentStatus.Cancelled)
        {
            _dgvHoaDon.Rows[e.RowIndex].DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FEE2E2");
            _dgvHoaDon.Rows[e.RowIndex].DefaultCellStyle.ForeColor = UITheme.TextMuted;
        }
    }

    private void OnDetailSelectionChanged()
    {
        if (_isBindingDetails || _dgvChiTiet.CurrentRow?.DataBoundItem is not InvoiceDetailRow row)
        {
            return;
        }

        _selectedCartDrugId = row.ThuocId;
        SelectDrugById(row.ThuocId);
        _nudSoLuong.Value = Math.Clamp(row.SoLuong, (int)_nudSoLuong.Minimum, (int)_nudSoLuong.Maximum);
    }

    private void AddCartLine()
    {
        if (_selectedInvoiceId.HasValue)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);

        if (_cboThuoc.SelectedItem is not DrugSaleOption drug)
        {
            _errorProvider.SetError(_cboThuoc, "Vui lòng chọn thuốc cần bán.");
            return;
        }

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuong, "Số lượng", out int qty))
        {
            return;
        }

        int existingIndex = _cartLines.FindIndex(x => x.ThuocId == drug.Id);
        if (existingIndex >= 0)
        {
            InvoiceDetailRow current = _cartLines[existingIndex];
            int newQty = current.SoLuong + qty;
            _cartLines[existingIndex] = current with
            {
                SoLuong = newQty,
                ThanhTien = newQty * current.DonGiaBan
            };
        }
        else
        {
            _cartLines.Add(new InvoiceDetailRow(
                ThuocId: drug.Id,
                MaThuoc: drug.MaThuoc,
                TenThuoc: drug.TenThuoc,
                HoatChat: drug.HoatChat,
                LoaiThuoc: drug.IsPrescriptionOnly ? "Rx" : "OTC",
                LoFefoInfo: "Tự phân bổ FEFO",
                SoLuong: qty,
                DonGiaBan: drug.GiaBanNiemYet,
                ThanhTien: qty * drug.GiaBanNiemYet));
        }

        _nudSoLuong.Value = 1;
        BindDetailGrid();
        RecalculateDynamicTotals();
    }

    private void UpdateSelectedCartLine()
    {
        if (_selectedInvoiceId.HasValue || !_selectedCartDrugId.HasValue)
        {
            return;
        }

        if (!FormValidationHelper.RequirePositiveInt(_errorProvider, _nudSoLuong, "Số lượng", out int qty))
        {
            return;
        }

        int index = _cartLines.FindIndex(x => x.ThuocId == _selectedCartDrugId.Value);
        if (index < 0)
        {
            return;
        }

        InvoiceDetailRow current = _cartLines[index];
        _cartLines[index] = current with
        {
            SoLuong = qty,
            ThanhTien = qty * current.DonGiaBan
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

        _cartLines.RemoveAll(x => x.ThuocId == _selectedCartDrugId.Value);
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

        decimal subtotal = _cartLines.Sum(x => x.ThanhTien);
        string? strategyCode = (_cboDiscountStrategy.SelectedItem as IDiscountStrategy)?.Code;
        int? customerId = (_cboKhachHang.SelectedItem as CustomerOption)?.Id;

        try
        {
            DiscountPreviewResult preview = _salesService.PreviewDiscount(subtotal, strategyCode, customerId);
            _lblTamTinh.Text = UIFormatHelper.FormatCurrency(preview.TamTinh);
            _lblGiamGia.Text = $"-{UIFormatHelper.FormatCurrency(preview.TienGiamGia)}";
            _lblTongThanhToan.Text = UIFormatHelper.FormatCurrency(preview.TongThanhToan);
            _lblDiemDuKien.Text = $"+{UIFormatHelper.FormatNumber(preview.DuKienDiemCong)} điểm";
        }
        catch (PharmacyDomainException ex)
        {
            _lblTamTinh.Text = UIFormatHelper.FormatCurrency(subtotal);
            _lblGiamGia.Text = "0 VNĐ";
            _lblTongThanhToan.Text = UIFormatHelper.FormatCurrency(subtotal);
            _lblDiemDuKien.Text = ex.Message;
        }

        RefreshClinicalSafetyBanner();
    }

    private ClinicalSafetyReport EvaluateCurrentCartSafety()
    {
        if (_clinicalSafetyAdvisor is null || _cartLines.Count == 0)
        {
            return new ClinicalSafetyReport(Array.Empty<ClinicalSafetyWarning>());
        }

        int? customerId = (_cboKhachHang.SelectedItem as CustomerOption)?.Id;
        List<int> drugIds = _cartLines.Select(x => x.ThuocId).Distinct().ToList();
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
                _lblAllergyBanner.BackColor = ColorTranslator.FromHtml("#FEE2E2");
                _lblAllergyBanner.ForeColor = UITheme.Danger;
                _lblAllergyBanner.Visible = true;
                return;
            }

            if (report.HasWarnings)
            {
                ClinicalSafetyWarning top = report.Warnings[0];
                _lblAllergyBanner.Text = $"LƯU Ý LÂM SÀNG ({report.Warnings.Count}): {top.Title} — {top.Recommendation}";
                _lblAllergyBanner.BackColor = UITheme.LowStockRowBackground;
                _lblAllergyBanner.ForeColor = ColorTranslator.FromHtml("#92400E");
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

        if (_cboKhachHang.SelectedItem is CustomerOption c && !string.IsNullOrWhiteSpace(c.TienSuDiUng))
        {
            _lblAllergyBanner.Text = $"CẢNH BÁO DỊ ỨNG (BR07+): {c.TienSuDiUng}";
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

        if (!FormValidationHelper.RequireNotEmpty(_errorProvider, _txtMaHoaDon, "Mã hóa đơn"))
        {
            return;
        }

        if (_cartLines.Count == 0)
        {
            MessageBox.Show("Giỏ hàng trống. Vui lòng thêm ít nhất một dòng thuốc trước khi thanh toán.", "Thiếu chi tiết", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int? customerId = (_cboKhachHang.SelectedItem as CustomerOption)?.Id;
        int? prescriptionId = (_cboDonThuocRx.SelectedItem as PrescriptionOption)?.Id;
        string? strategyCode = (_cboDiscountStrategy.SelectedItem as IDiscountStrategy)?.Code;
        PaymentMethod paymentMethod = _cboPaymentMethod.SelectedItem is PaymentOption pay ? pay.Value : PaymentMethod.Cash;

        var saleRequest = new CompleteSaleRequest(
            MaHoaDon: _txtMaHoaDon.Text.Trim(),
            Items: _cartLines.Select(x => new SaleItemRequest(x.ThuocId, x.SoLuong)).ToList(),
            KhachHangId: customerId,
            DonThuocId: prescriptionId,
            DiscountStrategyCode: strategyCode,
            PaymentMethod: paymentMethod,
            GhiChu: _txtGhiChu.Text.Trim(),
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
                $"Thanh toán thành công hóa đơn '{result.Invoice.MaHoaDon}'!\n" +
                $"• Số dòng lô FEFO đã xuất: {result.Invoice.ChiTiet.Count}\n" +
                $"• Tổng thanh toán: {UIFormatHelper.FormatCurrency(result.Invoice.TongThanhToan)}\n" +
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
            HoaDon cancelled = _checkoutFacade.CancelInvoice(_selectedInvoiceId.Value, reason, DateTime.Now);
            MessageBox.Show(
                $"Đã hủy hóa đơn '{cancelled.MaHoaDon}' thành công.\n" +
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
            _dgvChiTiet.DataSource = new BindingList<InvoiceDetailRow>(_cartLines.ToList());
            _dgvChiTiet.ClearSelection();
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

        _txtMaHoaDon.ReadOnly = !isNewMode;
        _cboKhachHang.Enabled = isNewMode && canSell;
        _cboDonThuocRx.Enabled = isNewMode && canSell;
        _cboDiscountStrategy.Enabled = isNewMode && canSell;
        _cboPaymentMethod.Enabled = isNewMode && canSell;
        _txtGhiChu.ReadOnly = !isNewMode;

        _cboThuoc.Enabled = isNewMode && canSell;
        _nudSoLuong.Enabled = isNewMode && canSell;
        _btnAddLine.Enabled = isNewMode && canSell;
        _btnUpdateLine.Enabled = isNewMode && canSell;
        _btnRemoveLine.Enabled = isNewMode && canSell;

        _btnCheckout.Enabled = isNewMode && canSell;
        _btnCancelInvoice.Enabled = !isNewMode && _selectedInvoiceStatus != DocumentStatus.Cancelled && isAdmin;
    }

    private void SelectCustomerById(int? customerId)
    {
        for (int i = 0; i < _cboKhachHang.Items.Count; i++)
        {
            if (_cboKhachHang.Items[i] is CustomerOption opt && opt.Id == customerId)
            {
                _cboKhachHang.SelectedIndex = i;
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

    private void SelectDrugById(int thuocId)
    {
        for (int i = 0; i < _cboThuoc.Items.Count; i++)
        {
            if (_cboThuoc.Items[i] is DrugSaleOption d && d.Id == thuocId)
            {
                _cboThuoc.SelectedIndex = i;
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
