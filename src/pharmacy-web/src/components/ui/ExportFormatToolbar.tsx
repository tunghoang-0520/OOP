import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Download, FileSpreadsheet } from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../../context/AuthContext';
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
  const { user } = useAuth();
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
    <div className="inline-flex items-center gap-2">
      <select
        value={activeFormat}
        onChange={(e) => setSelectedFormat(e.target.value)}
        className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs font-medium text-on-surface outline-none focus:ring-2 focus:ring-primary/25 focus:border-primary"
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
        className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-surface-lowest border border-input-border text-xs font-semibold text-on-surface hover:border-primary hover:bg-surface-low transition-colors cursor-pointer disabled:opacity-50"
      >
        <Download className="w-3.5 h-3.5 text-primary" />
        <span>{exporting ? 'Đang xuất...' : label}</span>
      </button>
      {user?.role === 'Admin' && (
        <Link
          to="/reports/excel-template"
          title="Chỉnh sửa khung mẫu Excel cho 5 báo cáo"
          className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-surface-lowest border border-border-hairline text-xs font-semibold text-on-surface-variant hover:border-primary hover:text-primary transition-colors"
        >
          <FileSpreadsheet className="w-3.5 h-3.5" />
          <span>Khung mẫu</span>
        </Link>
      )}
    </div>
  );
}
