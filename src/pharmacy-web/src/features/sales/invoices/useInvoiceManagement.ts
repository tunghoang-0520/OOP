import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../../lib/apiClient';
import { addDays, toIsoDateInput } from '../../../lib/formatters';
import { useAuth } from '../../../context/AuthContext';
import { useAlertStream } from '../../../context/AlertStreamContext';
import { usePharmacyProfile } from '../../system/usePharmacyProfile';
import { usePrintSettings } from '../../system/usePrintSettings';
import type {
  InvoiceManagementDetailDto,
  InvoiceManagementSummaryDto,
} from './invoiceTypes';

export function useInvoiceManagement() {
  const { hasRole } = useAuth();
  const { refreshNow } = useAlertStream();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const { settings: printSettings } = usePrintSettings();
  const navigate = useNavigate();
  const qc = useQueryClient();

  const isAdmin = hasRole('Admin');

  const [fromDate, setFromDate] = useState(() => toIsoDateInput(addDays(new Date(), -30)));
  const [toDate, setToDate] = useState(() => toIsoDateInput(new Date()));
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [paymentFilter, setPaymentFilter] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const [detailInvoiceId, setDetailInvoiceId] = useState<number | null>(null);
  const [printInvoiceId, setPrintInvoiceId] = useState<number | null>(null);
  const [cancelTarget, setCancelTarget] = useState<InvoiceManagementSummaryDto | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [cancelError, setCancelError] = useState<string | null>(null);

  const { data: invoices = [], isLoading } = useQuery({
    queryKey: ['invoices-management', fromDate, toDate, statusFilter, paymentFilter, keyword],
    queryFn: () => {
      const qs = new URLSearchParams();
      if (fromDate) qs.set('fromDate', fromDate);
      if (toDate) qs.set('toDate', toDate);
      if (statusFilter) qs.set('status', statusFilter);
      if (paymentFilter) qs.set('paymentMethod', paymentFilter);
      if (keyword.trim()) qs.set('keyword', keyword.trim());
      return apiGet<InvoiceManagementSummaryDto[]>(
        `/api/sales/invoices/management?${qs.toString()}`
      );
    },
  });

  const activeDetailId = detailInvoiceId ?? printInvoiceId;
  const { data: invoiceDetail, isLoading: loadingDetail } = useQuery({
    queryKey: ['invoice-management-detail', activeDetailId],
    enabled: activeDetailId !== null,
    queryFn: () =>
      apiGet<InvoiceManagementDetailDto>(`/api/sales/invoices/${activeDetailId}/detail`),
  });

  const cancelMutation = useMutation({
    mutationFn: () => {
      if (!cancelTarget) throw new Error('Không tìm thấy hóa đơn cần hủy.');
      return apiPost(`/api/sales/invoices/${cancelTarget.id}/cancel`, {
        reason: cancelReason.trim(),
      });
    },
    onSuccess: () => {
      toast.success('Đã hủy hóa đơn và hoàn tồn kho FEFO.');
      setCancelTarget(null);
      setCancelReason('');
      setCancelError(null);
      qc.invalidateQueries({ queryKey: ['invoices-management'] });
      qc.invalidateQueries({ queryKey: ['pos-invoices'] });
      qc.invalidateQueries({ queryKey: ['pos-drugs'] });
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      refreshNow();
    },
    onError: (e) => {
      setCancelError(
        e instanceof ApiError || e instanceof Error ? e.message : 'Không thể hủy hóa đơn.'
      );
    },
  });

  const kpis = useMemo(() => {
    const completed = invoices.filter((i) => i.status === 'Completed');
    const cancelled = invoices.filter((i) => i.status === 'Cancelled');
    const revenue = completed.reduce((acc, i) => acc + i.totalAmount, 0);
    return {
      totalCount: invoices.length,
      completedCount: completed.length,
      cancelledCount: cancelled.length,
      totalRevenue: revenue,
    };
  }, [invoices]);

  const openCancelModal = (invoice: InvoiceManagementSummaryDto) => {
    setCancelError(null);
    setCancelReason('');
    setCancelTarget(invoice);
  };

  const confirmCancel = () => {
    if (!cancelReason.trim()) {
      setCancelError('Vui lòng nhập lý do hủy hóa đơn.');
      return;
    }
    setCancelError(null);
    cancelMutation.mutate();
  };

  return {
    navigate,
    isAdmin,
    pharmacyProfile,
    printSettings,
    fromDate,
    setFromDate,
    toDate,
    setToDate,
    statusFilter,
    setStatusFilter,
    paymentFilter,
    setPaymentFilter,
    keyword,
    setKeyword,
    detailInvoiceId,
    setDetailInvoiceId,
    printInvoiceId,
    setPrintInvoiceId,
    cancelTarget,
    setCancelTarget,
    cancelReason,
    setCancelReason,
    cancelError,
    invoices,
    isLoading,
    invoiceDetail,
    loadingDetail,
    cancelMutation,
    kpis,
    openCancelModal,
    confirmCancel,
  };
}
