import { useEffect, useState, type CSSProperties } from 'react';
import { useSearchParams } from 'react-router-dom';
import { FileSpreadsheet, QrCode, ShieldCheck } from 'lucide-react';
import { ExcelReportTemplatePanel } from './settings/ExcelReportTemplatePanel';
import { VietQrSettingsPanel } from '../sales/VietQrSettingsPanel';

type ConfigTab = 'excel' | 'vietqr';

interface ConfigurationManagementPageProps {
  defaultTab?: ConfigTab;
}

/** Hợp nhất quản lý cấu hình hệ thống: Mẫu báo cáo Excel (BC01–BC05) và Tài khoản VietQR. */
export function ConfigurationManagementPage({ defaultTab = 'excel' }: ConfigurationManagementPageProps) {
  const [searchParams, setSearchParams] = useSearchParams();
  const paramTab = searchParams.get('tab');
  const resolvedInitial: ConfigTab =
    paramTab === 'vietqr' || paramTab === 'excel' ? paramTab : defaultTab;

  const [activeTab, setActiveTab] = useState<ConfigTab>(resolvedInitial);

  useEffect(() => {
    if (paramTab === 'vietqr' || paramTab === 'excel') {
      setActiveTab(paramTab);
    } else {
      setActiveTab(defaultTab);
    }
  }, [paramTab, defaultTab]);

  const handleSelectTab = (tab: ConfigTab) => {
    setActiveTab(tab);
    setSearchParams({ tab }, { replace: true });
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Cấu hình</h2>
        </div>
        <div
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-emerald-200 bg-emerald-50 text-xs font-semibold text-emerald-700"
          title="Chỉ tài khoản Quản trị viên mới có quyền chỉnh sửa cấu hình hệ thống."
        >
          <ShieldCheck className="w-4 h-4 shrink-0" />
          <span>Chỉ Admin</span>
        </div>
      </div>

      <div
        className="flex items-center gap-2 border-b border-border-hairline pb-2 animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <button
          type="button"
          onClick={() => handleSelectTab('excel')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            activeTab === 'excel'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <FileSpreadsheet className="w-4 h-4" />
          <span>Mẫu báo cáo Excel</span>
        </button>
        <button
          type="button"
          onClick={() => handleSelectTab('vietqr')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-all duration-200 active:scale-[0.98] ${
            activeTab === 'vietqr'
              ? 'btn-primary-gradient btn-shine text-white shadow-sm'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface hover:bg-surface-container/70'
          }`}
        >
          <QrCode className="w-4 h-4" />
          <span>Cấu hình VietQR</span>
        </button>
      </div>

      {activeTab === 'excel' ? (
        <ExcelReportTemplatePanel key="tab-excel" />
      ) : (
        <VietQrSettingsPanel key="tab-vietqr" />
      )}
    </div>
  );
}
