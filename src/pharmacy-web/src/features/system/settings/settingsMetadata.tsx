import type { ReactNode } from 'react';
import {
  BadgePercent,
  Building2,
  DatabaseBackup,
  FileSearch,
  FileSpreadsheet,
  Mail,
  PackageCheck,
  Percent,
  Printer,
  QrCode,
  ShieldCheck,
  SlidersHorizontal,
} from 'lucide-react';

export type SettingCategory =
  | 'PHARMACY_PROFILE'
  | 'INVENTORY_RULES'
  | 'PRINT_PERIPHERALS'
  | 'SALES_PRICING_TAX'
  | 'BUSINESS'
  | 'LOYALTY_DISCOUNT'
  | 'EMAIL_SMTP'
  | 'SYSTEM'
  | 'SECURITY_ACCESS'
  | 'AUDIT_LOG'
  | 'BACKUP_RESTORE';

export type SettingGroupCode =
  | 'PHARMACY_PROFILE'
  | 'PRINT_PERIPHERALS'
  | 'EXCEL_TEMPLATE'
  | 'INVENTORY_BUSINESS'
  | 'SALES_VIETQR'
  | 'SYSTEM_SECURITY';

export type ActiveGroup = SettingGroupCode;
export type SettingValueType = 'number' | 'text' | 'secret' | 'boolean' | 'select';

export interface SystemSettingItemDto {
  key: string;
  category: SettingCategory;
  valueType: SettingValueType;
  label: string;
  unit: string;
  description: string;
  value: string;
  defaultValue: string;
  minValue: number | null;
  maxValue: number | null;
  options: string[] | null;
  hasSecretValue: boolean;
  updatedByName: string | null;
  updatedAt: string | null;
}

export interface SystemSettingsSnapshotDto {
  items: SystemSettingItemDto[];
  lastUpdatedByName: string | null;
  lastUpdatedAt: string | null;
}

export type ConfigFormState = Record<string, string>;

export const PRESET_OPTIONS: Record<string, number[]> = {
  NearExpiryWarningDays: [30, 60, 90, 180, 365],
  NearExpiryLockDays: [0, 7, 15, 30, 60],
  DefaultMinStockThreshold: [10, 20, 50, 100],
  DefaultMaxStockThreshold: [200, 500, 1000, 2000],
  PrescriptionValidityDays: [3, 5, 7, 14, 30],
  InvoiceCancelWindowHours: [12, 24, 48, 72, 168],
  ReturnWindowDays: [3, 7, 14, 30],
  BulkOrderMinimumSubtotal: [500_000, 1_000_000, 2_000_000, 5_000_000],
  BulkOrderDiscountPercent: [3, 5, 8, 10],
  BulkOrderMaxDiscountCap: [100_000, 200_000, 500_000, 1_000_000],
  CommandTimeoutSeconds: [15, 30, 60, 120],
  SmtpPort: [587, 465, 25],
  RxProfitMarginPercent: [10, 15, 20, 25],
  OtcProfitMarginPercent: [15, 20, 25, 30],
  SupplementProfitMarginPercent: [20, 25, 30, 40],
  CosmeticProfitMarginPercent: [20, 25, 30, 40],
  DrugVatRatePercent: [0, 5, 8, 10],
  MedicalSupplyCosmeticVatRatePercent: [5, 8, 10],
  LoyaltyEarnAmountPerPoint: [5_000, 10_000, 20_000, 50_000],
  LoyaltyPointRedemptionValue: [500, 1_000, 2_000, 5_000],
  MaxLoyaltyRedeemPercent: [20, 30, 50, 100],
  MaxFailedLoginAttempts: [3, 5, 10],
  AccountLockoutDurationMinutes: [0, 15, 30, 60],
  PasswordMinLength: [6, 8, 10, 12],
  PasswordExpirationDays: [0, 60, 90, 180],
  PasswordHistoryCount: [0, 3, 5, 10],
  AuditLogRetentionDays: [30, 90, 180, 365],
  AnomalyAlertHighValueCancelThreshold: [500_000, 1_000_000, 2_000_000, 5_000_000],
  BackupDailyRetentionCount: [3, 7, 14, 30],
  BackupWeeklyRetentionCount: [0, 4, 8, 12],
};

export const SELECT_OPTION_LABELS: Record<string, string> = {
  FEFO: 'FEFO — Hết hạn trước xuất trước',
  FIFO: 'FIFO — Nhập trước xuất trước',
  ROUND_UP: 'Làm tròn lên số nguyên gần nhất',
  ROUND_NEAREST: 'Làm tròn chuẩn',
  NONE: 'Không tự làm tròn',
  K80: 'K80 — Khổ 80mm',
  K58: 'K58 — Khổ 58mm',
  A5: 'A5 — Khổ 148×210mm',
  '35x22': '35 × 22 mm — Tem đôi',
  '40x30': '40 × 30 mm — Tem tiêu chuẩn',
  '50x30': '50 × 30 mm — Tem lớn',
  '30x20': '30 × 20 mm — Tem nhỏ',
  EMAIL: 'Email',
  SMS: 'Tin nhắn SMS',
  APP: 'Ứng dụng xác thực',
  TELEGRAM: 'Telegram',
  ZALO: 'Zalo OA',
};

export const HIDDEN_SETTING_KEYS = new Set<string>([
  'PharmacyLogoUrl',
  'OtpEnableDemoFallback',
  'SmtpUseSsl',
  'FromEmail',
  'PasswordHistoryCount',
  'PasswordExpirationDays',
  'RequireOtpForHighRiskActions',
  'RestoreRequireSuperAdmin',
  'RestoreRequirePasswordReauth',
]);

export const SHORT_LABELS: Record<string, string> = {
  PharmacyName: 'Tên nhà thuốc',
  PharmacyAddress: 'Địa chỉ',
  PharmacyHotline: 'Hotline',
  PharmacyEmail: 'Email',
  PharmacyTaxCode: 'Mã số thuế',
  BusinessLicenseNumber: 'Số giấy phép kinh doanh',
  GppCertificateNumber: 'Số chứng nhận GPP',
  ChiefPharmacistName: 'Dược sĩ phụ trách',
  NearExpiryWarningDays: 'Cảnh báo cận hạn',
  NearExpiryLockDays: 'Khóa bán cận hạn',
  AllowAdminOverrideNearExpiryLock: 'Admin mở khóa lô cận hạn',
  DefaultMinStockThreshold: 'Tồn tối thiểu',
  DefaultMaxStockThreshold: 'Tồn tối đa',
  DefaultStockOutStrategy: 'Quy tắc xuất kho',
  StandardUnits: 'Đơn vị tính chuẩn',
  DoseRoundingMode: 'Làm tròn bán lẻ',
  PrescriptionValidityDays: 'Hiệu lực đơn thuốc',
  InvoiceCancelWindowHours: 'Thời hạn hủy chứng từ',
  RxProfitMarginPercent: 'Thuốc kê đơn',
  OtcProfitMarginPercent: 'Thuốc không kê đơn',
  SupplementProfitMarginPercent: 'Thực phẩm chức năng',
  CosmeticProfitMarginPercent: 'Mỹ phẩm',
  AllowStaffManualDiscount: 'Nhân viên tự giảm giá',
  DrugVatRatePercent: 'Thuốc',
  MedicalSupplyCosmeticVatRatePercent: 'Vật tư y tế / Mỹ phẩm',
  ReturnWindowDays: 'Thời hạn đổi trả',
  RequireOriginalInvoiceForReturn: 'Bắt buộc hóa đơn gốc',
  LoyaltyEarnAmountPerPoint: 'Số tiền tích 1 điểm',
  LoyaltyPointRedemptionValue: 'Giá trị 1 điểm',
  MaxLoyaltyRedeemPercent: 'Tối đa trừ hóa đơn',
  BulkOrderMinimumSubtotal: 'Đơn tối thiểu',
  BulkOrderDiscountPercent: 'Tỷ lệ giảm',
  BulkOrderMaxDiscountCap: 'Mức giảm tối đa',
  SmtpHost: 'Máy chủ SMTP',
  SmtpPort: 'Cổng SMTP',
  SmtpUser: 'Email gửi',
  SmtpPassword: 'Mật khẩu ứng dụng',
  ReceiptPaperSize: 'Khổ giấy in hóa đơn',
  ReceiptGreetingMessage: 'Lời chào cuối hóa đơn',
  ReceiptUsageNote: 'Lưu ý dùng thuốc',
  ShowPaymentQrOnReceipt: 'Hiện mã QR trên hóa đơn',
  BarcodeLabelSize: 'Kích thước tem mã vạch',
  BarcodeShowDrugName: 'Tên thuốc',
  BarcodeShowCode: 'Mã vạch',
  BarcodeShowPrice: 'Giá bán',
  BarcodeShowExpiryDate: 'Hạn sử dụng',
  ReceiptPrinterPort: 'Máy in hóa đơn',
  BarcodePrinterPort: 'Máy in tem',
  BarcodeScannerPort: 'Máy quét mã vạch',
  CashDrawerPort: 'Ngăn kéo đựng tiền',
  MaxFailedLoginAttempts: 'Số lần sai tối đa',
  AccountLockoutDurationMinutes: 'Thời gian khóa',
  PasswordMinLength: 'Độ dài tối thiểu',
  PasswordRequireUppercase: 'Chữ hoa',
  PasswordRequireDigit: 'Chữ số',
  PasswordRequireSpecialChar: 'Ký tự đặc biệt',
  RestrictCashierByIpOrDevice: 'Bật giới hạn',
  AllowedCounterIpsOrDevices: 'Danh sách IP / Mã thiết bị',
  RequireAdmin2FaLogin: 'Xác thực 2 lớp Admin',
  TwoFactorDeliveryChannel: 'Kênh nhận OTP',
  AuditLogRetentionDays: 'Thời gian lưu nhật ký',
  EnableAnomalyAlerts: 'Bật cảnh báo',
  AnomalyAlertChannel: 'Kênh gửi',
  AnomalyAlertRecipient: 'Người nhận',
  AnomalyAlertHighValueCancelThreshold: 'Ngưỡng hủy đơn lớn',
  WorkingHoursStart: 'Bắt đầu',
  WorkingHoursEnd: 'Kết thúc',
  BackupDailyRetentionCount: 'Bản lưu theo ngày',
  BackupWeeklyRetentionCount: 'Bản lưu theo tuần',
  BackupEncryptionEnabled: 'Bật mã hóa',
  BackupEncryptionPassword: 'Mật khẩu mã hóa',
  GoogleDriveAutoUpload: 'Tự động tải lên',
  GoogleDriveFolderName: 'Thư mục lưu',
};

export const GROUPED_FIELDS: Partial<
  Record<SettingCategory, { id: string; title: string; keys: string[] }[]>
> = {
  INVENTORY_RULES: [
    {
      id: 'stock-thresholds',
      title: 'Định mức tồn kho',
      keys: ['DefaultMinStockThreshold', 'DefaultMaxStockThreshold'],
    },
  ],
  PRINT_PERIPHERALS: [
    {
      id: 'barcode-fields',
      title: 'Thông tin in trên tem mã vạch',
      keys: ['BarcodeShowDrugName', 'BarcodeShowCode', 'BarcodeShowPrice', 'BarcodeShowExpiryDate'],
    },
    {
      id: 'hardware-ports',
      title: 'Cổng kết nối thiết bị',
      keys: ['ReceiptPrinterPort', 'BarcodePrinterPort', 'BarcodeScannerPort', 'CashDrawerPort'],
    },
  ],
  SALES_PRICING_TAX: [
    {
      id: 'profit-margins',
      title: 'Lợi nhuận biên',
      keys: [
        'RxProfitMarginPercent',
        'OtcProfitMarginPercent',
        'SupplementProfitMarginPercent',
        'CosmeticProfitMarginPercent',
      ],
    },
    {
      id: 'vat-rates',
      title: 'Thuế suất VAT',
      keys: ['DrugVatRatePercent', 'MedicalSupplyCosmeticVatRatePercent'],
    },
    {
      id: 'loyalty-rules',
      title: 'Quy đổi điểm thưởng',
      keys: ['LoyaltyEarnAmountPerPoint', 'LoyaltyPointRedemptionValue', 'MaxLoyaltyRedeemPercent'],
    },
  ],
  LOYALTY_DISCOUNT: [
    {
      id: 'bulk-order',
      title: 'Ưu đãi đơn hàng lớn',
      keys: ['BulkOrderMinimumSubtotal', 'BulkOrderDiscountPercent', 'BulkOrderMaxDiscountCap'],
    },
  ],
  SECURITY_ACCESS: [
    {
      id: 'login-lockout',
      title: 'Khóa đăng nhập sai',
      keys: ['MaxFailedLoginAttempts', 'AccountLockoutDurationMinutes'],
    },
    {
      id: 'password-policy',
      title: 'Quy tắc mật khẩu',
      keys: [
        'PasswordMinLength',
        'PasswordRequireUppercase',
        'PasswordRequireDigit',
        'PasswordRequireSpecialChar',
      ],
    },
    {
      id: 'device-restriction',
      title: 'Giới hạn thiết bị quầy',
      keys: ['RestrictCashierByIpOrDevice', 'AllowedCounterIpsOrDevices'],
    },
    {
      id: 'admin-2fa',
      title: 'Xác thực 2 lớp Admin',
      keys: ['RequireAdmin2FaLogin', 'TwoFactorDeliveryChannel'],
    },
  ],
  AUDIT_LOG: [
    {
      id: 'working-hours',
      title: 'Giờ làm việc',
      keys: ['WorkingHoursStart', 'WorkingHoursEnd'],
    },
    {
      id: 'anomaly-alerts',
      title: 'Cảnh báo bất thường',
      keys: [
        'EnableAnomalyAlerts',
        'AnomalyAlertChannel',
        'AnomalyAlertRecipient',
        'AnomalyAlertHighValueCancelThreshold',
      ],
    },
  ],
  BACKUP_RESTORE: [
    {
      id: 'backup-retention',
      title: 'Lưu trữ bản sao lưu',
      keys: ['BackupDailyRetentionCount', 'BackupWeeklyRetentionCount'],
    },
    {
      id: 'backup-encryption',
      title: 'Mã hóa sao lưu',
      keys: ['BackupEncryptionEnabled', 'BackupEncryptionPassword'],
    },
    {
      id: 'google-drive-sync',
      title: 'Đồng bộ Google Drive',
      keys: ['GoogleDriveAutoUpload', 'GoogleDriveFolderName'],
    },
  ],
};

export const TEXT_PRESET_OPTIONS: Record<string, string[]> = {
  ReceiptPrinterPort: ['USB001', 'COM1', 'LAN:192.168.1.100:9100', 'BROWSER_PRINT'],
  BarcodePrinterPort: ['USB002', 'COM2', 'LAN:192.168.1.101:9100', 'BROWSER_PRINT'],
  BarcodeScannerPort: ['HID_KEYBOARD', 'USB_CDC', 'COM3', 'COM4'],
  CashDrawerPort: ['RJ11_PRINTER', 'COM5', 'USB_TRIGGER', 'NONE'],
};

export const CATEGORY_META: {
  code: SettingCategory;
  title: string;
  icon: ReactNode;
}[] = [
  {
    code: 'PHARMACY_PROFILE',
    title: 'Thông tin nhà thuốc',
    icon: <Building2 className="w-5 h-5 text-primary" />,
  },
  {
    code: 'INVENTORY_RULES',
    title: 'Quy tắc kho',
    icon: <PackageCheck className="w-5 h-5 text-primary" />,
  },
  {
    code: 'PRINT_PERIPHERALS',
    title: 'Thiết bị',
    icon: <Printer className="w-5 h-5 text-primary" />,
  },
  {
    code: 'SALES_PRICING_TAX',
    title: 'Giá, Thuế & Tích điểm',
    icon: <BadgePercent className="w-5 h-5 text-primary" />,
  },
  {
    code: 'BUSINESS',
    title: 'Nghiệp vụ',
    icon: <SlidersHorizontal className="w-5 h-5 text-primary" />,
  },
  {
    code: 'LOYALTY_DISCOUNT',
    title: 'Ưu đãi đơn lớn',
    icon: <Percent className="w-5 h-5 text-primary" />,
  },
  {
    code: 'EMAIL_SMTP',
    title: 'Cấu hình Email',
    icon: <Mail className="w-5 h-5 text-primary" />,
  },
  {
    code: 'SECURITY_ACCESS',
    title: 'Bảo mật truy cập',
    icon: <ShieldCheck className="w-5 h-5 text-primary" />,
  },
  {
    code: 'AUDIT_LOG',
    title: 'Nhật ký & Cảnh báo',
    icon: <FileSearch className="w-5 h-5 text-primary" />,
  },
  {
    code: 'BACKUP_RESTORE',
    title: 'Sao lưu & Phục hồi',
    icon: <DatabaseBackup className="w-5 h-5 text-primary" />,
  },
];

export function formatDateTimeVi(iso: string | null): string {
  if (!iso) return 'Chưa có lịch sử cập nhật';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  });
}

export function formatPresetLabel(value: number, unit: string): string {
  if (unit === 'VNĐ') {
    return `${value.toLocaleString('vi-VN')}đ`;
  }
  return unit ? `${value} ${unit}` : String(value);
}

export const GROUP_META: {
  code: SettingGroupCode;
  title: string;
  icon: ReactNode;
  categories: SettingCategory[];
  includesVietQr?: boolean;
  includesExcelTemplate?: boolean;
}[] = [
  {
    code: 'PHARMACY_PROFILE',
    title: 'Thông tin nhà thuốc',
    icon: <Building2 className="w-4 h-4" />,
    categories: ['PHARMACY_PROFILE'],
  },
  {
    code: 'PRINT_PERIPHERALS',
    title: 'Thiết bị',
    icon: <Printer className="w-4 h-4" />,
    categories: ['PRINT_PERIPHERALS'],
  },
  {
    code: 'EXCEL_TEMPLATE',
    title: 'Mẫu báo cáo Excel',
    icon: <FileSpreadsheet className="w-4 h-4" />,
    categories: [],
    includesExcelTemplate: true,
  },
  {
    code: 'INVENTORY_BUSINESS',
    title: 'Nghiệp vụ',
    icon: <PackageCheck className="w-4 h-4" />,
    categories: ['INVENTORY_RULES', 'BUSINESS'],
  },
  {
    code: 'SALES_VIETQR',
    title: 'Bán hàng',
    icon: <QrCode className="w-4 h-4" />,
    categories: ['SALES_PRICING_TAX', 'LOYALTY_DISCOUNT'],
    includesVietQr: true,
  },
  {
    code: 'SYSTEM_SECURITY',
    title: 'Hệ thống',
    icon: <ShieldCheck className="w-4 h-4" />,
    categories: ['SECURITY_ACCESS', 'EMAIL_SMTP', 'AUDIT_LOG', 'BACKUP_RESTORE'],
  },
];

export const DEFAULT_GROUP: ActiveGroup = 'PHARMACY_PROFILE';

export function resolveActiveGroup(rawParam: string | null | undefined): ActiveGroup {
  const upper = rawParam?.trim().toUpperCase();
  if (!upper || upper === 'ALL') return DEFAULT_GROUP;
  if (upper === 'VIETQR') return 'SALES_VIETQR';
  const directGroup = GROUP_META.find((g) => g.code === upper);
  if (directGroup) return directGroup.code;
  const legacyGroup = GROUP_META.find((g) => g.categories.includes(upper as SettingCategory));
  return legacyGroup ? legacyGroup.code : DEFAULT_GROUP;
}
