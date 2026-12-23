import { useMemo, useState, type CSSProperties } from 'react';
import { useNavigate } from 'react-router-dom';
import { AlertCircle, Building2, Clock, CreditCard, Eye, Plus, RefreshCw, Search, Wallet } from 'lucide-react';
import { formatNumber, formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { KpiCard } from '../../components/ui/KpiCard';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { cn } from '../../lib/cn';
import { SupplierFormModal } from './suppliers/SupplierFormModal';
import { useSupplierCatalog } from './suppliers/useSupplierCatalog';
import { SupplierDetailModal } from './components/SupplierDetailModal';
import type { SupplierDto } from './suppliers/supplierTypes';

export function SupplierCatalogPage() {
  const navigate = useNavigate();
  const [inspectSupplier, setInspectSupplier] = useState<SupplierDto | null>(null);
  const sc = useSupplierCatalog();

  // Compute supplier KPI summaries strictly from loaded supplier records
  const summary = useMemo(() => {
    const total = sc.suppliers.length;
    const totalDebt = sc.suppliers.reduce((sum, s) => sum + s.currentDebt, 0);
    const debtSupplierCount = sc.suppliers.filter((s) => s.currentDebt > 0).length;
    const activeCount = sc.suppliers.filter((s) => s.isActive).length;
    const inactiveCount = total - activeCount;

    const terms = sc.suppliers.map((s) => s.paymentTermDays ?? 0);
    const avgPaymentTermDays = total > 0 ? Math.round(terms.reduce((a, b) => a + b, 0) / total) : 0;
    const minTerm = total > 0 ? Math.min(...terms) : 0;
    const maxTerm = total > 0 ? Math.max(...terms) : 0;

    const maxDebtSupplier = sc.suppliers.reduce<SupplierDto | null>(
      (best, cur) => (cur.currentDebt > (best?.currentDebt ?? 0) ? cur : best),
      null
    );

    return {
      total,
      totalDebt,
      debtSupplierCount,
      activeCount,
      inactiveCount,
      avgPaymentTermDays,
      minTerm,
      maxTerm,
      maxDebtSupplier,
    };
  }, [sc.suppliers]);

  const columns: DataTableColumn<SupplierDto>[] = [
    {
      key: 'code',
      header: 'Mã NCC',
      render: (r) => <span className="font-mono-data text-sm font-bold text-primary whitespace-nowrap">{r.supplierCode}</span>,
    },
    {
      key: 'name',
      header: 'Tên nhà cung cấp',
      render: (r) => (
        <div>
          <span className="text-sm font-semibold text-on-surface">{r.supplierName}</span>
          <div className="text-xs text-outline mt-0.5">{r.address || 'Chưa cập nhật địa chỉ'}</div>
        </div>
      ),
    },
    {
      key: 'contact',
      header: 'Liên hệ / MST',
      render: (r) => (
        <div className="text-xs">
          <div className="font-medium text-on-surface">{r.contactPerson || '—'}</div>
          <div className="font-mono-data">{r.phoneNumber || '—'}</div>
          <div className="font-mono-data text-[11px] text-outline">MST: {r.taxCode || '—'}</div>
        </div>
      ),
    },
    {
      key: 'paymentTerm',
      header: 'Hạn thanh toán',
      align: 'center',
      render: (r) => {
        const days = r.paymentTermDays ?? 0;
        const toneClass =
          days === 0
            ? 'bg-slate-100 text-slate-700 border-slate-200'
            : days <= 30
              ? 'bg-teal-50 text-teal-800 border-teal-200'
              : 'bg-amber-50 text-amber-800 border-amber-200';
        return (
          <span className={cn('inline-flex items-center gap-1 px-2.5 py-1 rounded-full border text-[11px] font-semibold whitespace-nowrap', toneClass)}>
            <Clock className="w-3 h-3" />
            {days > 0 ? `${days} ngày` : 'Thanh toán ngay'}
          </span>
        );
      },
    },
    {
      key: 'debt',
      header: 'Công nợ',
      align: 'right',
      render: (r) => {
        const hasDebt = r.currentDebt > 0;
        return (
          <div className="flex flex-col items-end gap-1">
            <span className={cn('font-mono-data text-sm font-bold whitespace-nowrap', hasDebt ? 'text-error' : 'text-emerald-700')}>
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
      header: 'Trạng thái hợp tác',
      render: (r) => (
        <StatusBadge label={r.isActive ? 'Đang hợp tác' : 'Ngừng hợp tác'} tone={r.isActive ? 'safe' : 'neutral'} />
      ),
    },
    {
      key: 'actions',
      header: 'Chi tiết',
      align: 'center',
      render: (r) => (
        <button
          type="button"
          title="Xem hồ sơ đối tác"
          onClick={(e) => {
            e.stopPropagation();
            setInspectSupplier(r);
          }}
          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg border border-border-hairline bg-surface-lowest text-xs font-semibold text-on-surface-variant hover:text-primary hover:border-primary/40 hover:bg-secondary-fixed/40 transition-colors cursor-pointer"
        >
          <Eye className="w-3.5 h-3.5" />
          <span>Chi tiết</span>
        </button>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Nhà cung cấp</h2>
          <p className="text-xs text-outline mt-0.5">
            Theo dõi tổng công nợ phải trả, trạng thái hợp tác và hạn thanh toán của từng đối tác cung ứng
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {sc.canEdit && (
            <button
              type="button"
              onClick={sc.startNew}
              className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45 shadow-sm"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm nhà cung cấp</span>
            </button>
          )}
        </div>
      </div>

      <div
        className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3.5 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <KpiCard
          title="Tổng công nợ NCC"
          valueText={formatVnd(summary.totalDebt)}
          badgeText={`${summary.debtSupplierCount} NCC có nợ`}
          subText="Tổng dư nợ phải trả hiện tại"
          tone={summary.totalDebt > 0 ? 'danger' : 'success'}
          progressRatio={summary.totalDebt > 0 ? 0.8 : 0.1}
          icon={<Wallet className="w-4 h-4" />}
        />
        <KpiCard
          title="NCC đang hợp tác"
          valueText={`${formatNumber(summary.activeCount)} / ${formatNumber(summary.total)}`}
          badgeText={`Ngừng: ${summary.inactiveCount}`}
          subText="Đối tác đang cung ứng thuốc"
          tone="primary"
          progressRatio={summary.total > 0 ? summary.activeCount / summary.total : 0.1}
          icon={<Building2 className="w-4 h-4" />}
        />
        <KpiCard
          title="Hạn thanh toán TB"
          valueText={`${formatNumber(summary.avgPaymentTermDays)} ngày`}
          badgeText={`Phạm vi: ${summary.minTerm}–${summary.maxTerm} ngày`}
          subText="Theo điều khoản hợp đồng"
          tone="primaryDark"
          progressRatio={summary.maxTerm > 0 ? summary.avgPaymentTermDays / summary.maxTerm : 0.1}
          icon={<Clock className="w-4 h-4" />}
        />
        <KpiCard
          title="Dư nợ lớn nhất"
          valueText={formatVnd(summary.maxDebtSupplier?.currentDebt ?? 0)}
          subText={summary.maxDebtSupplier?.supplierName ?? 'Không có công nợ'}
          badgeText={summary.maxDebtSupplier ? `${summary.maxDebtSupplier.paymentTermDays} ngày` : 'Sạch nợ'}
          tone={summary.maxDebtSupplier ? 'warning' : 'success'}
          progressRatio={
            summary.totalDebt > 0 && summary.maxDebtSupplier
              ? summary.maxDebtSupplier.currentDebt / summary.totalDebt
              : 0.1
          }
          icon={<AlertCircle className="w-4 h-4" />}
        />
      </div>

      <div
        className="bg-surface-lowest p-4 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={sc.keyword}
            onChange={(e) => sc.setKeyword(e.target.value)}
            placeholder="Tìm mã NCC, tên nhà cung cấp, số điện thoại..."
            className="w-full h-9 pl-9 pr-3 rounded-lg border border-input-border bg-surface-low/50 text-xs transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={sc.includeInactive}
            onChange={(e) => sc.setIncludeInactive(e.target.checked)}
          />
          <span>Hiển thị ngừng hợp tác</span>
        </label>
        {(sc.keyword || sc.includeInactive) && (
          <button
            type="button"
            onClick={() => {
              sc.setKeyword('');
              sc.setIncludeInactive(false);
            }}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        )}
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={sc.suppliers}
          rowKey={(r) => r.id}
          loading={sc.isLoading}
          onRowClick={(r) => (sc.canEdit ? sc.selectRow(r) : setInspectSupplier(r))}
          rowClassName={(r) =>
            sc.selectedId === r.id && sc.formModalOpen ? 'bg-secondary-fixed/25' : ''
          }
        />
      </div>

      <SupplierDetailModal
        open={inspectSupplier !== null}
        onClose={() => setInspectSupplier(null)}
        supplier={inspectSupplier}
        totalPortfolioDebt={summary.totalDebt}
        canEdit={sc.canEdit}
        onEdit={(supplier) => sc.selectRow(supplier)}
        onPayDebt={(supplierId) => navigate(`/debt-payments?supplierId=${supplierId}`)}
        onOpenBc02={() => navigate('/reports/procurement')}
      />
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
