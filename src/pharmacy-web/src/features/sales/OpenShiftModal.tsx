import { useEffect, useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  AlertTriangle,
  Banknote,
  Calculator,
  CheckCircle2,
  ChevronDown,
  ChevronUp,
  Clock,
  PlayCircle,
  RotateCcw,
  UserCheck,
} from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../../context/AuthContext';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { formatDateTime, formatVnd, toIsoDateInput, translateRole } from '../../lib/formatters';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { Modal } from '../../components/ui/Modal';
import { NumberInput } from '../../components/ui/NumberInput';
import type { WorkShiftDetailDto } from './ShiftManagementPage';

interface OpenShiftModalProps {
  open: boolean;
  onClose: () => void;
  onOpened?: (shift: WorkShiftDetailDto) => void;
}

const QUICK_CASH_PRESETS = [0, 500_000, 1_000_000, 2_000_000, 5_000_000] as const;

const VND_DENOMINATIONS = [
  500_000,
  200_000,
  100_000,
  50_000,
  20_000,
  10_000,
  5_000,
  2_000,
  1_000,
] as const;

const QUICK_NOTE_CHIPS = [
  'Nhận bàn giao đủ từ ca trước',
  'Đủ tiền lẻ đầu ca',
  'Bổ sung tiền lẻ từ quỹ',
] as const;

function createEmptyDenominations(): Record<number, number> {
  return Object.fromEntries(VND_DENOMINATIONS.map((d) => [d, 0]));
}

export function OpenShiftModal({ open, onClose, onOpened }: OpenShiftModalProps) {
  const qc = useQueryClient();
  const { user } = useAuth();

  const [openingCash, setOpeningCash] = useState<number>(0);
  const [openNotes, setOpenNotes] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [showDenomCalc, setShowDenomCalc] = useState(false);
  const [denominations, setDenominations] = useState<Record<number, number>>(createEmptyDenominations);
  const [nowText, setNowText] = useState(() => formatDateTime(new Date()));
  const hasUserEditedCashRef = useRef(false);

  const todayIso = toIsoDateInput(new Date());
  const { data: todayClosedShifts = [] } = useQuery({
    queryKey: ['shifts-closed-today', todayIso],
    queryFn: () =>
      apiGet<WorkShiftDetailDto[]>(
        `/api/shifts?fromDate=${todayIso}&toDate=${todayIso}&status=Closed`
      ),
    enabled: open,
  });

  const latestClosedShiftToday = useMemo(() => {
    if (todayClosedShifts.length === 0) return null;
    return todayClosedShifts[0];
  }, [todayClosedShifts]);

  // Reset form state each time modal opens
  useEffect(() => {
    if (!open) return;
    hasUserEditedCashRef.current = false;
    setOpeningCash(0);
    setOpenNotes('');
    setError(null);
    setShowDenomCalc(false);
    setDenominations(createEmptyDenominations());
    setNowText(formatDateTime(new Date()));
  }, [open]);

  // Pre-fill opening cash from previous closed shift today if user hasn't edited yet
  useEffect(() => {
    if (
      open &&
      !hasUserEditedCashRef.current &&
      latestClosedShiftToday &&
      latestClosedShiftToday.actualClosingCash !== null
    ) {
      setOpeningCash(latestClosedShiftToday.actualClosingCash);
    }
  }, [open, latestClosedShiftToday]);

  const handoverVariance = useMemo(() => {
    if (!latestClosedShiftToday || latestClosedShiftToday.actualClosingCash === null) {
      return null;
    }
    return openingCash - latestClosedShiftToday.actualClosingCash;
  }, [latestClosedShiftToday, openingCash]);

  const denomTotal = useMemo(() => {
    return VND_DENOMINATIONS.reduce((sum, denom) => sum + denom * (denominations[denom] || 0), 0);
  }, [denominations]);

  const openShiftMutation = useMutation({
    mutationFn: () =>
      apiPost<WorkShiftDetailDto>('/api/shifts/open', {
        openingCash,
        openNotes: openNotes.trim() || null,
      }),
    onSuccess: (opened) => {
      toast.success(`Đã mở ca ${opened.shiftCode} thành công.`);
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['shifts-history'] });
      onOpened?.(opened);
      onClose();
    },
    onError: (e) => {
      setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể mở ca làm việc.');
    },
  });

  const handleSelectCash = (val: number) => {
    hasUserEditedCashRef.current = true;
    setOpeningCash(Math.max(0, Math.round(val)));
    setError(null);
  };

  const handleDenomChange = (denom: number, count: number) => {
    const safeCount = Math.max(0, Math.floor(count || 0));
    const next = { ...denominations, [denom]: safeCount };
    setDenominations(next);
    const total = VND_DENOMINATIONS.reduce((sum, d) => sum + d * (next[d] || 0), 0);
    hasUserEditedCashRef.current = true;
    setOpeningCash(total);
    setError(null);
  };

  const handleAppendNote = (chip: string) => {
    setOpenNotes((prev) => {
      const trimmed = prev.trim();
      if (!trimmed) return chip;
      if (trimmed.includes(chip)) return prev;
      return `${trimmed}; ${chip}`;
    });
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (Number.isNaN(openingCash) || openingCash < 0) {
      setError('Tiền mặt đầu ca phải là số không âm.');
      return;
    }
    setError(null);
    openShiftMutation.mutate();
  };

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Mở ca làm việc POS"
      maxWidthClass="max-w-lg"
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        {error && <FormErrorBanner message={error} />}

        {/* Session & Cashier Context Strip */}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5 p-3 rounded-xl bg-surface-low/80 border border-border-hairline text-xs">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <UserCheck className="w-4 h-4" />
            </div>
            <div className="min-w-0">
              <div className="text-[11px] text-outline">Thu ngân mở ca</div>
              <div className="font-semibold text-on-surface truncate">
                {user?.fullName ?? 'Nhân viên POS'}
              </div>
              <div className="text-[11px] text-primary font-medium">
                {translateRole(user?.role)}
              </div>
            </div>
          </div>

          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-surface-container text-on-surface-variant flex items-center justify-center shrink-0">
              <Clock className="w-4 h-4" />
            </div>
            <div className="min-w-0">
              <div className="text-[11px] text-outline">Thời điểm mở ca</div>
              <div className="font-mono-data font-semibold text-on-surface">{nowText}</div>
              <div className="text-[11px] text-emerald-700 font-medium">Sẵn sàng nhận ca</div>
            </div>
          </div>
        </div>

        {/* Previous Shift Handover Banner */}
        {latestClosedShiftToday && latestClosedShiftToday.actualClosingCash !== null && (
          <div
            className={
              handoverVariance === 0
                ? 'p-3 rounded-xl bg-emerald-50/80 border border-emerald-200 text-emerald-950 text-xs space-y-1.5'
                : 'p-3 rounded-xl bg-amber-50 border border-amber-200 text-amber-950 text-xs space-y-1.5'
            }
          >
            <div className="flex items-center justify-between gap-2">
              <div className="flex items-center gap-1.5 font-semibold">
                {handoverVariance === 0 ? (
                  <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                ) : (
                  <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
                )}
                <span>Bàn giao từ ca trước ({latestClosedShiftToday.shiftCode})</span>
              </div>
              {handoverVariance === 0 ? (
                <span className="px-2 py-0.5 rounded-full bg-emerald-100 text-emerald-800 text-[11px] font-semibold">
                  Khớp két
                </span>
              ) : (
                <button
                  type="button"
                  onClick={() => handleSelectCash(latestClosedShiftToday.actualClosingCash ?? 0)}
                  className="inline-flex items-center gap-1 px-2 py-0.5 rounded-md bg-white border border-amber-300 text-amber-900 hover:bg-amber-100/70 text-[11px] font-semibold cursor-pointer transition-colors"
                >
                  <RotateCcw className="w-3 h-3" /> Lấy đúng số két
                </button>
              )}
            </div>
            <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] opacity-90">
              <span>
                Chốt bởi <strong>{latestClosedShiftToday.closedByUserName ?? '—'}</strong> lúc{' '}
                <span className="font-mono-data">{formatDateTime(latestClosedShiftToday.closedAt)}</span>
              </span>
              <span>
                Tiền chốt két:{' '}
                <strong className="font-mono-data">
                  {formatVnd(latestClosedShiftToday.actualClosingCash)}
                </strong>
              </span>
            </div>
            {handoverVariance !== null && handoverVariance !== 0 && (
              <div className="pt-1 border-t border-amber-200/80 text-[11px]">
                Tiền đầu ca đang lệch{' '}
                <strong className="font-mono-data">
                  {handoverVariance > 0 ? '+' : ''}
                  {formatVnd(handoverVariance)}
                </strong>{' '}
                so với két ca trước. Vui lòng kiểm tra lại hoặc ghi chú lý do bên dưới.
              </div>
            )}
          </div>
        )}

        {/* Opening Cash Input + Presets */}
        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <label htmlFor="pos-opening-cash" className="block text-xs font-semibold text-on-surface">
              Tiền mặt đầu ca (VNĐ) <span className="text-error">*</span>
            </label>
            <span className="text-xs font-mono-data font-bold text-primary">
              {formatVnd(openingCash)}
            </span>
          </div>

          <div className="relative">
            <Banknote className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
            <NumberInput
              id="pos-opening-cash"
              min={0}
              step={1000}
              value={openingCash}
              onValueChange={handleSelectCash}
              className="w-full h-11 pl-9 pr-14 rounded-xl border border-input-border bg-white text-base font-mono-data font-semibold text-on-surface focus:border-primary transition-colors"
              placeholder="0"
            />
            <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs font-semibold text-outline pointer-events-none">
              VNĐ
            </span>
          </div>

          {/* Quick Cash Preset Pills */}
          <div className="flex flex-wrap items-center gap-1.5 pt-0.5">
            {QUICK_CASH_PRESETS.map((preset) => {
              const active = openingCash === preset;
              return (
                <button
                  key={preset}
                  type="button"
                  onClick={() => handleSelectCash(preset)}
                  className={
                    active
                      ? 'px-2.5 py-1 rounded-lg bg-primary text-white text-[11px] font-mono-data font-semibold cursor-pointer transition-colors'
                      : 'px-2.5 py-1 rounded-lg bg-surface-low hover:bg-surface-container text-on-surface-variant border border-border-hairline text-[11px] font-mono-data font-medium cursor-pointer transition-colors'
                  }
                >
                  {formatVnd(preset)}
                </button>
              );
            })}
          </div>
        </div>

        {/* Collapsible Denomination Counter */}
        <div className="rounded-xl border border-border-hairline bg-surface-base overflow-hidden">
          <button
            type="button"
            onClick={() => setShowDenomCalc((v) => !v)}
            className="w-full px-3.5 py-2.5 flex items-center justify-between text-xs font-semibold text-on-surface hover:bg-surface-low/60 transition-colors cursor-pointer"
          >
            <span className="inline-flex items-center gap-2">
              <Calculator className="w-4 h-4 text-primary" />
              Kiểm đếm theo mệnh giá tiền
            </span>
            <span className="inline-flex items-center gap-2 text-[11px] text-outline">
              {denomTotal > 0 && (
                <span className="font-mono-data font-semibold text-primary">
                  {formatVnd(denomTotal)}
                </span>
              )}
              {showDenomCalc ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
            </span>
          </button>

          {showDenomCalc && (
            <div className="px-3.5 pb-3 pt-2 border-t border-border-hairline space-y-2.5 bg-white">
              <div className="grid grid-cols-3 gap-2">
                {VND_DENOMINATIONS.map((denom) => {
                  const count = denominations[denom] || 0;
                  return (
                    <div
                      key={denom}
                      className="flex items-center justify-between gap-1.5 px-2 py-1.5 rounded-lg border border-border-hairline bg-surface-base"
                    >
                      <span className="text-[11px] font-mono-data font-semibold text-on-surface-variant whitespace-nowrap">
                        {(denom / 1000).toLocaleString('vi-VN')}k
                      </span>
                      <NumberInput
                        min={0}
                        step={1}
                        value={count}
                        onValueChange={(val) => handleDenomChange(denom, val)}
                        className="w-12 h-7 px-1.5 rounded border border-input-border bg-white text-right text-xs font-mono-data"
                        aria-label={`Số tờ mệnh giá ${formatVnd(denom)}`}
                      />
                    </div>
                  );
                })}
              </div>
              <div className="flex items-center justify-between text-[11px] pt-1 border-t border-border-hairline">
                <button
                  type="button"
                  onClick={() => {
                    setDenominations(createEmptyDenominations());
                    handleSelectCash(0);
                  }}
                  className="text-outline hover:text-on-surface font-medium cursor-pointer"
                >
                  Đặt lại bảng đếm
                </button>
                <span>
                  Tổng kiểm đếm:{' '}
                  <strong className="font-mono-data text-primary">{formatVnd(denomTotal)}</strong>
                </span>
              </div>
            </div>
          )}
        </div>

        {/* Opening Notes + Quick Chips */}
        <div className="space-y-1.5">
          <label htmlFor="pos-opening-notes" className="block text-xs font-semibold text-on-surface">
            Ghi chú mở ca
          </label>
          <textarea
            id="pos-opening-notes"
            rows={2}
            value={openNotes}
            onChange={(e) => setOpenNotes(e.target.value)}
            className="w-full p-2.5 rounded-xl border border-input-border bg-white text-xs text-on-surface focus:border-primary transition-colors"
            placeholder="Ghi chú bàn giao đầu ca, tình trạng két tiền (nếu có)..."
          />
          <div className="flex flex-wrap gap-1.5">
            {QUICK_NOTE_CHIPS.map((chip) => (
              <button
                key={chip}
                type="button"
                onClick={() => handleAppendNote(chip)}
                className="px-2 py-0.5 rounded-md bg-surface-low hover:bg-surface-container text-[11px] text-on-surface-variant border border-border-hairline cursor-pointer transition-colors"
              >
                + {chip}
              </button>
            ))}
          </div>
        </div>

        {/* Footer Actions */}
        <div className="flex items-center justify-end gap-2.5 pt-3 border-t border-border-hairline">
          <button
            type="button"
            onClick={onClose}
            disabled={openShiftMutation.isPending}
            className="px-4 py-2 rounded-xl border border-input-border bg-white hover:bg-surface-low text-xs font-semibold text-on-surface cursor-pointer transition-colors disabled:opacity-50"
          >
            Hủy
          </button>
          <button
            type="submit"
            disabled={openShiftMutation.isPending}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer disabled:opacity-50"
          >
            <PlayCircle className="w-4 h-4" />
            {openShiftMutation.isPending ? 'Đang mở ca...' : 'Xác nhận mở ca'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
