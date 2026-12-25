import { type CSSProperties, useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useLocation } from 'react-router-dom';
import { Ban, RotateCcw } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, guiPostApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  dinhDangNgayGio,
  dinhDangTienVnd,
  dichTrangThaiChungTu,
  type TrangThaiChungTu,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../nguCanh/NguCanhCanhBao';

interface HoaDonHopLeDoiTraDto {
  id: number;
  maHoaDon: string;
  ngayLap: string;
  idKhachHang: number | null;
  tongThanhToan: number;
}

interface DongCoTheTraDto {
  idThuoc: number;
  idLoThuoc: number;
  soLuongDaMua: number;
  soLuongDaTra: number;
  soLuongConDuocTra: number;
  donGiaBanLichSu: number;
  donGiaHoanHieuLuc: number;
  tenThuoc: string | null;
  dieuKienBaoQuan: string;
  duocPhepDoiTra: boolean;
}

interface PhieuDoiTraDto {
  id: number;
  maPhieuDoiTra: string;
  idHoaDonGoc: number;
  idKhachHang: number | null;
  ngayLap: string;
  lyDo: string;
  tongTienHoan: number;
  trangThai: TrangThaiChungTu;
}

interface DongNhapDoiTra {
  idThuoc: number;
  idLoThuoc: number;
  soLuongTra: number;
  donGiaBanLichSu: number;
  hoanTonVeKho: boolean;
}

export function TrangDoiTraHang() {
  const { coVaiTro } = useXacThuc();
  const laQuanTriVien = coVaiTro('QuanTriVien');
  const { lamMoiNgay } = useLuongCanhBao();
  const boDemTruyVan = useQueryClient();
  const viTri = useLocation();

  const [maPhieuTra, setMaPhieuTra] = useState(`PDT-${Date.now().toString().slice(-6)}`);
  const [tuKhoaHoaDon, setTuKhoaHoaDon] = useState('');
  const [idHoaDonDaChon, setIdHoaDonDaChon] = useState<number>(0);

  useEffect(() => {
    const trangThai = viTri.state as { originalInvoiceId?: number } | null;
    if (trangThai?.originalInvoiceId && trangThai.originalInvoiceId > 0) {
      setIdHoaDonDaChon(trangThai.originalInvoiceId);
    }
  }, [viTri.state]);

  const [lyDo, setLyDo] = useState('Khách trả hàng trong hạn 7 ngày');
  const [cacDongNhap, setCacDongNhap] = useState<DongNhapDoiTra[]>([]);
  const [loiBieuMau, setLoiBieuMau] = useState<string | null>(null);

  const { data: danhSachHoaDonHopLe = [] } = useQuery({
    queryKey: ['returns-eligible-invoices', tuKhoaHoaDon.trim()],
    queryFn: () => {
      const tuKhoa = tuKhoaHoaDon.trim();
      const duongDan = tuKhoa
        ? `/api/doi-tra/hoa-don-hop-le?tuKhoa=${encodeURIComponent(tuKhoa)}`
        : '/api/doi-tra/hoa-don-hop-le';
      return layApi<HoaDonHopLeDoiTraDto[]>(duongDan);
    },
  });

  const { data: danhSachDongCoTheTra = [] } = useQuery({
    queryKey: ['returns-lines', idHoaDonDaChon],
    enabled: idHoaDonDaChon > 0,
    queryFn: () =>
      layApi<DongCoTheTraDto[]>(`/api/doi-tra/hoa-don/${idHoaDonDaChon}/dong-co-the-tra`),
  });

  const { data: lichSu = [], isLoading: dangTai } = useQuery({
    queryKey: ['returns-history'],
    queryFn: () => layApi<PhieuDoiTraDto[]>('/api/doi-tra'),
  });

  const tongTienHoan = useMemo(
    () => cacDongNhap.reduce((tong, dong) => tong + dong.soLuongTra * dong.donGiaBanLichSu, 0),
    [cacDongNhap]
  );

  const thaoTacGui = useMutation({
    mutationFn: async () => {
      if (!maPhieuTra.trim()) throw new Error('Mã phiếu trả hàng không được để trống.');
      if (!idHoaDonDaChon) throw new Error('Vui lòng chọn hóa đơn gốc hợp lệ (≤ 7 ngày).');
      if (!lyDo.trim()) throw new Error('Lý do trả hàng không được để trống.');
      if (cacDongNhap.length === 0) throw new Error('Vui lòng chọn ít nhất 1 dòng thuốc cần trả.');

      return guiPostApi<{ phieuDoiTra: PhieuDoiTraDto }>('/api/doi-tra', {
        maPhieuDoiTra: maPhieuTra.trim(),
        idHoaDonGoc: idHoaDonDaChon,
        lyDo: lyDo.trim(),
        danhSachMatHang: cacDongNhap.map((dong) => ({
          idThuoc: dong.idThuoc,
          idLoThuoc: dong.idLoThuoc,
          soLuongTra: dong.soLuongTra,
          hoanTonVeKho: dong.hoanTonVeKho,
        })),
        ghiChu: null,
      });
    },
    onSuccess: (ketQua) => {
      toast.success(`Hoàn tất phiếu trả hàng ${ketQua.phieuDoiTra.maPhieuDoiTra}!`);
      boDemTruyVan.invalidateQueries({ queryKey: ['returns-history'] });
      boDemTruyVan.invalidateQueries({ queryKey: ['returns-lines'] });
      boDemTruyVan.invalidateQueries({ queryKey: ['batches'] });
      lamMoiNgay();
      setMaPhieuTra(`PDT-${Date.now().toString().slice(-6)}`);
      setCacDongNhap([]);
    },
    onError: (loi) =>
      setLoiBieuMau(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi lập phiếu trả hàng.'),
  });

  const thaoTacHuy = useMutation({
    mutationFn: (id: number) => {
      const lyDoHuy = window.prompt('Nhập lý do hủy phiếu trả hàng (Admin ≤ 24h):');
      if (!lyDoHuy || !lyDoHuy.trim()) return Promise.reject(new Error('DA_HUY_NHAP_LIEU'));
      return guiPostApi(`/api/doi-tra/${id}/huy`, { lyDo: lyDoHuy.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu trả hàng và trừ ngược tồn kho lô.');
      boDemTruyVan.invalidateQueries({ queryKey: ['returns-history'] });
      lamMoiNgay();
    },
    onError: (loi) => {
      if (loi instanceof Error && loi.message === 'DA_HUY_NHAP_LIEU') return;
      toast.error(loi instanceof LoiApi ? loi.message : 'Không thể hủy phiếu trả hàng.');
    },
  });

  const cacCot: CotBangDuLieu<PhieuDoiTraDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã Phiếu',
      hienThi: (dong) => <span className="font-mono-data font-bold text-primary">{dong.maPhieuDoiTra}</span>,
    },
    {
      khoa: 'date',
      tieuDe: 'Ngày lập',
      hienThi: (dong) => <span className="font-mono-data text-xs">{dinhDangNgayGio(dong.ngayLap)}</span>,
    },
    {
      khoa: 'refund',
      tieuDe: 'Tiền hoàn',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold text-error">{dinhDangTienVnd(dong.tongTienHoan)}</span>
      ),
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (dong) => (
        <NhanTrangThai
          nhan={dichTrangThaiChungTu(dong.trangThai)}
          sacThai={dong.trangThai === 'HoanTat' ? 'safe' : dong.trangThai === 'DaHuy' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      khoa: 'actions',
      tieuDe: 'Thao tác',
      canLe: 'center',
      hienThi: (dong) =>
        laQuanTriVien && dong.trangThai === 'HoanTat' ? (
          <button
            type="button"
            disabled={thaoTacHuy.isPending}
            onClick={() => thaoTacHuy.mutate(dong.id)}
            className="inline-flex items-center gap-1 px-2 py-1 rounded bg-rose-50 text-error text-xs font-semibold cursor-pointer disabled:opacity-50"
          >
            <Ban className="w-3.5 h-3.5" /> Hủy
          </button>
        ) : (
          <span className="text-xs text-outline">—</span>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Trả hàng</h2>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <div
          className="lg:col-span-6 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal"
          style={{ '--stagger-delay': '60ms' } as CSSProperties}
        >
          <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2">
              <RotateCcw className="w-4 h-4 text-primary" />
              <h3 className="font-headline text-sm font-bold text-on-surface">Lập phiếu</h3>
            </div>
            <span className="font-mono-data text-sm font-bold text-error">Hoàn: {dinhDangTienVnd(tongTienHoan)}</span>
          </div>

          <div className="p-4 space-y-3.5">
            <BieuNguLoiBieuMau thongBao={loiBieuMau} />

            <div className="space-y-3">
              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Mã phiếu *</label>
                <input
                  type="text"
                  value={maPhieuTra}
                  onChange={(suKien) => setMaPhieuTra(suKien.target.value)}
                  className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hóa đơn gốc *</label>
              <input
                type="text"
                value={tuKhoaHoaDon}
                onChange={(suKien) => setTuKhoaHoaDon(suKien.target.value)}
                placeholder="Tìm mã hóa đơn hoặc SĐT..."
                className="w-full h-9 px-3 mb-2 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
              <select
                value={idHoaDonDaChon}
                onChange={(suKien) => {
                  setIdHoaDonDaChon(Number(suKien.target.value));
                  setCacDongNhap([]);
                }}
                className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              >
                <option value={0}>-- Chọn hóa đơn gốc ({danhSachHoaDonHopLe.length} hóa đơn) --</option>
                {danhSachHoaDonHopLe.map((hoaDon) => (
                  <option key={hoaDon.id} value={hoaDon.id}>
                    {hoaDon.maHoaDon} ({dinhDangNgayGio(hoaDon.ngayLap)}) — {dinhDangTienVnd(hoaDon.tongThanhToan)}
                  </option>
                ))}
              </select>
            </div>

            {danhSachDongCoTheTra.length > 0 && (
              <div className="border border-border-hairline rounded-lg overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead>
                    <tr className="bg-surface-low text-on-surface-variant text-[11px] font-bold uppercase">
                      <th className="py-2 px-2.5">Thuốc / Lô</th>
                      <th className="py-2 px-2.5 text-right">Còn được trả</th>
                      <th className="py-2 px-2.5 text-right">SL Trả</th>
                      <th className="py-2 px-2.5">Tình trạng hàng</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {danhSachDongCoTheTra.map((dong) => {
                      const dongHienTai = cacDongNhap.find(
                        (phanTu) => phanTu.idThuoc === dong.idThuoc && phanTu.idLoThuoc === dong.idLoThuoc
                      );
                      const giaHoan = dong.donGiaHoanHieuLuc ?? dong.donGiaBanLichSu;
                      const biChan = !dong.duocPhepDoiTra;
                      return (
                        <tr
                          key={`${dong.idThuoc}-${dong.idLoThuoc}`}
                          className={biChan ? 'bg-rose-50/40 opacity-75' : undefined}
                        >
                          <td className="py-2 px-2.5">
                            <div className="font-semibold flex items-center gap-1.5 flex-wrap">
                              <span>{dong.tenThuoc || `Thuốc #${dong.idThuoc}`}</span>
                              {biChan && (
                                <NhanTrangThai nhan={`Cấm trả • ${dong.dieuKienBaoQuan}`} sacThai="danger" />
                              )}
                            </div>
                            <div className="font-mono-data text-[10px] text-outline">
                              Lô #{dong.idLoThuoc} • Hoàn thực tế: {dinhDangTienVnd(giaHoan)}
                              {giaHoan !== dong.donGiaBanLichSu && (
                                <span className="ml-1 line-through opacity-70">
                                  {dinhDangTienVnd(dong.donGiaBanLichSu)}
                                </span>
                              )}
                            </div>
                          </td>
                          <td className="py-2 px-2.5 text-right font-mono-data font-bold">
                            {dong.soLuongConDuocTra}
                          </td>
                          <td className="py-2 px-2.5 text-right">
                            <input
                              type="number"
                              min={0}
                              max={dong.soLuongConDuocTra}
                              disabled={biChan}
                              value={dongHienTai?.soLuongTra ?? 0}
                              onChange={(suKien) => {
                                const soLuong = Math.min(
                                  dong.soLuongConDuocTra,
                                  Math.max(0, Math.floor(Number(suKien.target.value) || 0))
                                );
                                setCacDongNhap((truocDo) => {
                                  const conLai = truocDo.filter(
                                    (phanTu) =>
                                      !(phanTu.idThuoc === dong.idThuoc && phanTu.idLoThuoc === dong.idLoThuoc)
                                  );
                                  if (soLuong <= 0) return conLai;
                                  return [
                                    ...conLai,
                                    {
                                      idThuoc: dong.idThuoc,
                                      idLoThuoc: dong.idLoThuoc,
                                      soLuongTra: soLuong,
                                      donGiaBanLichSu: giaHoan,
                                      hoanTonVeKho: dongHienTai?.hoanTonVeKho ?? true,
                                    },
                                  ];
                                });
                              }}
                              className="w-16 h-7 px-1.5 text-right rounded border border-input-border font-mono-data disabled:bg-surface-low"
                            />
                          </td>
                          <td className="py-2 px-2.5">
                            <select
                              disabled={!dongHienTai || biChan}
                              value={dongHienTai?.hoanTonVeKho ?? true ? 'intact' : 'defective'}
                              onChange={(suKien) => {
                                const hoanTon = suKien.target.value === 'intact';
                                setCacDongNhap((truocDo) =>
                                  truocDo.map((phanTu) =>
                                    phanTu.idThuoc === dong.idThuoc && phanTu.idLoThuoc === dong.idLoThuoc
                                      ? { ...phanTu, hoanTonVeKho: hoanTon }
                                      : phanTu
                                  )
                                );
                              }}
                              className="h-7 px-1.5 rounded border border-input-border text-[11px] bg-surface-lowest disabled:opacity-50"
                            >
                              <option value="intact">Nguyên vẹn (Hoàn lô)</option>
                              <option value="defective">Lỗi / Hư hỏng (Chờ hủy)</option>
                            </select>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}

            <div>
              <label className="block text-xs font-semibold mb-1.5 text-on-surface">Lý do *</label>
              <input
                type="text"
                value={lyDo}
                onChange={(suKien) => setLyDo(suKien.target.value)}
                className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>

            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                disabled={thaoTacGui.isPending}
                onClick={() => thaoTacGui.mutate()}
                className="flex-1 h-9 rounded-lg btn-primary-gradient btn-shine text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
              >
                Hoàn tất
              </button>
            </div>
          </div>
        </div>

        <div className="lg:col-span-6 animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
          <BangDuLieu cacCot={cacCot} duLieu={lichSu} khoaDong={(dong) => dong.id} dangTai={dangTai} />
        </div>
      </div>
    </div>
  );
}
