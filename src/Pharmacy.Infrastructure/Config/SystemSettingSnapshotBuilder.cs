using Pharmacy.Shared.Contracts;

namespace Pharmacy.Infrastructure.Config;

internal static class SystemSettingSnapshotBuilder
{
    public static SystemSettingsSnapshotDto BuildSnapshot(
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        IReadOnlyList<SystemSettingRecord> dbRecords)
    {
        var recordByKey = dbRecords.ToDictionary(r => r.SettingKey, StringComparer.OrdinalIgnoreCase);

        var items = new List<SystemSettingItemDto>();
        AddPharmacyProfileAndBusinessItems(items, current, defaults, recordByKey);
        AddInventoryAndSalesItems(items, current, defaults, recordByKey);
        AddIntegrationItems(items, current, defaults, recordByKey);
        AddPrintAndSecurityItems(items, current, defaults, recordByKey);
        AddAuditAndBackupItems(items, current, defaults, recordByKey);

        SystemSettingRecord? latest = dbRecords
            .OrderByDescending(r => r.UpdatedAt)
            .FirstOrDefault();

        return new SystemSettingsSnapshotDto(
            Items: items,
            LastUpdatedByName: latest?.UpdatedByName,
            LastUpdatedAt: latest?.UpdatedAt);
    }

    private static void AddPharmacyProfileAndBusinessItems(
        List<SystemSettingItemDto> items,
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        items.AddRange([
            CreateTextItem(SystemSettingKeys.PharmacyName, "PHARMACY_PROFILE", "Tên nhà thuốc",
                "Tên chính thức của nhà thuốc hiển thị trên thanh bên, màn hình đăng nhập và chứng từ in.",
                current.PharmacyName, defaults.PharmacyName, recordByKey),
            CreateTextItem(SystemSettingKeys.PharmacyAddress, "PHARMACY_PROFILE", "Địa chỉ nhà thuốc",
                "Địa chỉ kinh doanh đầy đủ hiển thị trên hóa đơn bán lẻ và phiếu chứng từ.",
                current.PharmacyAddress, defaults.PharmacyAddress, recordByKey),
            CreateTextItem(SystemSettingKeys.PharmacyHotline, "PHARMACY_PROFILE", "Số điện thoại hotline",
                "Số điện thoại hỗ trợ khách hàng và tư vấn dược phẩm in trên hóa đơn.",
                current.PharmacyHotline, defaults.PharmacyHotline, recordByKey),
            CreateTextItem(SystemSettingKeys.PharmacyEmail, "PHARMACY_PROFILE", "Email liên hệ",
                "Địa chỉ email chính thức của nhà thuốc hiển thị trên chứng từ (nếu có).",
                current.PharmacyEmail, defaults.PharmacyEmail, recordByKey),
            CreateTextItem(SystemSettingKeys.PharmacyLogoUrl, "PHARMACY_PROFILE", "Logo nhà thuốc",
                "Hình ảnh logo hiển thị trên giao diện phần mềm và đầu trang hóa đơn.",
                current.PharmacyLogoUrl, defaults.PharmacyLogoUrl, recordByKey),
            CreateTextItem(SystemSettingKeys.PharmacyTaxCode, "PHARMACY_PROFILE", "Mã số thuế",
                "Mã số thuế doanh nghiệp / hộ kinh doanh in trên hóa đơn và chứng từ.",
                current.PharmacyTaxCode, defaults.PharmacyTaxCode, recordByKey),
            CreateTextItem(SystemSettingKeys.BusinessLicenseNumber, "PHARMACY_PROFILE", "Số giấy phép kinh doanh",
                "Số Giấy chứng nhận đăng ký kinh doanh / Đăng ký doanh nghiệp.",
                current.BusinessLicenseNumber, defaults.BusinessLicenseNumber, recordByKey),
            CreateTextItem(SystemSettingKeys.GppCertificateNumber, "PHARMACY_PROFILE", "Số chứng nhận đạt chuẩn GPP",
                "Số Giấy chứng nhận đạt chuẩn Thực hành tốt cơ sở bán lẻ thuốc (GPP).",
                current.GppCertificateNumber, defaults.GppCertificateNumber, recordByKey),
            CreateTextItem(SystemSettingKeys.ChiefPharmacistName, "PHARMACY_PROFILE", "Dược sĩ phụ trách chuyên môn",
                "Họ và tên Dược sĩ chịu trách nhiệm chuyên môn về dược của cơ sở.",
                current.ChiefPharmacistName, defaults.ChiefPharmacistName, recordByKey),
            CreateNumberItem(SystemSettingKeys.NearExpiryWarningDays, "BUSINESS", "Cảnh báo thuốc cận hạn (Báo vàng)", "ngày",
                "Số ngày trước khi hết hạn để hệ thống gắn cờ cảnh báo vàng trên Dashboard, danh sách lô, báo cáo và cảnh báo realtime.",
                current.NearExpiryWarningDays, defaults.NearExpiryWarningDays, 1, 365, recordByKey)
        ]);
    }

    private static void AddInventoryAndSalesItems(
        List<SystemSettingItemDto> items,
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        items.AddRange([
            CreateNumberItem(SystemSettingKeys.NearExpiryLockDays, "INVENTORY_RULES", "Khóa xuất bán thuốc cận hạn (Báo đỏ)", "ngày",
                "Số ngày trước khi hết hạn sẽ tự động báo đỏ và khóa không cho xuất bán tại quầy POS (nhập 0 để chỉ khóa khi đã hết hạn).",
                current.NearExpiryLockDays, defaults.NearExpiryLockDays, 0, 365, recordByKey),
            CreateBoolItem(SystemSettingKeys.AllowAdminOverrideNearExpiryLock, "INVENTORY_RULES", "Cho phép Admin mở khóa xuất lô cận hạn",
                "Khi bật, tài khoản Admin có thể xác nhận mở khóa xuất bán đối với lô đang bị chặn bởi ngưỡng khóa cận hạn.",
                current.AllowAdminOverrideNearExpiryLock, defaults.AllowAdminOverrideNearExpiryLock, recordByKey),
            CreateNumberItem(SystemSettingKeys.DefaultMinStockThreshold, "INVENTORY_RULES", "Định mức tồn kho tối thiểu mặc định", "đơn vị",
                "Ngưỡng tồn kho tối thiểu mặc định toàn hệ thống để cảnh báo thiếu hàng và gợi ý nhập hàng.",
                current.DefaultMinStockThreshold, defaults.DefaultMinStockThreshold, 0, 100_000, recordByKey),
            CreateNumberItem(SystemSettingKeys.DefaultMaxStockThreshold, "INVENTORY_RULES", "Định mức tồn kho tối đa mặc định", "đơn vị",
                "Ngưỡng tồn kho tối đa mặc định toàn hệ thống để cảnh báo tồn dư cao tránh đọng vốn.",
                current.DefaultMaxStockThreshold, defaults.DefaultMaxStockThreshold, 1, 1_000_000, recordByKey),
            CreateSelectItem(SystemSettingKeys.DefaultStockOutStrategy, "INVENTORY_RULES", "Quy tắc xuất kho mặc định",
                "FEFO: ưu tiên xuất lô có hạn sử dụng gần nhất. FIFO: ưu tiên xuất lô nhập kho trước.",
                current.DefaultStockOutStrategy, defaults.DefaultStockOutStrategy, SystemSettingValidator.StockOutStrategyOptions, recordByKey),
            CreateTextItem(SystemSettingKeys.StandardUnits, "INVENTORY_RULES", "Danh mục đơn vị tính chuẩn",
                "Danh sách đơn vị tính chuẩn phân cách bởi dấu phẩy (VD: Hộp,Vỉ,Viên,Chai,Tuýp) dùng khi khai báo thuốc và quy đổi.",
                current.StandardUnits, defaults.StandardUnits, recordByKey),
            CreateSelectItem(SystemSettingKeys.DoseRoundingMode, "INVENTORY_RULES", "Quy tắc làm tròn khi bán lẻ theo liều",
                "ROUND_UP: làm tròn lên số nguyên gần nhất. ROUND_NEAREST: làm tròn chuẩn. NONE: không tự làm tròn.",
                current.DoseRoundingMode, defaults.DoseRoundingMode, SystemSettingValidator.DoseRoundingModeOptions, recordByKey),
            CreateNumberItem(SystemSettingKeys.PrescriptionValidityDays, "BUSINESS", "Hiệu lực đơn thuốc", "ngày",
                "Số ngày tối đa đơn thuốc còn giá trị sử dụng kể từ ngày bác sĩ kê đơn.",
                current.PrescriptionValidityDays, defaults.PrescriptionValidityDays, 1, 90, recordByKey),
            CreateNumberItem(SystemSettingKeys.InvoiceCancelWindowHours, "BUSINESS", "Thời hạn hủy chứng từ đã hoàn tất", "giờ",
                "Khoảng thời gian tối đa kể từ lúc lập chứng từ (Hóa đơn, Phiếu đổi trả, Phiếu chi NCC) mà Admin được phép hủy (BR09/BR13/BR15).",
                current.InvoiceCancelWindowHours, defaults.InvoiceCancelWindowHours, 1, 720, recordByKey),
            CreateNumberItem(SystemSettingKeys.RxProfitMarginPercent, "SALES_PRICING_TAX", "Lợi nhuận biên mặc định — Thuốc kê đơn (Rx)", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thuốc kê đơn.",
                current.RxProfitMarginPercent, defaults.RxProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(SystemSettingKeys.OtcProfitMarginPercent, "SALES_PRICING_TAX", "Lợi nhuận biên mặc định — Thuốc không kê đơn (OTC)", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thuốc không kê đơn.",
                current.OtcProfitMarginPercent, defaults.OtcProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(SystemSettingKeys.SupplementProfitMarginPercent, "SALES_PRICING_TAX", "Lợi nhuận biên mặc định — Thực phẩm chức năng", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Thực phẩm chức năng.",
                current.SupplementProfitMarginPercent, defaults.SupplementProfitMarginPercent, 0, 200, recordByKey),
            CreateNumberItem(SystemSettingKeys.CosmeticProfitMarginPercent, "SALES_PRICING_TAX", "Lợi nhuận biên mặc định — Mỹ phẩm", "%",
                "Tỷ lệ lợi nhuận biên (%) mặc định gợi ý khi định giá bán lẻ cho nhóm Mỹ phẩm & chăm sóc cá nhân.",
                current.CosmeticProfitMarginPercent, defaults.CosmeticProfitMarginPercent, 0, 200, recordByKey),
            CreateBoolItem(SystemSettingKeys.AllowStaffManualDiscount, "SALES_PRICING_TAX", "Cho phép nhân viên tự giảm giá tại quầy (POS)",
                "Khi tắt, nhân viên bán hàng bị khóa quyền tự nhập chiết khấu tay tại quầy và chỉ được áp dụng chương trình khuyến mãi hệ thống.",
                current.AllowStaffManualDiscount, defaults.AllowStaffManualDiscount, recordByKey),
            CreateNumberItem(SystemSettingKeys.DrugVatRatePercent, "SALES_PRICING_TAX", "Thuế suất VAT mặc định — Thuốc", "%",
                "Mức thuế GTGT (VAT) mặc định áp dụng cho các mặt hàng thuốc (thường là 5%).",
                current.DrugVatRatePercent, defaults.DrugVatRatePercent, 0, 30, recordByKey),
            CreateNumberItem(SystemSettingKeys.MedicalSupplyCosmeticVatRatePercent, "SALES_PRICING_TAX", "Thuế suất VAT mặc định — Vật tư y tế / Mỹ phẩm", "%",
                "Mức thuế GTGT (VAT) mặc định áp dụng cho vật tư y tế, mỹ phẩm và thực phẩm chức năng (8% hoặc 10%).",
                current.MedicalSupplyCosmeticVatRatePercent, defaults.MedicalSupplyCosmeticVatRatePercent, 0, 30, recordByKey),
            CreateNumberItem(SystemSettingKeys.ReturnWindowDays, "SALES_PRICING_TAX", "Thời hạn đổi / trả thuốc tối đa", "ngày",
                "Số ngày tối đa khách hàng được phép đổi hoặc trả thuốc kể từ ngày mua trên hóa đơn gốc (BR15).",
                current.ReturnWindowDays, defaults.ReturnWindowDays, 1, 90, recordByKey),
            CreateBoolItem(SystemSettingKeys.RequireOriginalInvoiceForReturn, "SALES_PRICING_TAX", "Bắt buộc kèm hóa đơn gốc khi đổi trả",
                "Yêu cầu khách hàng xuất trình và đối chiếu mã hóa đơn gốc hợp lệ trước khi lập phiếu đổi/trả thuốc.",
                current.RequireOriginalInvoiceForReturn, defaults.RequireOriginalInvoiceForReturn, recordByKey),
            CreateNumberItem(SystemSettingKeys.LoyaltyEarnAmountPerPoint, "SALES_PRICING_TAX", "Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)", "VNĐ",
                "Số tiền thanh toán cần thiết để khách hàng thân thiết tích lũy được 1 điểm (ví dụ: 10.000đ = 1 điểm).",
                current.LoyaltyEarnAmountPerPoint, defaults.LoyaltyEarnAmountPerPoint, 1_000, 1_000_000, recordByKey),
            CreateNumberItem(SystemSettingKeys.LoyaltyPointRedemptionValue, "SALES_PRICING_TAX", "Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)", "VNĐ",
                "Số tiền được trừ trực tiếp vào hóa đơn cho mỗi 1 điểm khách hàng sử dụng (ví dụ: 1 điểm = 1.000đ).",
                current.LoyaltyPointRedemptionValue, defaults.LoyaltyPointRedemptionValue, 100, 100_000, recordByKey),
            CreateNumberItem(SystemSettingKeys.MaxLoyaltyRedeemPercent, "SALES_PRICING_TAX", "Hạn mức dùng điểm trừ trực tiếp vào hóa đơn", "%",
                "Tỷ lệ phần trăm tối đa trên tổng giá trị hóa đơn được phép thanh toán bằng điểm tích lũy.",
                current.MaxLoyaltyRedeemPercent, defaults.MaxLoyaltyRedeemPercent, 0, 100, recordByKey)
        ]);
    }

    private static void AddIntegrationItems(
        List<SystemSettingItemDto> items,
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        items.AddRange([
            CreateNumberItem(SystemSettingKeys.BulkOrderMinimumSubtotal, "LOYALTY_DISCOUNT", "Đơn tối thiểu hưởng ưu đãi đơn lớn", "VNĐ",
                "Giá trị tạm tính tối thiểu của hóa đơn để tự động đủ điều kiện áp dụng chiến lược giảm giá đơn hàng lớn.",
                current.BulkOrderMinimumSubtotal, defaults.BulkOrderMinimumSubtotal, 100_000, 100_000_000, recordByKey),
            CreateNumberItem(SystemSettingKeys.BulkOrderDiscountPercent, "LOYALTY_DISCOUNT", "Tỷ lệ giảm giá đơn hàng lớn", "%",
                "Phần trăm chiết khấu áp dụng cho chiến lược giảm giá đơn hàng lớn (BULK_ORDER).",
                current.BulkOrderDiscountPercent, defaults.BulkOrderDiscountPercent, 1, 50, recordByKey),
            CreateNumberItem(SystemSettingKeys.BulkOrderMaxDiscountCap, "LOYALTY_DISCOUNT", "Mức giảm tối đa đơn hàng lớn", "VNĐ",
                "Số tiền giảm giá trần tối đa cho mỗi hóa đơn áp dụng chiến lược đơn hàng lớn.",
                current.BulkOrderMaxDiscountCap, defaults.BulkOrderMaxDiscountCap, 10_000, 10_000_000, recordByKey),
            CreateSecretItem(SystemSettingKeys.GeminiApiKey, "GEMINI_AI", "Google Gemini API Key",
                "Khóa xác thực Google AI Studio cho tính năng nhận diện đơn thuốc bằng hình ảnh (OCR). Để trống nếu giữ nguyên khóa hiện tại.",
                current.GeminiApiKey, defaults.GeminiApiKey, recordByKey),
            CreateSelectItem(SystemSettingKeys.GeminiModel, "GEMINI_AI", "Model Gemini Vision",
                "Phiên bản mô hình Gemini được gọi khi quét ảnh đơn thuốc tại quầy POS.",
                current.GeminiModel, defaults.GeminiModel, SystemSettingValidator.GeminiModelOptions, recordByKey),
            CreateNumberItem(SystemSettingKeys.GeminiTimeoutSeconds, "GEMINI_AI", "Thời gian chờ Gemini AI", "giây",
                "Thời gian tối đa chờ phản hồi từ Google Gemini API trước khi ngắt kết nối.",
                current.GeminiTimeoutSeconds, defaults.GeminiTimeoutSeconds, 5, 120, recordByKey),
            CreateBoolItem(SystemSettingKeys.GeminiEnableDemoFallback, "GEMINI_AI", "Chế độ Demo Fallback khi chưa có API Key",
                "Khi bật, hệ thống trả về dữ liệu mẫu minh họa nếu chưa cấu hình Gemini API Key hoặc gọi API lỗi mạng.",
                current.GeminiEnableDemoFallback, defaults.GeminiEnableDemoFallback, recordByKey),
            CreateNumberItem(SystemSettingKeys.CommandTimeoutSeconds, "SYSTEM", "Thời gian chờ truy vấn SQL", "giây",
                "Giới hạn thời gian thực thi mỗi câu lệnh SQL Server trước khi báo lỗi timeout.",
                current.CommandTimeoutSeconds, defaults.CommandTimeoutSeconds, 5, 300, recordByKey),
            CreateTextItem(SystemSettingKeys.LogDirectory, "SYSTEM", "Thư mục lưu nhật ký hệ thống",
                "Đường dẫn thư mục (tương đối hoặc tuyệt đối) dùng để ghi tệp nhật ký vận hành của máy chủ.",
                current.LogDirectory, defaults.LogDirectory, recordByKey),
            CreateTextItem(SystemSettingKeys.SmtpHost, "EMAIL_SMTP", "Máy chủ SMTP (gửi Email thật)",
                "Địa chỉ SMTP Server dùng để gửi OTP thật về Email (Gmail: smtp.gmail.com).",
                current.SmtpHost, defaults.SmtpHost, recordByKey),
            CreateNumberItem(SystemSettingKeys.SmtpPort, "EMAIL_SMTP", "Cổng kết nối SMTP", "port",
                "Cổng SMTP (587 cho STARTTLS / Gmail, 465 cho SSL, 25 cho SMTP nội bộ).",
                current.SmtpPort, defaults.SmtpPort, 1, 65535, recordByKey),
            CreateTextItem(SystemSettingKeys.SmtpUser, "EMAIL_SMTP", "Tài khoản Email SMTP",
                "Địa chỉ Gmail / tài khoản SMTP dùng để đăng nhập gửi thư (VD: nhathuoc@gmail.com).",
                current.SmtpUser, defaults.SmtpUser, recordByKey),
            CreateSecretItem(SystemSettingKeys.SmtpPassword, "EMAIL_SMTP", "Mật khẩu ứng dụng SMTP (App Password)",
                "Mật khẩu ứng dụng 16 ký tự (Google App Password) để gửi email thật. Để trống nếu giữ nguyên mật khẩu hiện tại.",
                current.SmtpPassword, defaults.SmtpPassword, recordByKey),
            CreateTextItem(SystemSettingKeys.FromEmail, "EMAIL_SMTP", "Email hiển thị người gửi (From)",
                "Địa chỉ email hiển thị ở mục Người gửi (để trống sẽ tự dùng Tài khoản Email SMTP).",
                current.FromEmail, defaults.FromEmail, recordByKey),
            CreateBoolItem(SystemSettingKeys.SmtpUseSsl, "EMAIL_SMTP", "Bật bảo mật SSL/TLS cho SMTP",
                "Khuyến nghị bật (true) khi gửi qua Gmail (smtp.gmail.com:587).",
                current.SmtpUseSsl, defaults.SmtpUseSsl, recordByKey),
            CreateBoolItem(SystemSettingKeys.OtpEnableDemoFallback, "EMAIL_SMTP", "Cho phép Demo Fallback khi chưa cấu hình Email (SMS luôn Demo)",
                "Kênh SĐT (SMS) luôn chạy chế độ Demo. Khi bật tùy chọn này, kênh Email cũng sẽ trả về OTP Demo nếu chưa điền SMTP.",
                current.OtpEnableDemoFallback, defaults.OtpEnableDemoFallback, recordByKey)
        ]);
    }

    private static void AddPrintAndSecurityItems(
        List<SystemSettingItemDto> items,
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        items.AddRange([
            CreateSelectItem(SystemSettingKeys.ReceiptPaperSize, "PRINT_PERIPHERALS", "Khổ giấy in hóa đơn / phiếu (Bill)",
                "Chọn khổ giấy mặc định khi in hóa đơn bán lẻ tại quầy POS: K80 (80mm), K58 (58mm) hoặc A5 (148×210mm).",
                current.ReceiptPaperSize, defaults.ReceiptPaperSize, SystemSettingValidator.ReceiptPaperSizeOptions, recordByKey),
            CreateTextItem(SystemSettingKeys.ReceiptGreetingMessage, "PRINT_PERIPHERALS", "Lời chào cuối hóa đơn / phiếu",
                "Thông điệp cảm ơn hiển thị ở chân trang hóa đơn bán lẻ (có thể để trống nếu không cần in).",
                current.ReceiptGreetingMessage, defaults.ReceiptGreetingMessage, recordByKey),
            CreateTextItem(SystemSettingKeys.ReceiptUsageNote, "PRINT_PERIPHERALS", "Lưu ý hướng dẫn sử dụng thuốc trên phiếu",
                "Khuyến cáo chuyên môn / hướng dẫn dùng thuốc an toàn in trên hóa đơn cho bệnh nhân.",
                current.ReceiptUsageNote, defaults.ReceiptUsageNote, recordByKey),
            CreateBoolItem(SystemSettingKeys.ShowPaymentQrOnReceipt, "PRINT_PERIPHERALS", "Hiển thị mã QR thanh toán trên hóa đơn",
                "Khi bật, phiếu in hóa đơn sẽ tự động kèm mã QR VietQR (Napas 247) để khách quét chuyển khoản hoặc đối chiếu.",
                current.ShowPaymentQrOnReceipt, defaults.ShowPaymentQrOnReceipt, recordByKey),
            CreateSelectItem(SystemSettingKeys.BarcodeLabelSize, "PRINT_PERIPHERALS", "Kích thước tem nhãn mã vạch (Vỉ / Hộp thuốc)",
                "Kích thước chuẩn (mm) của tem nhãn mã vạch dán lên vỉ thuốc hoặc hộp thuốc khi in từ máy in tem.",
                current.BarcodeLabelSize, defaults.BarcodeLabelSize, SystemSettingValidator.BarcodeLabelSizeOptions, recordByKey),
            CreateBoolItem(SystemSettingKeys.BarcodeShowDrugName, "PRINT_PERIPHERALS", "In Tên thuốc trên tem mã vạch",
                "Hiển thị tên thuốc thương mại / hoạt chất trên tem nhãn mã vạch.",
                current.BarcodeShowDrugName, defaults.BarcodeShowDrugName, recordByKey),
            CreateBoolItem(SystemSettingKeys.BarcodeShowCode, "PRINT_PERIPHERALS", "In Mã vạch (Barcode) trên tem nhãn",
                "Hiển thị vạch mã hóa EAN-13 / Code-128 và dãy số mã vạch trên tem.",
                current.BarcodeShowCode, defaults.BarcodeShowCode, recordByKey),
            CreateBoolItem(SystemSettingKeys.BarcodeShowPrice, "PRINT_PERIPHERALS", "In Giá bán niêm yết trên tem nhãn",
                "Hiển thị giá bán lẻ (VNĐ) trực tiếp trên tem dán vỉ/hộp thuốc.",
                current.BarcodeShowPrice, defaults.BarcodeShowPrice, recordByKey),
            CreateBoolItem(SystemSettingKeys.BarcodeShowExpiryDate, "PRINT_PERIPHERALS", "In Hạn sử dụng (HSD) trên tem nhãn",
                "Hiển thị ngày hết hạn của lô thuốc trên tem nhãn để hỗ trợ kiểm soát FEFO.",
                current.BarcodeShowExpiryDate, defaults.BarcodeShowExpiryDate, recordByKey),
            CreateTextItem(SystemSettingKeys.ReceiptPrinterPort, "PRINT_PERIPHERALS", "Cổng kết nối Máy in hóa đơn",
                "Cổng giao tiếp của máy in bill nhiệt (VD: USB001, COM1, LAN:192.168.1.100:9100 hoặc BROWSER_PRINT).",
                current.ReceiptPrinterPort, defaults.ReceiptPrinterPort, recordByKey),
            CreateTextItem(SystemSettingKeys.BarcodePrinterPort, "PRINT_PERIPHERALS", "Cổng kết nối Máy in tem mã vạch",
                "Cổng giao tiếp của máy in tem nhãn nhiệt / truyền nhiệt (VD: USB002, COM2, LAN:192.168.1.101:9100).",
                current.BarcodePrinterPort, defaults.BarcodePrinterPort, recordByKey),
            CreateTextItem(SystemSettingKeys.BarcodeScannerPort, "PRINT_PERIPHERALS", "Cổng kết nối Máy quét mã vạch (Scanner)",
                "Chế độ hoặc cổng nhận dữ liệu từ súng quét mã vạch (VD: HID_KEYBOARD, USB_CDC, COM3).",
                current.BarcodeScannerPort, defaults.BarcodeScannerPort, recordByKey),
            CreateTextItem(SystemSettingKeys.CashDrawerPort, "PRINT_PERIPHERALS", "Cổng kết nối Ngăn kéo đựng tiền",
                "Cổng kích mở két tiền tự động khi thanh toán tiền mặt (VD: RJ11_PRINTER, COM5, USB_TRIGGER hoặc NONE).",
                current.CashDrawerPort, defaults.CashDrawerPort, recordByKey),
            CreateNumberItem(SystemSettingKeys.MaxFailedLoginAttempts, "SECURITY_ACCESS", "Số lần nhập sai mật khẩu tối đa", "lần",
                "Số lần nhập sai mật khẩu liên tiếp trước khi hệ thống tự động khóa tài khoản để chống dò mật khẩu.",
                current.MaxFailedLoginAttempts, defaults.MaxFailedLoginAttempts, 1, 20, recordByKey),
            CreateNumberItem(SystemSettingKeys.AccountLockoutDurationMinutes, "SECURITY_ACCESS", "Thời gian khóa tài khoản tự động", "phút",
                "Số phút khóa tài khoản sau khi vượt quá số lần nhập sai (nhập 0 để khóa cứng chờ Admin mở khóa thủ công).",
                current.AccountLockoutDurationMinutes, defaults.AccountLockoutDurationMinutes, 0, 1440, recordByKey),
            CreateNumberItem(SystemSettingKeys.PasswordMinLength, "SECURITY_ACCESS", "Độ dài mật khẩu tối thiểu", "ký tự",
                "Số ký tự tối thiểu bắt buộc khi tạo mới, đổi hoặc đặt lại mật khẩu tài khoản.",
                current.PasswordMinLength, defaults.PasswordMinLength, 6, 32, recordByKey),
            CreateBoolItem(SystemSettingKeys.PasswordRequireUppercase, "SECURITY_ACCESS", "Bắt buộc mật khẩu có chữ hoa (A-Z)",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự chữ cái viết hoa.",
                current.PasswordRequireUppercase, defaults.PasswordRequireUppercase, recordByKey),
            CreateBoolItem(SystemSettingKeys.PasswordRequireDigit, "SECURITY_ACCESS", "Bắt buộc mật khẩu có chữ số (0-9)",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự chữ số.",
                current.PasswordRequireDigit, defaults.PasswordRequireDigit, recordByKey),
            CreateBoolItem(SystemSettingKeys.PasswordRequireSpecialChar, "SECURITY_ACCESS", "Bắt buộc mật khẩu có ký tự đặc biệt",
                "Yêu cầu mật khẩu phải chứa ít nhất 1 ký tự đặc biệt (VD: !@#$%^&*).",
                current.PasswordRequireSpecialChar, defaults.PasswordRequireSpecialChar, recordByKey),
            CreateNumberItem(SystemSettingKeys.PasswordExpirationDays, "SECURITY_ACCESS", "Chu kỳ hết hạn mật khẩu", "ngày",
                "Số ngày tối đa trước khi người dùng bắt buộc phải đổi mật khẩu định kỳ (nhập 0 để không hết hạn).",
                current.PasswordExpirationDays, defaults.PasswordExpirationDays, 0, 365, recordByKey),
            CreateNumberItem(SystemSettingKeys.PasswordHistoryCount, "SECURITY_ACCESS", "Số mật khẩu cũ không được trùng lặp", "mật khẩu",
                "Không cho phép đặt lại mật khẩu trùng với N mật khẩu gần nhất đã sử dụng (nhập 0 để tắt).",
                current.PasswordHistoryCount, defaults.PasswordHistoryCount, 0, 20, recordByKey),
            CreateBoolItem(SystemSettingKeys.RestrictCashierByIpOrDevice, "SECURITY_ACCESS", "Giới hạn đăng nhập quầy thu ngân theo IP / Thiết bị",
                "Khi bật, tài khoản Dược sĩ/Thu ngân và Thủ kho chỉ được đăng nhập trên máy tính có IP tĩnh hoặc mã thiết bị (X-Device-Id) thuộc danh sách cho phép.",
                current.RestrictCashierByIpOrDevice, defaults.RestrictCashierByIpOrDevice, recordByKey),
            CreateTextItem(SystemSettingKeys.AllowedCounterIpsOrDevices, "SECURITY_ACCESS", "Danh sách IP tĩnh / Mã thiết bị quầy được phép",
                "Các địa chỉ IP hoặc mã định danh máy tính tại quầy nhà thuốc, phân cách bởi dấu phẩy (VD: 127.0.0.1,192.168.1.10,COUNTER-POS-01).",
                current.AllowedCounterIpsOrDevices, defaults.AllowedCounterIpsOrDevices, recordByKey),
            CreateBoolItem(SystemSettingKeys.RequireAdmin2FaLogin, "SECURITY_ACCESS", "Bắt buộc xác thực 2FA / OTP khi Admin đăng nhập",
                "Khi bật, tài khoản Quản trị viên (Admin) phải nhập mã OTP xác thực 2 lớp sau khi kiểm tra mật khẩu.",
                current.RequireAdmin2FaLogin, defaults.RequireAdmin2FaLogin, recordByKey),
            CreateBoolItem(SystemSettingKeys.RequireOtpForHighRiskActions, "SECURITY_ACCESS", "Yêu cầu OTP cho thao tác rủi ro cao",
                "Bắt buộc xác thực mã OTP khi xóa dữ liệu nhạy cảm, xuất toàn bộ danh sách khách hàng hoặc thay đổi cấu hình bảo mật.",
                current.RequireOtpForHighRiskActions, defaults.RequireOtpForHighRiskActions, recordByKey),
            CreateSelectItem(SystemSettingKeys.TwoFactorDeliveryChannel, "SECURITY_ACCESS", "Kênh gửi mã xác thực 2FA / OTP mặc định",
                "Chọn kênh nhận mã OTP 2 lớp: EMAIL (gửi qua SMTP), SMS (tin nhắn điện thoại) hoặc APP (Authenticator).",
                current.TwoFactorDeliveryChannel, defaults.TwoFactorDeliveryChannel, SystemSettingValidator.TwoFactorDeliveryChannelOptions, recordByKey)
        ]);
    }

    private static void AddAuditAndBackupItems(
        List<SystemSettingItemDto> items,
        SystemBusinessConfig current,
        SystemBusinessConfig defaults,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        items.AddRange([
            CreateNumberItem(SystemSettingKeys.AuditLogRetentionDays, "AUDIT_LOG", "Thời gian lưu trữ nhật ký hệ thống (Log Retention)", "ngày",
                "Số ngày lưu giữ lịch sử thao tác (đăng nhập, sửa giá thuốc, hủy hóa đơn...) trước khi tự động dọn dẹp để tối ưu cơ sở dữ liệu.",
                current.AuditLogRetentionDays, defaults.AuditLogRetentionDays, 7, 3650, recordByKey),
            CreateBoolItem(SystemSettingKeys.EnableAnomalyAlerts, "AUDIT_LOG", "Bật cảnh báo bất thường tức thì cho chủ nhà thuốc",
                "Tự động gửi thông báo ngay lập tức khi phát hiện đăng nhập từ thiết bị lạ, hủy hóa đơn giá trị lớn hoặc xuất kho ngoài giờ.",
                current.EnableAnomalyAlerts, defaults.EnableAnomalyAlerts, recordByKey),
            CreateSelectItem(SystemSettingKeys.AnomalyAlertChannel, "AUDIT_LOG", "Kênh gửi cảnh báo bất thường",
                "Kênh nhận thông báo bảo mật & vận hành bất thường cho chủ nhà thuốc (EMAIL, TELEGRAM hoặc ZALO).",
                current.AnomalyAlertChannel, defaults.AnomalyAlertChannel, SystemSettingValidator.AnomalyAlertChannelOptions, recordByKey),
            CreateTextItem(SystemSettingKeys.AnomalyAlertRecipient, "AUDIT_LOG", "Địa chỉ / ID nhận cảnh báo bất thường",
                "Email chủ nhà thuốc, Telegram Chat ID hoặc SĐT/Zalo OA nhận thông báo cảnh báo tức thì.",
                current.AnomalyAlertRecipient, defaults.AnomalyAlertRecipient, recordByKey),
            CreateNumberItem(SystemSettingKeys.AnomalyAlertHighValueCancelThreshold, "AUDIT_LOG", "Ngưỡng hủy hóa đơn giá trị lớn kích hoạt cảnh báo", "VNĐ",
                "Khi có thao tác hủy hóa đơn có tổng tiền từ mức này trở lên, hệ thống sẽ phát cảnh báo bất thường ngay lập tức.",
                current.AnomalyAlertHighValueCancelThreshold, defaults.AnomalyAlertHighValueCancelThreshold, 100_000, 500_000_000, recordByKey),
            CreateTextItem(SystemSettingKeys.WorkingHoursStart, "AUDIT_LOG", "Giờ bắt đầu ca làm việc chuẩn (HH:mm)",
                "Mốc giờ mở cửa nhà thuốc (VD: 07:00). Thao tác xuất kho trước giờ này sẽ bị gắn cờ cảnh báo ngoài giờ.",
                current.WorkingHoursStart, defaults.WorkingHoursStart, recordByKey),
            CreateTextItem(SystemSettingKeys.WorkingHoursEnd, "AUDIT_LOG", "Giờ kết thúc ca làm việc chuẩn (HH:mm)",
                "Mốc giờ đóng cửa nhà thuốc (VD: 22:00). Thao tác xuất kho sau giờ này sẽ bị gắn cờ cảnh báo ngoài giờ.",
                current.WorkingHoursEnd, defaults.WorkingHoursEnd, recordByKey),
            CreateNumberItem(SystemSettingKeys.BackupDailyRetentionCount, "BACKUP_RESTORE", "Số bản sao lưu theo ngày giữ lại tối đa", "bản",
                "Chính sách xoay vòng (Backup Retention): tự động xóa các bản sao lưu ngày quá cũ vượt quá số lượng này.",
                current.BackupDailyRetentionCount, defaults.BackupDailyRetentionCount, 1, 90, recordByKey),
            CreateNumberItem(SystemSettingKeys.BackupWeeklyRetentionCount, "BACKUP_RESTORE", "Số bản sao lưu theo tuần giữ lại tối đa", "bản",
                "Số bản sao lưu tổng hợp theo tuần được giữ lại để dự phòng dài hạn (nhập 0 nếu chỉ xoay vòng theo ngày).",
                current.BackupWeeklyRetentionCount, defaults.BackupWeeklyRetentionCount, 0, 52, recordByKey),
            CreateBoolItem(SystemSettingKeys.BackupEncryptionEnabled, "BACKUP_RESTORE", "Bật mã hóa mật khẩu file sao lưu (AES-256)",
                "Mã hóa tệp tin backup để bảo vệ dữ liệu bệnh nhân và doanh thu nếu tệp bị lộ ra ngoài.",
                current.BackupEncryptionEnabled, defaults.BackupEncryptionEnabled, recordByKey),
            CreateSecretItem(SystemSettingKeys.BackupEncryptionPassword, "BACKUP_RESTORE", "Mật khẩu bảo vệ / mã hóa tệp sao lưu",
                "Mật khẩu dùng để mã hóa khi tạo bản sao lưu và giải mã khi phục hồi. Để trống nếu giữ nguyên mật khẩu hiện tại.",
                current.BackupEncryptionPassword, defaults.BackupEncryptionPassword, recordByKey),
            CreateBoolItem(SystemSettingKeys.RestoreRequireSuperAdmin, "BACKUP_RESTORE", "Chỉ cho phép Super Admin chạy Phục hồi (Restore)",
                "Ràng buộc chỉ tài khoản Quản trị cấp cao nhất (Super Admin) mới được phép thực hiện thao tác Restore ghi đè toàn bộ dữ liệu.",
                current.RestoreRequireSuperAdmin, defaults.RestoreRequireSuperAdmin, recordByKey),
            CreateBoolItem(SystemSettingKeys.RestoreRequirePasswordReauth, "BACKUP_RESTORE", "Bắt buộc xác thực lại mật khẩu khi Phục hồi (Restore)",
                "Yêu cầu nhập lại mật khẩu đăng nhập hiện tại để xác nhận trước khi thực thi Restore ghi đè dữ liệu.",
                current.RestoreRequirePasswordReauth, defaults.RestoreRequirePasswordReauth, recordByKey),
            CreateBoolItem(SystemSettingKeys.GoogleDriveAutoUpload, "BACKUP_RESTORE", "Tự động tải bản sao lưu lên Google Drive",
                "Ngay sau khi tạo bản sao lưu mới, tự động đồng bộ tệp lên thư mục đã kết nối trên Google Drive.",
                current.GoogleDriveAutoUpload, defaults.GoogleDriveAutoUpload, recordByKey),
            CreateTextItem(SystemSettingKeys.GoogleDriveFolderName, "BACKUP_RESTORE", "Tên thư mục lưu trữ trên Google Drive",
                "Tên thư mục dùng để chứa các bản sao lưu trên Google Drive (mặc định: PharmCare_Backups).",
                current.GoogleDriveFolderName, defaults.GoogleDriveFolderName, recordByKey)
        ]);
    }

    private static SystemSettingItemDto CreateNumberItem(
        string key, string category, string label, string unit, string description,
        int value, int defaultValue, int minValue, int maxValue,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(key, category, "number", label, unit, description,
            value.ToString(), defaultValue.ToString(), minValue, maxValue, null, false,
            rec?.UpdatedByName, rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateTextItem(
        string key, string category, string label, string description,
        string value, string defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(key, category, "text", label, string.Empty, description,
            value, defaultValue, null, null, null, false, rec?.UpdatedByName, rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateSecretItem(
        string key, string category, string label, string description,
        string value, string defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        bool hasSecret = !string.IsNullOrWhiteSpace(value);
        string masked = hasSecret
            ? (value.Length <= 8 ? "••••••••" : $"{value[..4]}••••{value[^4..]}")
            : string.Empty;

        return new SystemSettingItemDto(key, category, "secret", label, string.Empty, description,
            masked, string.IsNullOrWhiteSpace(defaultValue) ? "(Trống)" : "Đã cấu hình",
            null, null, null, hasSecret, rec?.UpdatedByName, rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateSelectItem(
        string key, string category, string label, string description,
        string value, string defaultValue, IReadOnlyList<string> options,
        Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(key, category, "select", label, string.Empty, description,
            value, defaultValue, null, null, options, false, rec?.UpdatedByName, rec?.UpdatedAt);
    }

    private static SystemSettingItemDto CreateBoolItem(
        string key, string category, string label, string description,
        bool value, bool defaultValue, Dictionary<string, SystemSettingRecord> recordByKey)
    {
        recordByKey.TryGetValue(key, out SystemSettingRecord? rec);
        return new SystemSettingItemDto(key, category, "boolean", label, string.Empty, description,
            value ? "true" : "false", defaultValue ? "true" : "false",
            null, null, null, false, rec?.UpdatedByName, rec?.UpdatedAt);
    }
}
