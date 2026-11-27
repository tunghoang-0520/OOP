using System.ComponentModel;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Inventory;

/// <summary>
/// Form Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf):
/// lọc lô đa tiêu chí, xem nguồn nhập/NCC, cảnh báo cận date &amp; quét đánh dấu lô hết hạn.
/// </summary>
public sealed class frm_nv_QuanLyLoThuoc : Form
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
    private Label _lblSummary = null!;
    private DataGridView _dgvBatches = null!;
    private Label _lblDetailInfo = null!;

    public frm_nv_QuanLyLoThuoc(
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
            Padding = new Padding(10),
            BackColor = UITheme.Surface
        };
        UITheme.StyleCardPanel(filterCard);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        _txtKeyword = new TextBox { Width = 200, PlaceholderText = "Số lô, tên thuốc, hoạt chất, PN..." };
        _cboGroup = new ComboBox { Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
        _cboDrug = new ComboBox { Width = 195, DropDownStyle = ComboBoxStyle.DropDownList };

        _cboStatus = new ComboBox { Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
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

        _btnSearch = new Button { Text = "Tra cứu", Width = 86 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadBatches();

        _btnReset = new Button { Text = "Đặt lại", Width = 78 };
        UITheme.StyleSecondaryButton(_btnReset);
        _btnReset.Click += (_, _) => ResetFilters();

        _btnMarkExpired = new Button { Text = "Quét lô hết hạn", Width = 135 };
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
        flow.Controls.Add(new Label { Text = "Mốc:", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_dtpRefDate);
        flow.Controls.Add(new Label { Text = "Cận (n):", AutoSize = true, Margin = new Padding(6, 6, 4, 0) });
        flow.Controls.Add(_cboWarningDays);
        flow.Controls.Add(_chkOnlyInStock);
        flow.Controls.Add(_chkOnlyNearOrExpired);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnReset);
        flow.Controls.Add(_btnMarkExpired);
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

        var detailCard = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 82,
            Padding = new Padding(12),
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

        var gridCard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        UITheme.StyleCardPanel(gridCard);

        _dgvBatches = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false };
        UITheme.StyleDataGridView(_dgvBatches);
        ConfigureColumns();
        _dgvBatches.CellFormatting += OnCellFormatting;
        _dgvBatches.SelectionChanged += (_, _) => UpdateSelectedDetail();
        gridCard.Controls.Add(_dgvBatches);

        Controls.Add(gridCard);
        Controls.Add(detailCard);
        Controls.Add(summaryPanel);
        Controls.Add(filterCard);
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

        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 68 });
        _dgvBatches.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(BatchGridRow.WarningText), HeaderText = "Cảnh báo", FillWeight = 90 });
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
            _lblSummary.Text =
                $"Tổng số lô: {UIFormatHelper.FormatNumber(result.TotalBatches)} | " +
                $"Đang Active: {UIFormatHelper.FormatNumber(result.ActiveBatches)} | " +
                $"Cận date: {UIFormatHelper.FormatNumber(result.NearExpiryBatchCount)} | " +
                $"Hết hạn còn tồn: {UIFormatHelper.FormatNumber(result.ExpiredBatchCount)} | " +
                $"Tổng tồn: {UIFormatHelper.FormatNumber(result.TotalUnitsInStock)} ĐVT | " +
                $"Giá trị vốn: {UIFormatHelper.FormatCurrency(result.TotalStockCostValue)}";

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
            e.CellStyle.BackColor = ColorTranslator.FromHtml("#FEE2E2");
        }
        else if (row.IsNearExpiry)
        {
            e.CellStyle.BackColor = UITheme.LowStockRowBackground;
        }
        else if (row.Status == BatchStatus.Active && row.QuantityOnHand > 0)
        {
            e.CellStyle.BackColor = ColorTranslator.FromHtml("#F0FDF4");
        }
    }
}
