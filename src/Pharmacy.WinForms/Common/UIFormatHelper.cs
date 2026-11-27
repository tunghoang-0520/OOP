using System.Globalization;

namespace Pharmacy.WinForms.Common;

/// <summary>
/// Chuẩn định dạng hiển thị tiền tệ (#,##0), ngày (dd/MM/yyyy) và ngày giờ (dd/MM/yyyy HH:mm) toàn app.
/// </summary>
public static class UIFormatHelper
{
    public const string CurrencyFormat = "#,##0";
    public const string DateFormat = "dd/MM/yyyy";
    public const string DateTimeFormat = "dd/MM/yyyy HH:mm";

    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    public static string FormatCurrency(decimal amount)
    {
        return $"{amount.ToString(CurrencyFormat, ViCulture)} VNĐ";
    }

    public static string FormatCurrencyPlain(decimal amount)
    {
        return amount.ToString(CurrencyFormat, ViCulture);
    }

    public static string FormatNumber(int number)
    {
        return number.ToString(CurrencyFormat, ViCulture);
    }

    public static string FormatDate(DateTime date)
    {
        return date.ToString(DateFormat, CultureInfo.InvariantCulture);
    }

    public static string FormatDateTime(DateTime dateTime)
    {
        return dateTime.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
    }

    public static void ConfigureCurrencyColumn(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        column.DefaultCellStyle.Format = CurrencyFormat;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        column.DefaultCellStyle.Font = UITheme.MonoBoldFont;
    }

    public static void ConfigureIntegerColumn(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        column.DefaultCellStyle.Format = CurrencyFormat;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        column.DefaultCellStyle.Font = UITheme.MonoFont;
    }

    public static void ConfigureDateColumn(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        column.DefaultCellStyle.Format = DateFormat;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        column.DefaultCellStyle.Font = UITheme.MonoFont;
    }

    public static void ConfigureDateTimeColumn(DataGridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        column.DefaultCellStyle.Format = DateTimeFormat;
        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        column.DefaultCellStyle.Font = UITheme.MonoFont;
    }
}
