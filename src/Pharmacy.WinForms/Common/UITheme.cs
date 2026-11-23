namespace Pharmacy.WinForms.Common;

/// <summary>
/// Bảng màu và kiểu dáng giao diện thống nhất cho cả phân hệ TV1 ↔ TV2 (Tiêu chí 2.1).
/// </summary>
public static class UITheme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#0F766E");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#115E59");
    public static readonly Color SidebarBackground = ColorTranslator.FromHtml("#134E4A");
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#0D9488");
    public static readonly Color Background = ColorTranslator.FromHtml("#F8FAFC");
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = ColorTranslator.FromHtml("#CBD5E1");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#475569");
    public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
    public static readonly Color Success = ColorTranslator.FromHtml("#15803D");
    public static readonly Color LowStockRowBackground = ColorTranslator.FromHtml("#FEF3C7");

    public static readonly Font DefaultFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font BoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font HeaderFont = new("Segoe UI", 13.5f, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 8.5f, FontStyle.Regular);

    public static void ApplyFormStyle(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        form.BackColor = Background;
        form.ForeColor = TextPrimary;
        form.Font = DefaultFont;
    }

    public static void StylePrimaryButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Primary;
        button.ForeColor = Color.White;
        button.Font = BoldFont;
        button.Cursor = Cursors.Hand;
        if (button.Height < 34)
        {
            button.Height = 34;
        }
    }

    public static void StyleSecondaryButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Border;
        button.BackColor = Surface;
        button.ForeColor = TextPrimary;
        button.Font = DefaultFont;
        button.Cursor = Cursors.Hand;
        if (button.Height < 34)
        {
            button.Height = 34;
        }
    }

    public static void StyleDangerButton(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Danger;
        button.ForeColor = Color.White;
        button.Font = BoldFont;
        button.Cursor = Cursors.Hand;
        if (button.Height < 34)
        {
            button.Height = 34;
        }
    }

    public static void StyleCardPanel(Panel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        panel.BackColor = Surface;
        panel.BorderStyle = BorderStyle.FixedSingle;
    }

    public static void StyleDataGridView(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 30;

        grid.ColumnHeadersDefaultCellStyle.BackColor = Primary;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.ColumnHeadersHeight = 34;

        grid.DefaultCellStyle.Font = DefaultFont;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#CCFBF1");
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");
    }
}
