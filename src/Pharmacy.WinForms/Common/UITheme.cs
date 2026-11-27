using System.Runtime.CompilerServices;

namespace Pharmacy.WinForms.Common;

/// <summary>
/// Bảng màu và kiểu dáng giao diện "Clinical Clarity" (PharmCare Pro — Stitch) thống nhất cho toàn phân hệ TV1 ↔ TV2.
/// </summary>
public static class UITheme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#00685F");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#008378");
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#005049");
    public static readonly Color SidebarBackground = Color.White;
    public static readonly Color SidebarActive = ColorTranslator.FromHtml("#008378");
    public static readonly Color Background = ColorTranslator.FromHtml("#F8F9FF");
    public static readonly Color Surface = Color.White;
    public static readonly Color SurfaceLow = ColorTranslator.FromHtml("#EFF4FF");
    public static readonly Color SurfaceMid = ColorTranslator.FromHtml("#E5EEFF");
    public static readonly Color SurfaceHigh = ColorTranslator.FromHtml("#DCE9FF");
    public static readonly Color MintContainer = ColorTranslator.FromHtml("#71F8E4");
    public static readonly Color MintText = ColorTranslator.FromHtml("#00201C");
    public static readonly Color Border = ColorTranslator.FromHtml("#DCE6F2");
    public static readonly Color InputBorder = ColorTranslator.FromHtml("#CBD5E1");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#0B1C30");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#3D4947");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#6D7A77");
    public static readonly Color Danger = ColorTranslator.FromHtml("#BA1A1A");
    public static readonly Color DangerSoft = ColorTranslator.FromHtml("#FFF1F2");
    public static readonly Color DangerBorder = ColorTranslator.FromHtml("#FECDD3");
    public static readonly Color DangerText = ColorTranslator.FromHtml("#93000A");
    public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
    public static readonly Color WarningSoft = ColorTranslator.FromHtml("#FFFBEB");
    public static readonly Color WarningBorder = ColorTranslator.FromHtml("#FDE68A");
    public static readonly Color WarningText = ColorTranslator.FromHtml("#B45309");
    public static readonly Color Success = ColorTranslator.FromHtml("#006947");
    public static readonly Color SuccessSoft = ColorTranslator.FromHtml("#ECFDF5");
    public static readonly Color SuccessBorder = ColorTranslator.FromHtml("#A7F3D0");
    public static readonly Color LowStockRowBackground = ColorTranslator.FromHtml("#FFFBEB");
    public static readonly Color DangerRowBackground = ColorTranslator.FromHtml("#FFF1F2");

    public static readonly Font DefaultFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font BoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 10.75f, FontStyle.Bold);
    public static readonly Font HeaderFont = new("Segoe UI", 13.5f, FontStyle.Bold);
    public static readonly Font SmallFont = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font MicroBoldFont = new("Segoe UI", 7.75f, FontStyle.Bold);
    public static readonly Font MonoFont = new("Cascadia Mono", 8.25f, FontStyle.Regular);
    public static readonly Font MonoBoldFont = new("Cascadia Mono", 8.5f, FontStyle.Bold);
    public static readonly Font CurrencyCompactFont = new("Cascadia Mono", 11.5f, FontStyle.Bold);
    public static readonly Font CurrencyPosFont = new("Cascadia Mono", 13.5f, FontStyle.Bold);

    private static readonly ConditionalWeakTable<Form, object> HookedForms = new();

    public static void ApplyFormStyle(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        form.BackColor = Background;
        form.ForeColor = TextPrimary;
        form.Font = DefaultFont;
        form.AutoScaleMode = AutoScaleMode.Dpi;

        if (!HookedForms.TryGetValue(form, out _))
        {
            HookedForms.Add(form, new object());
            form.Load += (_, _) => PolishControlTree(form);
        }
    }

    public static void StylePrimaryButton(Button button, StitchIconKind icon = StitchIconKind.None)
    {
        StitchButtonDecorator.Apply(button, StitchButtonVariant.Primary, icon);
    }

    public static void StyleSecondaryButton(Button button, StitchIconKind icon = StitchIconKind.None)
    {
        StitchButtonDecorator.Apply(button, StitchButtonVariant.Secondary, icon);
    }

    public static void StyleDangerButton(Button button, StitchIconKind icon = StitchIconKind.None)
    {
        StitchButtonDecorator.Apply(button, StitchButtonVariant.Danger, icon);
    }

    public static void StyleMintButton(Button button, StitchIconKind icon = StitchIconKind.None)
    {
        StitchButtonDecorator.Apply(button, StitchButtonVariant.Mint, icon);
    }

    public static void StyleCardPanel(Panel panel)
    {
        StitchCardDecorator.Apply(panel, StitchCardVariant.ElevatedWhite, 10f);
    }

    public static void StyleSoftPanel(Panel panel)
    {
        StitchCardDecorator.Apply(panel, StitchCardVariant.SoftBlueTint, 10f);
    }

    public static void StyleMintCalloutPanel(Panel panel)
    {
        StitchCardDecorator.Apply(panel, StitchCardVariant.MintCallout, 10f);
    }

    public static void StyleTabControl(TabControl tabControl)
    {
        StitchTabRenderer.Apply(tabControl);
    }

    public static void EnableStatusBadgeColumn(DataGridView grid, params string[] columnPropertyNamesOrHeaders)
    {
        StitchDataGridDecorator.EnableStatusBadgeRendering(grid, columnPropertyNamesOrHeaders);
    }

    public static void StyleDataGridView(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = SurfaceMid;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 36;

        grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceLow;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        grid.ColumnHeadersDefaultCellStyle.Font = MicroBoldFont;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SurfaceLow;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextSecondary;
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
        grid.ColumnHeadersHeight = 40;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        grid.DefaultCellStyle.Font = DefaultFont;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
        grid.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#E6FAF7");
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#FAFBFD");
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#E6FAF7");
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = TextPrimary;

        StitchDataGridDecorator.EnhanceGrid(grid);
    }

    public static void PolishControlTree(Control root)
    {
        ArgumentNullException.ThrowIfNull(root);
        foreach (Control control in root.Controls)
        {
            switch (control)
            {
                case TabControl tabControl:
                    StyleTabControl(tabControl);
                    break;
                case Label label:
                    label.UseMnemonic = false;
                    break;
                case SplitContainer splitContainer:
                    splitContainer.BackColor = Background;
                    break;
                case DataGridView grid:
                    StitchDataGridDecorator.EnhanceGrid(grid);
                    break;
                case TextBox textBox when textBox.Parent is not StitchSearchBox:
                    textBox.Font = DefaultFont;
                    if (!textBox.ReadOnly && textBox.BackColor == SystemColors.Window)
                    {
                        textBox.BackColor = Surface;
                    }
                    textBox.ForeColor = TextPrimary;
                    break;
                case ComboBox comboBox:
                    comboBox.FlatStyle = FlatStyle.Flat;
                    comboBox.BackColor = Surface;
                    comboBox.ForeColor = TextPrimary;
                    comboBox.Font = DefaultFont;
                    break;
                case NumericUpDown numericUpDown:
                    numericUpDown.BackColor = Surface;
                    numericUpDown.ForeColor = TextPrimary;
                    numericUpDown.Font = MonoFont;
                    break;
                case DateTimePicker datePicker:
                    datePicker.Font = DefaultFont;
                    datePicker.CalendarTitleBackColor = Primary;
                    datePicker.CalendarTitleForeColor = Color.White;
                    break;
                case StatusStrip statusStrip:
                    statusStrip.BackColor = Surface;
                    statusStrip.ForeColor = TextSecondary;
                    statusStrip.SizingGrip = false;
                    break;
            }

            if (control.HasChildren)
            {
                PolishControlTree(control);
            }
        }
    }
}
