import { Link } from 'react-router-dom';
import { ArrowLeft, ShieldCheck } from 'lucide-react';
import { ExcelReportTemplatePanel } from './settings/ExcelReportTemplatePanel';

export function ExcelReportTemplatePage() {
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div className="flex items-center gap-3">
          <Link
            to="/reports/inventory"
            className="group inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-on-surface-variant hover:text-primary transition-all duration-200"
          >
            <ArrowLeft className="w-3.5 h-3.5 transition-transform duration-200 group-hover:-translate-x-0.5" />
            <span>Quay lại Báo cáo</span>
          </Link>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Khung mẫu Báo cáo Excel
          </h2>
        </div>
        <div className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-emerald-200 bg-emerald-50 text-xs font-semibold text-emerald-700">
          <ShieldCheck className="w-4 h-4 shrink-0" />
          <span>Chỉ Admin</span>
        </div>
      </div>

      <ExcelReportTemplatePanel />
    </div>
  );
}
