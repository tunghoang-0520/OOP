import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { FileSpreadsheet, Lock, Plus, Search, Unlock, Upload } from 'lucide-react';
import { toast } from 'sonner';
import { apiDownload, apiGet, apiPatch, apiPost, apiPostForm, apiPut, ApiError } from '../../lib/apiClient';
import { formatNumber } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  loyaltyPoints: number;
  isActive: boolean;
}

interface ImportCustomersResponse {
  importedCount?: number;
  updatedCount?: number;
  skippedCount?: number;
  errors?: Array<{ row?: number; customerCode?: string; message?: string } | string>;
}

export function CustomerCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'Pharmacist');
  const qc = useQueryClient();
  const importInputRef = useRef<HTMLInputElement | null>(null);
  const [isExporting, setIsExporting] = useState(false);
  const [formModalOpen, setFormModalOpen] = useState(false);

  const [keyword, setKeyword] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [customerCode, setCustomerCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [selectedPoints, setSelectedPoints] = useState(0);
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: customers = [], isLoading } = useQuery({
    queryKey: ['customers', keyword, includeInactive],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (includeInactive) p.set('includeInactive', 'true');
      return apiGet<CustomerDto[]>(`/api/customers?${p.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setCustomerCode('');
    setFullName('');
    setPhoneNumber('');
    setSelectedPoints(0);
    setSelectedIsActive(true);
    setError(null);
    setFormModalOpen(true);
  };

  const selectCustomer = (c: CustomerDto) => {
    setSelectedId(c.id);
    setCustomerCode(c.customerCode);
    setFullName(c.fullName);
    setPhoneNumber(c.phoneNumber || '');
    setSelectedPoints(c.loyaltyPoints ?? 0);
    setSelectedIsActive(c.isActive);
    setError(null);
    setFormModalOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!fullName.trim()) throw new Error('Họ tên khách hàng không được để trống.');
      if (!phoneNumber.trim()) throw new Error('Số điện thoại không được để trống.');

      if (!selectedId) {
        const autoCode = `KH-${Date.now().toString().slice(-6)}`;
        await apiPost('/api/customers', {
          customerCode: autoCode,
          fullName: fullName.trim(),
          phoneNumber: phoneNumber.trim(),
        });
        return;
      }

      await apiPut(`/api/customers/${selectedId}`, {
        fullName: fullName.trim(),
        phoneNumber: phoneNumber.trim(),
      });
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật khách hàng thành công.' : 'Thêm khách hàng thành công.');
      qc.invalidateQueries({ queryKey: ['customers'] });
      setFormModalOpen(false);
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu khách hàng.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) => apiPatch(`/api/customers/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khách hàng.');
      qc.invalidateQueries({ queryKey: ['customers'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  const handleExport = async () => {
    try {
      setIsExporting(true);
      const p = new URLSearchParams();
      p.set('format', 'xlsx');
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (includeInactive) p.set('includeInactive', 'true');
      await apiDownload(`/api/customers/export?${p.toString()}`, 'danh-muc-khach-hang.xlsx');
      toast.success('Đã xuất tệp Excel danh mục khách hàng.');
    } catch (err) {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể xuất Excel.');
    } finally {
      setIsExporting(false);
    }
  };

  const importMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData();
      formData.append('file', file);
      return apiPostForm<ImportCustomersResponse>('/api/customers/import', formData);
    },
    onSuccess: (res) => {
      qc.invalidateQueries({ queryKey: ['customers'] });
      const created = res?.importedCount ?? 0;
      const updated = res?.updatedCount ?? 0;
      const skipped = res?.skippedCount ?? 0;
      toast.success(`Nhập danh mục KH hoàn tất: thêm ${created}, cập nhật ${updated}, bỏ qua ${skipped}.`);
      if (res?.errors && res.errors.length > 0) {
        const firstErr = res.errors[0];
        const msg = typeof firstErr === 'string' ? firstErr : firstErr?.message || 'Lỗi dữ liệu';
        toast.warning(`Có ${res.errors.length} dòng lỗi: ${msg}`);
      }
    },
    onError: (err) => {
      toast.error(err instanceof ApiError || err instanceof Error ? err.message : 'Không thể nhập tệp KH.');
    },
  });

  const columns: DataTableColumn<CustomerDto>[] = [
    {
      key: 'code',
      header: 'Mã KH',
      render: (c) => <span className="font-mono-data text-base font-bold text-primary">{c.customerCode}</span>,
    },
    {
      key: 'name',
      header: 'Họ tên',
      render: (c) => <span className="text-base font-semibold text-on-surface">{c.fullName}</span>,
    },
    {
      key: 'phone',
      header: 'Số điện thoại',
      render: (c) => <span className="font-mono-data text-sm text-on-surface-variant">{c.phoneNumber || '—'}</span>,
    },
    {
      key: 'points',
      header: 'Điểm',
      render: (c) => <span className="font-mono-data text-base font-bold">{formatNumber(c.loyaltyPoints)} điểm</span>,
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (c) => <StatusBadge label={c.isActive ? 'Hoạt động' : 'Đã khóa'} tone={c.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-2xl font-bold text-on-surface">Khách hàng</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={isExporting}
            onClick={handleExport}
            className="h-10 px-3.5 rounded-lg border border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 text-sm font-semibold inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
          >
            <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
            <span>{isExporting ? 'Đang xuất...' : 'Xuất Excel'}</span>
          </button>
          {canEdit && (
            <>
              <input
                ref={importInputRef}
                type="file"
                accept=".xlsx,.csv"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) {
                    importMutation.mutate(file);
                    e.target.value = '';
                  }
                }}
              />
              <button
                type="button"
                disabled={importMutation.isPending}
                onClick={() => importInputRef.current?.click()}
                className="h-10 px-3.5 rounded-lg border border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 text-sm font-semibold inline-flex items-center gap-2 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
              >
                <Upload className="w-4 h-4 text-primary" />
                <span>{importMutation.isPending ? 'Đang nhập...' : 'Nhập tệp'}</span>
              </button>
              <button
                type="button"
                onClick={startNew}
                className="btn-primary-gradient btn-shine h-10 px-4 rounded-lg text-white text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98]"
              >
                <Plus className="w-4 h-4" />
                <span>Thêm khách hàng</span>
              </button>
            </>
          )}
        </div>
      </div>

      <div className="bg-surface-lowest p-3.5 rounded-2xl border border-border-hairline shadow-clinical flex flex-wrap items-center gap-3 animate-intro-reveal">
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã KH, SĐT, họ tên..."
            className="w-full h-11 pl-10 pr-3.5 bg-surface-low/50 border border-input-border rounded-xl text-base focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
          />
        </div>
        <label className="inline-flex items-center gap-2 text-base cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal">
        <DataTable
          columns={columns}
          data={customers}
          rowKey={(c) => c.id}
          loading={isLoading}
          onRowClick={selectCustomer}
          rowClassName={(c) => (selectedId === c.id && formModalOpen ? 'bg-secondary-fixed/25' : '')}
        />
      </div>

      <Modal
        open={formModalOpen}
        onClose={() => setFormModalOpen(false)}
        title={selectedId ? 'Sửa khách hàng' : 'Thêm khách hàng'}
        maxWidthClass="max-w-lg"
      >
        <div className="space-y-4">
          <FormErrorBanner message={error} />

          {selectedId && (
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã khách hàng</label>
              <input
                type="text"
                disabled
                value={customerCode}
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low"
              />
            </div>
          )}

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Họ tên *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              placeholder="Nhập họ tên khách hàng..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Số điện thoại *</label>
            <input
              type="tel"
              disabled={!canEdit}
              value={phoneNumber}
              onChange={(e) => setPhoneNumber(e.target.value)}
              placeholder="Nhập số điện thoại..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          {selectedId && (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Điểm tích lũy</label>
                <input
                  type="text"
                  disabled
                  value={`${formatNumber(selectedPoints)} điểm`}
                  className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Trạng thái</label>
                <div className="h-11 flex items-center">
                  <StatusBadge label={selectedIsActive ? 'Hoạt động' : 'Đã khóa'} tone={selectedIsActive ? 'safe' : 'neutral'} />
                </div>
              </div>
            </div>
          )}

          {canEdit && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khách hàng'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer active:scale-[0.98] transition-all"
                >
                  {selectedIsActive ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </Modal>
    </div>
  );
}
