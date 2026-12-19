import { useState, type CSSProperties } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Lock, Plus, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPatch, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import { formatNumber, type CustomerTier } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge, type BadgeTone } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { useAuth } from '../../context/AuthContext';

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  loyaltyPoints: number;
  memberTier: CustomerTier;
  allergyNotes: string | null;
  isActive: boolean;
}

function getTierMeta(tier: CustomerTier): { label: string; tone: BadgeTone } {
  switch (tier) {
    case 'Silver':
      return { label: 'Bạc', tone: 'mint' };
    case 'Gold':
      return { label: 'Vàng', tone: 'warning' };
    case 'VIP':
      return { label: 'VIP', tone: 'safe' };
    case 'Standard':
    default:
      return { label: 'Thường', tone: 'neutral' };
  }
}

export function CustomerCatalogPage() {
  const { hasRole } = useAuth();
  const canEdit = hasRole('Admin', 'Pharmacist');
  const qc = useQueryClient();
  const [formModalOpen, setFormModalOpen] = useState(false);

  const [keyword, setKeyword] = useState('');
  const [tierFilter, setTierFilter] = useState<'' | CustomerTier>('');
  const [includeInactive, setIncludeInactive] = useState(false);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [customerCode, setCustomerCode] = useState('');
  const [fullName, setFullName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [allergyNotes, setAllergyNotes] = useState('');
  const [selectedPoints, setSelectedPoints] = useState(0);
  const [selectedTier, setSelectedTier] = useState<CustomerTier>('Standard');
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
    setAllergyNotes('');
    setSelectedPoints(0);
    setSelectedTier('Standard');
    setSelectedIsActive(true);
    setError(null);
    setFormModalOpen(true);
  };

  const selectCustomer = (c: CustomerDto) => {
    setSelectedId(c.id);
    setCustomerCode(c.customerCode);
    setFullName(c.fullName);
    setPhoneNumber(c.phoneNumber || '');
    setAllergyNotes(c.allergyNotes ?? '');
    setSelectedPoints(c.loyaltyPoints ?? 0);
    setSelectedTier(c.memberTier);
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
          allergyNotes: allergyNotes.trim() || null,
        });
        return;
      }

      await apiPut(`/api/customers/${selectedId}`, {
        fullName: fullName.trim(),
        phoneNumber: phoneNumber.trim(),
        allergyNotes: allergyNotes.trim(),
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

  const columns: DataTableColumn<CustomerDto>[] = [
    {
      key: 'code',
      header: 'Mã KH',
      render: (c) => <span className="font-mono-data text-base font-bold text-primary">{c.customerCode}</span>,
    },
    {
      key: 'name',
      header: 'Họ tên',
      render: (c) => (
        <div>
          <div className="text-base font-semibold text-on-surface">{c.fullName}</div>
          {c.allergyNotes && (
            <div className="text-xs font-medium text-error mt-0.5">Dị ứng: {c.allergyNotes}</div>
          )}
        </div>
      ),
    },
    {
      key: 'phone',
      header: 'Số điện thoại',
      render: (c) => <span className="font-mono-data text-sm text-on-surface-variant">{c.phoneNumber || '—'}</span>,
    },
    {
      key: 'tier',
      header: 'Hạng thẻ',
      render: (c) => {
        const tier = getTierMeta(c.memberTier);
        return <StatusBadge label={tier.label} tone={tier.tone} />;
      },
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
          <h2 className="font-headline text-xl font-bold text-on-surface">Khách hàng</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {canEdit && (
            <button
              type="button"
              onClick={startNew}
              className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm khách hàng</span>
            </button>
          )}
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
            placeholder="Tìm mã KH, SĐT, họ tên..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={tierFilter}
          onChange={(e) => setTierFilter(e.target.value as '' | CustomerTier)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs text-on-surface transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả hạng</option>
          <option value="Standard">Thường</option>
          <option value="Silver">Bạc</option>
          <option value="Gold">Vàng</option>
          <option value="VIP">VIP</option>
        </select>
        <label className="inline-flex items-center gap-2 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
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
              <label className="block text-[11px] font-semibold mb-1 text-on-surface">Mã khách hàng</label>
              <input
                type="text"
                disabled
                value={customerCode}
                className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low"
              />
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold mb-1 text-on-surface">Họ tên *</label>
            <input
              type="text"
              disabled={!canEdit}
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              placeholder="Nhập họ tên khách hàng..."
              className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1 text-on-surface">Số điện thoại *</label>
            <input
              type="tel"
              disabled={!canEdit}
              value={phoneNumber}
              onChange={(e) => setPhoneNumber(e.target.value)}
              placeholder="Nhập số điện thoại..."
              className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1 text-on-surface">Tiền sử dị ứng</label>
            <textarea
              rows={2}
              disabled={!canEdit}
              value={allergyNotes}
              onChange={(e) => setAllergyNotes(e.target.value)}
              placeholder="VD: Dị ứng Penicillin, Aspirin..."
              className="w-full px-3 py-2 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low resize-none"
            />
          </div>

          {selectedId && (
            <div className="grid grid-cols-3 gap-3">
              <div>
                <label className="block text-[11px] font-semibold mb-1 text-on-surface">Hạng thẻ</label>
                <div className="h-9 flex items-center">
                  {(() => {
                    const tier = getTierMeta(selectedTier);
                    return <StatusBadge label={tier.label} tone={tier.tone} />;
                  })()}
                </div>
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1 text-on-surface">Điểm tích lũy</label>
                <input
                  type="text"
                  disabled
                  value={`${formatNumber(selectedPoints)} điểm`}
                  className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-[11px] font-semibold mb-1 text-on-surface">Trạng thái</label>
                <div className="h-9 flex items-center">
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
                className="btn-primary-gradient btn-shine flex-1 h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
              >
                {saveMutation.isPending ? 'Đang lưu...' : selectedId ? 'Lưu cập nhật' : 'Thêm khách hàng'}
              </button>
              {selectedId && (
                <button
                  type="button"
                  onClick={() => toggleMutation.mutate({ id: selectedId, next: !selectedIsActive })}
                  className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200 cursor-pointer"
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
