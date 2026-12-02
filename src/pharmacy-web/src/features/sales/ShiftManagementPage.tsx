import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  AlertTriangle,
  CheckCircle2,
  Clock,
  DollarSign,
  Eye,
  Lock,
  PlayCircle,
  Search,
  Wallet,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../lib/apiClient';
import { formatDateTime, formatNumber, formatVnd, toIsoDateInput } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';

export interface WorkShiftDetailDto {
  id: number;
  shiftCode: string;
  openedByUserId: number;
  openedByUserName: string;
  openedAt: string;
  openingCash: number;
  closedByUserId: number | null;
  closedByUserName: string | null;
  closedAt: string | null;
  status: 'Open' | 'Closed' | number;
  openNotes: string | null;
  closeNotes: string | null;
  completedInvoiceCount: number;
  cancelledInvoiceCount: number;
  cashSalesTotal: number;
  bankTransferSalesTotal: number;
  returnReceiptCount: number;
  cashRefundTotal: number;
  expectedCash: number;
  actualClosingCash: number | null;
  cashVariance: number | null;
}

export interface CurrentWorkShiftResponse {
  hasOpenShift: boolean;
  shift: WorkShiftDetailDto | null;
}

function isShiftOpen(status: WorkShiftDetailDto['status']): boolean {
  return status === 'Open' || status === 1;
}

export function ShiftManagementPage() {
  const qc = useQueryClient();

  const [fromDate, setFromDate] = useState(() => {
    const d = new Date();
    d.setDate(d.getDate() - 30);
    return toIsoDateInput(d);
  });
  const [toDate, setToDate] = useState(() => toIsoDateInput(new Date()));
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const [openModalVisible, setOpenModalVisible] = useState(false);
  const [openingCashInput, setOpeningCashInput] = useState('0');
  const [openNotesInput, setOpenNotesInput] = useState('');
  const [openError, setOpenError] = useState<string | null>(null);

  const [closeModalVisible, setCloseModalVisible] = useState(false);
  const [actualCashInput, setActualCashInput] = useState('');
  const [closeNotesInput, setCloseNotesInput] = useState('');
  const [closeError, setCloseError] = useState<string | null>(null);

  const [selectedShift, setSelectedShift] = useState<WorkShiftDetailDto | null>(null);

  const { data: currentData, isLoading: loadingCurrent } = useQuery({
    queryKey: ['current-shift'],
    queryFn: () => apiGet<CurrentWorkShiftResponse>('/api/shifts/current'),
  });

  const { data: shiftList = [], isLoading: loadingList } = useQuery({
    queryKey: ['shifts-history', fromDate, toDate, statusFilter, keyword],
    queryFn: () => {
      const qs = new URLSearchParams();
      if (fromDate) qs.set('fromDate', fromDate);
      if (toDate) qs.set('toDate', toDate);
      if (statusFilter) qs.set('status', statusFilter);
      if (keyword.trim()) qs.set('keyword', keyword.trim());
      return apiGet<WorkShiftDetailDto[]>(`/api/shifts?${qs.toString()}`);
    },
  });

  const activeShift = currentData?.hasOpenShift ? currentData.shift : null;

  const todayIso = toIsoDateInput(new Date());
  const { data: todayClosedShifts = [] } = useQuery({
    queryKey: ['shifts-closed-today', todayIso],
    queryFn: () =>
      apiGet<WorkShiftDetailDto[]>(
        `/api/shifts?fromDate=${todayIso}&toDate=${todayIso}&status=Closed`
      ),
    enabled: openModalVisible,
  });

  const latestClosedShiftToday = useMemo(() => {
    if (todayClosedShifts.length === 0) return null;
    return todayClosedShifts[0];
  }, [todayClosedShifts]);

  useEffect(() => {
    if (
      openModalVisible &&
      latestClosedShiftToday &&
      latestClosedShiftToday.actualClosingCash !== null
    ) {
      setOpeningCashInput(String(latestClosedShiftToday.actualClosingCash));
    }
  }, [openModalVisible, latestClosedShiftToday]);

  const handoverVariance = useMemo(() => {
    if (!latestClosedShiftToday || latestClosedShiftToday.actualClosingCash === null) {
      return null;
    }
    const val = Number(openingCashInput);
    if (Number.isNaN(val) || val === latestClosedShiftToday.actualClosingCash) {
      return null;
    }
    return val - latestClosedShiftToday.actualClosingCash;
  }, [latestClosedShiftToday, openingCashInput]);

  const openShiftMutation = useMutation({
    mutationFn: () =>
      apiPost<WorkShiftDetailDto>('/api/shifts/open', {
        openingCash: Number(openingCashInput) || 0,
        openNotes: openNotesInput.trim() || null,
      }),
    onSuccess: (created) => {
      toast.success(`Đã mở ca ${created.shiftCode} thành công.`);
      setOpenModalVisible(false);
      setOpeningCashInput('0');
      setOpenNotesInput('');
      setOpenError(null);
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['shifts-history'] });
    },
    onError: (e) => {
      setOpenError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể mở ca làm việc.');
    },
  });

  const closeShiftMutation = useMutation({
    mutationFn: () => {
      if (!activeShift) throw new Error('Không có ca đang mở.');
      return apiPost<WorkShiftDetailDto>(`/api/shifts/${activeShift.id}/close`, {
        actualClosingCash: Number(actualCashInput),
        closeNotes: closeNotesInput.trim() || null,
      });
    },
    onSuccess: (closed) => {
      toast.success(`Đã đóng & bàn giao ca ${closed.shiftCode}.`);
      setCloseModalVisible(false);
      setActualCashInput('');
      setCloseNotesInput('');
      setCloseError(null);
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['shifts-history'] });
    },
    onError: (e) => {
      setCloseError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể đóng ca làm việc.');
    },
  });

  const previewVariance = useMemo(() => {
    if (!activeShift || actualCashInput.trim() === '') return null;
    const actual = Number(actualCashInput);
    if (Number.isNaN(actual)) return null;
    return actual - activeShift.expectedCash;
  }, [activeShift, actualCashInput]);

  const columns: DataTableColumn<WorkShiftDetailDto>[] = [
    {
      key: 'shiftCode',
      header: 'Mã Ca',
      render: (s) => <span className="font-mono-data font-bold text-primary">{s.shiftCode}</span>,
    },
    {
      key: 'openedBy',
      header: 'Mở ca',
      render: (s) => (
        <div className="text-xs">
          <div className="font-semibold text-on-surface">{s.openedByUserName}</div>
          <div className="text-outline font-mono-data">{formatDateTime(s.openedAt)}</div>
        </div>
      ),
    },
    {
      key: 'closedBy',
      header: 'Đóng / Giao ca',
      render: (s) =>
        s.closedAt ? (
          <div className="text-xs">
            <div className="font-semibold text-on-surface">{s.closedByUserName}</div>
            <div className="text-outline font-mono-data">{formatDateTime(s.closedAt)}</div>
          </div>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
    {
      key: 'openingCash',
      header: 'Tiền đầu ca',
      align: 'right',
      render: (s) => <span className="font-mono-data text-xs">{formatVnd(s.openingCash)}</span>,
    },
    {
      key: 'expectedCash',
      header: 'Lý thuyết két',
      align: 'right',
      render: (s) => <span className="font-mono-data font-semibold text-xs">{formatVnd(s.expectedCash)}</span>,
    },
    {
      key: 'actualCash',
      header: 'Thực kiểm',
      align: 'right',
      render: (s) =>
        s.actualClosingCash !== null ? (
          <span className="font-mono-data font-bold text-xs">{formatVnd(s.actualClosingCash)}</span>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
    {
      key: 'variance',
      header: 'Chênh lệch',
      align: 'right',
      render: (s) => {
        if (s.cashVariance === null) return <span className="text-xs text-outline">—</span>;
        const toneClass =
          s.cashVariance === 0
            ? 'text-emerald-700'
            : s.cashVariance > 0
              ? 'text-sky-700'
              : 'text-rose-700';
        const prefix = s.cashVariance > 0 ? '+' : '';
        return (
          <span className={`font-mono-data font-bold text-xs ${toneClass}`}>
            {prefix}
            {formatVnd(s.cashVariance)}
          </span>
        );
      },
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (s) => (
        <StatusBadge
          label={isShiftOpen(s.status) ? 'Đang mở' : 'Đã đóng'}
          tone={isShiftOpen(s.status) ? 'safe' : 'mint'}
        />
      ),
    },
    {
      key: 'actions',
      header: 'Chi tiết',
      align: 'center',
      render: (s) => (
        <button
          type="button"
          onClick={() => setSelectedShift(s)}
          className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-surface-low text-primary text-xs font-semibold hover:bg-primary/10 cursor-pointer"
        >
          <Eye className="w-3.5 h-3.5" /> Xem
        </button>
      ),
    },
  ];

  return (
    <div className="space-y-5 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Quản lý Ca làm việc &amp; Giao ca POS
          </h2>
          <p className="text-xs text-on-surface-variant">
            Mở ca thu ngân, theo dõi doanh thu tiền mặt/chuyển khoản và đối soát két tiền cuối ca
          </p>
        </div>
        {!loadingCurrent && !activeShift && (
          <button
            type="button"
            onClick={() => {
              setOpenError(null);
              setOpeningCashInput('0');
              setOpenNotesInput('');
              setOpenModalVisible(true);
            }}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer"
          >
            <PlayCircle className="w-4 h-4" /> Mở ca làm việc mới
          </button>
        )}
      </div>

      {/* Active Shift Card */}
      <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-5 shadow-sm space-y-4">
        {loadingCurrent ? (
          <div className="text-xs text-outline py-4">Đang kiểm tra trạng thái ca hiện tại...</div>
        ) : activeShift ? (
          <>
            <div className="flex flex-col md:flex-row md:items-center justify-between gap-3 pb-3 border-b border-border-hairline">
              <div className="flex items-center gap-3">
                <div className="w-10 h-10 rounded-xl bg-emerald-100 text-emerald-700 flex items-center justify-center">
                  <CheckCircle2 className="w-5 h-5" />
                </div>
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-mono-data font-bold text-base text-primary">
                      {activeShift.shiftCode}
                    </span>
                    <StatusBadge label="Đang mở" tone="safe" />
                  </div>
                  <div className="text-xs text-on-surface-variant mt-0.5">
                    Mở bởi <strong>{activeShift.openedByUserName}</strong> lúc{' '}
                    <span className="font-mono-data">{formatDateTime(activeShift.openedAt)}</span>
                  </div>
                </div>
              </div>

              <button
                type="button"
                onClick={() => {
                  setCloseError(null);
                  setActualCashInput(String(activeShift.expectedCash));
                  setCloseNotesInput('');
                  setCloseModalVisible(true);
                }}
                className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-amber-600 hover:bg-amber-700 text-white text-xs font-bold cursor-pointer"
              >
                <Lock className="w-4 h-4" /> Đóng ca &amp; Bàn giao
              </button>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
              <KpiCard
                title="Tiền mặt đầu ca"
                valueText={formatVnd(activeShift.openingCash)}
                subText="Quỹ đầu ca"
                icon={<Wallet className="w-4 h-4" />}
              />
              <KpiCard
                title="Thu tiền mặt"
                valueText={formatVnd(activeShift.cashSalesTotal)}
                subText={`${formatNumber(activeShift.completedInvoiceCount)} hóa đơn hoàn tất`}
                icon={<DollarSign className="w-4 h-4" />}
                tone="success"
              />
              <KpiCard
                title="Chuyển khoản VietQR"
                valueText={formatVnd(activeShift.bankTransferSalesTotal)}
                subText="Không cộng vào két mặt"
                icon={<Clock className="w-4 h-4" />}
              />
              <KpiCard
                title="Hoàn tiền đổi trả"
                valueText={formatVnd(activeShift.cashRefundTotal)}
                subText={`${formatNumber(activeShift.returnReceiptCount)} phiếu đổi trả`}
                icon={<AlertTriangle className="w-4 h-4" />}
                tone={activeShift.cashRefundTotal > 0 ? 'warning' : 'primary'}
              />
              <KpiCard
                title="Tiền mặt lý thuyết"
                valueText={formatVnd(activeShift.expectedCash)}
                subText="Đầu ca + Tiền mặt - Hoàn trả"
                icon={<CheckCircle2 className="w-4 h-4" />}
                tone="primary"
              />
            </div>

            {activeShift.openNotes && (
              <div className="text-xs text-on-surface-variant bg-surface-base rounded-lg px-3 py-2 border border-border-hairline">
                <strong>Ghi chú mở ca:</strong> {activeShift.openNotes}
              </div>
            )}
          </>
        ) : (
          <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 py-2">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-xl bg-amber-100 text-amber-700 flex items-center justify-center shrink-0">
                <AlertTriangle className="w-5 h-5" />
              </div>
              <div>
                <h3 className="text-sm font-bold text-on-surface">Hiện chưa có ca làm việc nào đang mở</h3>
                <p className="text-xs text-on-surface-variant">
                  Nhân viên cần mở ca thu ngân trước khi thực hiện thanh toán hóa đơn tại quầy POS.
                </p>
              </div>
            </div>
            <button
              type="button"
              onClick={() => {
                setOpenError(null);
                setOpeningCashInput('0');
                setOpenNotesInput('');
                setOpenModalVisible(true);
              }}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-xl btn-primary-gradient text-white text-xs font-bold cursor-pointer shrink-0"
            >
              <PlayCircle className="w-4 h-4" /> Mở ca ngay
            </button>
          </div>
        )}
      </div>

      {/* History Section */}
      <div className="rounded-2xl bg-surface-lowest border border-border-hairline p-4 space-y-3">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3">
          <h3 className="font-headline text-sm font-bold text-on-surface">Lịch sử Ca làm việc</h3>
          <div className="flex flex-wrap items-center gap-2">
            <input
              type="date"
              value={fromDate}
              onChange={(e) => setFromDate(e.target.value)}
              className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
            />
            <span className="text-xs text-outline">đến</span>
            <input
              type="date"
              value={toDate}
              onChange={(e) => setToDate(e.target.value)}
              className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
            />
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="h-9 px-2.5 rounded-lg border border-input-border text-xs bg-surface-lowest"
            >
              <option value="">Tất cả trạng thái</option>
              <option value="Open">Đang mở</option>
              <option value="Closed">Đã đóng</option>
            </select>
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={keyword}
                onChange={(e) => setKeyword(e.target.value)}
                placeholder="Tìm mã ca, nhân viên..."
                className="h-9 pl-8 pr-3 rounded-lg border border-input-border text-xs bg-surface-lowest"
              />
            </div>
          </div>
        </div>

        <DataTable
          columns={columns}
          data={shiftList}
          rowKey={(s) => s.id}
          loading={loadingList}
          emptyText="Chưa có dữ liệu ca làm việc trong khoảng thời gian đã chọn."
        />
      </div>

      {/* Modal Mở ca */}
      <Modal
        open={openModalVisible}
        onClose={() => setOpenModalVisible(false)}
        title="Mở ca làm việc POS"
        maxWidthClass="max-w-md"
      >
        <div className="space-y-4">
          {openError && <FormErrorBanner message={openError} />}
          {handoverVariance !== null && latestClosedShiftToday && (
            <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-amber-900 text-xs flex items-start gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
              <div>
                <strong>Cảnh báo bàn giao cùng ngày:</strong> Ca trước ({latestClosedShiftToday.shiftCode}) chốt két{' '}
                <strong className="font-mono-data">{formatVnd(latestClosedShiftToday.actualClosingCash ?? 0)}</strong>, tiền đầu ca đang lệch{' '}
                <strong className="font-mono-data">
                  {handoverVariance > 0 ? '+' : ''}
                  {formatVnd(handoverVariance)}
                </strong>
                . Vui lòng kiểm tra lại hoặc ghi chú lý do.
              </div>
            </div>
          )}
          <div>
            <label className="block text-xs font-semibold mb-1">Tiền mặt đầu ca (VNĐ) *</label>
            <input
              type="number"
              min={0}
              step={1000}
              value={openingCashInput}
              onFocus={(e) => e.target.select()}
              onChange={(e) => setOpeningCashInput(e.target.value.replace(/^0+(?=\d)/, ''))}
              className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
              placeholder="Ví dụ: 1000000"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold mb-1">Ghi chú mở ca</label>
            <textarea
              rows={3}
              value={openNotesInput}
              onChange={(e) => setOpenNotesInput(e.target.value)}
              className="w-full p-2.5 rounded-lg border border-input-border text-xs"
              placeholder="Ghi chú bàn giao đầu ca (nếu có)..."
            />
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={() => setOpenModalVisible(false)}
              className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="button"
              disabled={openShiftMutation.isPending}
              onClick={() => {
                const amount = Number(openingCashInput);
                if (Number.isNaN(amount) || amount < 0) {
                  setOpenError('Tiền mặt đầu ca phải là số không âm.');
                  return;
                }
                setOpenError(null);
                openShiftMutation.mutate();
              }}
              className="px-4 py-2 rounded-lg btn-primary-gradient text-white text-xs font-bold cursor-pointer disabled:opacity-50"
            >
              {openShiftMutation.isPending ? 'Đang mở ca...' : 'Xác nhận mở ca'}
            </button>
          </div>
        </div>
      </Modal>

      {/* Modal Đóng ca */}
      <Modal
        open={closeModalVisible}
        onClose={() => setCloseModalVisible(false)}
        title={`Đóng & Giao ca ${activeShift?.shiftCode ?? ''}`}
        maxWidthClass="max-w-md"
      >
        {activeShift && (
          <div className="space-y-4">
            {closeError && <FormErrorBanner message={closeError} />}
            <div className="p-3 rounded-xl bg-surface-base border border-border-hairline space-y-1.5 text-xs">
              <div className="flex justify-between">
                <span className="text-on-surface-variant">Tiền đầu ca:</span>
                <span className="font-mono-data font-semibold">{formatVnd(activeShift.openingCash)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-on-surface-variant">+ Thu tiền mặt ({activeShift.completedInvoiceCount} HĐ):</span>
                <span className="font-mono-data font-semibold text-emerald-700">
                  +{formatVnd(activeShift.cashSalesTotal)}
                </span>
              </div>
              <div className="flex justify-between">
                <span className="text-on-surface-variant">- Hoàn tiền đổi trả ({activeShift.returnReceiptCount} phiếu):</span>
                <span className="font-mono-data font-semibold text-rose-700">
                  -{formatVnd(activeShift.cashRefundTotal)}
                </span>
              </div>
              <div className="flex justify-between pt-1.5 border-t border-border-hairline font-bold text-sm">
                <span>Tiền mặt lý thuyết trong két:</span>
                <span className="font-mono-data text-primary">{formatVnd(activeShift.expectedCash)}</span>
              </div>
              <div className="flex justify-between text-[11px] text-outline pt-1">
                <span>Doanh thu chuyển khoản (không tính két mặt):</span>
                <span className="font-mono-data">{formatVnd(activeShift.bankTransferSalesTotal)}</span>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1">Tiền mặt thực kiểm cuối ca (VNĐ) *</label>
              <input
                type="number"
                min={0}
                step={1000}
                value={actualCashInput}
                onFocus={(e) => e.target.select()}
                onChange={(e) => setActualCashInput(e.target.value.replace(/^0+(?=\d)/, ''))}
                className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                placeholder="Nhập số tiền mặt kiểm đếm thực tế..."
              />
            </div>

            {previewVariance !== null && (
              <div
                className={`p-2.5 rounded-lg text-xs font-semibold flex justify-between ${
                  previewVariance === 0
                    ? 'bg-emerald-50 text-emerald-800 border border-emerald-200'
                    : previewVariance > 0
                      ? 'bg-sky-50 text-sky-800 border border-sky-200'
                      : 'bg-rose-50 text-rose-800 border border-rose-200'
                }`}
              >
                <span>Chênh lệch (Thực kiểm - Lý thuyết):</span>
                <span className="font-mono-data">
                  {previewVariance > 0 ? '+' : ''}
                  {formatVnd(previewVariance)}
                </span>
              </div>
            )}

            <div>
              <label className="block text-xs font-semibold mb-1">Ghi chú giao ca / giải trình chênh lệch</label>
              <textarea
                rows={3}
                value={closeNotesInput}
                onChange={(e) => setCloseNotesInput(e.target.value)}
                className="w-full p-2.5 rounded-lg border border-input-border text-xs"
                placeholder="Ghi chú bàn giao ca..."
              />
            </div>

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setCloseModalVisible(false)}
                className="px-4 py-2 rounded-lg border border-input-border text-xs font-semibold cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="button"
                disabled={closeShiftMutation.isPending}
                onClick={() => {
                  const amount = Number(actualCashInput);
                  if (actualCashInput.trim() === '' || Number.isNaN(amount) || amount < 0) {
                    setCloseError('Vui lòng nhập tiền mặt thực kiểm hợp lệ (không âm).');
                    return;
                  }
                  setCloseError(null);
                  closeShiftMutation.mutate();
                }}
                className="px-4 py-2 rounded-lg bg-amber-600 hover:bg-amber-700 text-white text-xs font-bold cursor-pointer disabled:opacity-50"
              >
                {closeShiftMutation.isPending ? 'Đang đóng ca...' : 'Xác nhận đóng & giao ca'}
              </button>
            </div>
          </div>
        )}
      </Modal>

      {/* Modal Chi tiết ca */}
      <Modal
        open={selectedShift !== null}
        onClose={() => setSelectedShift(null)}
        title={`Chi tiết Ca ${selectedShift?.shiftCode ?? ''}`}
        maxWidthClass="max-w-md"
      >
        {selectedShift && (
          <div className="space-y-3 text-xs">
            <div className="grid grid-cols-2 gap-2 p-3 rounded-xl bg-surface-base border border-border-hairline">
              <div>
                <span className="text-outline block">Người mở ca</span>
                <strong>{selectedShift.openedByUserName}</strong>
                <div className="font-mono-data text-[11px] text-outline">{formatDateTime(selectedShift.openedAt)}</div>
              </div>
              <div>
                <span className="text-outline block">Người đóng ca</span>
                <strong>{selectedShift.closedByUserName ?? 'Chưa đóng'}</strong>
                {selectedShift.closedAt && (
                  <div className="font-mono-data text-[11px] text-outline">
                    {formatDateTime(selectedShift.closedAt)}
                  </div>
                )}
              </div>
            </div>

            <div className="p-3 rounded-xl border border-border-hairline space-y-1.5">
              <div className="flex justify-between">
                <span>Tiền đầu ca:</span>
                <span className="font-mono-data font-semibold">{formatVnd(selectedShift.openingCash)}</span>
              </div>
              <div className="flex justify-between">
                <span>Hóa đơn hoàn tất / đã hủy:</span>
                <span className="font-mono-data">
                  {selectedShift.completedInvoiceCount} / {selectedShift.cancelledInvoiceCount}
                </span>
              </div>
              <div className="flex justify-between">
                <span>Doanh thu tiền mặt:</span>
                <span className="font-mono-data text-emerald-700 font-semibold">
                  {formatVnd(selectedShift.cashSalesTotal)}
                </span>
              </div>
              <div className="flex justify-between">
                <span>Doanh thu chuyển khoản:</span>
                <span className="font-mono-data">{formatVnd(selectedShift.bankTransferSalesTotal)}</span>
              </div>
              <div className="flex justify-between">
                <span>Hoàn tiền đổi trả ({selectedShift.returnReceiptCount} phiếu):</span>
                <span className="font-mono-data text-rose-700">{formatVnd(selectedShift.cashRefundTotal)}</span>
              </div>
              <div className="flex justify-between pt-1.5 border-t border-border-hairline font-bold">
                <span>Tiền mặt lý thuyết:</span>
                <span className="font-mono-data text-primary">{formatVnd(selectedShift.expectedCash)}</span>
              </div>
              {selectedShift.actualClosingCash !== null && (
                <>
                  <div className="flex justify-between font-bold">
                    <span>Tiền thực kiểm:</span>
                    <span className="font-mono-data">{formatVnd(selectedShift.actualClosingCash)}</span>
                  </div>
                  <div className="flex justify-between font-bold">
                    <span>Chênh lệch:</span>
                    <span className="font-mono-data">
                      {(selectedShift.cashVariance ?? 0) > 0 ? '+' : ''}
                      {formatVnd(selectedShift.cashVariance ?? 0)}
                    </span>
                  </div>
                </>
              )}
            </div>

            {selectedShift.openNotes && (
              <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
                <strong>Ghi chú mở ca:</strong> {selectedShift.openNotes}
              </div>
            )}
            {selectedShift.closeNotes && (
              <div className="p-2.5 rounded-lg bg-surface-base border border-border-hairline">
                <strong>Ghi chú đóng ca:</strong> {selectedShift.closeNotes}
              </div>
            )}
          </div>
        )}
      </Modal>
    </div>
  );
}
