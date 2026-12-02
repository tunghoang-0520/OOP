-- ============================================================================
-- 08_AddPrintAndPeripheralSettings.sql
-- Bổ sung 13 khóa cấu hình Nhóm 4: Mẫu in & Thiết bị ngoại vi vào dbo.SystemSetting.
-- Bao gồm: Mẫu hóa đơn/phiếu (K80/K58/A5, lời chào, lưu ý HDSD, QR thanh toán),
-- Tem nhãn mã vạch (kích thước & thông tin hiển thị) và Cổng kết nối phần cứng.
-- ============================================================================

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('ReceiptPaperSize',       N'K80',                                                                                             N'Khổ giấy in hóa đơn mặc định (K80, K58, A5)'),
    ('ReceiptGreetingMessage', N'Cảm ơn Quý khách đã tin tưởng Nhà thuốc! Chúc Quý khách mau khỏe.',                               N'Lời chào hiển thị cuối hóa đơn'),
    ('ReceiptUsageNote',       N'Đọc kỹ hướng dẫn sử dụng trước khi dùng. Dùng thuốc đúng liều theo chỉ định của Bác sĩ / Dược sĩ.', N'Lưu ý hướng dẫn sử dụng thuốc trên hóa đơn'),
    ('ShowPaymentQrOnReceipt', N'true',                                                                                            N'Hiển thị mã QR thanh toán VietQR trên hóa đơn'),
    ('BarcodeLabelSize',       N'35x22',                                                                                           N'Kích thước tem nhãn mã vạch dán vỉ/hộp thuốc (mm)'),
    ('BarcodeShowDrugName',    N'true',                                                                                            N'Hiển thị tên thuốc trên tem mã vạch'),
    ('BarcodeShowCode',        N'true',                                                                                            N'Hiển thị mã vạch trên tem nhãn'),
    ('BarcodeShowPrice',       N'true',                                                                                            N'Hiển thị giá bán trên tem nhãn'),
    ('BarcodeShowExpiryDate',  N'true',                                                                                            N'Hiển thị hạn sử dụng trên tem nhãn'),
    ('ReceiptPrinterPort',     N'USB001',                                                                                          N'Cổng kết nối máy in hóa đơn'),
    ('BarcodePrinterPort',     N'USB002',                                                                                          N'Cổng kết nối máy in tem mã vạch'),
    ('BarcodeScannerPort',     N'HID_KEYBOARD',                                                                                    N'Cổng kết nối máy quét mã vạch (Barcode scanner)'),
    ('CashDrawerPort',         N'RJ11_PRINTER',                                                                                    N'Cổng kết nối ngăn kéo đựng tiền')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO
