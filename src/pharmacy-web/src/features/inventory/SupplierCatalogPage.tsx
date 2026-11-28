import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Lock, Plus, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';
import { cn } from '../../lib/cn';

interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  taxCode: string | null;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  currentDebt: number;
  isActive: boolean;
}

export function SupplierCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'WarehouseManager');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [supplierCode, setSupplierCode] = useState('');
  const [supplierName, setSupplierName] = useState('');
  const [taxCode, setTaxCode] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [formError, setFormError] = useState<string | null>(null);

  const { data: suppliers = [], isLoading } = useQuery({
    queryKey: ['catalog-suppliers', keyword, includeInactive],
    queryFn: () => {
      const params = new URLSearchParams();
      if (keyword.trim()) params.set('keyword', keyword.trim());
      if (includeInactive) params.set('includeInactive', 'true');
      return apiGet<SupplierDto[]>(`/api/catalog/suppliers?${params.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setSupplierCode('');
    setSupplierName('');
    setTaxCode('');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setSelectedIsActive(true);
    setFormError(null);
  };

  const selectRow = (s: SupplierDto) => {
    setSelectedId(s.id);
    setSupplierCode(s.supplierCode);
    setSupplierName(s.supplierName);
    setTaxCode(s.taxCode || '');
    setPhoneNumber(s.phoneNumber || '');
    setEmail(s.email || '');
    setAddress(s.address || '');
    setSelectedIsActive(s.isActive);
    setFormError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !supplierCode.trim()) throw new Error('Mã nhà cung cấp không được để trống.');
      if (!supplierName.trim()) throw new Error('Tên nhà cung cấp không được để trống.');

      if (selectedId) {
        await apiPut(`/api/catalog/suppliers/${selectedId}`, {
          supplierName: supplierName.trim(),
          taxCode: taxCode.trim() || null,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
        });
      } else {
        await apiPost('/api/catalog/suppliers', {
          supplierCode: supplierCode.trim(),
          supplierName: supplierName.trim(),
          taxCode: taxCode.trim() || null,
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật nhà cung cấp thành công.' : 'Thêm nhà cung cấp thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      if (!selectedId) startNew();
    },
    onError: (err) => setFormError(err instanceof ApiError || err instanceof Error ? err.message : 'Lỗi lưu NCC.'),
  });

  const toggleMutation = useMutation({
    mutationFn: (d: { id: number; next: boolean }) =>
      apiPatch(`/api/catalog/suppliers/${d.id}/active`, { isActive: d.next }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhà cung cấp.');
      qc.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      setSelectedIsActive((v) => !v);
    },
    onError: (err) => toast.error(err instanceof ApiError ? err.message : 'Không thể đổi trạng thái.'),
  });

  const columns: DataTableColumn<SupplierDto>[] = [
    {
      key: 'code',
      header: 'Mã NCC',
      render: (r) => <span className="font-mono-data font-bold text-primary">{r.supplierCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên Nhà cung cấp & Địa chỉ',
      render: (r) => (
        <div>
          <div className="font-semibold text-on-surface">{r.supplierName}</div>
          <div className="text-[11px] text-outline">{r.address || 'Chưa cập nhật địa chỉ'}</div>
        </div>
      ),
    },
    {
      key: 'contact',
      header: 'Liên hệ / MST',
      render: (r) => (
        <div className="text-xs">
          <div>{r.phoneNumber || '—'}</div>
          <div className="font-mono-data text-[11px] text-outline">MST: {r.taxCode || '—'}</div>
        </div>
      ),
    },
    {
      key: 'debt',
      header: 'Công nợ hiện tại',
      align: 'right',
      render: (r) => (
        <span className={cn('font-mono-data font-bold', r.currentDebt > 0 ? 'text-error' : 'text-tertiary')}>
          {formatVnd(r.currentDebt)}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => (
        <StatusBadge label={r.isActive ? 'Hoạt động' : 'Đã khóa'} tone={r.isActive ? 'safe' : 'neutral'} />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Nhà cung cấp</h2>
        <p className="text-xs text-outline">Quản lý đối tác cung ứng dược phẩm và theo dõi công nợ hiện hành (BFD 2.2)</p>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã NCC, tên nhà cung cấp, số điện thoại..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Hiện NCC đã khóa</span>
        </label>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={suppliers}
            rowKey={(r) => r.id}
            loading={isLoading}
            onRowClick={selectRow}
            rowClassName={(r) => (selectedId === r.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold text-on-surface">
              {selectedId ? `Sửa NCC #${selectedId}` : 'Thêm nhà cung cấp'}
            </h3>
            {canEdit && (
              <button
                type="button"
                onClick={startNew}
                className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
              >
                <Plus className="w-3.5 h-3.5" /> Tạo mới
              </button>
            )}
          </div>

          <FormErrorBanner message={formError} />

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã NCC *</label>
              <input
                type="text"
                disabled={Boolean(selectedId) || !canEdit}
                value={supplierCode}
                onChange={(e) => setSupplierCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã số thuế</label>
              <input
                type="text"
                disabled={!canEdit}
                value={taxCode}
                onChange={(e) => setTaxCode(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
              />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Tên nhà cung cấp *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={supplierName}
              onChange={(e) => setSupplierName(e.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số điện thoại</label>
              <input
                type="text"
                disabled={!canEdit}
                value={phoneNumber}
                onChange={(e) => setPhoneNumber(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Email</label>
              <input
                type="email"
                disabled={!canEdit}
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
              />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Địa chỉ</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              className="w-full p-2.5 rounded-md border border-input-border text-xs"
            />
          </div>

          {canEdit && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => {
                  setFormError(null);
                  saveMutation.mutate();
                }}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm NCC mới'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className={cn(
                    'h-9 px-3 rounded-md text-xs font-semibold inline-flex items-center gap-1 cursor-pointer border',
                    selectedIsActive
                      ? 'bg-rose-50 border-rose-200 text-error hover:bg-rose-100'
                      : 'bg-emerald-50 border-emerald-200 text-tertiary hover:bg-emerald-100'
                  )}
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5" /> : <Unlock className="w-3.5 h-3.5" />}
                  <span>{selectedIsActive ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
