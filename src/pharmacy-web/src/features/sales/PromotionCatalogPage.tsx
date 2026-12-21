import type { CSSProperties } from 'react';
import { Check, Copy, Plus, Search } from 'lucide-react';
import { formatDate, formatVnd } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { UsageProgress } from './promotions/PromotionInputs';
import { PromotionFormModal } from './promotions/PromotionFormModal';
import { usePromotionCatalog } from './promotions/usePromotionCatalog';
import type { PromotionDto } from './promotions/promotionTypes';

export function PromotionCatalogPage() {
  const pm = usePromotionCatalog();

  const columns: DataTableColumn<PromotionDto>[] = [
    {
      key: 'code',
      header: 'Mã CTKM',
      render: (p) => (
        <div className="inline-flex items-center gap-1.5 group">
          <span className="font-mono-data text-sm font-bold text-primary">{p.promotionCode}</span>
          <button
            type="button"
            title="Sao chép mã"
            onClick={(e) => {
              e.stopPropagation();
              pm.copyPromoCode(p.promotionCode);
            }}
            className="p-1 rounded hover:bg-surface-container text-outline hover:text-primary opacity-70 group-hover:opacity-100 transition-all cursor-pointer"
          >
            {pm.copiedCode === p.promotionCode ? (
              <Check className="w-3.5 h-3.5 text-emerald-600" />
            ) : (
              <Copy className="w-3.5 h-3.5" />
            )}
          </button>
        </div>
      ),
    },
    {
      key: 'name',
      header: 'Tên chương trình',
      render: (p) => (
        <div>
          <div className="text-sm font-semibold text-on-surface">{p.programName}</div>
          <div className="text-xs text-outline">Đơn tối thiểu: {formatVnd(p.minOrderAmount)}</div>
        </div>
      ),
    },
    {
      key: 'val',
      header: 'Mức giảm',
      align: 'right',
      render: (p) => (
        <span className="font-mono-data text-sm font-bold text-tertiary">
          {p.discountType === 'Percentage' ? `${p.discountValue}%` : formatVnd(p.discountValue)}
        </span>
      ),
    },
    {
      key: 'usage',
      header: 'Lượt dùng',
      render: (p) => <UsageProgress usedCount={p.usedCount ?? 0} usageLimit={p.usageLimit} />,
    },
    {
      key: 'period',
      header: 'Hiệu lực',
      render: (p) => (
        <span className="font-mono-data text-sm">
          {formatDate(p.startDate)} → {formatDate(p.endDate)}
        </span>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (p) => (
        <StatusBadge
          label={p.isActive ? 'Đang chạy' : 'Tạm ngưng'}
          tone={p.isActive ? 'safe' : 'neutral'}
        />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Khuyến mãi</h2>
        </div>
        {pm.isAdmin && (
          <button
            type="button"
            onClick={pm.startNew}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
          >
            <Plus className="w-4 h-4" />
            <span>Thêm khuyến mãi</span>
          </button>
        )}
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={pm.keyword}
            onChange={(e) => pm.setKeyword(e.target.value)}
            placeholder="Tìm mã hoặc tên chương trình khuyến mãi..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={pm.statusFilter}
          onChange={(e) => pm.setStatusFilter(e.target.value as 'all' | 'active' | 'inactive')}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="all">Tất cả trạng thái</option>
          <option value="active">Đang chạy</option>
          <option value="inactive">Tạm ngưng</option>
        </select>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
        <DataTable
          columns={columns}
          data={pm.promotions}
          rowKey={(p) => p.id}
          loading={pm.isLoading}
          onRowClick={pm.selectPromo}
          rowClassName={(p) =>
            pm.selectedId === p.id && pm.formModalOpen ? 'bg-secondary-fixed/25' : ''
          }
        />
      </div>

      <PromotionFormModal
        open={pm.formModalOpen}
        onClose={() => pm.setFormModalOpen(false)}
        deleteModalOpen={pm.deleteModalOpen}
        onOpenDeleteModal={() => pm.setDeleteModalOpen(true)}
        onCloseDeleteModal={() => pm.setDeleteModalOpen(false)}
        isAdmin={pm.isAdmin}
        selectedId={pm.selectedId}
        selectedPromo={pm.selectedPromo}
        copiedCode={pm.copiedCode}
        promotionCode={pm.promotionCode}
        onPromotionCodeChange={pm.setPromotionCode}
        programName={pm.programName}
        onProgramNameChange={pm.setProgramName}
        discountType={pm.discountType}
        onDiscountTypeChange={pm.setDiscountType}
        discountValue={pm.discountValue}
        onDiscountValueChange={pm.setDiscountValue}
        maxDiscountAmount={pm.maxDiscountAmount}
        onMaxDiscountAmountChange={pm.setMaxDiscountAmount}
        minOrderAmount={pm.minOrderAmount}
        onMinOrderAmountChange={pm.setMinOrderAmount}
        startDate={pm.startDate}
        onStartDateChange={pm.setStartDate}
        endDate={pm.endDate}
        onEndDateChange={pm.setEndDate}
        description={pm.description}
        onDescriptionChange={pm.setDescription}
        usageLimit={pm.usageLimit}
        onUsageLimitChange={pm.setUsageLimit}
        selectedIsActive={pm.selectedIsActive}
        error={pm.error}
        isSaving={pm.saveMutation.isPending}
        isDeleting={pm.deleteMutation.isPending}
        onCopyPromoCode={pm.copyPromoCode}
        onGeneratePromoCode={pm.generatePromoCode}
        onSave={() => pm.saveMutation.mutate()}
        onToggleActive={() =>
          pm.selectedId &&
          pm.toggleMutation.mutate({ id: pm.selectedId, next: !pm.selectedIsActive })
        }
        onConfirmDelete={() => pm.selectedId && pm.deleteMutation.mutate(pm.selectedId)}
      />
    </div>
  );
}
