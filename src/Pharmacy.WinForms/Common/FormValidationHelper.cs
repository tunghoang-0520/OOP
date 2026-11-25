using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Pharmacy.WinForms.Common;

/// <summary>
/// Validation lớp 1 tại giao diện WinForms dùng ErrorProvider (Tiêu chí 2.1).
/// </summary>
public static class FormValidationHelper
{
    private static readonly Regex PhonePattern = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

    public static void ClearErrors(ErrorProvider errorProvider, Control container)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(container);

        foreach (Control child in container.Controls)
        {
            errorProvider.SetError(child, string.Empty);
            if (child.HasChildren)
            {
                ClearErrors(errorProvider, child);
            }
        }
    }

    public static bool RequireNotEmpty(ErrorProvider errorProvider, Control control, string fieldName)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(control);

        if (string.IsNullOrWhiteSpace(control.Text))
        {
            errorProvider.SetError(control, $"{fieldName} không được để trống.");
            return false;
        }

        errorProvider.SetError(control, string.Empty);
        return true;
    }

    public static bool RequireComboSelected(ErrorProvider errorProvider, ComboBox comboBox, string fieldName)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(comboBox);

        if (comboBox.SelectedValue is null && comboBox.SelectedIndex < 0)
        {
            errorProvider.SetError(comboBox, $"Vui lòng chọn {fieldName}.");
            return false;
        }

        errorProvider.SetError(comboBox, string.Empty);
        return true;
    }

    public static bool RequirePositiveDecimal(
        ErrorProvider errorProvider,
        Control control,
        string fieldName,
        out decimal value)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(control);

        string raw = control.Text.Trim().Replace(",", string.Empty).Replace(".", string.Empty);
        if (!decimal.TryParse(control.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value)
            && !decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            value = 0m;
            errorProvider.SetError(control, $"{fieldName} phải là số hợp lệ.");
            return false;
        }

        if (value <= 0m)
        {
            errorProvider.SetError(control, $"{fieldName} phải lớn hơn 0.");
            return false;
        }

        errorProvider.SetError(control, string.Empty);
        return true;
    }

    public static bool RequireNonNegativeInt(
        ErrorProvider errorProvider,
        Control control,
        string fieldName,
        out int value)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(control);

        if (control is NumericUpDown nud)
        {
            value = (int)nud.Value;
            if (value < 0)
            {
                errorProvider.SetError(control, $"{fieldName} không được âm.");
                return false;
            }

            errorProvider.SetError(control, string.Empty);
            return true;
        }

        if (!int.TryParse(control.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 0)
        {
            value = 0;
            errorProvider.SetError(control, $"{fieldName} phải là số nguyên >= 0.");
            return false;
        }

        errorProvider.SetError(control, string.Empty);
        return true;
    }

    public static bool RequirePositiveInt(
        ErrorProvider errorProvider,
        Control control,
        string fieldName,
        out int value)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(control);

        if (control is NumericUpDown nud)
        {
            value = (int)nud.Value;
            if (value <= 0)
            {
                errorProvider.SetError(control, $"{fieldName} phải lớn hơn 0.");
                return false;
            }

            errorProvider.SetError(control, string.Empty);
            return true;
        }

        if (!int.TryParse(control.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value <= 0)
        {
            value = 0;
            errorProvider.SetError(control, $"{fieldName} phải là số nguyên lớn hơn 0.");
            return false;
        }

        errorProvider.SetError(control, string.Empty);
        return true;
    }

    public static bool ValidateOptionalPhone(ErrorProvider errorProvider, TextBox textBox)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(textBox);

        string trimmed = textBox.Text.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            errorProvider.SetError(textBox, string.Empty);
            return true;
        }

        int digitCount = trimmed.Count(char.IsDigit);
        if (!PhonePattern.IsMatch(trimmed) || digitCount is < 8 or > 15)
        {
            errorProvider.SetError(textBox, "Số điện thoại phải gồm 8–15 chữ số.");
            return false;
        }

        errorProvider.SetError(textBox, string.Empty);
        return true;
    }

    public static bool ValidateOptionalEmail(ErrorProvider errorProvider, TextBox textBox)
    {
        ArgumentNullException.ThrowIfNull(errorProvider);
        ArgumentNullException.ThrowIfNull(textBox);

        string trimmed = textBox.Text.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            errorProvider.SetError(textBox, string.Empty);
            return true;
        }

        try
        {
            var addr = new MailAddress(trimmed);
            if (!string.Equals(addr.Address, trimmed, StringComparison.OrdinalIgnoreCase) || !trimmed.Contains('.'))
            {
                errorProvider.SetError(textBox, "Địa chỉ email không hợp lệ.");
                return false;
            }

            errorProvider.SetError(textBox, string.Empty);
            return true;
        }
        catch (FormatException)
        {
            errorProvider.SetError(textBox, "Địa chỉ email không hợp lệ.");
            return false;
        }
    }
}
