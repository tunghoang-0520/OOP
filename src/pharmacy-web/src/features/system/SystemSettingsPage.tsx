import { useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  BadgePercent,
  Building2,
  Clock,
  Cpu,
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
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { Modal } from '../../components/ui/Modal';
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
  FEFO: 'FEFO — Hết hạn trước xuất trước (Khuyến nghị GPP)',
  FIFO: 'FIFO — Nhập trước xuất trước',
  ROUND_UP: 'ROUND_UP — Làm tròn lên số nguyên gần nhất',
  ROUND_NEAREST: 'ROUND_NEAREST — Làm tròn chuẩn (0.5 lên 1)',
  NONE: 'NONE — Không tự làm tròn (chặn nếu lẻ)',
  K80: 'K80 — Khổ giấy nhiệt 80mm (Chuẩn quầy POS)',
  K58: 'K58 — Khổ giấy nhiệt 58mm (Máy in mini / cầm tay)',
  A5: 'A5 — Khổ giấy văn phòng 148×210mm (Hóa đơn chi tiết)',
  '35x22': '35 × 22 mm — Tem đôi 2 tem/hàng (Chuẩn dán vỉ/hộp thuốc)',
  '40x30': '40 × 30 mm — Tem tiêu chuẩn (Hộp thuốc vừa)',
  '50x30': '50 × 30 mm — Tem lớn (Hiển thị đầy đủ giá, HSD, mã vạch)',
  '30x20': '30 × 20 mm — Tem nhỏ (Dán vỉ thuốc / tuýp nhỏ)',
  EMAIL: 'Email (SMTP) — Gửi qua hộp thư điện tử',
  SMS: 'SMS — Tin nhắn điện thoại (Demo)',
  APP: 'App Authenticator — Ứng dụng xác thực',
  TELEGRAM: 'Telegram Bot — Gửi cảnh báo qua Telegram Chat ID',
  ZALO: 'Zalo OA — Gửi cảnh báo qua Zalo chính thức',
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
  subtitle: string;
  icon: React.ReactNode;
}[] = [
  {
    code: 'PHARMACY_PROFILE',
    title: 'Định danh, Pháp lý GPP',
    subtitle: 'Tên nhà thuốc, địa chỉ, hotline, email, logo, mã số thuế, GPKD, chứng nhận GPP, dược sĩ phụ trách',
    icon: <Building2 className="w-4 h-4 text-primary" />,
  },
  {
    code: 'INVENTORY_RULES',
    title: 'Quy tắc Kho, Cảnh báo Dược phẩm',
    subtitle: 'Khóa xuất bán cận hạn, định mức Min/Max mặc định, FEFO/FIFO, đơn vị chuẩn, làm tròn bán lẻ',
    icon: <PackageCheck className="w-4 h-4 text-primary" />,
  },
  {
    code: 'PRINT_PERIPHERALS',
    title: 'Mẫu in, Thiết bị ngoại vi',
    subtitle: 'Khổ giấy in bill (K80, K58, A5), lời chào, lưu ý HDSD, QR thanh toán, tem mã vạch, cổng phần cứng',
    icon: <Printer className="w-4 h-4 text-primary" />,
  },
  {
    code: 'SALES_PRICING_TAX',
    title: 'Bán hàng, Giá, Thuế',
    subtitle: 'Chính sách lợi nhuận biên, quyền giảm giá tại quầy, thuế suất VAT, quy tắc đổi trả, tích điểm',
    icon: <BadgePercent className="w-4 h-4 text-primary" />,
  },
  {
    code: 'BUSINESS',
    title: 'Nghiệp vụ, Cảnh báo',
    subtitle: 'Ngưỡng cận hạn FEFO, hiệu lực đơn thuốc, thời hạn hủy chứng từ, đổi trả',
    icon: <SlidersHorizontal className="w-4 h-4 text-primary" />,
  },
  {
    code: 'LOYALTY_DISCOUNT',
    title: 'Ưu đãi, Giảm giá mặc định',
    subtitle: 'Ngưỡng và hạn mức chiết khấu cho chiến lược đơn hàng lớn (BULK_ORDER)',
    icon: <Percent className="w-4 h-4 text-primary" />,
  },
  {
    code: 'EMAIL_SMTP',
    title: 'Email SMTP, OTP (Mô phỏng)',
    subtitle: 'Cấu hình thông số SMTP dự phòng; hiện tại cả Email và SĐT (SMS) đều gửi OTP mô phỏng',
    icon: <Mail className="w-4 h-4 text-primary" />,
  },
  {
    code: 'SYSTEM',
    title: 'Kỹ thuật, Hệ thống',
    subtitle: 'Timeout truy vấn SQL Server và thư mục ghi nhật ký vận hành',
    icon: <Cpu className="w-4 h-4 text-primary" />,
  },
  {
    code: 'SECURITY_ACCESS',
    title: 'Bảo mật, Kiểm soát truy cập',
    subtitle: 'Khóa tài khoản tự động, độ phức tạp mật khẩu, giới hạn IP/thiết bị quầy, xác thực 2FA/OTP',
    icon: <ShieldCheck className="w-4 h-4 text-primary" />,
  },
  {
    code: 'AUDIT_LOG',
    title: 'Nhật ký, Giám sát (Audit Log)',
    subtitle: 'Thời gian lưu trữ nhật ký hệ thống (Log Retention) và cấu hình cảnh báo bất thường tức thì',
    icon: <FileSearch className="w-4 h-4 text-primary" />,
  },
  {
    code: 'BACKUP_RESTORE',
    title: 'Sao lưu, Phục hồi (Backup, Restore)',
    subtitle: 'Chính sách xoay vòng bản sao lưu, mã hóa AES-256 và kiểm soát quyền Super Admin khi Restore',
    icon: <DatabaseBackup className="w-4 h-4 text-primary" />,
  },
];

function formatDateTimeVi(iso: string | null): string {
  if (!iso) return 'Chưa có lịch sử cập nhật trên DB (đang dùng mặc định)';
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
    title: 'Thông tin Nhà thuốc',
    icon: <Building2 className="w-3.5 h-3.5" />,
    categories: ['PHARMACY_PROFILE'],
  },
  {
    code: 'PRINT_PERIPHERALS',
    title: 'Mẫu in, Thiết bị',
    icon: <Printer className="w-3.5 h-3.5" />,
    categories: ['PRINT_PERIPHERALS'],
  },
  {
    code: 'INVENTORY_BUSINESS',
    title: 'Kho, Nghiệp vụ Dược',
    icon: <PackageCheck className="w-3.5 h-3.5" />,
    categories: ['INVENTORY_RULES', 'BUSINESS'],
  },
  {
    code: 'SALES_VIETQR',
    title: 'Bán hàng, Ưu đãi, VietQR',
    icon: <QrCode className="w-3.5 h-3.5" />,
    categories: ['SALES_PRICING_TAX', 'LOYALTY_DISCOUNT'],
    includesVietQr: true,
  },
  {
    code: 'SYSTEM_SECURITY',
    title: 'Hệ thống, Bảo mật, Dữ liệu',
    icon: <ShieldCheck className="w-3.5 h-3.5" />,
    categories: ['SECURITY_ACCESS', 'EMAIL_SMTP', 'SYSTEM', 'AUDIT_LOG', 'BACKUP_RESTORE'],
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
  const [confirmResetOpen, setConfirmResetOpen] = useState(false);
  const initializedRef = useRef(false);
  const lastSavedSecretInputsRef = useRef<Record<string, string>>({});
  const autoSaveTimerRef = useRef<number | null>(null);

  const clearAutoSaveTimer = () => {
    if (autoSaveTimerRef.current !== null) {
      window.clearTimeout(autoSaveTimerRef.current);
      autoSaveTimerRef.current = null;
    }
  };

  useEffect(() => {
    return () => clearAutoSaveTimer();
  }, []);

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

  const resetMutation = useMutation({
    mutationFn: () => apiPost<SystemSettingsSnapshotDto>('/api/system-settings/reset', {}),
    onSuccess: (defaultSnapshot) => {
      setError(null);
      setConfirmResetOpen(false);
      initializedRef.current = false;
      qc.setQueryData(['system-settings'], defaultSnapshot);
      toast.success('Đã khôi phục toàn bộ cấu hình về giá trị mặc định.');
      invalidateRelatedQueries(false);
    },
    onError: (e) => {
      setConfirmResetOpen(false);
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể khôi phục cấu hình mặc định.');
    },
  });

  const executeSave = (
    valuesOverride?: ConfigFormState,
    clearSecretsOverride?: Record<string, boolean>,
    silentValidation = false
  ) => {
    clearAutoSaveTimer();
    const targetValues = valuesOverride ?? formValues;
    const targetClearSecrets = clearSecretsOverride ?? clearSecretKeys;
    const { payload, validationError } = buildPayload(targetValues, targetClearSecrets);
    if (validationError || !payload) {
      if (validationError && !silentValidation) {
        setError(validationError);
      }
      return;
    }
    const secretSnapshot: Record<string, string> = {};
    for (const item of snapshot?.items ?? []) {
      if (item.valueType === 'secret') {
        const val = (targetValues[item.key] ?? '').trim();
        if (val.length > 0) secretSnapshot[item.key] = val;
      }
    }
    lastSavedSecretInputsRef.current = secretSnapshot;
    setError(null);
    saveMutation.mutate(payload);
  };

  const triggerSave = () => {
    executeSave(undefined, undefined, false);
  };

  const scheduleAutoSave = (
    nextValues: ConfigFormState,
    nextClearSecrets: Record<string, boolean> = clearSecretKeys
  ) => {
    clearAutoSaveTimer();
    autoSaveTimerRef.current = window.setTimeout(() => {
      autoSaveTimerRef.current = null;
      if (!saveMutation.isPending) {
        executeSave(nextValues, nextClearSecrets, true);
      }
    }, 650);
  };

  const commitImmediateChange = (
    nextValues: ConfigFormState,
    nextClearSecrets: Record<string, boolean> = clearSecretKeys
  ) => {
    clearAutoSaveTimer();
    if (!saveMutation.isPending) {
      executeSave(nextValues, nextClearSecrets, false);
    } else {
      scheduleAutoSave(nextValues, nextClearSecrets);
    }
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

  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Cấu hình</h2>

        <div className="flex items-center gap-2">
          <div className="hidden md:flex items-center gap-1.5 text-[11px] text-outline bg-surface-lowest border border-border-hairline rounded-lg px-3 py-2">
            <ShieldCheck className="w-4 h-4 text-primary shrink-0" />
            <span>Chỉ Admin</span>
          </div>
        </div>
      </div>

      {/* Segmented Tab Bar: 5 nhóm chính */}
      <div className="bg-surface-lowest border border-border-hairline rounded-xl p-1 inline-flex flex-wrap items-center gap-1 shadow-clinical">
        {GROUP_META.map((group) => {
          const isActive = activeGroup === group.code;
          return (
            <button
              key={group.code}
              type="button"
              onClick={() => handleSelectGroup(group.code)}
              className={`inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                isActive
                  ? 'bg-primary text-white shadow-sm'
                  : 'text-outline hover:text-on-surface hover:bg-surface-container/60'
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
          onSubmit={(e) => {
            e.preventDefault();
            triggerSave();
          }}
          className="space-y-6"
        >
        {isLoading ? (
          <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-8 text-center text-xs text-outline">
            Đang tải cấu hình hệ thống...
          </div>
        ) : (
          visibleCategories.map((cat) => {
            const catItems =
              snapshot?.items.filter((i) => i.category === cat.code && i.key !== 'PharmacyLogoUrl') ?? [];
            if (catItems.length === 0) return null;

            return (
              <section
                key={cat.code}
                className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden"
              >
                <div className="px-5 py-3.5 bg-surface-base/50 border-b border-border-hairline flex items-center gap-2.5">
                  <div className="w-7 h-7 rounded-lg bg-primary/10 flex items-center justify-center shrink-0">
                    {cat.icon}
                  </div>
                  <div className="min-w-0">
                    <h3 className="font-headline text-sm font-bold text-on-surface">{cat.title}</h3>
                    <p className="text-[11px] text-outline truncate">{cat.subtitle}</p>
                  </div>
                </div>

                <div className="p-5 space-y-5">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-x-8 gap-y-5">
                  {catItems.map((item) => {
                    const currentInput = formValues[item.key] ?? '';
                    const isClearingThisSecret = Boolean(clearSecretKeys[item.key]);
                    const isModified =
                      item.valueType === 'secret'
                        ? currentInput.trim().length > 0 || isClearingThisSecret
                        : currentInput.trim() !== item.value;
                    const isDefault =
                      item.valueType === 'secret'
                        ? !item.hasSecretValue && item.defaultValue === '(Trống)'
                        : item.value === item.defaultValue;

                    return (
                      <div
                        key={item.key}
                        className={`flex flex-col justify-between gap-2.5 transition-colors ${
                          isModified ? 'border-l-2 border-amber-500 pl-3 -ml-3' : ''
                        }`}
                      >
                        <div className="space-y-1">
                          <div className="flex items-center justify-between gap-2">
                            <h4 className="font-headline text-[13px] font-bold text-on-surface">{item.label}</h4>
                            {(isModified || !isDefault) && (
                              <span
                                className={`text-[10px] font-semibold px-2 py-0.5 rounded-full shrink-0 ${
                                  isModified
                                    ? 'bg-amber-500/15 text-amber-700'
                                    : 'bg-primary/10 text-primary'
                                }`}
                              >
                                {isModified ? 'Chưa lưu' : 'Đã tùy chỉnh'}
                              </span>
                            )}
                          </div>
                          <p className="text-[11px] text-outline leading-relaxed">{item.description}</p>
                        </div>

                        <div className="space-y-2.5">
                          {item.valueType === 'number' && PRESET_OPTIONS[item.key] && (
                            <div className="flex flex-wrap items-center gap-1.5">
                              <span className="text-[11px] text-outline mr-1">Chọn nhanh:</span>
                              {PRESET_OPTIONS[item.key].map((preset) => {
                                const isSelected = currentInput.trim() === String(preset);
                                return (
                                  <button
                                    key={preset}
                                    type="button"
                                    onClick={() => {
                                      setError(null);
                                      const nextValues = { ...formValues, [item.key]: String(preset) };
                                      setFormValues(nextValues);
                                      commitImmediateChange(nextValues);
                                    }}
                                    className={`px-2.5 py-1 rounded-md text-[11px] font-semibold border transition-colors ${
                                      isSelected
                                        ? 'bg-primary text-white border-primary'
                                        : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container'
                                    }`}
                                  >
                                    {formatPresetLabel(preset, item.unit)}
                                  </button>
                                );
                              })}
                            </div>
                          )}

                          {item.valueType === 'number' && (
                            <>
                              <div className="flex items-center gap-2">
                                <input
                                  type="number"
                                  min={item.minValue ?? undefined}
                                  max={item.maxValue ?? undefined}
                                  step={1}
                                  required
                                  aria-label={item.label}
                                  value={currentInput}
                                  onChange={(e) => {
                                    setError(null);
                                    const nextValues = { ...formValues, [item.key]: e.target.value };
                                    setFormValues(nextValues);
                                    scheduleAutoSave(nextValues);
                                  }}
                                  onBlur={() => {
                                    if (hasChanges && !saveMutation.isPending) {
                                      executeSave(undefined, undefined, true);
                                    }
                                  }}
                                  className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono font-semibold text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30 focus:border-primary"
                                />
                                {item.unit && (
                                  <span className="text-xs font-medium text-outline bg-surface-container px-3 py-2 rounded-lg shrink-0">
                                    {item.unit}
                                  </span>
                                )}
                              </div>
                              <div className="flex items-center justify-between text-[11px] text-outline">
                                <span>
                                  Giới hạn: {item.minValue?.toLocaleString('vi-VN')} – {item.maxValue?.toLocaleString('vi-VN')} {item.unit}
                                </span>
                                <span>
                                  Mặc định:{' '}
                                  <strong className="text-on-surface">
                                    {Number(item.defaultValue).toLocaleString('vi-VN')} {item.unit}
                                  </strong>
                                </span>
                              </div>
                            </>
                          )}

                          {item.valueType === 'select' && (
                            <>
                              <select
                                aria-label={item.label}
                                value={currentInput}
                                onChange={(e) => {
                                  setError(null);
                                  const nextValues = { ...formValues, [item.key]: e.target.value };
                                  setFormValues(nextValues);
                                  commitImmediateChange(nextValues);
                                }}
                                className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono font-semibold text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30 focus:border-primary"
                              >
                                {(item.options ?? []).map((opt) => (
                                  <option key={opt} value={opt}>
                                    {SELECT_OPTION_LABELS[opt] ?? opt}
                                  </option>
                                ))}
                              </select>
                              <div className="flex items-center justify-end text-[11px] text-outline">
                                <span>
                                  Mặc định: <strong className="text-on-surface font-mono">{item.defaultValue}</strong>
                                </span>
                              </div>
                            </>
                          )}

                          {item.valueType === 'boolean' && (
                            <div className="flex items-center justify-between bg-surface-base border border-border-hairline rounded-lg px-3 py-2.5">
                              <span className="text-xs font-semibold text-on-surface">
                                {currentInput === 'true' ? 'Đang bật' : 'Đang tắt'}
                              </span>
                              <button
                                type="button"
                                role="switch"
                                aria-checked={currentInput === 'true'}
                                onClick={() => {
                                  setError(null);
                                  const nextValues = {
                                    ...formValues,
                                    [item.key]: formValues[item.key] === 'true' ? 'false' : 'true',
                                  };
                                  setFormValues(nextValues);
                                  commitImmediateChange(nextValues);
                                }}
                                className={`relative inline-flex h-6 w-11 items-center rounded-full transition-colors ${
                                  currentInput === 'true' ? 'bg-primary' : 'bg-surface-container-high'
                                }`}
                              >
                                <span
                                  className={`inline-block h-4 w-4 transform rounded-full bg-white transition-transform ${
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
                                  <span className="text-[11px] text-outline mr-1">Chọn nhanh:</span>
                                  {TEXT_PRESET_OPTIONS[item.key].map((preset) => {
                                    const isSelected = currentInput.trim() === preset;
                                    return (
                                      <button
                                        key={preset}
                                        type="button"
                                        onClick={() => {
                                          setError(null);
                                          const nextValues = { ...formValues, [item.key]: preset };
                                          setFormValues(nextValues);
                                          commitImmediateChange(nextValues);
                                        }}
                                        className={`px-2 py-1 rounded-md text-[11px] font-mono font-semibold border transition-colors ${
                                          isSelected
                                            ? 'bg-primary text-white border-primary'
                                            : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container'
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
                                aria-label={item.label}
                                value={currentInput}
                                onChange={(e) => {
                                  setError(null);
                                  const nextValues = { ...formValues, [item.key]: e.target.value };
                                  setFormValues(nextValues);
                                  scheduleAutoSave(nextValues);
                                }}
                                onBlur={() => {
                                  if (hasChanges && !saveMutation.isPending) {
                                    executeSave(undefined, undefined, true);
                                  }
                                }}
                                className="w-full px-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30 focus:border-primary"
                              />
                              <div className="flex items-center justify-end text-[11px] text-outline">
                                <span>
                                  Mặc định: <strong className="text-on-surface font-mono">{item.defaultValue || '(Trống)'}</strong>
                                </span>
                              </div>
                            </>
                          )}

                          {item.valueType === 'secret' && (
                            <div className="space-y-2">
                              <div className="flex items-center gap-2">
                                <div className="relative flex-1">
                                  <KeyRound className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                                  <input
                                    type="password"
                                    autoComplete="new-password"
                                    aria-label={item.label}
                                    placeholder={
                                      isClearingThisSecret
                                        ? 'Sẽ xóa giá trị sau khi lưu'
                                        : item.hasSecretValue
                                          ? `Đã cấu hình (${item.value}) — nhập mới để thay thế`
                                          : 'Nhập giá trị mới...'
                                    }
                                    value={currentInput}
                                    onChange={(e) => {
                                      setError(null);
                                      const nextClearSecrets = { ...clearSecretKeys, [item.key]: false };
                                      const nextValues = { ...formValues, [item.key]: e.target.value };
                                      setClearSecretKeys(nextClearSecrets);
                                      setFormValues(nextValues);
                                      scheduleAutoSave(nextValues, nextClearSecrets);
                                    }}
                                    onBlur={() => {
                                      if (hasChanges && !saveMutation.isPending) {
                                        executeSave(undefined, undefined, true);
                                      }
                                    }}
                                    className="w-full pl-9 pr-3 py-2 rounded-lg border border-border-hairline bg-surface-base text-sm font-mono text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30 focus:border-primary"
                                  />
                                </div>
                                {item.hasSecretValue && !isClearingThisSecret && (
                                  <button
                                    type="button"
                                    onClick={() => {
                                      const nextClearSecrets = { ...clearSecretKeys, [item.key]: true };
                                      const nextValues = { ...formValues, [item.key]: '' };
                                      setClearSecretKeys(nextClearSecrets);
                                      setFormValues(nextValues);
                                      commitImmediateChange(nextValues, nextClearSecrets);
                                    }}
                                    className="inline-flex items-center gap-1 px-2.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-red-600 hover:bg-red-50 shrink-0"
                                    title="Xóa giá trị hiện tại"
                                  >
                                    <Trash2 className="w-3.5 h-3.5" />
                                    Xóa
                                  </button>
                                )}
                              </div>
                              <div className="flex items-center justify-between text-[11px] text-outline">
                                <span>
                                  Trạng thái:{' '}
                                  <strong className={item.hasSecretValue && !isClearingThisSecret ? 'text-primary' : 'text-outline'}>
                                    {isClearingThisSecret
                                      ? 'Sẽ xóa khi lưu'
                                      : item.hasSecretValue
                                        ? `Đã cấu hình (${item.value})`
                                        : 'Chưa cấu hình'}
                                  </strong>
                                </span>
                              </div>
                            </div>
                          )}
                        </div>
                      </div>
                    );
                  })}
                </div>

                {cat.code === 'PRINT_PERIPHERALS' && (
                  <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-4">
                    <div className="flex items-center justify-between border-b border-border-hairline pb-2.5">
                      <div>
                        <h4 className="font-headline text-sm font-bold text-on-surface">
                          Xem trước trực tiếp Mẫu hóa đơn &amp; Tem nhãn mã vạch
                        </h4>
                        <p className="text-[11px] text-outline">
                          Tự động cập nhật theo cấu hình khổ giấy, nội dung phiếu và thông số tem nhãn đang chọn ở trên.
                        </p>
                      </div>
                      <span className="text-[11px] font-mono font-semibold px-2.5 py-1 rounded-md bg-primary/10 text-primary">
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

                        <div className="bg-surface-base rounded-lg border border-border-hairline p-3.5 space-y-2">
                          <div className="text-[11px] font-semibold text-outline">Tóm tắt Cổng kết nối phần cứng</div>
                          <div className="grid grid-cols-2 gap-2 text-[11px]">
                            <div className="bg-white rounded border border-border-hairline px-2.5 py-1.5">
                              <div className="text-outline text-[10px]">Máy in hóa đơn</div>
                              <div className="font-mono font-semibold text-on-surface truncate">
                                {formValues['ReceiptPrinterPort'] || 'USB001'}
                              </div>
                            </div>
                            <div className="bg-white rounded border border-border-hairline px-2.5 py-1.5">
                              <div className="text-outline text-[10px]">Máy in tem mã vạch</div>
                              <div className="font-mono font-semibold text-on-surface truncate">
                                {formValues['BarcodePrinterPort'] || 'USB002'}
                              </div>
                            </div>
                            <div className="bg-white rounded border border-border-hairline px-2.5 py-1.5">
                              <div className="text-outline text-[10px]">Máy quét mã vạch</div>
                              <div className="font-mono font-semibold text-on-surface truncate">
                                {formValues['BarcodeScannerPort'] || 'HID_KEYBOARD'}
                              </div>
                            </div>
                            <div className="bg-white rounded border border-border-hairline px-2.5 py-1.5">
                              <div className="text-outline text-[10px]">Ngăn kéo đựng tiền</div>
                              <div className="font-mono font-semibold text-on-surface truncate">
                                {formValues['CashDrawerPort'] || 'RJ11_PRINTER'}
                              </div>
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

        <div
          className={`bg-surface-lowest rounded-xl border p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 transition-all ${
            hasChanges
              ? 'sticky bottom-3 z-20 border-primary/40 shadow-lg ring-1 ring-primary/15'
              : 'border-border-hairline shadow-clinical'
          }`}
        >
          <div className="flex flex-wrap items-center gap-2 text-xs text-outline">
            <Clock className="w-4 h-4 text-outline shrink-0" />
            <span>
              Cập nhật gần nhất:{' '}
              <strong className="text-on-surface">
                {snapshot?.lastUpdatedByName ? `${snapshot.lastUpdatedByName} — ` : ''}
                {formatDateTimeVi(snapshot?.lastUpdatedAt ?? null)}
              </strong>
            </span>
            {hasChanges && (
              <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-semibold bg-amber-500/15 text-amber-700">
                {modifiedCount} thay đổi chưa lưu
              </span>
            )}
          </div>

          <div className="flex items-center gap-2.5">
            <button
              type="button"
              onClick={() => setConfirmResetOpen(true)}
              disabled={isLoading || resetMutation.isPending || saveMutation.isPending}
              className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              Khôi phục mặc định
            </button>

            <button
              type="submit"
              disabled={isLoading || saveMutation.isPending || !hasChanges}
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
            >
              <Save className="w-3.5 h-3.5" />
              {saveMutation.isPending ? 'Đang lưu...' : 'Lưu cấu hình'}
            </button>
          </div>
        </div>
        </form>
      )}

      {showVietQrSection && (
        <section className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
          <div className="px-5 py-3.5 bg-surface-base/50 border-b border-border-hairline flex items-center gap-2.5">
            <div className="w-7 h-7 rounded-lg bg-primary/10 flex items-center justify-center shrink-0">
              <QrCode className="w-4 h-4 text-primary" />
            </div>
            <div className="min-w-0">
              <h3 className="font-headline text-sm font-bold text-on-surface">
                Thanh toán VietQR (Napas 247)
              </h3>
              <p className="text-[11px] text-outline truncate">
                Thiết lập tài khoản ngân hàng nhận tiền mặc định cho POS và xem trước mã QR chuẩn EMVCo offline
              </p>
            </div>
          </div>
          <div className="p-5">
            <VietQrSettingsPanel />
          </div>
        </section>
      )}

      <Modal
        open={confirmResetOpen}
        onClose={() => setConfirmResetOpen(false)}
        title="Khôi phục cấu hình mặc định?"
      >
        <div className="space-y-4">
          <p className="text-xs text-outline leading-relaxed">
            Toàn bộ tham số cấu hình hệ thống sẽ được đưa về giá trị mặc định ban đầu và áp dụng ngay lập tức.
          </p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setConfirmResetOpen(false)}
              className="px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container"
            >
              Hủy
            </button>
            <button
              type="button"
              onClick={() => resetMutation.mutate()}
              disabled={resetMutation.isPending}
              className="px-4 py-2 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary/90 disabled:opacity-50"
            >
              {resetMutation.isPending ? 'Đang khôi phục...' : 'Xác nhận khôi phục'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
