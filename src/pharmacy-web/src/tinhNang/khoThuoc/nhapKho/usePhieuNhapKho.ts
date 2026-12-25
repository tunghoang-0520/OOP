import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { congNgay, chuyenSangONhapNgayIso, type TrangThaiChungTu } from '../../../thuVien/dinhDang';
import { useLuongCanhBao } from '../../../nguCanh/NguCanhCanhBao';
import { useHoSoNhaThuoc } from '../../heThong/useHoSoNhaThuoc';
import type { QuyDoiDonViThuocDto } from '../useQuyTacKho';
import type { ThuocNhapKhoDto, PhieuNhapDto, NhaCungCapNhapKhoDto, DongNhapDangSoan } from './kieuPhieuNhap';
import { inPhieuNhapKho } from './inPhieuNhap';

function taoChuoiSnapshotNhap(params: {
  receiptCode: string;
  documentDate: string;
  supplierId: number;
  notes: string;
  discountAmount: number;
  vatPercent: number;
  lines: DongNhapDangSoan[];
}) {
  return JSON.stringify({
    receiptCode: params.receiptCode.trim(),
    documentDate: params.documentDate,
    supplierId: params.supplierId,
    notes: params.notes.trim(),
    discountAmount: Math.max(0, Number(params.discountAmount) || 0),
    vatPercent: Math.max(0, Number(params.vatPercent) || 0),
    lines: params.lines.map((l) => ({
      idThuoc: l.idThuoc,
      soLo: l.soLo.trim(),
      ngaySanXuat: l.ngaySanXuat,
      hanSuDung: l.hanSuDung,
      soLuong: l.soLuong,
      donGiaNhap: l.donGiaNhap,
    })),
  });
}

export function usePhieuNhapKho() {
  const qc = useQueryClient();
  const { lamMoiNgay } = useLuongCanhBao();
  const { hoSo } = useHoSoNhaThuoc();

  const [detailModalOpen, setDetailModalOpen] = useState(false);
  const [filterFrom, setFilterFrom] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -90)));
  const [filterTo, setFilterTo] = useState(chuyenSangONhapNgayIso(new Date()));
  const [filterStatus, setFilterStatus] = useState('');
  const [filterSupplierId, setFilterSupplierId] = useState('');
  const [filterKeyword, setFilterKeyword] = useState('');

  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [currentStatus, setCurrentStatus] = useState<TrangThaiChungTu>('Nhap');
  const [receiptCode, setReceiptCode] = useState(`PNK-${Date.now().toString().slice(-6)}`);
  const [documentDate, setDocumentDate] = useState(chuyenSangONhapNgayIso(new Date()));
  const [supplierId, setSupplierId] = useState(0);
  const [notes, setNotes] = useState('');
  const [discountAmount, setDiscountAmount] = useState(0);
  const [vatPercent, setVatPercent] = useState(0);
  const [paidAmount, setPaidAmount] = useState(0);
  const [lines, setLines] = useState<DongNhapDangSoan[]>([]);
  const [savedSnapshot, setSavedSnapshot] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [lineDrugId, setLineDrugId] = useState(0);
  const [lineConversionFactor, setLineConversionFactor] = useState(1);
  const [lineBatchNo, setLineBatchNo] = useState('');
  const [lineMfgDate, setLineMfgDate] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), -30)));
  const [lineExpDate, setLineExpDate] = useState(chuyenSangONhapNgayIso(congNgay(new Date(), 365)));
  const [lineQty, setLineQty] = useState(10);
  const [linePrice, setLinePrice] = useState(50000);

  const { data: drugs = [] } = useQuery({
    queryKey: ['catalog-drugs-all'],
    queryFn: () => layApi<ThuocNhapKhoDto[]>('/api/danh-muc/thuoc'),
  });

  const { data: lineUnitConversions = [] } = useQuery({
    queryKey: ['drug-unit-conversions', lineDrugId],
    queryFn: () => layApi<QuyDoiDonViThuocDto[]>(`/api/danh-muc/thuoc/${lineDrugId}/quy-doi-don-vi`),
    enabled: lineDrugId > 0,
    retry: false,
  });

  const { data: suppliers = [] } = useQuery({
    queryKey: ['catalog-suppliers-all'],
    queryFn: () => layApi<NhaCungCapNhapKhoDto[]>('/api/danh-muc/nha-cung-cap'),
  });

  const { data: receipts = [], isLoading } = useQuery({
    queryKey: ['imports', filterFrom, filterTo, filterStatus],
    queryFn: () => {
      const p = new URLSearchParams();
      if (filterFrom) p.set('tuNgay', filterFrom);
      if (filterTo) p.set('denNgay', `${filterTo}T23:59:59`);
      if (filterStatus) p.set('trangThai', filterStatus);
      return layApi<PhieuNhapDto[]>(`/api/phieu-nhap?${p.toString()}`);
    },
  });

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.idThuoc, d])), [drugs]);
  const supplierMap = useMemo(() => new Map(suppliers.map((s) => [s.id, s.tenNhaCungCap])), [suppliers]);

  const filteredReceipts = useMemo(() => {
    const q = filterKeyword.trim().toLowerCase();
    return receipts.filter((r) => {
      if (filterSupplierId && r.idNhaCungCap !== Number(filterSupplierId)) return false;
      if (!q) return true;
      return r.maPhieuNhap.toLowerCase().includes(q) || (supplierMap.get(r.idNhaCungCap) || '').toLowerCase().includes(q);
    });
  }, [receipts, filterSupplierId, filterKeyword, supplierMap]);

  const isEditable = currentStatus === 'Nhap';
  const currentSnapshot = useMemo(
    () =>
      taoChuoiSnapshotNhap({
        receiptCode,
        documentDate,
        supplierId,
        notes,
        discountAmount,
        vatPercent,
        lines,
      }),
    [receiptCode, documentDate, supplierId, notes, discountAmount, vatPercent, lines]
  );
  const hasUnsavedChanges = isEditable && selectedId !== null && savedSnapshot !== null && currentSnapshot !== savedSnapshot;
  const subtotal = useMemo(() => lines.reduce((sum, l) => sum + l.soLuong * l.donGiaNhap, 0), [lines]);
  const effectiveDiscount = Math.max(0, Number(discountAmount) || 0);
  const effectiveVatPercent = Math.max(0, Number(vatPercent) || 0);
  const effectivePaid = Math.max(0, Number(paidAmount) || 0);
  const vatAmount = useMemo(() => Math.round(Math.max(0, subtotal - effectiveDiscount) * (effectiveVatPercent / 100)), [subtotal, effectiveDiscount, effectiveVatPercent]);
  const totalImportAmount = useMemo(() => Math.max(0, subtotal - effectiveDiscount) + vatAmount, [subtotal, effectiveDiscount, vatAmount]);
  const debtAdded = Math.max(0, totalImportAmount - effectivePaid);

  const shelfLifeWarning = useMemo(() => {
    const exp = new Date(lineExpDate);
    const imp = new Date(documentDate);
    const mfg = new Date(lineMfgDate);
    if (exp <= mfg) return 'HSD phải lớn hơn NSX.';
    const diffDays = Math.floor((exp.getTime() - imp.getTime()) / (1000 * 60 * 60 * 24));
    if (diffDays <= 30) return `Cảnh báo BR01: HSD chỉ còn ${diffDays} ngày so với ngày nhập (yêu cầu > 30 ngày).`;
    return null;
  }, [lineExpDate, lineMfgDate, documentDate]);

  const startNew = () => {
    setSelectedId(null); setCurrentStatus('Nhap'); setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(chuyenSangONhapNgayIso(new Date())); setSupplierId(suppliers[0]?.id || 0);
    setNotes('');
    setDiscountAmount(0); setVatPercent(0); setPaidAmount(0); setLines([]); setSavedSnapshot(null); setError(null);
  };

  const selectReceipt = (r: PhieuNhapDto) => {
    const nextDate = chuyenSangONhapNgayIso(new Date(r.ngayLap));
    const nextNotes = r.ghiChu || '';
    const nextDiscount = r.soTienChietKhau ?? 0;
    const nextVat = r.phanTramVat ?? 0;
    const nextLines = r.danhSachChiTiet.map((i) => ({
      idThuoc: i.idThuoc, soLo: i.soLo,
      ngaySanXuat: chuyenSangONhapNgayIso(new Date(i.ngaySanXuat)),
      hanSuDung: chuyenSangONhapNgayIso(new Date(i.hanSuDung)),
      soLuong: i.soLuong, donGiaNhap: i.donGiaNhap,
    }));
    setSelectedId(r.id); setCurrentStatus(r.trangThai); setReceiptCode(r.maPhieuNhap);
    setDocumentDate(nextDate); setSupplierId(r.idNhaCungCap);
    setNotes(nextNotes); setDiscountAmount(nextDiscount);
    setVatPercent(nextVat); setPaidAmount(r.soTienDaThanhToan ?? 0);
    setLines(nextLines);
    setSavedSnapshot(
      taoChuoiSnapshotNhap({
        receiptCode: r.maPhieuNhap,
        documentDate: nextDate,
        supplierId: r.idNhaCungCap,
        notes: nextNotes,
        discountAmount: nextDiscount,
        vatPercent: nextVat,
        lines: nextLines,
      })
    );
    setError(null); setDetailModalOpen(true);
  };

  const handleCopyReceipt = () => {
    const source = selectedId ? receipts.find((r) => r.id === selectedId) : undefined;
    const copiedLines: DongNhapDangSoan[] = source
      ? source.danhSachChiTiet.map((i) => ({
          idThuoc: i.idThuoc, soLo: i.soLo,
          ngaySanXuat: chuyenSangONhapNgayIso(new Date(i.ngaySanXuat)),
          hanSuDung: chuyenSangONhapNgayIso(new Date(i.hanSuDung)),
          soLuong: i.soLuong, donGiaNhap: i.donGiaNhap,
        }))
      : lines.map((l) => ({ ...l }));

    setSelectedId(null); setCurrentStatus('Nhap'); setReceiptCode(`PNK-${Date.now().toString().slice(-6)}`);
    setDocumentDate(chuyenSangONhapNgayIso(new Date())); setSupplierId(source ? source.idNhaCungCap : supplierId);
    setNotes(source ? source.ghiChu || '' : notes);
    setDiscountAmount(source ? (source.soTienChietKhau ?? 0) : effectiveDiscount);
    setVatPercent(source ? (source.phanTramVat ?? 0) : effectiveVatPercent);
    setPaidAmount(0);
    setLines(copiedLines); setSavedSnapshot(null); setError(null);
    toast.success('Đã sao chép phiếu nhập sang bản nháp mới.');
  };

  const handlePrintReceipt = () => inPhieuNhapKho({
    pharmacyName: hoSo.tenNhaThuoc,
    lines, drugMap, supplierName: supplierMap.get(supplierId) || `NCC #${supplierId}`,
    receiptCode, documentDate, currentStatus, notes,
    subtotal, effectiveDiscount, effectiveVatPercent, vatAmount, totalImportAmount, effectivePaid, debtAdded,
  });

  const addLine = () => {
    setError(null);
    if (!lineDrugId) { setError('Vui lòng chọn thuốc cần nhập.'); return; }
    if (!lineBatchNo.trim()) { setError('Số lô không được để trống.'); return; }
    if (lineQty <= 0 || linePrice <= 0) { setError('Số lượng và đơn giá nhập phải lớn hơn 0.'); return; }
    if (lines.some((l) => l.idThuoc === lineDrugId && l.soLo.toLowerCase() === lineBatchNo.trim().toLowerCase())) {
      setError('Trùng thuốc và số lô trong cùng phiếu nhập.'); return;
    }
    const factor = Math.max(1, lineConversionFactor);
    setLines((prev) => [...prev, {
      idThuoc: lineDrugId, soLo: lineBatchNo.trim(),
      ngaySanXuat: lineMfgDate, hanSuDung: lineExpDate,
      soLuong: lineQty * factor, donGiaNhap: factor > 1 ? Math.round((linePrice / factor) * 100) / 100 : linePrice,
    }]);
    setLineBatchNo(''); setLineConversionFactor(1);
  };

  const saveDraftMutation = useMutation({
    mutationFn: async () => {
      if (!receiptCode.trim()) throw new Error('Mã phiếu nhập không được để trống.');
      if (!supplierId) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (lines.length === 0) throw new Error('Phiếu nhập phải có ít nhất 1 dòng thuốc.');
      const payload = {
        maPhieuNhap: receiptCode.trim(), ngayLap: documentDate, idNhaCungCap: supplierId,
        ghiChu: notes.trim() || null,
        soTienChietKhau: effectiveDiscount, phanTramVat: effectiveVatPercent, soTienDaThanhToan: 0, danhSachChiTiet: lines,
      };
      const snapshot = taoChuoiSnapshotNhap({
        receiptCode,
        documentDate,
        supplierId,
        notes,
        discountAmount: effectiveDiscount,
        vatPercent: effectiveVatPercent,
        lines,
      });
      if (selectedId) { await guiPutApi(`/api/phieu-nhap/${selectedId}`, payload); return { id: selectedId, snapshot }; }
      const res = await guiPostApi<{ id: number }>('/api/phieu-nhap', payload);
      return { id: res.id, snapshot };
    },
    onSuccess: ({ id, snapshot }) => {
      toast.success('Đã lưu phiếu nhập nháp.');
      setSelectedId(id);
      setSavedSnapshot(snapshot);
      qc.invalidateQueries({ queryKey: ['imports'] });
    },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi lưu phiếu nhập.'),
  });

  const approveMutation = useMutation({
    mutationFn: async () => { if (!selectedId) throw new Error('Vui lòng lưu nháp phiếu nhập trước khi duyệt.'); await guiPostApi(`/api/phieu-nhap/${selectedId}/duyet`); },
    onSuccess: () => {
      toast.success('Duyệt nhập kho thành công! Đã sinh lô FEFO và cập nhật công nợ NCC.');
      setCurrentStatus('HoanTat');
      [
        'imports',
        'batches',
        'dashboard',
        'catalog-drugs',
        'catalog-drugs-all',
        'catalog-suppliers',
        'disposable-batches',
        'report-bc01',
        'report-bc02',
      ].forEach((k) => qc.invalidateQueries({ queryKey: [k] }));
      lamMoiNgay();
    },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Lỗi duyệt nhập kho.'),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => {
      if (!selectedId) return false;
      const reason = window.prompt('Nhập lý do hủy phiếu nhập:');
      if (reason === null) return false;
      await guiPostApi(`/api/phieu-nhap/${selectedId}/huy`, { lyDo: reason.trim() || 'Hủy phiếu nhập' });
      return true;
    },
    onSuccess: (daHuy) => {
      if (!daHuy) return;
      toast.success('Đã hủy phiếu nhập.');
      setCurrentStatus('DaHuy');
      [
        'imports',
        'batches',
        'dashboard',
        'catalog-drugs',
        'catalog-drugs-all',
        'catalog-suppliers',
        'catalog-suppliers-all',
        'disposable-batches',
        'report-bc01',
        'report-bc02',
      ].forEach((k) => qc.invalidateQueries({ queryKey: [k] }));
      lamMoiNgay();
    },
    onError: (e) => setError(e instanceof LoiApi || e instanceof Error ? e.message : 'Không thể hủy phiếu nhập.'),
  });

  return {
    detailModalOpen, setDetailModalOpen,
    filterFrom, setFilterFrom, filterTo, setFilterTo, filterStatus, setFilterStatus,
    filterSupplierId, setFilterSupplierId, filterKeyword, setFilterKeyword,
    selectedId, currentStatus, receiptCode, setReceiptCode, documentDate, setDocumentDate,
    supplierId, setSupplierId,
    notes, setNotes, discountAmount, setDiscountAmount, vatPercent, setVatPercent, paidAmount, setPaidAmount,
    lines, setLines, error,
    lineDrugId, setLineDrugId, lineConversionFactor, setLineConversionFactor,
    lineBatchNo, setLineBatchNo, lineMfgDate, setLineMfgDate, lineExpDate, setLineExpDate,
    lineQty, setLineQty, linePrice, setLinePrice,
    drugs, lineUnitConversions, suppliers, isLoading, drugMap, supplierMap, filteredReceipts,
    isEditable, hasUnsavedChanges, subtotal, effectiveDiscount, effectiveVatPercent, effectivePaid, vatAmount, totalImportAmount, debtAdded, shelfLifeWarning,
    startNew, selectReceipt, handleCopyReceipt, handlePrintReceipt, addLine,
    saveDraftMutation, approveMutation, cancelMutation,
  };
}
