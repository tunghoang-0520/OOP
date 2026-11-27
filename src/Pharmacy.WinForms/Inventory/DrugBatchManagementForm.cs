using System.ComponentModel;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;
using Pharmacy.WinForms.Shell;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf):
/// lọc lô đa tiêu chí, xem nguồn nhập/NCC, cảnh báo cận date &amp; quét đánh dấu lô hết hạn.
/// </summary>
public sealed class DrugBatchManagementForm : Form, ISearchableModule
{
    private sealed record IdNameOption(int Id, string Name);
    private sealed record StatusOption(int Value, string Label);

    private sealed record BatchGridRow(
        int BatchId,
        string DrugCode,
        string DrugName,
        string ActiveIngredient,
        string GroupName,
        string BatchNumber,
        string ImportReceiptCode,
        DateTime ImportDate,
        string SupplierDisplay,
        DateTime ManufactureDate,
        DateTime ExpiryDate,
        int DaysRemaining,
        int InitialQuantity,
        int SoldOrUsedQuantity,
        int QuantityOnHand,
        decimal HistoricalCostPrice,
        decimal StockValue,
        string StatusText,
        string WarningText,
        bool IsExpired,
        bool IsNearExpiry,
        BatchStatus Status);

    private readonly InventoryBatchService _batchService;
    private readonly CatalogService _catalogService;
    private readonly ICurrentUserContext _userContext;

    private TextBox _txtKeyword = null!;
    private ComboBox _cboGroup = null!;
    private ComboBox _cboDrug = null!;
    private ComboBox _cboStatus = null!;
    private DateTimePicker _dtpRefDate = null!;
    private ComboBox _cboWarningDays = null!;
    private CheckBox _chkOnlyInStock = null!;
    private CheckBox _chkOnlyNearOrExpired = null!;
    private Button _btnSearch = null!;
    private Button _btnReset = null!;
    private Button _btnMarkExpired = null!;
    private StitchKpiCard _kpiTotalBatches = null!;
    private StitchKpiCard _kpiActiveBatches = null!;
    private StitchKpiCard _kpiExpiryRisk = null!;
    private StitchKpiCard _kpiStockValue = null!;
    private Label _lblGridCountPill = null!;
    private DataGridView _dgvBatches = null!;
    private Label _lblDetailInfo = null!;

    public DrugBatchManagementForm(
        InventoryBatchService batchService,
        CatalogService catalogService,
        ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(batchService);
        ArgumentNullException.ThrowIfNull(catalogService);
        ArgumentNullException.ThrowIfNull(userContext);

        _batchService = batchService;
        _catalogService = catalogService;
        _userContext = userContext;

        InitializeLayout();
        ApplyRolePermissions();
        LoadReferenceFilters();
        LoadBatches();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Quản lý Lô thuốc & Hạn sử dụng (FEFO)";
        MinimumSize = new Size(1080, 640);

        var filterCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 98,
            Padding = new Padding(12, 10, 12, 10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _txtKeyword = new TextBox { Width = 148, PlaceholderText = "Số lô, tên thuốc..." };
        _cboGroup = new ComboBox { Width = 122, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboDrug = new ComboBox { Width = 144, DropDownStyle = ComboBoxStyle.DropDownList };

        _cboStatus = new ComboBox { Width = 116, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboStatus.DisplayMember = nameof(StatusOption.Label);
        _cboStatus.ValueMember = nameof(StatusOption.Value);
        _cboStatus.DataSource = new List<StatusOption>
        {
            new(-1, "(Tất cả TT)"),
            new((int)BatchStatus.Active, "Active (Đang bán)"),
            new((int)BatchStatus.Depleted, "Depleted (Hết tồn)"),
            new((int)BatchStatus.Expired, "Expired (Hết hạn)"),
            new((int)BatchStatus.Disposed, "Disposed (Đã hủy)")
        };

        _dtpRefDate = new DateTimePicker
        {
            Width = 110,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = DateTime.Today
        };

        _cboWarningDays = new ComboBox { Width = 72, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboWarningDays.Items.AddRange([30, 60, 90]);
        _cboWarningDays.SelectedIndex = 0;

        _chkOnlyInStock = new CheckBox { Text = "Chỉ lô còn tồn", AutoSize = true, Margin = new Padding(6, 6, 6, 0) };
        _chkOnlyNearOrExpired = new CheckBox { Text = "Chỉ cận date / hết hạn", AutoSize = true, Margin = new Padding(4, 6, 8, 0) };

        _btnSearch = new Button { Text = "Tra cứu", Width = 92 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadBatches();

        _btnReset = new Button { Text = "Đặt lại", Width = 82 };
        UITheme.StyleSecondaryButton(_btnReset);
        _btnReset.Click += (_, _) => ResetFilters();

        _btnMarkExpired = new Button { Text = "Quét lô hết hạn", Width = 156 };
        UITheme.StyleDangerButton(_btnMarkExpired);
        _btnMarkExpired.Click += (_, _) => ExecuteMarkExpired();

        flow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        flow.Controls.Add(_txtKeyword);
        flow.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_cboGroup);
        flow.Controls.Add(new Label { Text = "Thuốc:", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_cboDrug);
        flow.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_cboStatus);
        flow.SetFlowBreak(_cboStatus, true);
        flow.Controls.Add(new Label { Text = "Mốc:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        flow.Controls.Add(_dtpRefDate);
        flow.Controls.Add(new Label { Text = "Cận (n):", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_cboWarningDays);
        flow.Controls.Add(_chkOnlyInStock);
        flow.Controls.Add(_chkOnlyNearOrExpired);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnReset);
        flow.Controls.Add(_btnMarkExpired);
        filterCard.Controls.Add(flow);

        var kpiStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 138,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = UITheme.Background,
            Padding = new Padding(0, 8, 0, 8)
        };
        for (int i = 0; i < 4; i++)
        {
            kpiStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }
        kpiStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _kpiTotalBatches = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        _kpiActiveBatches = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 6, 0) };
        _kpiExpiryRisk = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 6, 0) };
        _kpiStockValue = new StitchKpiCard { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };

        kpiStrip.Controls.Add(_kpiTotalBatches, 0, 0);
        kpiStrip.Controls.Add(_kpiActiveBatches, 1, 0);
        kpiStrip.Controls.Add(_kpiExpiryRisk, 2, 0);
        kpiStrip.Controls.Add(_kpiStockValue, 3, 0);

        var detailCard = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 86,
            Padding = new Padding(14, 10, 14, 10),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(detailCard);

        _lblDetailInfo = new Label
        {
            Dock = DockStyle.Fill,
            Font = UITheme.DefaultFont,
            ForeColor = UITheme.TextPrimary,
            Text = "Chọn một lô thuốc trên lưới để xem nguồn phiếu nhập, nhà cung cấp và chi tiết xuất/tồn."
        };
        detailCard.Controls.Add(_lblDetailInfo);

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 10) };
        UITheme.StyleCardPanel(gridCard);

        var gridHeader = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = UITheme.Surface };
        var lblGridTitle = new Label
        {
            Text = "Danh Mục Lô Thuốc Hiện Hành",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Left,
            Width = 235,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _lblGridCountPill = new Label
        {
            Text = "0 lô thực tế",
            Font = UITheme.MicroBoldFont,
            ForeColor = UITheme.Primary,
            BackColor = UITheme.SurfaceLow,
            Dock = DockStyle.Left,
            Width = 112,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 6, 0, 6)
        };
        var lblLegend = new Label
        {
            Text = "● An toàn    ● Cận date    ● Hết hạn / Hủy",
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextMuted,
            Dock = DockStyle.Right,
            Width = 310,
            TextAlign = ContentAlignment.MiddleRight
        };
        gridHeader.Controls.Add(lblLegend);
        gridHeader.Controls.Add(_lblGridCountPill);
        gridHeader.Controls.Add(lblGridTitle);

        _dgvBatches = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBatches);
        ConfigureColumns();
        UITheme.EnableStatusBadgeColumn(_dgvBatches, nameof(BatchGridRow.StatusText), nameof(BatchGridRow.WarningText));
        _dgvBatches.CellFormatting += OnCellFormatting;
        _dgvBatches.SelectionChanged += (_, _) => UpdateSelectedDetail();
        gridCard.Controls.Add(_dgvBatches);
        gridCard.Controls.Add(gridHeader);

        Controls.Add(gridCard);
        Controls.Add(detailCard);
        Controls.Add(kpiStrip);
        Controls.Add(filterCard);
    }

    public void ApplySearchKeyword(string keyword)
    {
        _txtKeyword.Text = keyword ?? string.Empty;
        LoadBatches();
    }

    private void ConfigureColumns()
    {
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.BatchNumber), HeaderText = "Số lô", FillWeight = 86 });
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.DrugCode), HeaderText = "Mã thuốc", FillWeight = 66 });
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.DrugName), HeaderText = "Tên thuốc", FillWeight = 135 });
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.ImportReceiptCode), HeaderText = "Phiếu nhập", FillWeight = 85 });

        var colManufactureDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.ManufactureDate), HeaderText = "NSX", FillWeight = 72 };
        UIFormatHelper.ConfigureDateColumn(colManufactureDate);
        _dgvBatches.Columns.Add(colManufactureDate);

        var colExpiryDate = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.ExpiryDate), HeaderText = "HSD", FillWeight = 72 };
        UIFormatHelper.ConfigureDateColumn(colExpiryDate);
        _dgvBatches.Columns.Add(colExpiryDate);

        var colDays = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.DaysRemaining), HeaderText = "Còn (n)", FillWeight = 55 };
        UIFormatHelper.ConfigureIntegerColumn(colDays);
        _dgvBatches.Columns.Add(colDays);

        var colInit = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.InitialQuantity), HeaderText = "Nhập ĐK", FillWeight = 58 };
        UIFormatHelper.ConfigureIntegerColumn(colInit);
        _dgvBatches.Columns.Add(colInit);

        var colUsed = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.SoldOrUsedQuantity), HeaderText = "Đã xuất", FillWeight = 58 };
        UIFormatHelper.ConfigureIntegerColumn(colUsed);
        _dgvBatches.Columns.Add(colUsed);

        var colStock = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.QuantityOnHand), HeaderText = "Tồn", FillWeight = 54 };
        UIFormatHelper.ConfigureIntegerColumn(colStock);
        _dgvBatches.Columns.Add(colStock);

        var colCost = new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.HistoricalCostPrice), HeaderText = "Giá vốn", FillWeight = 78 };
        UIFormatHelper.ConfigureCurrencyColumn(colCost);
        _dgvBatches.Columns.Add(colCost);

        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 90, MinimumWidth = 76 });
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.WarningText), HeaderText = "Cảnh báo", FillWeight = 110, MinimumWidth = 88 });
    }

    private void ApplyRolePermissions()
    {
        bool canManage = _userContext.Role is UserRole.Admin or UserRole.WarehouseManager;
        _btnMarkExpired.Enabled = canManage;
    }

    private void LoadReferenceFilters()
    {
        try
        {
            var groupOptions = new List<IdNameOption> { new(0, "(Tất cả nhóm)") };
            groupOptions.AddRange(_catalogService.GetAllGroups(includeInactive: true).Select(g => new IdNameOption(g.Id, g.GroupName)));
            _cboGroup.DisplayMember = nameof(IdNameOption.Name);
            _cboGroup.ValueMember = nameof(IdNameOption.Id);
            _cboGroup.DataSource = groupOptions;

            var drugOptions = new List<IdNameOption> { new(0, "(Tất cả thuốc)") };
            drugOptions.AddRange(_catalogService.SearchDrugs(includeInactive: true).Select(d => new IdNameOption(d.DrugId, $"{d.DrugCode} - {d.DrugName}")));
            _cboDrug.DisplayMember = nameof(IdNameOption.Name);
            _cboDrug.ValueMember = nameof(IdNameOption.Id);
            _cboDrug.DataSource = drugOptions;
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nạp bộ lọc lô thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LoadBatches()
    {
        try
        {
            int warningDays = _cboWarningDays.SelectedItem is int days ? days : 30;
            int? drugGroupId = _cboGroup.SelectedValue is int gid && gid > 0 ? gid : null;
            int? drugId = _cboDrug.SelectedValue is int tid && tid > 0 ? tid : null;
            BatchStatus? status = _cboStatus.SelectedValue is int st && st >= 0 ? (BatchStatus)st : null;

            BatchManagementResult result = _batchService.SearchBatches(
                referenceDate: _dtpRefDate.Value.Date,
                warningDays: warningDays,
                keyword: _txtKeyword.Text,
                drugId: drugId,
                drugGroupId: drugGroupId,
                status: status,
                onlyInStock: _chkOnlyInStock.Checked,
                onlyNearExpiryOrExpired: _chkOnlyNearOrExpired.Checked);

            var rows = result.Items.Select(item =>
            {
                string warningText = item.Row.Status == BatchStatus.Disposed
                    ? "Đã xuất hủy"
                    : item.IsExpired
                        ? "ĐÃ HẾT HẠN"
                        : item.IsNearExpiry
                            ? $"Cận date (≤ {result.WarningDays}n)"
                            : item.Row.QuantityOnHand == 0
                                ? "Hết tồn"
                                : "An toàn";

                return new BatchGridRow(
                    item.Row.BatchId,
                    item.Row.DrugCode,
                    item.Row.DrugName,
                    item.Row.ActiveIngredient,
                    item.Row.GroupName,
                    item.Row.BatchNumber,
                    item.Row.ImportReceiptCode,
                    item.Row.ImportDate,
                    $"{item.Row.SupplierCode} - {item.Row.SupplierName}",
                    item.Row.ManufactureDate,
                    item.Row.ExpiryDate,
                    item.DaysRemaining,
                    item.Row.InitialQuantity,
                    item.SoldOrUsedQuantity,
                    item.Row.QuantityOnHand,
                    item.Row.HistoricalCostPrice,
                    item.StockValue,
                    item.Row.Status.ToString(),
                    warningText,
                    item.IsExpired,
                    item.IsNearExpiry,
                    item.Row.Status);
            }).ToList();

            _dgvBatches.DataSource = new BindingList<BatchGridRow>(rows);
            _lblGridCountPill.Text = $"{UIFormatHelper.FormatNumber(result.TotalBatches)} Lô thực tế";

            _kpiTotalBatches.Configure(
                "Tổng số lô đang quản lý",
                UIFormatHelper.FormatNumber(result.TotalBatches),
                "lô thuốc",
                $"{UIFormatHelper.FormatNumber(result.TotalUnitsInStock)} ĐVT",
                "tồn kho khả dụng",
                StitchIconKind.Batch,
                UITheme.Primary,
                UITheme.MintContainer,
                UITheme.SurfaceLow,
                UITheme.Primary,
                0.85f);

            _kpiActiveBatches.Configure(
                "Lô đang bán (Active)",
                UIFormatHelper.FormatNumber(result.ActiveBatches),
                "lô Active",
                "FEFO Ready",
                "ưu tiên xuất HSD gần nhất",
                StitchIconKind.Medicine,
                UITheme.Success,
                UITheme.SuccessSoft,
                UITheme.SuccessSoft,
                ColorTranslator.FromHtml("#047857"),
                result.TotalBatches > 0 ? (float)result.ActiveBatches / result.TotalBatches : 0.5f);

            int expiryRisk = result.NearExpiryBatchCount + result.ExpiredBatchCount;
            _kpiExpiryRisk.Configure(
                "Cảnh báo cận date & hết hạn",
                UIFormatHelper.FormatNumber(expiryRisk),
                "lô cần xử lý",
                $"Cận {result.NearExpiryBatchCount} • Quá hạn {result.ExpiredBatchCount}",
                $"ngưỡng ≤ {result.WarningDays} ngày",
                StitchIconKind.Alert,
                expiryRisk > 0 ? UITheme.Danger : UITheme.Success,
                expiryRisk > 0 ? UITheme.DangerSoft : UITheme.SuccessSoft,
                expiryRisk > 0 ? UITheme.DangerSoft : UITheme.SuccessSoft,
                expiryRisk > 0 ? UITheme.DangerText : ColorTranslator.FromHtml("#047857"),
                result.TotalBatches > 0 ? Math.Clamp((float)expiryRisk / result.TotalBatches, 0.1f, 1f) : 0.1f);

            _kpiStockValue.Configure(
                "Tổng giá trị vốn tồn kho",
                UIFormatHelper.FormatCurrencyPlain(result.TotalStockCostValue),
                "VNĐ",
                "Giá vốn lịch sử",
                $"Mốc {UIFormatHelper.FormatDate(result.ReferenceDate)}",
                StitchIconKind.Wallet,
                UITheme.PrimaryDark,
                UITheme.SurfaceHigh,
                UITheme.SurfaceLow,
                UITheme.PrimaryDark,
                0.76f);

            UpdateSelectedDetail();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tra cứu lô thuốc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ExecuteMarkExpired()
    {
        DateTime refDate = _dtpRefDate.Value.Date;
        DialogResult confirm = MessageBox.Show(
            $"Quét và đánh dấu trạng thái Expired cho toàn bộ lô đang Active có HSD <= {UIFormatHelper.FormatDate(refDate)}?",
            "Xác nhận quét lô hết hạn",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            int count = _batchService.MarkExpiredBatches(refDate);
            MessageBox.Show(
                count > 0
                    ? $"Đã cập nhật {count} lô thuốc quá hạn sang trạng thái Expired."
                    : "Không có lô Active nào quá hạn tại ngày mốc đã chọn.",
                "Quét lô hết hạn",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            LoadBatches();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Lỗi cập nhật lô hết hạn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResetFilters()
    {
        _txtKeyword.Text = string.Empty;
        if (_cboGroup.Items.Count > 0)
        {
            _cboGroup.SelectedIndex = 0;
        }

        if (_cboDrug.Items.Count > 0)
        {
            _cboDrug.SelectedIndex = 0;
        }

        _cboStatus.SelectedIndex = 0;
        _dtpRefDate.Value = DateTime.Today;
        _cboWarningDays.SelectedIndex = 0;
        _chkOnlyInStock.Checked = false;
        _chkOnlyNearOrExpired.Checked = false;
        LoadBatches();
    }

    private void UpdateSelectedDetail()
    {
        if (_dgvBatches.CurrentRow?.DataBoundItem is not BatchGridRow row)
        {
            _lblDetailInfo.Text = "Chưa chọn lô thuốc nào.";
            return;
        }

        _lblDetailInfo.Text =
            $"Lô [{row.BatchNumber}] — {row.DrugCode} {row.DrugName} (Hoạt chất: {row.ActiveIngredient} | Nhóm: {row.GroupName})\r\n" +
            $"Nguồn nhập: {row.ImportReceiptCode} ngày {UIFormatHelper.FormatDate(row.ImportDate)} | NCC: {row.SupplierDisplay}\r\n" +
            $"Nhập ban đầu: {UIFormatHelper.FormatNumber(row.InitialQuantity)} | Đã xuất/hủy: {UIFormatHelper.FormatNumber(row.SoldOrUsedQuantity)} | " +
            $"Tồn hiện tại: {UIFormatHelper.FormatNumber(row.QuantityOnHand)} | Giá trị tồn vốn: {UIFormatHelper.FormatCurrency(row.StockValue)}";
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvBatches.Rows.Count)
        {
            return;
        }

        if (_dgvBatches.Rows[e.RowIndex].DataBoundItem is not BatchGridRow row || e.CellStyle is null)
        {
            return;
        }

        if (row.Status == BatchStatus.Disposed || (row.IsExpired && row.QuantityOnHand > 0))
        {
            e.CellStyle.BackColor = UITheme.DangerRowBackground;
        }
        else if (row.IsNearExpiry)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
        else if (row.Status == BatchStatus.Depleted)
        {
            e.CellStyle.ForeColor = UITheme.TextMuted;
        }
    }
}
