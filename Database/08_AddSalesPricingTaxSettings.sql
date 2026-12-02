-- ============================================================================
-- 08_AddSalesPricingTaxSettings.sql
-- Bổ sung các khóa cấu hình 3. Cấu hình Bán hàng, Giá & Thuế vào dbo.SystemSetting:
-- - Chính sách giá (lợi nhuận biên theo nhóm thuốc, quyền giảm giá tại quầy)
-- - Thuế suất VAT mặc định (thuốc, vật tư y tế / mỹ phẩm)
-- - Quy tắc đổi trả & Hủy đơn (bắt buộc hóa đơn gốc)
-- - Tích điểm khách hàng thân thiết (tỷ lệ tích điểm, giá trị quy đổi, hạn mức)
-- ============================================================================

MERGE dbo.SystemSetting AS target
USING (VALUES
    ('RxProfitMarginPercent',               N'15',    N'Tỷ lệ lợi nhuận biên mặc định - Thuốc kê đơn (%)'),
    ('OtcProfitMarginPercent',              N'20',    N'Tỷ lệ lợi nhuận biên mặc định - Thuốc không kê đơn (%)'),
    ('SupplementProfitMarginPercent',       N'25',    N'Tỷ lệ lợi nhuận biên mặc định - Thực phẩm chức năng (%)'),
    ('CosmeticProfitMarginPercent',         N'30',    N'Tỷ lệ lợi nhuận biên mặc định - Mỹ phẩm (%)'),
    ('AllowStaffManualDiscount',            N'false', N'Cho phép nhân viên tự giảm giá tại quầy POS'),
    ('DrugVatRatePercent',                  N'5',     N'Thuế suất VAT mặc định cho Thuốc (%)'),
    ('MedicalSupplyCosmeticVatRatePercent', N'8',     N'Thuế suất VAT mặc định cho Vật tư y tế / Mỹ phẩm (%)'),
    ('RequireOriginalInvoiceForReturn',     N'true',  N'Bắt buộc kèm hóa đơn gốc khi đổi/trả thuốc'),
    ('LoyaltyEarnAmountPerPoint',           N'10000', N'Tỷ lệ quy đổi tích điểm (VNĐ / 1 điểm)'),
    ('LoyaltyPointRedemptionValue',         N'1000',  N'Giá trị quy đổi khi dùng điểm (VNĐ / 1 điểm)'),
    ('MaxLoyaltyRedeemPercent',             N'50',    N'Hạn mức tối đa dùng điểm trừ trực tiếp vào hóa đơn (%)')
) AS source (SettingKey, SettingValue, Description)
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED THEN
    INSERT (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (source.SettingKey, source.SettingValue, source.Description, SYSDATETIME());
GO
