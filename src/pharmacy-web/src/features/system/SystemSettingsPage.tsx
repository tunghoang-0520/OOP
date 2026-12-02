import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  BadgePercent,
  Building2,
  Clock,
  DatabaseBackup,
  FileSearch,
  KeyRound,
  Mail,
  PackageCheck,
  Percent,
  Printer,
  QrCode,
  RotateCcw,
  Save,
  ShieldCheck,
  SlidersHorizontal,
  Trash2,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPut, ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { VietQrSettingsPanel } from '../sales/VietQrSettingsPanel';
import { AuditLogPanel } from './AuditLogPanel';
import { BackupRestorePanel } from './BackupRestorePanel';

type SettingCategory =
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
type SettingGroupCode =
  | 'PHARMACY_PROFILE'
  | 'PRINT_PERIPHERALS'
  | 'INVENTORY_BUSINESS'
  | 'SALES_VIETQR'
  | 'SYSTEM_SECURITY';
type ActiveGroup = SettingGroupCode;
type SettingValueType = 'number' | 'text' | 'secret' | 'boolean' | 'select';

interface SystemSettingItemDto {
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

interface SystemSettingsSnapshotDto {
  items: SystemSettingItemDto[];
  lastUpdatedByName: string | null;
  lastUpdatedAt: string | null;
}

type ConfigFormState = Record<string, string>;

const PRESET_OPTIONS: Record<string, number[]> = {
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

const SELECT_OPTION_LABELS: Record<string, string> = {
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

const HIDDEN_SETTING_KEYS = new Set<string>([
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

const SHORT_LABELS: Record<string, string> = {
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

const GROUPED_FIELDS: Partial<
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

const TEXT_PRESET_OPTIONS: Record<string, string[]> = {
  ReceiptPrinterPort: ['USB001', 'COM1', 'LAN:192.168.1.100:9100', 'BROWSER_PRINT'],
  BarcodePrinterPort: ['USB002', 'COM2', 'LAN:192.168.1.101:9100', 'BROWSER_PRINT'],
  BarcodeScannerPort: ['HID_KEYBOARD', 'USB_CDC', 'COM3', 'COM4'],
  CashDrawerPort: ['RJ11_PRINTER', 'COM5', 'USB_TRIGGER', 'NONE'],
};

const CATEGORY_META: {
  code: SettingCategory;
  title: string;
  icon: React.ReactNode;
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

function formatDateTimeVi(iso: string | null): string {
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

function formatPresetLabel(value: number, unit: string): string {
  if (unit === 'VNĐ') {
    return `${value.toLocaleString('vi-VN')}đ`;
  }
  return unit ? `${value} ${unit}` : String(value);
}

const GROUP_META: {
  code: SettingGroupCode;
  title: string;
  icon: React.ReactNode;
  categories: SettingCategory[];
  includesVietQr?: boolean;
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

const DEFAULT_GROUP: ActiveGroup = 'PHARMACY_PROFILE';

function resolveActiveGroup(rawParam: string | null | undefined): ActiveGroup {
  const upper = rawParam?.trim().toUpperCase();
  if (!upper || upper === 'ALL') return DEFAULT_GROUP;
  if (upper === 'VIETQR') return 'SALES_VIETQR';
  const directGroup = GROUP_META.find((g) => g.code === upper);
  if (directGroup) return directGroup.code;
  const legacyGroup = GROUP_META.find((g) => g.categories.includes(upper as SettingCategory));
  return legacyGroup ? legacyGroup.code : DEFAULT_GROUP;
}

export function SystemSettingsPage() {
  const qc = useQueryClient();
  const [searchParams, setSearchParams] = useSearchParams();
  const [formValues, setFormValues] = useState<ConfigFormState>({});
  const [clearSecretKeys, setClearSecretKeys] = useState<Record<string, boolean>>({});
  const [activeGroup, setActiveGroup] = useState<ActiveGroup>(() => resolveActiveGroup(searchParams.get('category')));
  const [error, setError] = useState<string | null>(null);
  const initializedRef = useRef(false);
  const lastSavedSecretInputsRef = useRef<Record<string, string>>({});

  useEffect(() => {
    const param = searchParams.get('category');
    if (param) {
      const resolved = resolveActiveGroup(param);
      if (resolved !== activeGroup) {
        setActiveGroup(resolved);
      }
    }
  }, [searchParams, activeGroup]);

  const handleSelectGroup = (group: ActiveGroup) => {
    setActiveGroup(group);
    if (group === DEFAULT_GROUP) {
      searchParams.delete('category');
      setSearchParams(searchParams, { replace: true });
    } else {
      setSearchParams({ category: group }, { replace: true });
    }
  };

  const {
    data: snapshot,
    isLoading,
    isError,
    error: queryError,
    refetch,
  } = useQuery({
    queryKey: ['system-settings'],
    queryFn: () => apiGet<SystemSettingsSnapshotDto>('/api/system-settings'),
  });

  useEffect(() => {
    if (!snapshot?.items || initializedRef.current) return;
    const next: ConfigFormState = {};
    for (const item of snapshot.items) {
      // Secret fields start empty on input so user only types if replacing
      next[item.key] = item.valueType === 'secret' ? '' : item.value;
    }
    setFormValues(next);
    setClearSecretKeys({});
    initializedRef.current = true;
  }, [snapshot]);

  const hasChanges = useMemo(() => {
    if (!snapshot?.items) return false;
    if (Object.values(clearSecretKeys).some(Boolean)) return true;
    return snapshot.items.some((item) => {
      const current = (formValues[item.key] ?? '').trim();
      if (item.valueType === 'secret') {
        return current.length > 0;
      }
      return current !== item.value;
    });
  }, [snapshot, formValues, clearSecretKeys]);

  const invalidateRelatedQueries = (includeSystemSettings = false) => {
    if (includeSystemSettings) {
      qc.invalidateQueries({ queryKey: ['system-settings'] });
    }
    qc.invalidateQueries({ queryKey: ['pharmacy-profile'] });
    qc.invalidateQueries({ queryKey: ['print-peripherals'] });
    qc.invalidateQueries({ queryKey: ['inventory-rules'] });
    qc.invalidateQueries({ queryKey: ['sales-rules'] });
    qc.invalidateQueries({ queryKey: ['dashboard'] });
    qc.invalidateQueries({ queryKey: ['batches'] });
    qc.invalidateQueries({ queryKey: ['alerts'] });
    qc.invalidateQueries({ queryKey: ['reports'] });
  };

  const buildPayload = (
    values: ConfigFormState = formValues,
    clearSecrets: Record<string, boolean> = clearSecretKeys
  ): { payload: Record<string, unknown> | null; validationError: string | null } => {
    if (!snapshot?.items) {
      return { payload: null, validationError: 'Chưa tải được danh sách cấu hình.' };
    }

    const payload: Record<string, unknown> = {
      clearGeminiApiKey: Boolean(clearSecrets['GeminiApiKey']),
      clearSmtpPassword: Boolean(clearSecrets['SmtpPassword']),
      clearBackupEncryptionPassword: Boolean(clearSecrets['BackupEncryptionPassword']),
    };

    for (const item of snapshot.items) {
      const raw = (values[item.key] ?? '').trim();
      const camelKey = item.key.charAt(0).toLowerCase() + item.key.slice(1);

      if (item.valueType === 'number') {
        const parsed = Number(raw);
        if (!raw || !Number.isInteger(parsed)) {
          return { payload: null, validationError: `"${item.label}" phải là số nguyên hợp lệ.` };
        }
        if (item.minValue !== null && item.maxValue !== null && (parsed < item.minValue || parsed > item.maxValue)) {
          return {
            payload: null,
            validationError: `"${item.label}" phải nằm trong khoảng từ ${item.minValue.toLocaleString('vi-VN')} đến ${item.maxValue.toLocaleString('vi-VN')} ${item.unit}.`,
          };
        }
        payload[camelKey] = parsed;
      } else if (item.valueType === 'boolean') {
        payload[camelKey] = raw === 'true';
      } else if (item.valueType === 'secret') {
        if (raw.length > 0) {
          payload[camelKey] = raw;
        }
      } else {
        const allowEmpty =
          item.category === 'EMAIL_SMTP' ||
          (item.category === 'PHARMACY_PROFILE' && item.key !== 'PharmacyName') ||
          item.key === 'ReceiptGreetingMessage' ||
          item.key === 'ReceiptUsageNote' ||
          item.key === 'AnomalyAlertRecipient' ||
          (item.key === 'AllowedCounterIpsOrDevices' && values['RestrictCashierByIpOrDevice'] !== 'true');
        if (!raw && !allowEmpty) {
          return { payload: null, validationError: `"${item.label}" không được để trống.` };
        }
        payload[camelKey] = raw;
      }
    }

    return { payload, validationError: null };
  };

  const saveMutation = useMutation({
    mutationFn: (payload: Record<string, unknown>) =>
      apiPut<SystemSettingsSnapshotDto>('/api/system-settings', payload),
    onSuccess: (updatedSnapshot) => {
      setError(null);
      qc.setQueryData(['system-settings'], updatedSnapshot);
      // Clear secret inputs only if they haven't been modified further since the request started
      setFormValues((prev) => {
        const next = { ...prev };
        for (const [key, sentValue] of Object.entries(lastSavedSecretInputsRef.current)) {
          if ((next[key] ?? '').trim() === sentValue) {
            next[key] = '';
          }
        }
        return next;
      });
      setClearSecretKeys({});
      toast.success('Đã lưu toàn bộ cấu hình hệ thống. Thay đổi có hiệu lực ngay lập tức.', { id: 'save-settings' });
      invalidateRelatedQueries(false);
    },
    onError: (e) => {
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể lưu cấu hình hệ thống.');
    },
  });

  const triggerSave = () => {
    const { payload, validationError } = buildPayload(formValues, clearSecretKeys);
    if (validationError || !payload) {
      if (validationError) {
        setError(validationError);
      }
      return;
    }
    const secretSnapshot: Record<string, string> = {};
    for (const item of snapshot?.items ?? []) {
      if (item.valueType === 'secret') {
        const val = (formValues[item.key] ?? '').trim();
        if (val.length > 0) secretSnapshot[item.key] = val;
      }
    }
    lastSavedSecretInputsRef.current = secretSnapshot;
    setError(null);
    saveMutation.mutate(payload);
  };

  const modifiedCount = useMemo(() => {
    if (!snapshot?.items) return 0;
    return snapshot.items.filter((item) => {
      const current = (formValues[item.key] ?? '').trim();
      if (item.valueType === 'secret') {
        return current.length > 0 || Boolean(clearSecretKeys[item.key]);
      }
      return current !== item.value;
    }).length;
  }, [snapshot, formValues, clearSecretKeys]);

  const activeGroupMeta = useMemo(
    () => GROUP_META.find((g) => g.code === activeGroup) ?? GROUP_META[0],
    [activeGroup]
  );

  const visibleCategories = useMemo(
    () => CATEGORY_META.filter((c) => activeGroupMeta.categories.includes(c.code)),
    [activeGroupMeta]
  );

  const showSystemSettingsForm = visibleCategories.length > 0;
  const showVietQrSection = Boolean(activeGroupMeta.includesVietQr);

  const getShortLabel = (item: SystemSettingItemDto) =>
    SHORT_LABELS[item.key] ?? item.label.replace(/\s*\([^)]*\)/g, '').trim();

  const isItemModified = (item: SystemSettingItemDto) => {
    const currentInput = formValues[item.key] ?? '';
    const isClearingThisSecret = Boolean(clearSecretKeys[item.key]);
    return item.valueType === 'secret'
      ? currentInput.trim().length > 0 || isClearingThisSecret
      : currentInput.trim() !== item.value;
  };

  const renderSettingControl = (item: SystemSettingItemDto) => {
    const currentInput = formValues[item.key] ?? '';
    const isClearingThisSecret = Boolean(clearSecretKeys[item.key]);
    const labelText = getShortLabel(item);

    return (
      <div className="space-y-2.5">
        {item.valueType === 'number' && PRESET_OPTIONS[item.key] && (
          <div className="flex flex-wrap items-center gap-1.5">
            {PRESET_OPTIONS[item.key].map((preset) => {
              const isSelected = currentInput.trim() === String(preset);
              return (
                <button
                  key={preset}
                  type="button"
                  onClick={() => {
                    setError(null);
                    setFormValues((prev) => ({ ...prev, [item.key]: String(preset) }));
                  }}
                  className={`px-3 py-1.5 rounded-lg text-xs font-semibold border transition-all duration-150 cursor-pointer hover:-translate-y-0.5 active:scale-95 ${
                    isSelected
                      ? 'bg-primary text-white border-primary shadow-sm shadow-primary/25'
                      : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container hover:border-primary/30'
                  }`}
                >
                  {formatPresetLabel(preset, item.unit)}
                </button>
              );
            })}
          </div>
        )}

        {item.valueType === 'number' && (
          <div className="flex items-center gap-2">
            <input
              type="number"
              min={item.minValue ?? undefined}
              max={item.maxValue ?? undefined}
              step={1}
              required
              aria-label={labelText}
              value={currentInput}
              onChange={(e) => {
                setError(null);
                setFormValues((prev) => ({ ...prev, [item.key]: e.target.value }));
              }}
              className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono font-semibold text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
            />
            {item.unit && (
              <span className="text-sm font-medium text-on-surface-variant bg-surface-container px-3.5 py-2.5 rounded-xl shrink-0">
                {item.unit}
              </span>
            )}
          </div>
        )}

        {item.valueType === 'select' && (
          <select
            aria-label={labelText}
            value={currentInput}
            onChange={(e) => {
              setError(null);
              setFormValues((prev) => ({ ...prev, [item.key]: e.target.value }));
            }}
            className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono font-semibold text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary cursor-pointer"
          >
            {(item.options ?? []).map((opt) => (
              <option key={opt} value={opt}>
                {SELECT_OPTION_LABELS[opt] ?? opt}
              </option>
            ))}
          </select>
        )}

        {item.valueType === 'boolean' && (
          <div className="flex items-center justify-between bg-surface-base border border-border-hairline rounded-xl px-4 py-2.5 transition-all duration-200 hover:border-primary/40">
            <span className="text-sm font-semibold text-on-surface">
              {currentInput === 'true' ? 'Đang bật' : 'Đang tắt'}
            </span>
            <button
              type="button"
              role="switch"
              aria-checked={currentInput === 'true'}
              onClick={() => {
                setError(null);
                setFormValues((prev) => ({
                  ...prev,
                  [item.key]: prev[item.key] === 'true' ? 'false' : 'true',
                }));
              }}
              className={`relative inline-flex h-7 w-12 items-center rounded-full transition-all duration-200 cursor-pointer ${
                currentInput === 'true' ? 'bg-primary shadow-sm shadow-primary/30' : 'bg-surface-container-high'
              }`}
            >
              <span
                className={`inline-block h-5 w-5 transform rounded-full bg-white shadow-sm transition-transform duration-200 ${
                  currentInput === 'true' ? 'translate-x-6' : 'translate-x-1'
                }`}
              />
            </button>
          </div>
        )}

        {item.valueType === 'text' && (
          <>
            {TEXT_PRESET_OPTIONS[item.key] && (
              <div className="flex flex-wrap items-center gap-1.5">
                {TEXT_PRESET_OPTIONS[item.key].map((preset) => {
                  const isSelected = currentInput.trim() === preset;
                  return (
                    <button
                      key={preset}
                      type="button"
                      onClick={() => {
                        setError(null);
                        setFormValues((prev) => ({ ...prev, [item.key]: preset }));
                      }}
                      className={`px-2.5 py-1.5 rounded-lg text-xs font-mono font-semibold border transition-all duration-150 cursor-pointer hover:-translate-y-0.5 active:scale-95 ${
                        isSelected
                          ? 'bg-primary text-white border-primary shadow-sm shadow-primary/25'
                          : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container hover:border-primary/30'
                      }`}
                    >
                      {preset}
                    </button>
                  );
                })}
              </div>
            )}
            <input
              type="text"
              required={
                item.category !== 'EMAIL_SMTP' &&
                (item.category !== 'PHARMACY_PROFILE' || item.key === 'PharmacyName') &&
                item.key !== 'ReceiptGreetingMessage' &&
                item.key !== 'ReceiptUsageNote'
              }
              aria-label={labelText}
              value={currentInput}
              onChange={(e) => {
                setError(null);
                setFormValues((prev) => ({ ...prev, [item.key]: e.target.value }));
              }}
              className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
            />
          </>
        )}

        {item.valueType === 'secret' && (
          <div className="space-y-2">
            <div className="flex items-center gap-2">
              <div className="relative flex-1">
                <KeyRound className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2" />
                <input
                  type="password"
                  autoComplete="new-password"
                  aria-label={labelText}
                  placeholder={
                    isClearingThisSecret
                      ? 'Sẽ xóa khi lưu'
                      : item.hasSecretValue
                        ? `Đã lưu (${item.value})`
                        : 'Nhập mật khẩu mới...'
                  }
                  value={currentInput}
                  onChange={(e) => {
                    setError(null);
                    setClearSecretKeys((prev) => ({ ...prev, [item.key]: false }));
                    setFormValues((prev) => ({ ...prev, [item.key]: e.target.value }));
                  }}
                  className="w-full pl-10 pr-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
                />
              </div>
              {item.hasSecretValue && !isClearingThisSecret && (
                <button
                  type="button"
                  onClick={() => {
                    setError(null);
                    setClearSecretKeys((prev) => ({ ...prev, [item.key]: true }));
                    setFormValues((prev) => ({ ...prev, [item.key]: '' }));
                  }}
                  className="inline-flex items-center gap-1.5 px-3 py-2.5 rounded-xl border border-border-hairline text-sm font-semibold text-red-600 hover:bg-red-50 transition-all duration-150 cursor-pointer active:scale-95 shrink-0"
                  title="Xóa"
                >
                  <Trash2 className="w-4 h-4" />
                  Xóa
                </button>
              )}
            </div>
          </div>
        )}
      </div>
    );
  };

  return (
    <div className="space-y-6 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <h2 className="font-headline text-2xl sm:text-[26px] font-bold tracking-tight text-on-surface">
          Quản lý Cấu hình
        </h2>

        <div className="flex items-center gap-2">
          <div className="hidden md:flex items-center gap-2 text-xs sm:text-sm font-medium text-on-surface-variant bg-surface-lowest border border-border-hairline rounded-xl px-3.5 py-2 shadow-clinical transition-all duration-200 hover:border-primary/30 hover:shadow-sm">
            <ShieldCheck className="w-4 h-4 text-primary shrink-0" />
            <span>Chỉ Admin</span>
          </div>
        </div>
      </div>

      {/* Segmented Tab Bar: 5 nhóm chính */}
      <div className="bg-surface-lowest border border-border-hairline rounded-2xl p-1.5 inline-flex flex-wrap items-center gap-1.5 shadow-clinical">
        {GROUP_META.map((group) => {
          const isActive = activeGroup === group.code;
          return (
            <button
              key={group.code}
              type="button"
              onClick={() => handleSelectGroup(group.code)}
              className={`inline-flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-semibold transition-all duration-200 cursor-pointer active:scale-[0.98] ${
                isActive
                  ? 'bg-primary text-white shadow-md shadow-primary/20'
                  : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
              }`}
            >
              {group.icon}
              <span>{group.title}</span>
            </button>
          );
        })}
      </div>

      <FormErrorBanner
        message={
          error ??
          (isError
            ? queryError instanceof ApiError || queryError instanceof Error
              ? `Không thể tải cấu hình hệ thống: ${queryError.message}`
              : 'Không thể tải cấu hình hệ thống từ máy chủ.'
            : null)
        }
      />

      {isError && !isLoading && (
        <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 flex items-center justify-between gap-3">
          <span className="text-xs text-outline">
            Vui lòng kiểm tra máy chủ Pharmacy.WebApi đã được khởi động lại với bản build mới nhất chưa.
          </span>
          <button
            type="button"
            onClick={() => refetch()}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container shrink-0"
          >
            <RotateCcw className="w-3.5 h-3.5" />
            Tải lại
          </button>
        </div>
      )}

      {showSystemSettingsForm && (
        <form
          id="system-settings-form"
          key={activeGroup}
          onSubmit={(e) => {
            e.preventDefault();
            triggerSave();
          }}
          className="space-y-6 animate-fade-slide-in"
        >
        {isLoading ? (
          <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical p-10 text-center text-sm text-outline">
            Đang tải cấu hình hệ thống...
          </div>
        ) : (
          visibleCategories.map((cat) => {
            const catItems =
              snapshot?.items.filter((i) => i.category === cat.code && !HIDDEN_SETTING_KEYS.has(i.key)) ?? [];
            if (catItems.length === 0) return null;

            const itemByKey = new Map(catItems.map((i) => [i.key, i]));
            const groups = GROUPED_FIELDS[cat.code] ?? [];
            const groupedKeys = new Set(groups.flatMap((g) => g.keys));
            const ungroupedItems = catItems.filter((i) => !groupedKeys.has(i.key));

            return (
              <section
                key={cat.code}
                className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden transition-all duration-300 hover:shadow-md hover:border-primary/20"
              >
                {(visibleCategories.length > 1 || showVietQrSection) && (
                  <div className="px-6 py-4 bg-gradient-to-r from-surface-base/80 to-surface-lowest border-b border-border-hairline flex items-center gap-3">
                    <div className="w-9 h-9 rounded-xl bg-primary/10 flex items-center justify-center shrink-0 transition-transform duration-200 hover:scale-105">
                      {cat.icon}
                    </div>
                    <div className="min-w-0">
                      <h3 className="font-headline text-base sm:text-lg font-bold text-on-surface">{cat.title}</h3>
                    </div>
                  </div>
                )}

                <div className="p-6 space-y-6">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-x-8 gap-y-6">
                  {ungroupedItems.map((item) => {
                    const isModified = isItemModified(item);
                    return (
                      <div
                        key={item.key}
                        className={`flex flex-col justify-between gap-3 rounded-xl p-3.5 -m-1.5 transition-all duration-200 hover:bg-surface-base/60 focus-within:bg-primary/[0.03] focus-within:ring-1 focus-within:ring-primary/20 ${
                          isModified ? 'border-l-[3px] border-amber-500 bg-amber-50/40' : ''
                        }`}
                      >
                        <div className="flex items-center justify-between gap-2">
                          <h4 className="font-headline text-[15px] font-bold text-on-surface">
                            {getShortLabel(item)}
                          </h4>
                          {isModified && (
                            <span className="inline-flex items-center gap-1.5 text-xs font-semibold px-2.5 py-0.5 rounded-full shrink-0 bg-amber-500/15 text-amber-700">
                              <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                              Chưa lưu
                            </span>
                          )}
                        </div>
                        {renderSettingControl(item)}
                      </div>
                    );
                  })}

                  {groups.map((group) => {
                    const groupItems = group.keys
                      .map((k) => itemByKey.get(k))
                      .filter((x): x is SystemSettingItemDto => Boolean(x));
                    if (groupItems.length === 0) return null;
                    const groupModified = groupItems.some(isItemModified);

                    return (
                      <div
                        key={group.id}
                        className={`md:col-span-2 rounded-2xl border border-border-hairline bg-surface-base/35 p-4 sm:p-5 space-y-4 transition-all duration-200 hover:border-primary/30 ${
                          groupModified ? 'border-l-[3px] border-l-amber-500 bg-amber-50/30' : ''
                        }`}
                      >
                        <div className="flex items-center justify-between gap-2 border-b border-border-hairline pb-2.5">
                          <h4 className="font-headline text-[15px] font-bold text-on-surface">{group.title}</h4>
                          {groupModified && (
                            <span className="inline-flex items-center gap-1.5 text-xs font-semibold px-2.5 py-0.5 rounded-full shrink-0 bg-amber-500/15 text-amber-700">
                              <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                              Chưa lưu
                            </span>
                          )}
                        </div>
                        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                          {groupItems.map((subItem) => (
                            <div key={subItem.key} className="space-y-2 sm:col-span-1 lg:col-span-2">
                              <label className="block text-sm font-semibold text-on-surface">
                                {getShortLabel(subItem)}
                              </label>
                              {renderSettingControl(subItem)}
                            </div>
                          ))}
                        </div>
                      </div>
                    );
                  })}
                </div>

                {cat.code === 'PRINT_PERIPHERALS' && (
                  <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
                    <div className="flex items-center justify-between border-b border-border-hairline pb-3">
                      <div>
                        <h4 className="font-headline text-[15px] font-bold text-on-surface">
                          Xem trước trực tiếp Mẫu hóa đơn &amp; Tem nhãn mã vạch
                        </h4>
                      </div>
                      <span className="text-xs font-mono font-semibold px-3 py-1 rounded-lg bg-primary/10 text-primary">
                        {formValues['ReceiptPaperSize'] || 'K80'} • Tem {formValues['BarcodeLabelSize'] || '35x22'}mm
                      </span>
                    </div>

                    <div className="grid grid-cols-1 lg:grid-cols-2 gap-5 items-start">
                      {/* Receipt Preview */}
                      <div className="bg-surface-base rounded-lg border border-border-hairline p-4 flex flex-col items-center">
                        <div className="text-[11px] font-semibold text-outline mb-2 self-start">
                          Mẫu hóa đơn ({formValues['ReceiptPaperSize'] || 'K80'})
                        </div>
                        <div
                          className={`bg-white border border-dashed border-outline-variant rounded-md p-3 text-[11px] text-on-surface shadow-sm space-y-2 transition-all ${
                            (formValues['ReceiptPaperSize'] || 'K80') === 'K58'
                              ? 'w-[220px]'
                              : (formValues['ReceiptPaperSize'] || 'K80') === 'A5'
                                ? 'w-full max-w-[380px]'
                                : 'w-[290px]'
                          }`}
                        >
                          <div className="text-center border-b border-dashed border-outline-variant pb-1.5">
                            <div className="font-bold text-primary uppercase text-xs">
                              {formValues['PharmacyName'] || 'PharmCare Pro — Nhà thuốc GPP'}
                            </div>
                            <div className="text-[10px] text-outline">HÓA ĐƠN BÁN LẺ • HD-DEMO-001</div>
                          </div>
                          <div className="space-y-1 text-[10px]">
                            <div className="flex justify-between">
                              <span>Panadol Extra (Hộp) × 1</span>
                              <span className="font-mono font-semibold">35.000đ</span>
                            </div>
                            <div className="flex justify-between font-bold border-t border-surface-container pt-1">
                              <span>TỔNG CỘNG:</span>
                              <span className="font-mono text-primary">35.000đ</span>
                            </div>
                          </div>
                          {formValues['ShowPaymentQrOnReceipt'] !== 'false' && (
                            <div className="border-t border-dashed border-outline-variant pt-2 flex flex-col items-center gap-1">
                              <div className="w-14 h-14 rounded border border-border-hairline bg-surface-base flex items-center justify-center">
                                <QrCode className="w-10 h-10 text-on-surface" />
                              </div>
                              <span className="text-[9px] text-outline">Quét mã VietQR để thanh toán</span>
                            </div>
                          )}
                          {(formValues['ReceiptUsageNote'] ?? '').trim() && (
                            <div className="border-t border-dashed border-outline-variant pt-1.5 text-[9.5px] text-amber-800 bg-amber-50/70 rounded px-2 py-1 leading-snug">
                              <strong>Lưu ý HDSD:</strong> {formValues['ReceiptUsageNote']}
                            </div>
                          )}
                          {(formValues['ReceiptGreetingMessage'] ?? '').trim() && (
                            <div className="text-center text-[10px] italic text-outline pt-0.5">
                              {formValues['ReceiptGreetingMessage']}
                            </div>
                          )}
                        </div>
                      </div>

                      {/* Barcode Label & Hardware Summary */}
                      <div className="space-y-4">
                        <div className="bg-surface-base rounded-lg border border-border-hairline p-4 flex flex-col items-center">
                          <div className="text-[11px] font-semibold text-outline mb-2 self-start">
                            Tem nhãn mã vạch ({formValues['BarcodeLabelSize'] || '35x22'} mm)
                          </div>
                          <div
                            className={`bg-white border border-border-hairline rounded p-2.5 shadow-sm flex flex-col justify-between text-on-surface transition-all ${
                              (formValues['BarcodeLabelSize'] || '35x22') === '50x30'
                                ? 'w-[250px] min-h-[120px]'
                                : (formValues['BarcodeLabelSize'] || '35x22') === '40x30'
                                  ? 'w-[215px] min-h-[115px]'
                                  : (formValues['BarcodeLabelSize'] || '35x22') === '30x20'
                                    ? 'w-[175px] min-h-[90px]'
                                    : 'w-[195px] min-h-[100px]'
                            }`}
                          >
                            {formValues['BarcodeShowDrugName'] !== 'false' && (
                              <div className="font-bold text-[11px] leading-tight truncate">
                                Paracetamol 500mg (Hộp 10 vỉ)
                              </div>
                            )}
                            {formValues['BarcodeShowCode'] !== 'false' && (
                              <div className="my-1.5 flex flex-col items-center">
                                <div className="flex items-stretch gap-[1.5px] h-7">
                                  {[2, 1, 3, 1, 2, 1, 1, 3, 2, 1, 2, 1, 3, 1, 2, 2, 1, 3, 1, 2].map((w, idx) => (
                                    <span
                                      key={idx}
                                      className="bg-on-surface inline-block"
                                      style={{ width: `${w}px` }}
                                    />
                                  ))}
                                </div>
                                <span className="font-mono text-[9px] tracking-widest mt-0.5">8934567890123</span>
                              </div>
                            )}
                            <div className="flex items-center justify-between text-[10px] gap-2 pt-0.5 border-t border-surface-container">
                              {formValues['BarcodeShowPrice'] !== 'false' ? (
                                <span className="font-mono font-bold text-primary">45.000đ</span>
                              ) : (
                                <span />
                              )}
                              {formValues['BarcodeShowExpiryDate'] !== 'false' && (
                                <span className="font-mono text-[9px] text-outline">HSD: 12/2027</span>
                              )}
                            </div>
                          </div>
                        </div>

                      </div>
                    </div>
                  </div>
                )}

                {cat.code === 'AUDIT_LOG' && <AuditLogPanel />}

                {cat.code === 'BACKUP_RESTORE' && <BackupRestorePanel />}
                </div>
              </section>
            );
          })
        )}
        </form>
      )}

      {showVietQrSection && (
        <section className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden animate-fade-slide-in transition-all duration-300 hover:shadow-md hover:border-primary/20">
          <div className="px-6 py-4 bg-gradient-to-r from-surface-base/80 to-surface-lowest border-b border-border-hairline flex items-center gap-3">
            <div className="w-9 h-9 rounded-xl bg-primary/10 flex items-center justify-center shrink-0">
              <QrCode className="w-5 h-5 text-primary" />
            </div>
            <div className="min-w-0">
              <h3 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                Thanh toán VietQR
              </h3>
            </div>
          </div>
          <div className="p-6">
            <VietQrSettingsPanel />
          </div>
        </section>
      )}

      {showSystemSettingsForm && (
        <div
          className={`bg-surface-lowest rounded-2xl border p-4 sm:px-6 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 transition-all duration-300 ${
            hasChanges
              ? 'sticky bottom-3 z-20 border-primary/40 shadow-lg ring-1 ring-primary/15'
              : 'border-border-hairline shadow-clinical'
          }`}
        >
          <div className="flex flex-wrap items-center gap-2 text-sm text-on-surface-variant">
            <Clock className="w-4 h-4 text-primary shrink-0" />
            <span>
              Cập nhật gần nhất:{' '}
              <strong className="text-on-surface">
                {snapshot?.lastUpdatedByName ? `${snapshot.lastUpdatedByName} — ` : ''}
                {formatDateTimeVi(snapshot?.lastUpdatedAt ?? null)}
              </strong>
            </span>
            {hasChanges && (
              <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-amber-500/15 text-amber-700">
                <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                {modifiedCount} thay đổi chưa lưu
              </span>
            )}
          </div>

          <div className="flex items-center gap-2.5">
            <button
              type="submit"
              form="system-settings-form"
              disabled={isLoading || saveMutation.isPending || !hasChanges}
              className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-primary text-white text-sm font-semibold hover:bg-primary/90 hover:-translate-y-0.5 hover:shadow-md hover:shadow-primary/25 active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed disabled:hover:translate-y-0 disabled:hover:shadow-none transition-all duration-200 cursor-pointer"
            >
              <Save className="w-4 h-4" />
              {saveMutation.isPending ? 'Đang lưu...' : 'Lưu cấu hình'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
