import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Clock, Plus, Save, Trash2, XCircle } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPost, apiPut, ApiError } from '../../lib/apiClient';
import {
  addDays,
  formatDate,
  formatNumber,
  toIsoDateInput,
  translatePrescriptionStatus,
  type PrescriptionStatus,
} from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';

interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
}

interface DrugDto {
  drugId: number;
  drugCode: string;
  drugName: string;
  unit: string;
  isPrescriptionOnly: boolean;
}

interface PrescriptionItemDto {
  drugId: number;
  prescribedQuantity: number;
  dosage: string;
  usageInstructions?: string | null;
}

interface PrescriptionDto {
  id: number;
  prescriptionCode: string;
  customerId: number;
  prescribingDoctor: string;
  medicalFacility: string;
  diagnosis: string;
  prescriptionDate: string;
  prescriptionStatus: PrescriptionStatus;
  notes: string | null;
  items: PrescriptionItemDto[];
}

export function PrescriptionPage() {
  const qc = useQueryClient();

  const [filterFrom, setFilterFrom] = useState(toIsoDateInput(addDays(new Date(), -90)));
  const [filterTo, setFilterTo] = useState(toIsoDateInput(new Date()));
  const [filterStatus, setFilterStatus] = useState('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<PrescriptionStatus>('Pending');
  const [prescriptionCode, setPrescriptionCode] = useState(`RX-${Date.now().toString().slice(-6)}`);
  const [customerId, setCustomerId] = useState<number>(0);
  const [doctor, setDoctor] = useState('');
  const [facility, setFacility] = useState('');
  const [diagnosis, setDiagnosis] = useState('');
  const [prescriptionDate, setPrescriptionDate] = useState(toIsoDateInput(new Date()));
  const [notes, setNotes] = useState('');
  const [items, setItems] = useState<PrescriptionItemDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  const [addDrugId, setAddDrugId] = useState<number>(0);
  const [addQty, setAddQty] = useState(1);
  const [addDosage, setAddDosage] = useState('Ngày uống 2 lần sau ăn');

  const { data: customers = [] } = useQuery({
    queryKey: ['customers-all'],
    queryFn: () => apiGet<CustomerDto[]>('/api/customers'),
  });

  const { data: drugs = [] } = useQuery({
    queryKey: ['drugs-all'],
    queryFn: () => apiGet<DrugDto[]>('/api/catalog/drugs'),
  });

  const { data: prescriptions = [], isLoading } = useQuery({
    queryKey: ['prescriptions', filterFrom, filterTo, filterStatus],
    queryFn: () => {
      const p = new URLSearchParams();
      if (filterFrom) p.set('fromDate', filterFrom);
      if (filterTo) p.set('toDate', filterTo);
      if (filterStatus) p.set('status', filterStatus);
      return apiGet<PrescriptionDto[]>(`/api/prescriptions?${p.toString()}`);
    },
  });

  const customerMap = useMemo(() => new Map(customers.map((c) => [c.id, c.fullName])), [customers]);
  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);

  const isEditable = !selectedId || currentStatus === 'Pending';

  const startNew = () => {
    setSelectedId(null);
    setCurrentStatus('Pending');
    setPrescriptionCode(`RX-${Date.now().toString().slice(-6)}`);
    setCustomerId(customers[0]?.id || 0);
    setDoctor('');
    setFacility('');
    setDiagnosis('');
    setPrescriptionDate(toIsoDateInput(new Date()));
    setNotes('');
    setItems([]);
    setError(null);
  };

  const selectRx = (rx: PrescriptionDto) => {
    setSelectedId(rx.id);
    setCurrentStatus(rx.prescriptionStatus);
    setPrescriptionCode(rx.prescriptionCode);
    setCustomerId(rx.customerId);
    setDoctor(rx.prescribingDoctor);
    setFacility(rx.medicalFacility);
    setDiagnosis(rx.diagnosis);
    setPrescriptionDate(toIsoDateInput(new Date(rx.prescriptionDate)));
    setNotes(rx.notes || '');
    setItems(
      rx.items.map((i) => ({
        drugId: i.drugId,
        prescribedQuantity: i.prescribedQuantity,
        dosage: i.dosage,
        usageInstructions: i.usageInstructions ?? null,
      }))
    );
    setError(null);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId && !prescriptionCode.trim()) throw new Error('Mã đơn thuốc không được để trống.');
      if (!customerId) throw new Error('Vui lòng chọn khách hàng.');
      if (!doctor.trim() || !facility.trim() || !diagnosis.trim()) {
        throw new Error('Vui lòng nhập đầy đủ Bác sĩ, Cơ sở y tế và Chẩn đoán.');
      }
      if (items.length === 0) throw new Error('Đơn thuốc phải có ít nhất 1 thuốc.');

      if (selectedId) {
        return apiPut<PrescriptionDto>(`/api/prescriptions/${selectedId}`, {
          prescribingDoctor: doctor.trim(),
          medicalFacility: facility.trim(),
          diagnosis: diagnosis.trim(),
          prescriptionDate,
          items,
          notes: notes.trim() || null,
        });
      } else {
        return apiPost<PrescriptionDto>('/api/prescriptions', {
          prescriptionCode: prescriptionCode.trim(),
          customerId,
          prescribingDoctor: doctor.trim(),
          medicalFacility: facility.trim(),
          diagnosis: diagnosis.trim(),
          prescriptionDate,
          items,
          notes: notes.trim() || null,
        });
      }
    },
    onSuccess: (res) => {
      toast.success(selectedId ? 'Cập nhật đơn thuốc Pending thành công.' : 'Lập đơn thuốc Rx thành công.');
      setSelectedId(res.id);
      setCurrentStatus(res.prescriptionStatus);
      qc.invalidateQueries({ queryKey: ['prescriptions'] });
    },
    onError: (e) => setError(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu đơn thuốc.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return;
      const reason = window.prompt('Nhập lý do hủy đơn thuốc:') || 'Hủy đơn theo yêu cầu';
      return apiPost<PrescriptionDto>(`/api/prescriptions/${selectedId}/cancel`, { reason });
    },
    onSuccess: (res) => {
      if (!res) return;
      toast.success('Đã hủy đơn thuốc.');
      setCurrentStatus(res.prescriptionStatus);
      qc.invalidateQueries({ queryKey: ['prescriptions'] });
    },
    onError: (e) => setError(e instanceof ApiError ? e.message : 'Không thể hủy đơn thuốc.'),
  });

  const markExpiredMutation = useMutation({
    mutationFn: () => apiPost<PrescriptionDto>(`/api/prescriptions/${selectedId}/mark-expired`, {}),
    onSuccess: (res) => {
      toast.success(`Trạng thái đơn hiện tại: ${translatePrescriptionStatus(res.prescriptionStatus)}.`);
      setCurrentStatus(res.prescriptionStatus);
      qc.invalidateQueries({ queryKey: ['prescriptions'] });
    },
    onError: (e) => setError(e instanceof ApiError ? e.message : 'Không thể đánh dấu quá hạn.'),
  });

  const columns: DataTableColumn<PrescriptionDto>[] = [
    { key: 'code', header: 'Mã Đơn Rx', render: (r) => <span className="font-mono-data font-bold text-primary">{r.prescriptionCode}</span> },
    {
      key: 'cust',
      header: 'Bệnh nhân / Bác sĩ',
      render: (r) => (
        <div>
          <div className="font-semibold">{customerMap.get(r.customerId) || `KH #${r.customerId}`}</div>
          <div className="text-[11px] text-outline">BS. {r.prescribingDoctor}</div>
        </div>
      ),
    },
    { key: 'date', header: 'Ngày kê', render: (r) => <span className="font-mono-data text-xs">{formatDate(r.prescriptionDate)}</span> },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (r) => (
        <StatusBadge
          label={translatePrescriptionStatus(r.prescriptionStatus)}
          tone={r.prescriptionStatus === 'Fulfilled' ? 'safe' : r.prescriptionStatus === 'Pending' ? 'mint' : 'danger'}
        />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Đơn thuốc Bác sĩ (Rx) [Master-Detail #3]</h2>
          <p className="text-xs text-outline">Đơn Rx có hiệu lực 5 ngày (BR06), cho phép sửa đơn đang Pending và kiểm tra dị ứng chéo BR07+ (BFD 4.1)</p>
        </div>
        <button type="button" onClick={startNew} className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg bg-primary text-white text-xs font-semibold cursor-pointer">
          <Plus className="w-4 h-4" /> Kê đơn Rx mới
        </button>
      </div>

      <div className="bg-surface-low p-3 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs">
        <input type="date" value={filterFrom} onChange={(e) => setFilterFrom(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
        <span>đến</span>
        <input type="date" value={filterTo} onChange={(e) => setFilterTo(e.target.value)} className="h-8 px-2 rounded border border-input-border bg-surface-lowest font-mono-data" />
        <select value={filterStatus} onChange={(e) => setFilterStatus(e.target.value)} className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest">
          <option value="">Tất cả trạng thái</option>
          <option value="Pending">Chờ cấp thuốc</option>
          <option value="Fulfilled">Đã cấp đơn</option>
          <option value="Expired">Quá hạn</option>
          <option value="Cancelled">Đã hủy</option>
        </select>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div className="lg:col-span-5">
          <DataTable
            columns={columns}
            data={prescriptions}
            rowKey={(r) => r.id}
            loading={isLoading}
            onRowClick={selectRx}
            rowClassName={(r) => (selectedId === r.id ? 'bg-secondary-fixed/25' : '')}
            pageSize={10}
          />
        </div>

        <div className="lg:col-span-7 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical p-5 space-y-3.5">
          <div className="flex items-center justify-between border-b border-surface-container pb-3">
            <h3 className="font-headline text-sm font-bold">{selectedId ? `Đơn Rx #${selectedId}` : 'Soạn đơn thuốc mới'}</h3>
            <StatusBadge
              label={translatePrescriptionStatus(currentStatus)}
              tone={currentStatus === 'Fulfilled' ? 'safe' : currentStatus === 'Pending' ? 'mint' : 'danger'}
            />
          </div>

          <FormErrorBanner message={error} />

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Mã đơn Rx *</label>
              <input type="text" disabled={Boolean(selectedId)} value={prescriptionCode} onChange={(e) => setPrescriptionCode(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Khách hàng *</label>
              <select disabled={Boolean(selectedId)} value={customerId} onChange={(e) => setCustomerId(Number(e.target.value))} className="w-full h-9 px-2.5 rounded border border-input-border text-xs bg-surface-lowest disabled:bg-surface-low">
                <option value={0}>-- Chọn KH --</option>
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>{c.customerCode} - {c.fullName}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Ngày kê đơn *</label>
              <input type="date" disabled={!isEditable} value={prescriptionDate} onChange={(e) => setPrescriptionDate(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs font-mono-data disabled:bg-surface-low" />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Bác sĩ kê đơn *</label>
              <input type="text" disabled={!isEditable} value={doctor} onChange={(e) => setDoctor(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Cơ sở y tế *</label>
              <input type="text" disabled={!isEditable} value={facility} onChange={(e) => setFacility(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low" />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Chẩn đoán *</label>
              <input type="text" disabled={!isEditable} value={diagnosis} onChange={(e) => setDiagnosis(e.target.value)} className="w-full h-9 px-2.5 rounded border border-input-border text-xs disabled:bg-surface-low" />
            </div>
          </div>

          {isEditable && (
            <div className="grid grid-cols-12 gap-2 p-3 rounded-lg bg-surface-low border border-border-hairline items-center">
              <select value={addDrugId} onChange={(e) => setAddDrugId(Number(e.target.value))} className="col-span-5 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs">
                <option value={0}>-- Chọn thuốc --</option>
                {drugs.map((d) => (
                  <option key={d.drugId} value={d.drugId}>{d.drugCode} - {d.drugName}</option>
                ))}
              </select>
              <input type="number" min={1} value={addQty} onChange={(e) => setAddQty(Math.max(1, Number(e.target.value)))} className="col-span-2 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs font-mono-data" />
              <input type="text" value={addDosage} onChange={(e) => setAddDosage(e.target.value)} placeholder="Liều dùng..." className="col-span-3 h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs" />
              <button
                type="button"
                onClick={() => {
                  if (!addDrugId || !addDosage.trim()) return;
                  if (items.some((i) => i.drugId === addDrugId)) return;
                  setItems((p) => [...p, { drugId: addDrugId, prescribedQuantity: addQty, dosage: addDosage.trim() }]);
                }}
                className="col-span-2 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                + Thêm
              </button>
            </div>
          )}

          <div className="border border-border-hairline rounded-lg overflow-hidden">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-surface-low text-outline uppercase text-[10px]">
                  <th className="py-2 px-3">Thuốc</th>
                  <th className="py-2 px-3 text-right">SL Kê</th>
                  <th className="py-2 px-3">Liều dùng</th>
                  {isEditable && <th className="py-2 px-2" />}
                </tr>
              </thead>
              <tbody className="divide-y divide-surface-container">
                {items.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="py-5 text-center text-outline">Chưa có thuốc nào trong đơn.</td>
                  </tr>
                ) : (
                  items.map((item, idx) => {
                    const drug = drugMap.get(item.drugId);
                    return (
                      <tr key={item.drugId}>
                        <td className="py-2 px-3 font-medium">{drug ? drug.drugName : `Thuốc #${item.drugId}`}</td>
                        <td className="py-2 px-3 text-right font-mono-data font-bold">{formatNumber(item.prescribedQuantity)}</td>
                        <td className="py-2 px-3 text-on-surface-variant">{item.dosage}</td>
                        {isEditable && (
                          <td className="py-2 px-2 text-center">
                            <button type="button" onClick={() => setItems((p) => p.filter((_, i) => i !== idx))} className="p-1 text-error cursor-pointer">
                              <Trash2 className="w-3.5 h-3.5" />
                            </button>
                          </td>
                        )}
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          <div className="flex flex-wrap gap-2">
            {isEditable && (
              <button
                type="button"
                disabled={saveMutation.isPending}
                onClick={() => saveMutation.mutate()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer"
              >
                <Save className="w-3.5 h-3.5" />
                <span>{selectedId ? 'Lưu cập nhật đơn Pending' : 'Lưu đơn thuốc Rx'}</span>
              </button>
            )}
            {selectedId && currentStatus === 'Pending' && (
              <>
                <button
                  type="button"
                  onClick={() => markExpiredMutation.mutate()}
                  className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md border border-warning-border bg-warning-soft text-warning-text text-xs font-semibold cursor-pointer"
                >
                  <Clock className="w-3.5 h-3.5" />
                  <span>Kiểm tra quá hạn (5n)</span>
                </button>
                <button
                  type="button"
                  onClick={() => cancelMutation.mutate()}
                  className="inline-flex items-center gap-1.5 h-9 px-3 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold cursor-pointer"
                >
                  <XCircle className="w-3.5 h-3.5" />
                  <span>Hủy đơn</span>
                </button>
              </>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
