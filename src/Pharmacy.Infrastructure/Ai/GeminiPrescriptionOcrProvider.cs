using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Pharmacy.Infrastructure.Config;
using Pharmacy.Sales.Contracts;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Exceptions;

namespace Pharmacy.Infrastructure.Ai;

/// <summary>
/// Trình trích xuất OCR đơn thuốc bằng Google Gemini Vision API (có chế độ Demo Fallback khi chưa cấu hình API key).
/// </summary>
public sealed class GeminiPrescriptionOcrProvider : IPrescriptionOcrProvider
{
    private const string ExtractionPrompt = """
        Bạn là trợ lý dược sĩ AI chuyên đọc đơn thuốc tiếng Việt. Hãy đọc CHÍNH XÁC từng thông tin có trên ảnh đơn thuốc này và trả về DUY NHẤT một đối tượng JSON hợp lệ (không markdown, không ```json) theo đúng cấu trúc:
        {
          "prescribingDoctor": "tên bác sĩ kê đơn hoặc null",
          "medicalFacility": "tên bệnh viện/phòng khám hoặc null",
          "diagnosis": "chẩn đoán bệnh hoặc null",
          "items": [
            {
              "drugName": "tên thuốc chính xác trên đơn (bỏ số thứ tự đầu dòng như 1., 2.)",
              "dosage": "hàm lượng/nồng độ ghi trên đơn (vd: 500mg, 1g, 250mg/5ml) hoặc null",
              "quantity": 1,
              "unit": "đơn vị tính của tổng số lượng trên đơn, chọn 1 trong: Viên, Vỉ, Hộp, Gói, Chai, Lọ, Tuýp, Ống",
              "usageInstructions": "liều dùng và cách dùng ghi trên đơn hoặc null",
              "activeIngredient": "hoạt chất ghi trên đơn (hoặc hoạt chất chính của biệt dược nếu biết chắc) hoặc null"
            }
          ]
        }
        Quy tắc bắt buộc:
        1. Chỉ đọc đúng các thuốc thực sự có trong ảnh, KHÔNG tự bịa thêm hoặc suy đoán thuốc không có trên đơn.
        2. "quantity" phải là TỔNG SỐ LƯỢNG được kê (ví dụ: "SL: 20 viên", "x 14", "Số lượng: 10", "2 hộp" -> quantity = 20, 14, 10, 2), KHÔNG nhầm với liều mỗi lần uống (ví dụ "Uống 1 viên/lần"). Nếu không thấy tổng số lượng thì để 1.
        3. Nếu ảnh mờ không đọc được thuốc nào hoặc không phải đơn thuốc, trả về "items": [].
        """;

    private static readonly Regex LeadingItemNumberRegex = new(
        @"^\s*(?:\d+[\.\)\:]|[-•*])\s*",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly HttpClient _httpClient;
    private readonly GeminiAiConfig _config;
    private readonly ISystemConfigProvider? _systemConfigProvider;

    public GeminiPrescriptionOcrProvider(
        HttpClient httpClient,
        PharmacyAppConfig appConfig,
        ISystemConfigProvider? systemConfigProvider = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(appConfig);

        _httpClient = httpClient;
        _config = appConfig.EffectiveGeminiAi;
        _systemConfigProvider = systemConfigProvider;
    }

    private GeminiAiConfig ResolveConfig()
    {
        if (_systemConfigProvider is null)
        {
            return _config;
        }

        SystemBusinessConfig current = _systemConfigProvider.Current;
        return new GeminiAiConfig(
            ApiKey: string.IsNullOrWhiteSpace(current.GeminiApiKey) ? _config.ApiKey : current.GeminiApiKey,
            Model: string.IsNullOrWhiteSpace(current.GeminiModel) ? _config.Model : current.GeminiModel,
            TimeoutSeconds: current.GeminiTimeoutSeconds > 0 ? current.GeminiTimeoutSeconds : _config.TimeoutSeconds,
            EnableDemoFallback: current.GeminiEnableDemoFallback);
    }

    public async Task<PrescriptionOcrExtraction> ExtractFromImageAsync(
        byte[] imageBytes,
        string mimeType,
        CancellationToken cancellationToken = default)
    {
        GeminiAiConfig cfg = ResolveConfig();
        if (string.IsNullOrWhiteSpace(cfg.ApiKey))
        {
            return HandleFallbackOrThrow("Chưa cấu hình GeminiAi:ApiKey trong cấu hình hệ thống.", cfg.EnableDemoFallback);
        }

        string endpoint =
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(cfg.Model)}:generateContent";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = ExtractionPrompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = mimeType,
                                data = Convert.ToBase64String(imageBytes)
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                responseMimeType = "application/json",
                responseSchema = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        prescribingDoctor = new { type = "STRING", nullable = true },
                        medicalFacility = new { type = "STRING", nullable = true },
                        diagnosis = new { type = "STRING", nullable = true },
                        items = new
                        {
                            type = "ARRAY",
                            items = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    drugName = new { type = "STRING" },
                                    dosage = new { type = "STRING", nullable = true },
                                    quantity = new { type = "INTEGER" },
                                    unit = new { type = "STRING" },
                                    usageInstructions = new { type = "STRING", nullable = true },
                                    activeIngredient = new { type = "STRING", nullable = true }
                                },
                                required = new[] { "drugName", "quantity", "unit" }
                            }
                        }
                    },
                    required = new[] { "items" }
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", cfg.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(cfg.TimeoutSeconds));

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, timeoutCts.Token);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BusinessRuleException(
                $"Hết thời gian chờ phản hồi từ Gemini AI ({cfg.TimeoutSeconds}s). Vui lòng thử lại hoặc dùng ảnh dung lượng nhỏ hơn.");
        }
        catch (HttpRequestException ex)
        {
            throw new BusinessRuleException($"Không thể kết nối tới Google AI Studio (Gemini API): {ex.Message}");
        }

        string responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw MapHttpError(response.StatusCode, responseJson);
        }

        return ParseGeminiResponse(responseJson);
    }

    private static BusinessRuleException MapHttpError(HttpStatusCode statusCode, string responseText)
    {
        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                new BusinessRuleException("Khóa API Google AI Studio (Gemini) không hợp lệ hoặc chưa được cấp quyền."),
            HttpStatusCode.TooManyRequests =>
                new BusinessRuleException("Gemini API gói miễn phí đang vượt giới hạn lượt gọi (429). Vui lòng đợi vài giây rồi thử lại."),
            _ =>
                new BusinessRuleException($"Gemini AI trả về lỗi HTTP {(int)statusCode}. Chi tiết: {(responseText.Length <= 180 ? responseText : responseText[..180] + "...")}")
        };
    }

    private PrescriptionOcrExtraction ParseGeminiResponse(string responseJson)
    {
        using var outerDoc = JsonDocument.Parse(responseJson);
        string? rawText = null;

        if (outerDoc.RootElement.TryGetProperty("candidates", out JsonElement candidates)
            && candidates.GetArrayLength() > 0)
        {
            JsonElement first = candidates[0];
            if (first.TryGetProperty("content", out JsonElement content)
                && content.TryGetProperty("parts", out JsonElement parts)
                && parts.GetArrayLength() > 0)
            {
                foreach (JsonElement part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("thought", out JsonElement thoughtEl)
                        && thoughtEl.ValueKind == JsonValueKind.True)
                    {
                        continue;
                    }

                    if (part.TryGetProperty("text", out JsonElement textEl))
                    {
                        string? candidateText = textEl.GetString();
                        if (!string.IsNullOrWhiteSpace(candidateText))
                        {
                            rawText = candidateText;
                            break;
                        }
                    }
                }
            }
        }

        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new BusinessRuleException("Gemini AI không trả về nội dung văn bản từ ảnh đơn thuốc này.");
        }

        string cleanedJson = StripCodeFences(rawText);
        JsonDocument innerDoc;
        try
        {
            innerDoc = JsonDocument.Parse(cleanedJson);
        }
        catch (JsonException ex)
        {
            throw new BusinessRuleException($"Phản hồi từ Gemini AI không đúng định dạng JSON: {ex.Message}");
        }

        using (innerDoc)
        {
            JsonElement root = innerDoc.RootElement;

            string? doctor = GetOptionalString(root, "prescribingDoctor");
            string? facility = GetOptionalString(root, "medicalFacility");
            string? diagnosis = GetOptionalString(root, "diagnosis");

            var items = new List<PrescriptionScanItemInput>();
            if (root.TryGetProperty("items", out JsonElement itemsArr) && itemsArr.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in itemsArr.EnumerateArray())
                {
                    string? rawDrugName = GetOptionalString(item, "drugName");
                    if (string.IsNullOrWhiteSpace(rawDrugName))
                    {
                        continue;
                    }

                    string drugName = LeadingItemNumberRegex.Replace(rawDrugName, string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(drugName))
                    {
                        continue;
                    }

                    int qty = 1;
                    if (item.TryGetProperty("quantity", out JsonElement qtyEl))
                    {
                        if (qtyEl.ValueKind == JsonValueKind.Number && qtyEl.TryGetInt32(out int parsedQty) && parsedQty > 0)
                        {
                            qty = parsedQty;
                        }
                        else if (qtyEl.ValueKind == JsonValueKind.String
                            && int.TryParse(qtyEl.GetString()?.Trim(), out int strQty)
                            && strQty > 0)
                        {
                            qty = strQty;
                        }
                    }

                    string? rawUnit = GetOptionalString(item, "unit");
                    string? usage = GetOptionalString(item, "usageInstructions");

                    items.Add(new PrescriptionScanItemInput(
                        DrugName: drugName,
                        Dosage: GetOptionalString(item, "dosage"),
                        Quantity: qty,
                        UsageInstructions: usage,
                        ActiveIngredient: GetOptionalString(item, "activeIngredient"),
                        Unit: NormalizeExtractedUnit(rawUnit, usage)));
                }
            }

            if (items.Count == 0)
            {
                throw new BusinessRuleException("AI không nhận diện được dòng thuốc nào trong ảnh. Vui lòng chụp rõ hơn hoặc nhập thủ công.");
            }

            return new PrescriptionOcrExtraction(
                SourceMode: "AiVision",
                PrescribingDoctor: doctor,
                MedicalFacility: facility,
                Diagnosis: diagnosis,
                Items: items.AsReadOnly(),
                RawText: cleanedJson,
                IsDemoFallback: false);
        }
    }

    private PrescriptionOcrExtraction HandleFallbackOrThrow(string reason, bool? enableDemoFallbackOverride = null)
    {
        bool allowFallback = enableDemoFallbackOverride ?? _config.EnableDemoFallback;
        if (!allowFallback)
        {
            throw new BusinessRuleException($"Quét đơn thuốc AI thất bại: {reason}");
        }

        return new PrescriptionOcrExtraction(
            SourceMode: "AiDemoFallback",
            PrescribingDoctor: "BS. Nguyễn Văn An (Demo)",
            MedicalFacility: "Bệnh viện Đa khoa (Demo OCR)",
            Diagnosis: "Viêm đường hô hấp trên / Hạ sốt",
            Items:
            [
                new PrescriptionScanItemInput("Paracetamol 500mg", "500mg", 20, "Uống 1 viên x 2 lần/ngày khi sốt", "Paracetamol", "Viên"),
                new PrescriptionScanItemInput("Amoxicillin 500mg", "500mg", 2, "Uống 1 viên x 3 lần/ngày sau ăn", "Amoxicillin", "Vỉ")
            ],
            RawText: reason,
            IsDemoFallback: true,
            WarningMessage: $"Đang chạy chế độ Demo Fallback ({reason}). Vui lòng kiểm tra lại danh sách thuốc trước khi thêm vào giỏ hàng.");
    }

    private static string StripCodeFences(string text)
    {
        string trimmed = text.Trim();
        if (trimmed.StartsWith("```"))
        {
            int firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0)
            {
                trimmed = trimmed[(firstNewline + 1)..];
            }

            if (trimmed.EndsWith("```"))
            {
                trimmed = trimmed[..^3];
            }
        }

        return trimmed.Trim();
    }

    private static string? NormalizeExtractedUnit(string? rawUnit, string? usage)
    {
        string? candidate = !string.IsNullOrWhiteSpace(rawUnit) ? rawUnit.Trim() : usage;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        string lower = candidate.ToLowerInvariant().Trim();
        if (lower is "v" or "viên" or "vien" || lower.Contains("viên", StringComparison.Ordinal)) return "Viên";
        if (lower is "vỉ" or "vi" || lower.Contains("vỉ", StringComparison.Ordinal)) return "Vỉ";
        if (lower is "h" or "hộp" or "hop" || lower.Contains("hộp", StringComparison.Ordinal)) return "Hộp";
        if (lower is "gói" or "goi" || lower.Contains("gói", StringComparison.Ordinal)) return "Gói";
        if (lower is "chai" || lower.Contains("chai", StringComparison.Ordinal)) return "Chai";
        if (lower is "lọ" or "lo" || lower.Contains("lọ", StringComparison.Ordinal)) return "Lọ";
        if (lower is "tuýp" or "tuyp" || lower.Contains("tuýp", StringComparison.Ordinal)) return "Tuýp";
        if (lower is "ống" or "ong" || lower.Contains("ống", StringComparison.Ordinal)) return "Ống";

        return string.IsNullOrWhiteSpace(rawUnit) ? null : rawUnit.Trim();
    }

    private static string? GetOptionalString(JsonElement el, string propName)
    {
        if (el.TryGetProperty(propName, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
        {
            string? val = prop.GetString()?.Trim();
            return string.IsNullOrEmpty(val) ? null : val;
        }

        return null;
    }
}
