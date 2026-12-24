import type { CSSProperties } from 'react';
import { useNavigate } from 'react-router-dom';
import { CreditCard, Plus, Search } from 'lucide-react';
import { formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { cn } from '../../lib/cn';
import { SupplierFormModal } from './suppliers/SupplierFormModal';
import { useSupplierCatalog } from './suppliers/useSupplierCatalog';
import type { SupplierDto } from './suppliers/supplierTypes';

export function SupplierCatalogPage() {
  const navigate = useNavigate();
  const sc = useSupplierCatalog();

  const columns: DataTableColumn<SupplierDto>[] = [
    {
      key: 'code',
      header: 'Mã NCC',
      render: (r) => <span className="font-mono-data text-base font-bold text-primary">{r.supplierCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên nhà cung cấp',
      render: (r) => (
        <div>
          <span className="text-base font-semibold text-on-surface">{r.supplierName}</span>
          <div className="text-xs text-outline mt-0.5">{r.address || 'Chưa cập nhật địa chỉ'}</div>
        </div>
      ),
    },
    {
      key: 'contact',
      header: 'Liên hệ / MST',
      render: (r) => (
        <div className="text-sm">
          <div className="font-medium text-on-surface">{r.contactPerson || '—'}</div>
          <div className="font-mono-data text-xs">{r.phoneNumber || '—'}</div>
          <div className="font-mono-data text-xs text-outline">MST: {r.taxCode || '—'}</div>
        </div>
      ),
    },
    {
      key: 'debt',
      header: 'Công nợ',
      align: 'right',
      render: (r) => {
        const hasDebt = r.currentDebt > 0;
        return (
          <div className="flex flex-col items-end gap-1">
            <span className={cn('font-mono-data text-base font-bold', hasDebt ? 'text-error' : 'text-tertiary')}>
              {formatVnd(r.currentDebt)}
            </span>
            {hasDebt && (
              <button
                type="button"
                onClick={(e) => {
                  e.stopPropagation();
                  navigate(`/debt-payments?supplierId=${r.id}`);
                }}
                className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-rose-50 border border-rose-200 text-[11px] font-semibold text-error hover:bg-rose-100 transition-colors cursor-pointer"
              >
                <CreditCard className="w-3 h-3" />
                <span>Trả nợ</span>
              </button>
            )}
          </div>
        );
      },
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
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Nhà cung cấp</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {sc.canEdit && (
            <button
              type="button"
              onClick={sc.startNew}
              className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm nhà cung cấp</span>
            </button>
          )}
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={sc.keyword}
            onChange={(e) => sc.setKeyword(e.target.value)}
            placeholder="Tìm mã NCC, tên nhà cung cấp, số điện thoại..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={sc.includeInactive}
            onChange={(e) => sc.setIncludeInactive(e.target.checked)}
          />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={sc.suppliers}
          rowKey={(r) => r.id}
          loading={sc.isLoading}
          onRowClick={sc.selectRow}
          rowClassName={(r) =>
            sc.selectedId === r.id && sc.formModalOpen ? 'bg-secondary-fixed/25' : ''
          }
        />
      </div>

      <SupplierFormModal
        open={sc.formModalOpen}
        onClose={() => sc.setFormModalOpen(false)}
        canEdit={sc.canEdit}
        selectedId={sc.selectedId}
        formError={sc.formError}
        selectedDebt={sc.selectedDebt}
        selectedIsActive={sc.selectedIsActive}
        supplierCode={sc.supplierCode}
        onSupplierCodeChange={sc.setSupplierCode}
        taxCode={sc.taxCode}
        onTaxCodeChange={sc.setTaxCode}
        supplierName={sc.supplierName}
        onSupplierNameChange={sc.setSupplierName}
        contactPerson={sc.contactPerson}
        onContactPersonChange={sc.setContactPerson}
        phoneNumber={sc.phoneNumber}
        onPhoneNumberChange={sc.setPhoneNumber}
        email={sc.email}
        onEmailChange={sc.setEmail}
        address={sc.address}
        onAddressChange={sc.setAddress}
        isSaving={sc.saveMutation.isPending}
        onSave={() => {
          sc.setFormError(null);
          sc.saveMutation.mutate();
        }}
        onToggleActive={() =>
          sc.selectedId &&
          sc.toggleMutation.mutate({ id: sc.selectedId, next: !sc.selectedIsActive })
        }
      />
    </div>
  );
}
