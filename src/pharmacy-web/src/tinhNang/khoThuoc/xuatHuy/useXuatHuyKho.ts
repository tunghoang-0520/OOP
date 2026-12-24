import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { dinhDangNgay, chuyenSangONhapNgayIso, type TrangThaiChungTu } from '../../../thuVien/dinhDang';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../../nguCanh/NguCanhCanhBao';
import {
  getDisposalTypeMeta,
  normalizeDisposalType,
  type DisposableBatchDto,
  type DisposalLineItem,
  type DisposalReceiptDto,
  type DisposalType,
  type StockCountEvaluationDto,
  type StockCountRow,
} from './kieuXuatHuy';
import { printDisposalReceipt, printStockCountReport } from './inPhieuXuatHuy';

export function useStockDisposal() {
  const { nguoiDung: user, coVaiTro } = useXacThuc();
  const { lamMoiNgay } = useLuongCanhBao();
  const isAdmin = coVaiTro('QuanTriVien');
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<'count' | 'disposal'>('count');
  const [countRefDate, setCountRefDate] = useState(chuyenSangONhapNgayIso(new Date()));
  const [countRows, setCountRows] = useState<StockCountRow[]>([]);
  const [evalResult, setEvalResult] = useState<StockCountEvaluationDto | null>(null);

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<TrangThaiChungTu>('Nhap');
  const [disposalCode, setDisposalCode] = useState(`PXH-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(chuyenSangONhapNgayIso(new Date()));
  const [disposalType, setDisposalType] = useState<DisposalType>('HetHanHoacHuHong');
  const [reason, setReason] = useState('Thuốc hết hạn / hư hỏng theo kiểm kê');
  const [notes, setNotes] = useState('');
  const [lines, setLines] = useState<DisposalLineItem[]>([]);
  const [addBatchId, setAddBatchId] = useState(0);
  const [addQty, setAddQty] = useState(1);
  const [error, setError] = useState<string | null>(null);

  const [countSearch, setCountSearch] = useState('');
  const [countFilter, setCountFilter] = useState<'all' | 'variance' | 'expired'>('all');
  const [batchSearch, setBatchSearch] = useState('');
  const [batchDropdownOpen, setBatchDropdownOpen] = useState(false);
  const [disposalModalOpen, setDisposalModalOpen] = useState(false);
  const [disposalSearch, setDisposalSearch] = useState('');

  const { data: batches = [] } = useQuery({
    queryKey: ['disposable-batches'],
    queryFn: () => layApi<DisposableBatchDto[]>('/api/xuat-huy/lo-co-the-huy'),
  });

  const {
    data: disposals = [],
    isLoading: loadingDisposals,
    error: disposalsError,
    isError: isDisposalsError,
  } = useQuery({
    queryKey: ['disposals'],
    queryFn: () => layApi<DisposalReceiptDto[]>('/api/xuat-huy'),
  });

  useEffect(() => {
    if (batches.length === 0) return;
    setCountRows((prev) => {
      if (prev.length === 0) {
        return batches.map((b) => ({
          idLoThuoc: b.idLoThuoc, maThuoc: b.maThuoc, tenThuoc: b.tenThuoc, soLo: b.soLo,
          hanSuDung: b.hanSuDung, soLuongSoSach: b.soLuongTon, soLuongThucTe: b.soLuongTon,
          giaVonLichSu: b.giaVonLichSu, ghiChu: '',
        }));
      }
      const prevMap = new Map(prev.map((r) => [r.idLoThuoc, r]));
      return batches.map((b) => {
        const existing = prevMap.get(b.idLoThuoc);
        if (!existing) {
          return {
            idLoThuoc: b.idLoThuoc, maThuoc: b.maThuoc, tenThuoc: b.tenThuoc, soLo: b.soLo,
            hanSuDung: b.hanSuDung, soLuongSoSach: b.soLuongTon, soLuongThucTe: b.soLuongTon,
            giaVonLichSu: b.giaVonLichSu, ghiChu: '',
          };
        }
        return {
          ...existing,
          maThuoc: b.maThuoc,
          tenThuoc: b.tenThuoc,
          soLo: b.soLo,
          hanSuDung: b.hanSuDung,
          soLuongSoSach: b.soLuongTon,
          giaVonLichSu: b.giaVonLichSu,
        };
      });
    });
  }, [batches]);

  const batchMap = useMemo(() => new Map(batches.map((b) => [b.idLoThuoc, b])), [batches]);
  const varianceRows = useMemo(() => countRows.filter((r) => r.soLuongThucTe !== r.soLuongSoSach), [countRows]);

  const filteredCountRows = useMemo(() => {
    const q = countSearch.trim().toLowerCase();
    const refTime = new Date(countRefDate).setHours(23, 59, 59, 999);
    return countRows.filter((r) => {
      if (countFilter === 'variance' && r.soLuongThucTe === r.soLuongSoSach) return false;
      if (countFilter === 'expired' && new Date(r.hanSuDung).getTime() > refTime) return false;
      if (!q) return true;
      return r.soLo.toLowerCase().includes(q) || r.tenThuoc.toLowerCase().includes(q);
    });
  }, [countRows, countSearch, countFilter, countRefDate]);

  const expiredSuggestedBatches = useMemo(() => {
    const todayEnd = new Date().setHours(23, 59, 59, 999);
    const usedIds = new Set(lines.map((l) => l.idLoThuoc));
    return batches.filter((b) => b.soLuongTon > 0 && new Date(b.hanSuDung).getTime() <= todayEnd && !usedIds.has(b.idLoThuoc));
  }, [batches, lines]);

  const filteredDisposalBatches = useMemo(() => {
    const q = batchSearch.trim().toLowerCase();
    const usedIds = new Set(lines.map((l) => l.idLoThuoc));
    return batches
      .filter((b) => !usedIds.has(b.idLoThuoc))
      .filter((b) => !q || b.soLo.toLowerCase().includes(q) || b.tenThuoc.toLowerCase().includes(q))
      .slice(0, 30);
  }, [batches, batchSearch, lines]);

  const totalLoss = useMemo(() => lines.reduce((sum, l) => sum + l.soLuongXuatHuy * l.giaVonLichSu, 0), [lines]);

  const filteredDisposals = useMemo(() => {
    const q = disposalSearch.trim().toLowerCase();
    if (!q) return disposals;
    return disposals.filter(
      (r) => r.maPhieuXuatHuy.toLowerCase().includes(q) || r.lyDoXuatHuy.toLowerCase().includes(q) || getDisposalTypeMeta(r.loaiXuatHuy).label.toLowerCase().includes(q)
    );
  }, [disposals, disposalSearch]);

  const evaluateMutation = useMutation({
    mutationFn: () =>
      guiPostApi<StockCountEvaluationDto>('/api/xuat-huy/kiem-ke/danh-gia', {
        ngayThamChieu: countRefDate,
        cacDong: countRows.map((r) => ({ idLoThuoc: r.idLoThuoc, soLuongThucTe: r.soLuongThucTe, ghiChu: r.ghiChu || null })),
      }),
    onSuccess: (res) => {
      setEvalResult(res);
      toast.success(`Đã đối chiếu ${res.tongSoLoKiemKe} lô: ${res.tongSoLoKiemKe - res.soLoKhopSoSach} lô lệch / hết hạn.`);
    },
    onError: (e) => toast.error(e instanceof LoiApi ? e.message : 'Lỗi đối chiếu kiểm kê.'),
  });

  const transferToDisposal = () => {
    if (!evalResult) { toast.warning('Vui lòng bấm "Đối chiếu chênh lệch" trước khi chuyển sang biên bản xuất hủy.'); return; }
    const candidates = evalResult.danhSachMuc.filter((i) => i.soLuongDeXuatXuatHuy > 0);
    if (candidates.length === 0) { toast.info('Không có lô nào hết hạn hoặc thiếu hụt cần lập biên bản xuất hủy.'); return; }
    setSelectedId(null); setCurrentStatus('Nhap'); setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDisposalType('HetHanHoacHuHong'); setReason(`Xuất hủy theo kết quả kiểm kê ngày ${dinhDangNgay(countRefDate)}`);
    setLines(candidates.map((c) => ({ idLoThuoc: c.idLoThuoc, soLuongXuatHuy: c.soLuongDeXuatXuatHuy, giaVonLichSu: batchMap.get(c.idLoThuoc)?.giaVonLichSu ?? 0 })));
    setActiveTab('disposal'); setDisposalModalOpen(true);
    toast.success(`Đã nạp ${candidates.length} lô cần hủy sang Tab Biên bản Xuất hủy.`);
  };

  const startNewDisposal = () => {
    setSelectedId(null); setCurrentStatus('Nhap'); setDisposalCode(`PXH-${Date.now().toString().slice(-6)}`);
    setDocumentDate(chuyenSangONhapNgayIso(new Date())); setDisposalType('HetHanHoacHuHong');
    setReason('Thuốc hết hạn / hư hỏng'); setNotes(''); setLines([]); setError(null); setDisposalModalOpen(true);
  };

  const selectDisposal = (d: DisposalReceiptDto) => {
    setSelectedId(d.id); setCurrentStatus(d.trangThai); setDisposalCode(d.maPhieuXuatHuy);
    setDocumentDate(chuyenSangONhapNgayIso(new Date(d.ngayLap))); setDisposalType(normalizeDisposalType(d.loaiXuatHuy));
    setReason(d.lyDoXuatHuy); setNotes(d.ghiChu || ''); setLines(d.danhSachChiTiet.map((i) => ({ ...i })));
    setError(null); setDisposalModalOpen(true);
  };

  const selectedDisposalRecord = useMemo(
    () => (selectedId ? disposals.find((d) => d.id === selectedId) ?? null : null),
    [disposals, selectedId]
  );

  const handlePrintStockCount = () => printStockCountReport(countRows, countRefDate, user?.hoTen || user?.tenDangNhap || 'Nhân viên kho');

  const handlePrintDisposal = () => printDisposalReceipt({
    lines, batchMap, disposalCode, documentDate, disposalType, currentStatus, reason, notes, totalLoss,
    creatorName: user?.hoTen || user?.tenDangNhap || 'Thủ kho',
    approverName: currentStatus === 'HoanTat' ? 'Admin' : 'Chưa duyệt',
  });

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!disposalCode.trim()) throw new Error('Mã biên bản không được để trống.');
      if (!reason.trim()) throw new Error('Lý do xuất hủy không được để trống.');
      if (lines.length === 0) throw new Error('Biên bản phải có ít nhất 1 lô thuốc.');
      const payload = { maPhieuXuatHuy: disposalCode.trim(), ngayLap: documentDate, loaiXuatHuy: disposalType, lyDoXuatHuy: reason.trim(), ghiChu: notes.trim() || null, danhSachChiTiet: lines };
      if (selectedId) { await guiPutApi(`/api/xuat-huy/${selectedId}`, payload); return selectedId; }
      const res = await guiPostApi<{ id: number }>('/api/xuat-huy', payload);
      return res.id;
    },
    onSuccess: (id) => { toast.success('Đã lưu biên bản xuất hủy nháp.'); setSelectedId(id); qc.invalidateQueries({ queryKey: ['disposals'] }); },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi lưu biên bản.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) throw new Error('Vui lòng lưu nháp trước khi duyệt.');
      await guiPostApi(`/api/xuat-huy/${selectedId}/duyet`);
    },
    onSuccess: () => {
      toast.success('Admin đã duyệt xuất hủy! Đã trừ tồn kho lô tương ứng.');
      setCurrentStatus('HoanTat');
      [
        'disposals',
        'disposable-batches',
        'batches',
        'catalog-drugs',
        'catalog-drugs-all',
        'report-bc01',
      ].forEach((k) => qc.invalidateQueries({ queryKey: [k] }));
      void lamMoiNgay();
    },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi duyệt xuất hủy.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => { if (selectedId) await guiPostApi(`/api/xuat-huy/${selectedId}/huy`, { lyDo: 'Hủy bản nháp' }); },
    onSuccess: () => { toast.success('Đã hủy biên bản nháp.'); setCurrentStatus('DaHuy'); qc.invalidateQueries({ queryKey: ['disposals'] }); },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Không thể hủy nháp.'),
  });

  return {
    user, isAdmin, activeTab, setActiveTab,
    countRefDate, setCountRefDate, countRows, setCountRows, evalResult,
    selectedId, selectedDisposalRecord, currentStatus, disposalCode, setDisposalCode, documentDate, setDocumentDate,
    disposalType, setDisposalType, reason, setReason, notes, setNotes, lines, setLines,
    addBatchId, setAddBatchId, addQty, setAddQty, error,
    countSearch, setCountSearch, countFilter, setCountFilter,
    batchSearch, setBatchSearch, batchDropdownOpen, setBatchDropdownOpen,
    disposalModalOpen, setDisposalModalOpen, disposalSearch, setDisposalSearch,
    batches, loadingDisposals, disposalsError, isDisposalsError, batchMap, varianceRows, filteredCountRows,
    expiredSuggestedBatches, filteredDisposalBatches, totalLoss, filteredDisposals,
    evaluateMutation, transferToDisposal,
    startNewDisposal, selectDisposal, handlePrintStockCount, handlePrintDisposal,
    saveDraftMutation, approveMutation, cancelMutation,
  };
}
