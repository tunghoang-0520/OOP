import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiGet, apiPost, ApiError } from '../../../lib/apiClient';
import { toIsoDateInput } from '../../../lib/formatters';
import {
  getDefaultShiftFromDate,
  type CurrentWorkShiftResponse,
  type WorkShiftDetailDto,
} from './shiftTypes';

/** Manages shift queries, filter state, modal visibility, and close-shift submission. */
export function useShiftManagement() {
  const qc = useQueryClient();

  const [fromDate, setFromDate] = useState(getDefaultShiftFromDate);
  const [toDate, setToDate] = useState(() => toIsoDateInput(new Date()));
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [keyword, setKeyword] = useState('');

  const [openModalVisible, setOpenModalVisible] = useState(false);

  const [closeModalVisible, setCloseModalVisible] = useState(false);
  const [actualCashInput, setActualCashInput] = useState('');
  const [closeNotesInput, setCloseNotesInput] = useState('');
  const [closeError, setCloseError] = useState<string | null>(null);

  const [selectedShift, setSelectedShift] = useState<WorkShiftDetailDto | null>(null);

  const { data: currentData, isLoading: loadingCurrent } = useQuery({
    queryKey: ['current-shift'],
    queryFn: () => apiGet<CurrentWorkShiftResponse>('/api/shifts/current'),
  });

  const { data: shiftList = [], isLoading: loadingList } = useQuery({
    queryKey: ['shifts-history', fromDate, toDate, statusFilter, keyword],
    queryFn: () => {
      const qs = new URLSearchParams();
      if (fromDate) qs.set('fromDate', fromDate);
      if (toDate) qs.set('toDate', toDate);
      if (statusFilter) qs.set('status', statusFilter);
      if (keyword.trim()) qs.set('keyword', keyword.trim());
      return apiGet<WorkShiftDetailDto[]>(`/api/shifts?${qs.toString()}`);
    },
  });

  const activeShift = currentData?.hasOpenShift ? currentData.shift : null;

  const closeShiftMutation = useMutation({
    mutationFn: () => {
      if (!activeShift) throw new Error('Không có ca đang mở.');
      return apiPost<WorkShiftDetailDto>(`/api/shifts/${activeShift.id}/close`, {
        actualClosingCash: Number(actualCashInput),
        closeNotes: closeNotesInput.trim() || null,
      });
    },
    onSuccess: (closed) => {
      toast.success(`Đã đóng & bàn giao ca ${closed.shiftCode}.`);
      setCloseModalVisible(false);
      setActualCashInput('');
      setCloseNotesInput('');
      setCloseError(null);
      qc.invalidateQueries({ queryKey: ['current-shift'] });
      qc.invalidateQueries({ queryKey: ['shifts-history'] });
    },
    onError: (e) => {
      setCloseError(
        e instanceof ApiError || e instanceof Error ? e.message : 'Không thể đóng ca làm việc.'
      );
    },
  });

  const previewVariance = useMemo(() => {
    if (!activeShift || actualCashInput.trim() === '') return null;
    const actual = Number(actualCashInput);
    if (Number.isNaN(actual)) return null;
    return actual - activeShift.expectedCash;
  }, [activeShift, actualCashInput]);

  const openCloseShiftModal = () => {
    if (!activeShift) return;
    setCloseError(null);
    setActualCashInput(String(activeShift.expectedCash));
    setCloseNotesInput('');
    setCloseModalVisible(true);
  };

  const submitCloseShift = () => {
    const amount = Number(actualCashInput);
    if (actualCashInput.trim() === '' || Number.isNaN(amount) || amount < 0) {
      setCloseError('Vui lòng nhập tiền mặt thực kiểm hợp lệ (không âm).');
      return;
    }
    setCloseError(null);
    closeShiftMutation.mutate();
  };

  return {
    fromDate,
    setFromDate,
    toDate,
    setToDate,
    statusFilter,
    setStatusFilter,
    keyword,
    setKeyword,
    openModalVisible,
    setOpenModalVisible,
    closeModalVisible,
    setCloseModalVisible,
    actualCashInput,
    setActualCashInput,
    closeNotesInput,
    setCloseNotesInput,
    closeError,
    selectedShift,
    setSelectedShift,
    loadingCurrent,
    loadingList,
    activeShift,
    shiftList,
    previewVariance,
    isClosingShift: closeShiftMutation.isPending,
    openCloseShiftModal,
    submitCloseShift,
  };
}
