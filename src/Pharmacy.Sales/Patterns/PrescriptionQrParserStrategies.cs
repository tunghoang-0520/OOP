using System.Text.Json;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Sales.Patterns;

/// <summary>
/// GoF Strategy phân tích chuỗi QR đơn thuốc theo nhiều định dạng khác nhau (JSON, mã nội bộ, URL cổng đơn thuốc).
/// </summary>
public interface IPrescriptionQrParserStrategy
{
    bool CanParse(string payload);
    PrescriptionOcrExtraction Parse(string payload);
}

public sealed class JsonPrescriptionQrStrategy : IPrescriptionQrParserStrategy
{
    public bool CanParse(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        string trimmed = payload.Trim();
        return trimmed.StartsWith('{') && trimmed.EndsWith('}');
    }

    public PrescriptionOcrExtraction Parse(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            JsonElement root = doc.RootElement;

            string? doctor = GetString(root, "bac_si", "prescribingDoctor", "doctor");
            string? facility = GetString(root, "co_so_kham_chua_benh", "medicalFacility", "facility", "hospital");
            string? diagnosis = GetString(root, "chan_doan", "diagnosis");

            var items = new List<PrescriptionScanItemInput>();
            if (TryGetArray(root, out JsonElement arr, "thong_tin_don_thuoc", "items", "drugs", "medications"))
            {
                foreach (JsonElement el in arr.EnumerateArray())
                {
                    string? name = GetString(el, "ten_thuoc", "drugName", "name");
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    string? dosage = GetString(el, "ham_luong", "dosage", "strength");
                    string? usage = GetString(el, "cach_dung", "usageInstructions", "usage");
                    string? ingredient = GetString(el, "hoat_chat", "activeIngredient");
                    string? unit = GetString(el, "don_vi", "don_vi_tinh", "unit");
                    int qty = GetInt(el, 1, "so_luong", "quantity", "qty");

                    items.Add(new PrescriptionScanItemInput(
                        DrugName: name.Trim(),
                        Dosage: dosage,
                        Quantity: qty > 0 ? qty : 1,
                        UsageInstructions: usage,
                        ActiveIngredient: ingredient,
                        Unit: unit));
                }
            }

            if (items.Count == 0)
            {
                throw new ValidationDomainException("Mã QR JSON không chứa danh sách thuốc hợp lệ.");
            }

            return new PrescriptionOcrExtraction(
                SourceMode: "QrCode",
                PrescribingDoctor: doctor,
                MedicalFacility: facility,
                Diagnosis: diagnosis,
                Items: items.AsReadOnly(),
                RawText: payload);
        }
        catch (JsonException ex)
        {
            throw new ValidationDomainException($"Chuỗi QR JSON không hợp lệ: {ex.Message}");
        }
    }

    private static string? GetString(JsonElement el, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (el.TryGetProperty(key, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
            {
                string? val = prop.GetString()?.Trim();
                if (!string.IsNullOrEmpty(val))
                {
                    return val;
                }
            }
        }

        return null;
    }

    private static int GetInt(JsonElement el, int fallback, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (!el.TryGetProperty(key, out JsonElement prop))
            {
                continue;
            }

            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out int num))
            {
                return num;
            }

            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out int parsed))
            {
                return parsed;
            }
        }

        return fallback;
    }

    private static bool TryGetArray(JsonElement el, out JsonElement arr, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (el.TryGetProperty(key, out JsonElement prop) && prop.ValueKind == JsonValueKind.Array)
            {
                arr = prop;
                return true;
            }
        }

        arr = default;
        return false;
    }
}

public sealed class InternalCodePrescriptionQrStrategy : IPrescriptionQrParserStrategy
{
    public bool CanParse(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        string trimmed = payload.Trim();
        return trimmed.StartsWith("RX:", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains('|');
    }

    public PrescriptionOcrExtraction Parse(string payload)
    {
        string cleaned = payload.Trim();
        if (cleaned.StartsWith("RX:", StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned[3..].Trim();
        }

        var items = new List<PrescriptionScanItemInput>();
        string[] segments = cleaned.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (string segment in segments)
        {
            string[] parts = segment.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
            {
                continue;
            }

            string name = parts[0];
            int qty = parts.Length > 1 && int.TryParse(parts[1], out int parsedQty) && parsedQty > 0 ? parsedQty : 1;
            string? usage = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2] : null;

            items.Add(new PrescriptionScanItemInput(name, Quantity: qty, UsageInstructions: usage));
        }

        if (items.Count == 0)
        {
            throw new ValidationDomainException("Không trích xuất được thuốc từ mã QR nội bộ.");
        }

        return new PrescriptionOcrExtraction(
            SourceMode: "QrCode",
            PrescribingDoctor: null,
            MedicalFacility: null,
            Diagnosis: null,
            Items: items.AsReadOnly(),
            RawText: payload);
    }
}

public sealed class NationalUrlPrescriptionQrStrategy : IPrescriptionQrParserStrategy
{
    public bool CanParse(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return false;
        }

        return Uri.TryCreate(payload.Trim(), UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    public PrescriptionOcrExtraction Parse(string payload)
    {
        var uri = new Uri(payload.Trim());
        string query = uri.Query.TrimStart('?');
        string? itemsParam = null;
        string? doctor = null;
        string? diagnosis = null;

        foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = pair.Split('=', 2);
            if (kv.Length != 2)
            {
                continue;
            }

            string key = Uri.UnescapeDataString(kv[0]);
            string val = Uri.UnescapeDataString(kv[1]);

            if (key.Equals("drugs", StringComparison.OrdinalIgnoreCase) || key.Equals("items", StringComparison.OrdinalIgnoreCase))
            {
                itemsParam = val;
            }
            else if (key.Equals("doctor", StringComparison.OrdinalIgnoreCase))
            {
                doctor = val;
            }
            else if (key.Equals("diagnosis", StringComparison.OrdinalIgnoreCase))
            {
                diagnosis = val;
            }
        }

        var items = new List<PrescriptionScanItemInput>();
        if (!string.IsNullOrWhiteSpace(itemsParam))
        {
            foreach (string entry in itemsParam.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = entry.Split(':', StringSplitOptions.TrimEntries);
                if (!string.IsNullOrWhiteSpace(parts[0]))
                {
                    int qty = parts.Length > 1 && int.TryParse(parts[1], out int q) && q > 0 ? q : 1;
                    items.Add(new PrescriptionScanItemInput(parts[0], Quantity: qty));
                }
            }
        }

        if (items.Count == 0)
        {
            throw new ValidationDomainException(
                "Liên kết QR đơn thuốc không chứa danh sách thuốc trực tiếp (tham số ?drugs=TenThuoc:SoLuong).");
        }

        return new PrescriptionOcrExtraction(
            SourceMode: "QrCode",
            PrescribingDoctor: doctor,
            MedicalFacility: uri.Host,
            Diagnosis: diagnosis,
            Items: items.AsReadOnly(),
            RawText: payload);
    }
}
