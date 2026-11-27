using System.ComponentModel;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Pharmacy.WinForms.Common;

namespace Pharmacy.WinForms.Sales;

/// <summary>
/// Form Danh mục Chương trình Khuyến mãi (BFD 2.4, BR14).
/// Đồng bộ 100% UITheme, UIFormatHelper, ErrorProvider Validation lớp 1 và RBAC tầng Service
/// (Admin CRUD &amp; khóa mềm; Pharmacist/WarehouseManager chỉ xem &amp; tra cứu CTKM hiệu lực).
/// </summary>
public sealed class PromotionCatalogForm : Form
{
    private sealed record TypeOption(PromotionDiscountType? Value, string Label);

    private sealed record PromotionGridRow(
        int Id,
        string PromotionCode,
        string ProgramName,
        PromotionDiscountType DiscountTypeValue,
        string DiscountType,
        decimal DiscountValue,
        string DiscountDisplay,
        decimal? MaxDiscountAmount,
        decimal MinOrderAmount,
        DateTime StartDate,
        DateTime EndDate,
        bool IsActive,
        bool IsCurrentlyEffective,
        string StatusText,
        string Description);

    private readonly PromotionService _promotionService;
    private readonly ICurrentUserContext _userContext;
    private readonly ErrorProvider _errorProvider;

    private TextBox _txtSearch = null!;
    private ComboBox _cboFilterType = null!;
    private CheckBox _chkOnlyEffectiveToday = null!;
    private CheckBox _chkIncludeInactive = null!;
    private Button _btnSearch = null!;
    private Button _btnResetFilter = null!;
    private Label _lblSummary = null!;
    private DataGridView _dgvPromotions = null!;

    private TextBox _txtPromotionCode = null!;
    private TextBox _txtProgramName = null!;
    private ComboBox _cboDiscountType = null!;
    private TextBox _txtDiscountValue = null!;
    private TextBox _txtMaxDiscount = null!;
    private TextBox _txtMinOrderAmount = null!;
    private DateTimePicker _dtpStartDate = null!;
    private DateTimePicker _dtpEndDate = null!;
    private TextBox _txtDescription = null!;
    private Label _lblStatus = null!;
    private Button _btnNew = null!;
    private Button _btnSave = null!;
    private Button _btnToggleActive = null!;

    private int? _selectedPromotionId;
    private bool _selectedIsActive = true;
    private bool _suppressSelectionChanged;

    public PromotionCatalogForm(PromotionService promotionService, ICurrentUserContext userContext)
    {
        ArgumentNullException.ThrowIfNull(promotionService);
        ArgumentNullException.ThrowIfNull(userContext);

        _promotionService = promotionService;
        _userContext = userContext;
        _errorProvider = new ErrorProvider { ContainerControl = this };

        InitializeLayout();
        ApplyRolePermissions();
        LoadPromotionGrid();
    }

    private void InitializeLayout()
    {
        UITheme.ApplyFormStyle(this);
        Text = "Danh mục Chương trình Khuyến mãi (BFD 2.4 — BR14)";
        MinimumSize = new Size(1060, 620);

        // 1. Thanh lọc đa tiêu chí
        var filterPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(10),
            BackColor = UITheme.SurfaceLow
        };
        UITheme.StyleSoftPanel(filterPanel);

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _txtSearch = new TextBox { Width = 220, PlaceholderText = "Tìm mã KM, tên chương trình..." };
        _txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadPromotionGrid();
            }
        };

        _cboFilterType = new ComboBox
        {
            Width = 152,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TypeOption.Label),
            ValueMember = nameof(TypeOption.Value),
            DataSource = new List<TypeOption>
            {
                new(null, "Tất cả hình thức"),
                new(PromotionDiscountType.Percentage, "Giảm theo %"),
                new(PromotionDiscountType.FixedAmount, "Giảm tiền cố định")
            }
        };

        _chkOnlyEffectiveToday = new CheckBox
        {
            Text = "Đang hiệu lực hôm nay",
            AutoSize = true,
            Margin = new Padding(8, 7, 8, 0)
        };

        _chkIncludeInactive = new CheckBox
        {
            Text = "Hiện CTKM đã khóa",
            AutoSize = true,
            Checked = true,
            Margin = new Padding(4, 7, 8, 0)
        };

        _btnSearch = new Button { Text = "Tìm kiếm", Width = 92 };
        UITheme.StylePrimaryButton(_btnSearch);
        _btnSearch.Click += (_, _) => LoadPromotionGrid();

        _btnResetFilter = new Button { Text = "Đặt lại", Width = 80 };
        UITheme.StyleSecondaryButton(_btnResetFilter);
        _btnResetFilter.Click += (_, _) =>
        {
            _txtSearch.Text = string.Empty;
            _cboFilterType.SelectedIndex = 0;
            _chkOnlyEffectiveToday.Checked = false;
            _chkIncludeInactive.Checked = true;
            LoadPromotionGrid();
        };

        flow.Controls.Add(new Label { Text = "Từ khóa:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        flow.Controls.Add(_txtSearch);
        flow.Controls.Add(new Label { Text = "Hình thức:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        flow.Controls.Add(_cboFilterType);
        flow.Controls.Add(_chkOnlyEffectiveToday);
        flow.Controls.Add(_chkIncludeInactive);
        flow.Controls.Add(_btnSearch);
        flow.Controls.Add(_btnResetFilter);
        filterPanel.Controls.Add(flow);

        // 2. Khu vực chính: Danh sách bên trái + Chi tiết bên phải
        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };

        var detailCard = new Panel
        {
            Dock = DockStyle.Right,
            Width = 400,
            Padding = new Padding(14)
        };
        UITheme.StyleCardPanel(detailCard);

        var lblDetailHeader = new Label
        {
            Text = "THÔNG TIN CHƯƠNG TRÌNH KHUYẾN MÃI (BR14)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 30
        };

        var formTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 6)
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtPromotionCode = new TextBox { Dock = DockStyle.Fill, MaxLength = 30, PlaceholderText = "VD: KM-TET-10" };
        _txtProgramName = new TextBox { Dock = DockStyle.Fill, MaxLength = 150 };

        _cboDiscountType = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(TypeOption.Label),
            ValueMember = nameof(TypeOption.Value),
            DataSource = new List<TypeOption>
            {
                new(PromotionDiscountType.Percentage, "Giảm theo phần trăm (%)"),
                new(PromotionDiscountType.FixedAmount, "Giảm số tiền cố định (VNĐ)")
            }
        };
        _cboDiscountType.SelectedIndexChanged += (_, _) => UpdateDiscountTypeHints();

        _txtDiscountValue = new TextBox { Dock = DockStyle.Fill, Text = "10" };
        _txtMaxDiscount = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Để trống nếu không giới hạn trần" };
        _txtMinOrderAmount = new TextBox { Dock = DockStyle.Fill, Text = "0" };

        _dtpStartDate = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = DateTime.Today
        };
        _dtpEndDate = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = UIFormatHelper.DateFormat,
            Value = DateTime.Today.AddDays(30)
        };

        _txtDescription = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical, MaxLength = 400 };
        _lblStatus = new Label
        {
            Text = "Đang tạo CTKM mới",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };

        AddFormRow(formTable, 0, "Mã khuyến mãi (*):", _txtPromotionCode);
        AddFormRow(formTable, 1, "Tên chương trình (*):", _txtProgramName);
        AddFormRow(formTable, 2, "Hình thức giảm (*):", _cboDiscountType);
        AddFormRow(formTable, 3, "Giá trị giảm (*):", _txtDiscountValue);
        AddFormRow(formTable, 4, "Giảm tối đa (VNĐ):", _txtMaxDiscount);
        AddFormRow(formTable, 5, "Đơn tối thiểu (VNĐ):", _txtMinOrderAmount);
        AddFormRow(formTable, 6, "Từ ngày (*):", _dtpStartDate);
        AddFormRow(formTable, 7, "Đến ngày (*):", _dtpEndDate);
        AddFormRow(formTable, 8, "Mô tả:", _txtDescription);
        AddFormRow(formTable, 9, "Trạng thái:", _lblStatus);

        var btnPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };

        _btnSave = new Button { Text = "Lưu CTKM", Width = 104 };
        UITheme.StylePrimaryButton(_btnSave);
        _btnSave.Click += (_, _) => SavePromotion();

        _btnNew = new Button { Text = "Tạo mới", Width = 90 };
        UITheme.StyleSecondaryButton(_btnNew);
        _btnNew.Click += (_, _) => ResetEditorForNew();

        _btnToggleActive = new Button { Text = "Khóa CTKM", Width = 112, Enabled = false };
        UITheme.StyleDangerButton(_btnToggleActive);
        _btnToggleActive.Click += (_, _) => TogglePromotionActive();

        btnPanel.Controls.Add(_btnSave);
        btnPanel.Controls.Add(_btnToggleActive);
        btnPanel.Controls.Add(_btnNew);

        detailCard.Controls.Add(formTable);
        detailCard.Controls.Add(lblDetailHeader);
        detailCard.Controls.Add(btnPanel);

        // Left: Grid
        var gridCard = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };
        UITheme.StyleCardPanel(gridCard);

        _lblSummary = new Label
        {
            Text = "Danh sách chương trình khuyến mãi",
            Font = UITheme.BoldFont,
            ForeColor = UITheme.Primary,
            Dock = DockStyle.Top,
            Height = 28
        };

        _dgvPromotions = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false
        };
        UITheme.StyleDataGridView(_dgvPromotions);

        _dgvPromotions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.PromotionCode), HeaderText = "Mã KM", FillWeight = 95 });
        _dgvPromotions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.ProgramName), HeaderText = "Tên chương trình", FillWeight = 180 });
        _dgvPromotions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.DiscountType), HeaderText = "Loại", FillWeight = 72 });
        _dgvPromotions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.DiscountDisplay), HeaderText = "Mức giảm", FillWeight = 90 });

        var colCap = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.MaxDiscountAmount), HeaderText = "Tối đa", FillWeight = 82 };
        UIFormatHelper.ConfigureCurrencyColumn(colCap);
        _dgvPromotions.Columns.Add(colCap);

        var colMin = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.MinOrderAmount), HeaderText = "Đơn tối thiểu", FillWeight = 90 };
        UIFormatHelper.ConfigureCurrencyColumn(colMin);
        _dgvPromotions.Columns.Add(colMin);

        var colStart = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.StartDate), HeaderText = "Từ ngày", FillWeight = 82 };
        UIFormatHelper.ConfigureDateColumn(colStart);
        _dgvPromotions.Columns.Add(colStart);

        var colEnd = new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.EndDate), HeaderText = "Đến ngày", FillWeight = 82 };
        UIFormatHelper.ConfigureDateColumn(colEnd);
        _dgvPromotions.Columns.Add(colEnd);

        _dgvPromotions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(PromotionGridRow.StatusText), HeaderText = "Trạng thái", FillWeight = 92 });
        UITheme.EnableStatusBadgeColumn(_dgvPromotions, nameof(PromotionGridRow.StatusText));
        _dgvPromotions.SelectionChanged += (_, _) => OnGridSelectionChanged();
        _dgvPromotions.RowPrePaint += OnGridRowPrePaint;

        gridCard.Controls.Add(_dgvPromotions);
        gridCard.Controls.Add(_lblSummary);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = UITheme.Background };
        mainPanel.Controls.Add(gridCard);
        mainPanel.Controls.Add(spacer);
        mainPanel.Controls.Add(detailCard);

        Controls.Add(mainPanel);
        Controls.Add(filterPanel);
    }

    private void ApplyRolePermissions()
    {
        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        _txtPromotionCode.ReadOnly = !isAdmin;
        _txtProgramName.ReadOnly = !isAdmin;
        _cboDiscountType.Enabled = isAdmin;
        _txtDiscountValue.ReadOnly = !isAdmin;
        _txtMaxDiscount.ReadOnly = !isAdmin;
        _txtMinOrderAmount.ReadOnly = !isAdmin;
        _dtpStartDate.Enabled = isAdmin;
        _dtpEndDate.Enabled = isAdmin;
        _txtDescription.ReadOnly = !isAdmin;

        _btnNew.Visible = isAdmin;
        _btnSave.Visible = isAdmin;
        _btnToggleActive.Visible = isAdmin;

        if (!isAdmin)
        {
            _lblStatus.Text = "Chế độ chỉ xem (Admin mới được chỉnh sửa CTKM)";
            _lblStatus.ForeColor = UITheme.TextMuted;
        }
    }

    private void LoadPromotionGrid()
    {
        try
        {
            PromotionDiscountType? typeFilter = _cboFilterType.SelectedItem is TypeOption t ? t.Value : null;
            bool? isActiveFilter = _chkIncludeInactive.Checked ? null : true;
            DateTime? effectiveFilter = _chkOnlyEffectiveToday.Checked ? DateTime.Today : null;

            IReadOnlyList<Promotion> list = _promotionService.Search(
                keyword: _txtSearch.Text,
                discountType: typeFilter,
                isActive: isActiveFilter,
                effectiveDate: effectiveFilter);

            DateTime today = DateTime.Today;
            var rows = list.Select(promotion =>
            {
                bool effectiveNow = promotion.IsEffectiveOn(today);
                string statusText = !promotion.IsActive
                    ? "Đã khóa"
                    : effectiveNow
                        ? "Đang áp dụng"
                        : today < promotion.StartDate.Date ? "Sắp diễn ra" : "Hết hạn";

                return new PromotionGridRow(
                    Id: promotion.Id,
                    PromotionCode: promotion.PromotionCode,
                    ProgramName: promotion.ProgramName,
                    DiscountTypeValue: promotion.DiscountType,
                    DiscountType: promotion.DiscountType == PromotionDiscountType.Percentage ? "Phần trăm" : "Tiền mặt",
                    DiscountValue: promotion.DiscountValue,
                    DiscountDisplay: promotion.DiscountType == PromotionDiscountType.Percentage
                        ? $"{promotion.DiscountValue:0.##}%"
                        : UIFormatHelper.FormatCurrency(promotion.DiscountValue),
                    MaxDiscountAmount: promotion.MaxDiscountAmount,
                    MinOrderAmount: promotion.MinOrderAmount,
                    StartDate: promotion.StartDate,
                    EndDate: promotion.EndDate,
                    IsActive: promotion.IsActive,
                    IsCurrentlyEffective: effectiveNow,
                    StatusText: statusText,
                    Description: promotion.Description ?? string.Empty);
            }).ToList();

            _suppressSelectionChanged = true;
            try
            {
                _dgvPromotions.DataSource = new BindingList<PromotionGridRow>(rows);
                _dgvPromotions.ClearSelection();
            }
            finally
            {
                _suppressSelectionChanged = false;
            }

            int effectiveCount = rows.Count(r => r.IsCurrentlyEffective);
            _lblSummary.Text = $"Tìm thấy {rows.Count} chương trình khuyến mãi ({effectiveCount} đang hiệu lực hôm nay)";
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnGridSelectionChanged()
    {
        if (_suppressSelectionChanged || _dgvPromotions.CurrentRow?.DataBoundItem is not PromotionGridRow row)
        {
            return;
        }

        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedPromotionId = row.Id;
        _selectedIsActive = row.IsActive;

        _txtPromotionCode.Text = row.PromotionCode;
        _txtPromotionCode.ReadOnly = true;
        _txtProgramName.Text = row.ProgramName;
        SelectDiscountType(row.DiscountTypeValue);
        _txtDiscountValue.Text = row.DiscountValue.ToString("0.##");
        _txtMaxDiscount.Text = row.MaxDiscountAmount.HasValue ? row.MaxDiscountAmount.Value.ToString("0") : string.Empty;
        _txtMinOrderAmount.Text = row.MinOrderAmount.ToString("0");
        _dtpStartDate.Value = row.StartDate;
        _dtpEndDate.Value = row.EndDate;
        _txtDescription.Text = row.Description;

        _lblStatus.Text = row.StatusText;
        _lblStatus.ForeColor = row.IsCurrentlyEffective
            ? UITheme.Success
            : row.IsActive ? UITheme.Warning : UITheme.Danger;

        bool isAdmin = RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        _btnToggleActive.Enabled = isAdmin;
        _btnToggleActive.Text = row.IsActive ? "Khóa CTKM" : "Mở khóa";
    }

    private void ResetEditorForNew()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);
        _selectedPromotionId = null;
        _selectedIsActive = true;

        _txtPromotionCode.Text = string.Empty;
        _txtPromotionCode.ReadOnly = !RoleGuard.HasAnyRole(_userContext, UserRole.Admin);
        _txtProgramName.Text = string.Empty;
        _cboDiscountType.SelectedIndex = 0;
        _txtDiscountValue.Text = "10";
        _txtMaxDiscount.Text = string.Empty;
        _txtMinOrderAmount.Text = "0";
        _dtpStartDate.Value = DateTime.Today;
        _dtpEndDate.Value = DateTime.Today.AddDays(30);
        _txtDescription.Text = string.Empty;
        _lblStatus.Text = "Đang tạo CTKM mới";
        _lblStatus.ForeColor = UITheme.Primary;
        _btnToggleActive.Enabled = false;
        _btnToggleActive.Text = "Khóa CTKM";
        _dgvPromotions.ClearSelection();
        _txtPromotionCode.Focus();
    }

    private void SavePromotion()
    {
        FormValidationHelper.ClearErrors(_errorProvider, this);

        bool valid = true;
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtPromotionCode, "Mã khuyến mãi");
        valid &= FormValidationHelper.RequireNotEmpty(_errorProvider, _txtProgramName, "Tên chương trình");
        valid &= FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtDiscountValue, "Giá trị giảm", out decimal discountValue);

        PromotionDiscountType discountType = _cboDiscountType.SelectedItem is TypeOption { Value: PromotionDiscountType t }
            ? t
            : PromotionDiscountType.Percentage;

        if (valid && discountType == PromotionDiscountType.Percentage && discountValue > 100m)
        {
            _errorProvider.SetError(_txtDiscountValue, "Tỷ lệ giảm phần trăm phải nằm trong khoảng (0, 100]%.");
            valid = false;
        }

        decimal? maxDiscountAmount = null;
        if (!string.IsNullOrWhiteSpace(_txtMaxDiscount.Text))
        {
            if (!FormValidationHelper.RequirePositiveDecimal(_errorProvider, _txtMaxDiscount, "Giảm tối đa", out decimal parsedCap))
            {
                valid = false;
            }
            else
            {
                maxDiscountAmount = parsedCap;
            }
        }

        decimal minOrderAmount = 0m;
        if (!string.IsNullOrWhiteSpace(_txtMinOrderAmount.Text))
        {
            string rawMin = _txtMinOrderAmount.Text.Trim().Replace(",", string.Empty).Replace(".", string.Empty);
            if (!decimal.TryParse(rawMin, out minOrderAmount) || minOrderAmount < 0m)
            {
                _errorProvider.SetError(_txtMinOrderAmount, "Đơn tối thiểu phải là số >= 0.");
                valid = false;
            }
        }

        if (_dtpEndDate.Value.Date < _dtpStartDate.Value.Date)
        {
            _errorProvider.SetError(_dtpEndDate, "Ngày kết thúc phải >= ngày bắt đầu (BR14).");
            valid = false;
        }

        if (!valid)
        {
            return;
        }

        try
        {
            if (_selectedPromotionId.HasValue)
            {
                _promotionService.UpdatePromotion(
                    promotionId: _selectedPromotionId.Value,
                    programName: _txtProgramName.Text,
                    discountType: discountType,
                    discountValue: discountValue,
                    maxDiscountAmount: maxDiscountAmount,
                    minOrderAmount: minOrderAmount,
                    startDate: _dtpStartDate.Value.Date,
                    endDate: _dtpEndDate.Value.Date,
                    description: _txtDescription.Text);

                MessageBox.Show("Đã cập nhật chương trình khuyến mãi thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _promotionService.CreatePromotion(
                    promotionCode: _txtPromotionCode.Text,
                    programName: _txtProgramName.Text,
                    discountType: discountType,
                    discountValue: discountValue,
                    maxDiscountAmount: maxDiscountAmount,
                    minOrderAmount: minOrderAmount,
                    startDate: _dtpStartDate.Value.Date,
                    endDate: _dtpEndDate.Value.Date,
                    description: _txtDescription.Text);

                MessageBox.Show("Đã thêm mới chương trình khuyến mãi thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            LoadPromotionGrid();
            ResetEditorForNew();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo nghiệp vụ (BR14 / RBAC)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void TogglePromotionActive()
    {
        if (!_selectedPromotionId.HasValue)
        {
            return;
        }

        bool nextState = !_selectedIsActive;
        string actionLabel = nextState ? "mở khóa" : "khóa mềm";
        DialogResult confirm = MessageBox.Show(
            $"Bạn có chắc chắn muốn {actionLabel} chương trình khuyến mãi '{_txtPromotionCode.Text}'?",
            "Xác nhận trạng thái CTKM",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _promotionService.SetPromotionActive(_selectedPromotionId.Value, nextState);
            LoadPromotionGrid();
            ResetEditorForNew();
        }
        catch (PharmacyDomainException ex)
        {
            MessageBox.Show(ex.Message, "Từ chối thao tác (RBAC)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void UpdateDiscountTypeHints()
    {
        PromotionDiscountType discountType = _cboDiscountType.SelectedItem is TypeOption { Value: PromotionDiscountType t }
            ? t
            : PromotionDiscountType.Percentage;

        _txtDiscountValue.PlaceholderText = discountType == PromotionDiscountType.Percentage
            ? "Nhập tỷ lệ % (1..100)"
            : "Nhập số tiền VNĐ (VD: 50000)";
    }

    private void SelectDiscountType(PromotionDiscountType type)
    {
        for (int i = 0; i < _cboDiscountType.Items.Count; i++)
        {
            if (_cboDiscountType.Items[i] is TypeOption { Value: PromotionDiscountType v } && v == type)
            {
                _cboDiscountType.SelectedIndex = i;
                return;
            }
        }
    }

    private void OnGridRowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _dgvPromotions.Rows.Count)
        {
            return;
        }

        if (_dgvPromotions.Rows[e.RowIndex].DataBoundItem is not PromotionGridRow row)
        {
            return;
        }

        DataGridViewCellStyle style = _dgvPromotions.Rows[e.RowIndex].DefaultCellStyle;
        if (!row.IsActive)
        {
            style.BackColor = UITheme.DangerRowBackground;
            style.ForeColor = UITheme.TextMuted;
        }
        else if (!row.IsCurrentlyEffective)
        {
            style.BackColor = UITheme.LowStockRowBackground;
            style.ForeColor = UITheme.WarningText;
        }
    }

    private static void AddFormRow(TableLayoutPanel table, int rowIndex, string labelText, Control input)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 4, 6)
        };
        input.Margin = new Padding(0, 4, 0, 4);
        table.Controls.Add(lbl, 0, rowIndex);
        table.Controls.Add(input, 1, rowIndex);
    }
}
