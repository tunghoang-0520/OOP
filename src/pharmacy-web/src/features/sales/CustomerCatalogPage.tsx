import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, Lock, Plus, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatNumber, toIsoDateInput, type CustomerTier } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  dateOfBirth: string | null;
  allergyHistory: string | null;
  loyaltyPoints: number;
  memberTier: CustomerTier;
  isActive: boolean;
}

export function CustomerCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'Pharmacist');
  const qc = useQueryClient();

  const [keyword, setKeyword] = useState('');
  const [tierFilter, setTierFilter] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [customerCode, setCustomerCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [address, setAddress] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('');
  const [allergyHistory, setAllergyHistory] = useState('');
  const [selectedIsActive, setSelectedIsActive] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const { data: customers = [], isLoading } = useQuery({
    queryKey: ['customers', keyword, tierFilter, includeInactive],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (tierFilter) p.set('tier', tierFilter);
      if (includeInactive) p.set('includeInactive', 'true');
      return apiGet<CustomerDto[]>(`/api/customers?${p.toString()}`);
    },
  });

  const startNew = () => {
    setSelectedId(null);
    setCustomerCode('');
    setFullName('');
    setPhoneNumber('');
    setEmail('');
    setAddress('');
    setDateOfBirth('');
    setAllergyHistory('');
    setSelectedIsActive(true);
    setError(null);
  };

  const selectCustomer = (c: CustomerDto) => {
    setSelectedId(c.id);
    setCustomerCode(c.customerCode);
    setFullName(c.fullName);
    setPhoneNumber(c.phoneNumber || '');
    setEmail(c.email || '');
    setAddress(c.address || '');
    setDateOfBirth(c.dateOfBirth ? toIsoDateInput(new Date(c.dateOfBirth)) : '');
    setAllergyHistory(c.allergyHistory || '');
    setSelectedIsActive(c.isActive);
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !customerCode.trim()) throw new Error('Mã khách hàng không được để trống.');
      if (!fullName.trim()) throw new Error('Họ tên khách hàng không được để trống.');

      if (selectedId) {
        await apiPut(`/api/customers/${selectedId}`, {
          fullName: fullName.trim(),
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
          dateOfBirth: dateOfBirth || null,
          allergyHistory: allergyHistory.trim() || null,
        });
      } else {
        await apiPost('/api/customers', {
          customerCode: customerCode.trim(),
          fullName: fullName.trim(),
          phoneNumber: phoneNumber.trim() || null,
          email: email.trim() || null,
          address: address.trim() || null,
          dateOfBirth: dateOfBirth || null,
          allergyHistory: allergyHistory.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(selectedId ? 'Cập nhật khách hàng thành công.' : 'Thêm khách hàng thành công.');
      qc.invalidateQueries({ queryKey: ['customers'] });
      if (!selectedId) startNew();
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

  const columns: DataTableColumn<CustomerDto>[] = [
    { key: 'code', header: 'Mã KH', render: (c) => <span className="font-mono-data font-bold text-primary">{c.customerCode}</span> },
    {
      key: 'name',
      header: 'Họ tên & Liên hệ',
      render: (c) => (
        <div>
          <div className="font-semibold text-on-surface">{c.fullName}</div>
          <div className="text-[11px] text-outline">{c.phoneNumber || '—'}</div>
        </div>
      ),
    },
    {
      key: 'allergy',
      header: 'Tiền sử dị ứng (BR07+)',
      render: (c) =>
        c.allergyHistory ? (
          <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-rose-50 border border-rose-200 text-error text-[11px] font-semibold">
            <AlertTriangle className="w-3 h-3" />
            {c.allergyHistory}
          </span>
        ) : (
          <span className="text-xs text-outline">Không ghi nhận</span>
        ),
    },
    {
      key: 'tier',
      header: 'Hạng / Điểm',
      render: (c) => (
        <div className="flex items-center gap-2">
          <StatusBadge
            label={c.memberTier}
            tone={c.memberTier === 'VIP' ? 'danger' : c.memberTier === 'Gold' ? 'warning' : c.memberTier === 'Silver' ? 'mint' : 'neutral'}
          />
          <span className="font-mono-data text-xs font-bold">{formatNumber(c.loyaltyPoints)} đ</span>
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (c) => <StatusBadge label={c.isActive ? 'Hoạt động' : 'Đã khóa'} tone={c.isActive ? 'safe' : 'neutral'} />,
    },
  ];

  return (
    <div className="space-y-4">
      <div>
        <h2 className="font-headline text-xl font-bold text-on-surface">Danh mục Khách hàng &amp; Hồ sơ Dị ứng</h2>
        <p className="text-xs text-outline">Theo dõi tiền sử dị ứng hoạt chất (BR07+) và tích điểm 4 hạng thành viên (BR10) (BFD 2.3)</p>
      </div>

      <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã KH, họ tên, số điện thoại, dị ứng..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
          />
        </div>
        <select
          value={tierFilter}
          onChange={(e) => setTierFilter(e.target.value)}
          className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs"
        >
          <option value="">Tất cả hạng</option>
          <option value="Standard">Standard</option>
          <option value="Silver">Silver</option>
          <option value="Gold">Gold</option>
          <option value="VIP">VIP</option>
        </select>
        <label className="inline-flex items-center gap-1.5 text-xs cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Hiện đã khóa</span>
        </label>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-8">
          <DataTable
            columns={columns}
            data={customers}
            rowKey={(c) => c.id}
            loading={isLoading}
            onRowClick={selectCustomer}
            rowClassName={(c) => (selectedId === c.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Sửa KH #${selectedId}` : 'Thêm khách hàng'}</h3>
            {canEdit && (
              <button type="button" onClick={startNew} className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer">
                <Plus className="w-3.5 h-3.5" /> Mới
              </button>
            )}
          </div>

          <FormErrorBanner message={error} />

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã KH *</label>
              <input type="text" disabled={Boolean(selectedId) || !canEdit} value={customerCode} onChange={(e) => setCustomerCode(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày sinh</label>
              <input type="date" disabled={!canEdit} value={dateOfBirth} onChange={(e) => setDateOfBirth(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data" />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Họ tên *</label>
            <input type="text" disabled={!canEdit} value={fullName} onChange={(e) => setFullName(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số điện thoại</label>
              <input type="text" disabled={!canEdit} value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Email</label>
              <input type="email" disabled={!canEdit} value={email} onChange={(e) => setEmail(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold text-error mb-1">Tiền sử dị ứng hoạt chất (BR07+)</label>
            <input
              type="text"
              disabled={!canEdit}
              value={allergyHistory}
              onChange={(e) => setAllergyHistory(e.target.value)}
              placeholder="Ví dụ: Penicillin, Aspirin..."
              className="w-full h-9 px-2.5 rounded border border-rose-300 bg-rose-50/30 text-xs"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Địa chỉ</label>
            <input type="text" disabled={!canEdit} value={address} onChange={(e) => setAddress(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs" />
          </div>

          {canEdit && (
            <div className="flex gap-2 pt-1">
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="flex-1 h-9 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khách hàng'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="h-9 px-3 rounded-md border border-input-border text-xs font-semibold inline-flex items-center gap-1 cursor-pointer"
                >
                  {selectedIsActive ? <Lock className="w-3.5 h-3.5 text-error" /> : <Unlock className="w-3.5 h-3.5 text-tertiary" />}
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
