import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Download, Loader2 } from 'lucide-react';
import { toast } from 'sonner';
import { apiDownload, apiGet, ApiError } from '../../lib/apiClient';

export interface ReportFormatOption {
  formatCode: string;
  displayName: string;
  fileExtension: string;
}

interface ExportFormatToolbarProps {
  reportType: 'bc01' | 'bc02' | 'bc03' | 'bc04' | 'bc05';
  queryParams?: Record<string, string | number | boolean | undefined | null>;
  label?: string;
}

export function ExportFormatToolbar({
  reportType,
  queryParams = {},
  label = 'Xuất báo cáo',
}: ExportFormatToolbarProps) {
  const { data: formats = [] } = useQuery({
    queryKey: ['report-export-formats'],
    queryFn: () => apiGet<ReportFormatOption[]>('/api/reports/export-formats'),
    staleTime: 60_000,
  });

  const [selectedFormat, setSelectedFormat] = useState<string>('');
  const [exporting, setExporting] = useState(false);

  const activeFormat = selectedFormat || formats[0]?.formatCode || 'EXCEL';

  const handleExport = async () => {
    setExporting(true);
    try {
      const params = new URLSearchParams();
      params.set('format', activeFormat);
      for (const [key, value] of Object.entries(queryParams)) {
        if (value !== undefined && value !== null && value !== '') {
          params.set(key, String(value));
        }
      }

      const ext = formats.find((f) => f.formatCode === activeFormat)?.fileExtension || '.xlsx';
      await apiDownload(`/api/reports/export/${reportType}?${params.toString()}`, `${reportType}${ext}`);
      toast.success(`Xuất báo cáo ${activeFormat} thành công.`);
    } catch (err) {
      const msg = err instanceof ApiError ? err.message : 'Không thể xuất báo cáo.';
      toast.error(msg);
    } finally {
      setExporting(false);
    }
  };

  return (
    <div className="inline-flex items-center gap-1.5 p-1 rounded-xl bg-surface-low/80 border border-border-hairline shadow-xs">
      <select
        value={activeFormat}
        onChange={(e) => setSelectedFormat(e.target.value)}
        aria-label="Chọn định dạng xuất báo cáo"
        className="h-8 px-2.5 bg-surface-lowest border border-border-hairline rounded-lg text-xs font-medium text-on-surface outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary transition-colors cursor-pointer"
      >
        {formats.map((f) => (
          <option key={f.formatCode} value={f.formatCode}>
            {f.displayName}
          </option>
        ))}
      </select>
      <button
        type="button"
        disabled={exporting}
        onClick={handleExport}
        className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-primary text-white text-xs font-semibold hover:bg-primary-dark active:translate-y-px transition-all cursor-pointer disabled:opacity-60 disabled:cursor-not-allowed shadow-xs"
      >
        {exporting ? (
          <Loader2 className="w-3.5 h-3.5 animate-spin" />
        ) : (
          <Download className="w-3.5 h-3.5" />
        )}
        <span>{exporting ? 'Đang xuất...' : label}</span>
      </button>
    </div>
  );
}
