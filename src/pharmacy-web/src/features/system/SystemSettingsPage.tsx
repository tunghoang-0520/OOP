import { Clock, QrCode, RotateCcw, Save, ShieldCheck } from 'lucide-react';
import { ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { VietQrSettingsPanel } from '../sales/VietQrSettingsPanel';
import { AuditLogPanel } from './AuditLogPanel';
import { BackupRestorePanel } from './BackupRestorePanel';
import { ExcelReportTemplatePanel } from './settings/ExcelReportTemplatePanel';
import { PrintPeripheralsPreview } from './settings/PrintPeripheralsPreview';
import { SettingFieldRenderer } from './settings/SettingFieldRenderer';
import {
  formatDateTimeVi,
  GROUP_META,
  GROUPED_FIELDS,
  HIDDEN_SETTING_KEYS,
  type SystemSettingItemDto,
} from './settings/settingsMetadata';
import { useSystemSettings } from './settings/useSystemSettings';

export function SystemSettingsPage() {
  const ss = useSystemSettings();
  const showSystemSettingsForm = ss.visibleCategories.length > 0;
  const showVietQrSection = Boolean(ss.activeGroupMeta.includesVietQr);
  const showExcelTemplateSection = Boolean(ss.activeGroupMeta.includesExcelTemplate);

  return (
    <div className="space-y-6 animate-fade-slide-in">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3">
        <h2 className="font-headline text-2xl sm:text-[26px] font-bold tracking-tight text-on-surface">
          Quản lý Cấu hình
        </h2>

        <div className="flex items-center gap-2">
          <div className="hidden md:flex items-center gap-2 text-xs sm:text-sm font-medium text-on-surface-variant bg-surface-lowest border border-border-hairline rounded-xl px-3.5 py-2 shadow-clinical transition-all duration-200 hover:border-primary/30 hover:shadow-sm">
            <ShieldCheck className="w-4 h-4 text-primary shrink-0" />
            <span>Chỉ Admin</span>
          </div>
        </div>
      </div>

      <div className="bg-surface-lowest border border-border-hairline rounded-2xl p-1.5 inline-flex flex-wrap items-center gap-1.5 shadow-clinical">
        {GROUP_META.map((group) => {
          const isActive = ss.activeGroup === group.code;
          return (
            <button
              key={group.code}
              type="button"
              onClick={() => ss.handleSelectGroup(group.code)}
              className={`inline-flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-semibold transition-all duration-200 cursor-pointer active:scale-[0.98] ${
                isActive
                  ? 'bg-primary text-white shadow-md shadow-primary/20'
                  : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
              }`}
            >
              {group.icon}
              <span>{group.title}</span>
            </button>
          );
        })}
      </div>

      <FormErrorBanner
        message={
          ss.error ??
          (ss.isError
            ? ss.queryError instanceof ApiError || ss.queryError instanceof Error
              ? `Không thể tải cấu hình hệ thống: ${ss.queryError.message}`
              : 'Không thể tải cấu hình hệ thống từ máy chủ.'
            : null)
        }
      />

      {ss.isError && !ss.isLoading && (
        <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 flex items-center justify-between gap-3">
          <span className="text-xs text-outline">
            Vui lòng kiểm tra máy chủ Pharmacy.WebApi đã được khởi động lại với bản build mới nhất chưa.
          </span>
          <button
            type="button"
            onClick={() => ss.refetch()}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-border-hairline text-xs font-semibold text-on-surface hover:bg-surface-container shrink-0"
          >
            <RotateCcw className="w-3.5 h-3.5" />
            Tải lại
          </button>
        </div>
      )}

      {showExcelTemplateSection && <ExcelReportTemplatePanel />}

      {showSystemSettingsForm && (
        <form
          id="system-settings-form"
          key={ss.activeGroup}
          onSubmit={(e) => {
            e.preventDefault();
            ss.triggerSave();
          }}
          className="space-y-6 animate-fade-slide-in"
        >
          {ss.isLoading ? (
            <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical p-10 text-center text-sm text-outline">
              Đang tải cấu hình hệ thống...
            </div>
          ) : (
            ss.visibleCategories.map((cat) => {
              const catItems =
                ss.snapshot?.items.filter(
                  (i) => i.category === cat.code && !HIDDEN_SETTING_KEYS.has(i.key)
                ) ?? [];
              if (catItems.length === 0) return null;

              const itemByKey = new Map(catItems.map((i) => [i.key, i]));
              const groups = GROUPED_FIELDS[cat.code] ?? [];
              const groupedKeys = new Set(groups.flatMap((g) => g.keys));
              const ungroupedItems = catItems.filter((i) => !groupedKeys.has(i.key));

              return (
                <section
                  key={cat.code}
                  className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden transition-all duration-300 hover:shadow-md hover:border-primary/20"
                >
                  {(ss.visibleCategories.length > 1 || showVietQrSection) && (
                    <div className="px-6 py-4 bg-gradient-to-r from-surface-base/80 to-surface-lowest border-b border-border-hairline flex items-center gap-3">
                      <div className="w-9 h-9 rounded-xl bg-primary/10 flex items-center justify-center shrink-0 transition-transform duration-200 hover:scale-105">
                        {cat.icon}
                      </div>
                      <div className="min-w-0">
                        <h3 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                          {cat.title}
                        </h3>
                      </div>
                    </div>
                  )}

                  <div className="p-6 space-y-6">
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-x-8 gap-y-6">
                      {ungroupedItems.map((item) => {
                        const isModified = ss.isItemModified(item);
                        return (
                          <div
                            key={item.key}
                            className={`flex flex-col justify-between gap-3 rounded-xl p-3.5 -m-1.5 transition-all duration-200 hover:bg-surface-base/60 focus-within:bg-primary/[0.03] focus-within:ring-1 focus-within:ring-primary/20 ${
                              isModified ? 'border-l-[3px] border-amber-500 bg-amber-50/40' : ''
                            }`}
                          >
                            <div className="flex items-center justify-between gap-2">
                              <h4 className="font-headline text-[15px] font-bold text-on-surface">
                                {ss.getShortLabel(item)}
                              </h4>
                              {isModified && (
                                <span className="inline-flex items-center gap-1.5 text-xs font-semibold px-2.5 py-0.5 rounded-full shrink-0 bg-amber-500/15 text-amber-700">
                                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                                  Chưa lưu
                                </span>
                              )}
                            </div>
                            <SettingFieldRenderer
                              item={item}
                              labelText={ss.getShortLabel(item)}
                              currentInput={ss.formValues[item.key] ?? ''}
                              isClearingThisSecret={Boolean(ss.clearSecretKeys[item.key])}
                              onUpdateField={ss.updateField}
                              onToggleBoolean={ss.toggleBooleanField}
                              onUpdateSecret={ss.updateSecretField}
                              onMarkClearSecret={ss.markClearSecret}
                            />
                          </div>
                        );
                      })}

                      {groups.map((group) => {
                        const groupItems = group.keys
                          .map((k) => itemByKey.get(k))
                          .filter((x): x is SystemSettingItemDto => Boolean(x));
                        if (groupItems.length === 0) return null;
                        const groupModified = groupItems.some(ss.isItemModified);

                        return (
                          <div
                            key={group.id}
                            className={`md:col-span-2 rounded-2xl border border-border-hairline bg-surface-base/35 p-4 sm:p-5 space-y-4 transition-all duration-200 hover:border-primary/30 ${
                              groupModified
                                ? 'border-l-[3px] border-l-amber-500 bg-amber-50/30'
                                : ''
                            }`}
                          >
                            <div className="flex items-center justify-between gap-2 border-b border-border-hairline pb-2.5">
                              <h4 className="font-headline text-[15px] font-bold text-on-surface">
                                {group.title}
                              </h4>
                              {groupModified && (
                                <span className="inline-flex items-center gap-1.5 text-xs font-semibold px-2.5 py-0.5 rounded-full shrink-0 bg-amber-500/15 text-amber-700">
                                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                                  Chưa lưu
                                </span>
                              )}
                            </div>
                            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                              {groupItems.map((subItem) => (
                                <div
                                  key={subItem.key}
                                  className="space-y-2 sm:col-span-1 lg:col-span-2"
                                >
                                  <label className="block text-sm font-semibold text-on-surface">
                                    {ss.getShortLabel(subItem)}
                                  </label>
                                  <SettingFieldRenderer
                                    item={subItem}
                                    labelText={ss.getShortLabel(subItem)}
                                    currentInput={ss.formValues[subItem.key] ?? ''}
                                    isClearingThisSecret={Boolean(ss.clearSecretKeys[subItem.key])}
                                    onUpdateField={ss.updateField}
                                    onToggleBoolean={ss.toggleBooleanField}
                                    onUpdateSecret={ss.updateSecretField}
                                    onMarkClearSecret={ss.markClearSecret}
                                  />
                                </div>
                              ))}
                            </div>
                          </div>
                        );
                      })}
                    </div>

                    {cat.code === 'PRINT_PERIPHERALS' && (
                      <PrintPeripheralsPreview formValues={ss.formValues} />
                    )}

                    {cat.code === 'AUDIT_LOG' && <AuditLogPanel />}

                    {cat.code === 'BACKUP_RESTORE' && <BackupRestorePanel />}
                  </div>
                </section>
              );
            })
          )}
        </form>
      )}

      {showVietQrSection && (
        <section className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden animate-fade-slide-in transition-all duration-300 hover:shadow-md hover:border-primary/20">
          <div className="px-6 py-4 bg-gradient-to-r from-surface-base/80 to-surface-lowest border-b border-border-hairline flex items-center gap-3">
            <div className="w-9 h-9 rounded-xl bg-primary/10 flex items-center justify-center shrink-0">
              <QrCode className="w-5 h-5 text-primary" />
            </div>
            <div className="min-w-0">
              <h3 className="font-headline text-base sm:text-lg font-bold text-on-surface">
                Thanh toán VietQR
              </h3>
            </div>
          </div>
          <div className="p-6">
            <VietQrSettingsPanel />
          </div>
        </section>
      )}

      {showExcelTemplateSection && <ExcelReportTemplatePanel />}

      {showSystemSettingsForm && (
        <div
          className={`bg-surface-lowest rounded-2xl border p-4 sm:px-6 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 transition-all duration-300 ${
            ss.hasChanges
              ? 'sticky bottom-3 z-20 border-primary/40 shadow-lg ring-1 ring-primary/15'
              : 'border-border-hairline shadow-clinical'
          }`}
        >
          <div className="flex flex-wrap items-center gap-2 text-sm text-on-surface-variant">
            <Clock className="w-4 h-4 text-primary shrink-0" />
            <span>
              Cập nhật gần nhất:{' '}
              <strong className="text-on-surface">
                {ss.snapshot?.lastUpdatedByName ? `${ss.snapshot.lastUpdatedByName} — ` : ''}
                {formatDateTimeVi(ss.snapshot?.lastUpdatedAt ?? null)}
              </strong>
            </span>
            {ss.hasChanges && (
              <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-amber-500/15 text-amber-700">
                <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                {ss.modifiedCount} thay đổi chưa lưu
              </span>
            )}
          </div>

          <div className="flex items-center gap-2.5">
            <button
              type="submit"
              form="system-settings-form"
              disabled={ss.isLoading || ss.saveMutation.isPending || !ss.hasChanges}
              className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-primary text-white text-sm font-semibold hover:bg-primary/90 hover:-translate-y-0.5 hover:shadow-md hover:shadow-primary/25 active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed disabled:hover:translate-y-0 disabled:hover:shadow-none transition-all duration-200 cursor-pointer"
            >
              <Save className="w-4 h-4" />
              {ss.saveMutation.isPending ? 'Đang lưu...' : 'Lưu cấu hình'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
