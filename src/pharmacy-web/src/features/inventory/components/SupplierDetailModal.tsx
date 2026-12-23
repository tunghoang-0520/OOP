import {
  Building2,
  CheckCircle2,
  Clock,
  CreditCard,
  Edit3,
  FileBarChart2,
  Hash,
  Mail,
  MapPin,
  Phone,
  UserCheck,
  Wallet,
} from 'lucide-react';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { cn } from '../../../lib/cn';
import { formatNumber, formatVnd } from '../../../lib/formatters';
import type { SupplierDto } from '../suppliers/supplierTypes';

export interface SupplierDetailModalProps {
  open: boolean;
  onClose: () => void;
  supplier: SupplierDto | null;
  totalPortfolioDebt: number;
  canEdit: boolean;
  onEdit: (supplier: SupplierDto) => void;
  onPayDebt: (supplierId: number) => void;
  onOpenBc02: () => void;
}

interface ContactItemProps {
  label: string;
  value: string;
  icon: React.ReactNode;
  mono?: boolean;
  fullWidth?: boolean;
}

function ContactItem({ label, value, icon, mono = false, fullWidth = false }: ContactItemProps) {
  return (
    <div
      className={cn(
        'rounded-lg border border-border-hairline bg-surface-lowest px-3 py-2.5 flex items-start gap-2.5',
        fullWidth && 'sm:col-span-2',
      )}
    >
      <div className="w-7 h-7 rounded-md bg-teal-50 text-primary flex items-center justify-center shrink-0 mt-0.5">
        {icon}
      </div>
      <div className="min-w-0">
        <div className="text-[10.5px] font-semibold uppercase tracking-wide text-outline">{label}</div>
        <div className={cn('text-xs font-semibold text-on-surface mt-0.5 break-words', mono && 'font-mono-data')}>
          {value}
        </div>
      </div>
    </div>
  );
}

/**
 * Detailed partner profile modal showing a supplier's debt share, payment term, and contact metadata.
 */
export function SupplierDetailModal({
  open,
  onClose,
  supplier,
  totalPortfolioDebt,
  canEdit,
  onEdit,
  onPayDebt,
  onOpenBc02,
}: SupplierDetailModalProps) {
  if (!supplier) return null;

  const hasDebt = supplier.currentDebt > 0;
  const debtSharePercent =
    totalPortfolioDebt > 0 ? Math.min(100, (supplier.currentDebt / totalPortfolioDebt) * 100) : 0;
  const termDays = supplier.paymentTermDays ?? 0;

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={`Hồ sơ Nhà cung cấp ${supplier.supplierCode}`}
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        {/* Partner header card */}
        <div className="rounded-xl border border-teal-200/80 bg-gradient-to-r from-teal-50/90 via-surface-low to-surface-lowest p-4 flex flex-wrap items-start justify-between gap-3">
          <div className="flex items-start gap-3 min-w-0 flex-1">
            <div className="w-11 h-11 rounded-xl bg-primary text-white flex items-center justify-center shrink-0 shadow-sm">
              <Building2 className="w-5 h-5" />
            </div>
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-mono-data text-sm font-bold text-primary">{supplier.supplierCode}</span>
                <StatusBadge
                  label={supplier.isActive ? 'Đang hợp tác' : 'Ngừng hợp tác'}
                  tone={supplier.isActive ? 'safe' : 'neutral'}
                  dot
                />
              </div>
              <h3 className="text-base font-bold text-on-surface mt-1 leading-snug">{supplier.supplierName}</h3>
              <div className="mt-1.5 flex flex-wrap items-center gap-2">
                <span
                  className={cn(
                    'inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full border text-[11px] font-semibold',
                    termDays === 0
                      ? 'bg-slate-100 text-slate-700 border-slate-200'
                      : termDays <= 30
                        ? 'bg-teal-50 text-teal-800 border-teal-200'
                        : 'bg-amber-50 text-amber-800 border-amber-200',
                  )}
                >
                  <Clock className="w-3 h-3" />
                  {termDays > 0 ? `Hạn thanh toán: ${termDays} ngày` : 'Thanh toán ngay'}
                </span>
              </div>
            </div>
          </div>
        </div>

        {/* Debt & portfolio share card */}
        <div
          className={cn(
            'rounded-xl border p-4 space-y-3',
            hasDebt ? 'border-rose-200/90 bg-rose-50/45' : 'border-emerald-200/90 bg-emerald-50/45',
          )}
        >
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2.5">
              <div
                className={cn(
                  'w-9 h-9 rounded-lg flex items-center justify-center',
                  hasDebt ? 'bg-rose-100 text-error' : 'bg-emerald-100 text-emerald-700',
                )}
              >
                {hasDebt ? <Wallet className="w-4 h-4" /> : <CheckCircle2 className="w-4 h-4" />}
              </div>
              <div>
                <div className="text-[10.5px] font-bold uppercase tracking-wider text-outline">
                  Dư nợ phải trả hiện tại
                </div>
                <div
                  className={cn(
                    'font-mono-data text-xl font-bold leading-tight',
                    hasDebt ? 'text-error' : 'text-emerald-700',
                  )}
                >
                  {formatVnd(supplier.currentDebt)}
                </div>
              </div>
            </div>

            <span
              className={cn(
                'inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-bold border',
                hasDebt
                  ? 'bg-white text-error border-rose-200'
                  : 'bg-white text-emerald-700 border-emerald-200',
              )}
            >
              {hasDebt ? 'Có công nợ cần theo dõi' : 'Đã sạch công nợ'}
            </span>
          </div>

          <div className="space-y-1.5">
            <div className="flex items-center justify-between text-[11px]">
              <span className="text-on-surface-variant font-medium">
                Tỷ trọng trên tổng dư nợ toàn hệ thống
              </span>
              <span className="font-mono-data font-bold text-on-surface">
                {formatNumber(Math.round(debtSharePercent * 10) / 10)}%
              </span>
            </div>
            <div className="h-2.5 rounded-full bg-white/80 border border-border-hairline overflow-hidden">
              <div
                className={cn(
                  'h-full rounded-full transition-all duration-300',
                  hasDebt ? 'bg-rose-500' : 'bg-emerald-500',
                )}
                style={{ width: `${hasDebt ? Math.max(4, debtSharePercent) : 0}%` }}
              />
            </div>
            <div className="text-[11px] text-outline font-mono-data">
              Tổng công nợ danh mục NCC: {formatVnd(totalPortfolioDebt)}
            </div>
          </div>
        </div>

        {/* Contact and tax details */}
        <div className="space-y-2">
          <div className="text-[11px] font-bold uppercase tracking-wider text-outline">
            Thông tin pháp lý &amp; Liên hệ
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
            <ContactItem
              label="Người liên hệ"
              value={supplier.contactPerson || 'Chưa cập nhật'}
              icon={<UserCheck className="w-3.5 h-3.5" />}
            />
            <ContactItem
              label="Số điện thoại"
              value={supplier.phoneNumber || 'Chưa cập nhật'}
              icon={<Phone className="w-3.5 h-3.5" />}
              mono
            />
            <ContactItem
              label="Mã số thuế (MST)"
              value={supplier.taxCode || 'Chưa cập nhật'}
              icon={<Hash className="w-3.5 h-3.5" />}
              mono
            />
            <ContactItem
              label="Email liên hệ"
              value={supplier.email || 'Chưa cập nhật'}
              icon={<Mail className="w-3.5 h-3.5" />}
            />
            <ContactItem
              label="Địa chỉ trụ sở / kho"
              value={supplier.address || 'Chưa cập nhật địa chỉ'}
              icon={<MapPin className="w-3.5 h-3.5" />}
              fullWidth
            />
          </div>
        </div>

        {/* Quick actions footer */}
        <div className="flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-border-hairline">
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => {
                onClose();
                onOpenBc02();
              }}
              className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface hover:border-primary hover:text-primary transition-colors cursor-pointer"
            >
              <FileBarChart2 className="w-3.5 h-3.5" /> Báo cáo BC02
            </button>
            {hasDebt && (
              <button
                type="button"
                onClick={() => {
                  onClose();
                  onPayDebt(supplier.id);
                }}
                className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg bg-rose-50 border border-rose-200 text-xs font-semibold text-error hover:bg-rose-100 transition-colors cursor-pointer"
              >
                <CreditCard className="w-3.5 h-3.5" /> Lập phiếu trả nợ
              </button>
            )}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={onClose}
              className="h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface-variant hover:bg-surface-low transition-colors cursor-pointer"
            >
              Đóng
            </button>
            {canEdit && (
              <button
                type="button"
                onClick={() => {
                  onClose();
                  onEdit(supplier);
                }}
                className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer shadow-sm"
              >
                <Edit3 className="w-3.5 h-3.5" /> Chỉnh sửa NCC
              </button>
            )}
          </div>
        </div>
      </div>
    </Modal>
  );
}
