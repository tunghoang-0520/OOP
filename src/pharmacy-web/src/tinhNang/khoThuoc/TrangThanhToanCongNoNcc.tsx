import { useEffect, useMemo, useState, type CSSProperties } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Ban, CreditCard, Plus, Search } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, guiPostApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  dinhDangNgayGio,
  dinhDangSo,
  dinhDangTienVnd,
  chuyenSangONhapNgayIso,
  dichTrangThaiChungTu,
  dichPhuongThucThanhToan,
  type TrangThaiChungTu,
  type PhuongThucThanhToan,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { HopThoai } from '../../thanhPhan/giaoDien/HopThoai';
import { ONhapSo } from '../../thanhPhan/giaoDien/ONhapSo';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';

interface NhaCungCapRutGonDto {
  id: number;
  maNhaCungCap: string;
  tenNhaCungCap: string;
  congNoHienTai: number;
  dangHoatDong: boolean;
}

interface PhieuThanhToanCongNoDto {
  id: number;
  maPhieuThanhToan: string;
  idNhaCungCap: number;
  ngayThanhToan: string;
  soTienThanhToan: number;
  phuongThucThanhToan: PhuongThucThanhToan;
  soChungTuThamChieu: string | null;
  trangThai: TrangThaiChungTu;
  lyDoHuy?: string | null;
  thoiDiemHuy?: string | null;
  ghiChu: string | null;
}

function taoChuoiNgayThanhToan(ngayIso: string): string {
  const hienTai = new Date();
  if (ngayIso === chuyenSangONhapNgayIso(hienTai)) {
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${ngayIso}T${pad(hienTai.getHours())}:${pad(hienTai.getMinutes())}:${pad(hienTai.getSeconds())}`;
  }
  return ngayIso;
}

export function TrangThanhToanCongNoNcc() {
  const { coVaiTro } = useXacThuc();
  const laQuanTriVien = coVaiTro('QuanTriVien');
  const boNhoTruyVan = useQueryClient();
  const [thamSoUrl, datThamSoUrl] = useSearchParams();

  const [tuKhoaLoc, datTuKhoaLoc] = useState('');
  const [locIdNhaCungCap, datLocIdNhaCungCap] = useState<string>('');
  const [locTrangThai, datLocTrangThai] = useState<string>('');
  const [dangMoHopThoai, datDangMoHopThoai] = useState(false);
  const [phieuDangChon, datPhieuDangChon] = useState<PhieuThanhToanCongNoDto | null>(null);

  const [idNhaCungCap, datIdNhaCungCap] = useState<number>(0);
  const [maPhieuThanhToan, datMaPhieuThanhToan] = useState(`PCN-${Date.now().toString().slice(-6)}`);
  const [soTienThanhToan, datSoTienThanhToan] = useState<number>(0);
  const [phuongThucThanhToan, datPhuongThucThanhToan] = useState<PhuongThucThanhToan>('ChuyenKhoan');
  const [soChungTuThamChieu, datSoChungTuThamChieu] = useState('');
  const [ghiChu, datGhiChu] = useState('');
  const [ngayThanhToan, datNgayThanhToan] = useState(chuyenSangONhapNgayIso(new Date()));
  const [loi, datLoi] = useState<string | null>(null);

  const { data: danhSachNhaCungCap = [] } = useQuery({
    queryKey: ['catalog-suppliers', '', true],
    queryFn: () => layApi<NhaCungCapRutGonDto[]>('/api/danh-muc/nha-cung-cap?baoGomNgungHoatDong=true'),
  });

  const danhSachNhaCungCapHoatDong = useMemo(
    () => danhSachNhaCungCap.filter((muc) => muc.dangHoatDong),
    [danhSachNhaCungCap]
  );

  useEffect(() => {
    const thamSo = thamSoUrl.get('idNhaCungCap') || thamSoUrl.get('supplierId');
    if (!thamSo || danhSachNhaCungCap.length === 0) return;
    const idMucTieu = Number(thamSo);
    const mucTieu = danhSachNhaCungCap.find((muc) => muc.id === idMucTieu);
    if (mucTieu && mucTieu.congNoHienTai > 0) {
      datPhieuDangChon(null);
      datIdNhaCungCap(mucTieu.id);
      datMaPhieuThanhToan(`PCN-${Date.now().toString().slice(-6)}`);
      datSoTienThanhToan(mucTieu.congNoHienTai);
      datPhuongThucThanhToan('ChuyenKhoan');
      datSoChungTuThamChieu('');
      datGhiChu('');
      datNgayThanhToan(chuyenSangONhapNgayIso(new Date()));
      datLoi(null);
      datDangMoHopThoai(true);
    }
    datThamSoUrl({}, { replace: true });
  }, [thamSoUrl, danhSachNhaCungCap, datThamSoUrl]);

  const {
    data: danhSachPhieu = [],
    isLoading: dangTai,
    isError: biLoi,
    error: loiTruyVan,
  } = useQuery({
    queryKey: ['debt-payments'],
    queryFn: () => layApi<PhieuThanhToanCongNoDto[]>('/api/thanh-toan-cong-no'),
  });

  const nhaCungCapDangChon = danhSachNhaCungCap.find((muc) => muc.id === idNhaCungCap);
  const banDoTenNcc = useMemo(
    () => new Map(danhSachNhaCungCap.map((muc) => [muc.id, muc.tenNhaCungCap])),
    [danhSachNhaCungCap]
  );

  const danhSachDaLoc = useMemo(() => {
    const tuKhoaChuan = tuKhoaLoc.trim().toLowerCase();
    return danhSachPhieu.filter((phieu) => {
      if (locIdNhaCungCap && phieu.idNhaCungCap !== Number(locIdNhaCungCap)) return false;
      if (locTrangThai && phieu.trangThai !== locTrangThai) return false;
      if (!tuKhoaChuan) return true;
      const tenNcc = (banDoTenNcc.get(phieu.idNhaCungCap) || '').toLowerCase();
      return (
        phieu.maPhieuThanhToan.toLowerCase().includes(tuKhoaChuan) ||
        tenNcc.includes(tuKhoaChuan) ||
        (phieu.soChungTuThamChieu || '').toLowerCase().includes(tuKhoaChuan)
      );
    });
  }, [danhSachPhieu, tuKhoaLoc, locIdNhaCungCap, locTrangThai, banDoTenNcc]);

  const batDauLapPhieuMoi = () => {
    datPhieuDangChon(null);
    datIdNhaCungCap(0);
    datMaPhieuThanhToan(`PCN-${Date.now().toString().slice(-6)}`);
    datSoTienThanhToan(0);
    datPhuongThucThanhToan('ChuyenKhoan');
    datSoChungTuThamChieu('');
    datGhiChu('');
    datNgayThanhToan(chuyenSangONhapNgayIso(new Date()));
    datLoi(null);
    datDangMoHopThoai(true);
  };

  const thaoTacThanhToan = useMutation({
    mutationFn: async () => {
      const soTien = Number(soTienThanhToan);
      if (!idNhaCungCap) throw new Error('Vui lòng chọn nhà cung cấp.');
      if (!maPhieuThanhToan.trim()) throw new Error('Mã phiếu chi không được để trống.');
      if (Number.isNaN(soTien) || soTien <= 0) throw new Error('Số tiền chi trả phải lớn hơn 0.');
      if (nhaCungCapDangChon && soTien > nhaCungCapDangChon.congNoHienTai) {
        throw new Error(`Số tiền chi vượt quá dư nợ hiện tại (${dinhDangTienVnd(nhaCungCapDangChon.congNoHienTai)}).`);
      }

      return guiPostApi<PhieuThanhToanCongNoDto>('/api/thanh-toan-cong-no', {
        maPhieuThanhToan: maPhieuThanhToan.trim(),
        idNhaCungCap,
        soTienThanhToan: soTien,
        phuongThucThanhToan,
        soChungTuThamChieu: soChungTuThamChieu.trim() || null,
        ghiChu: ghiChu.trim() || null,
        ngayThanhToan: taoChuoiNgayThanhToan(ngayThanhToan),
      });
    },
    onSuccess: () => {
      toast.success('Thanh toán công nợ NCC thành công.');
      datMaPhieuThanhToan(`PCN-${Date.now().toString().slice(-6)}`);
      datSoTienThanhToan(0);
      datSoChungTuThamChieu('');
      datGhiChu('');
      datDangMoHopThoai(false);
      boNhoTruyVan.invalidateQueries({ queryKey: ['debt-payments'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers-all'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['report-bc02'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['dashboard'] });
    },
    onError: (loiXayRa) => datLoi(loiXayRa instanceof LoiApi || loiXayRa instanceof Error ? loiXayRa.message : 'Lỗi thanh toán công nợ.'),
  });

  const thaoTacHuy = useMutation({
    mutationFn: (id: number) => {
      const lyDo = window.prompt('Nhập lý do hủy phiếu thanh toán công nợ (Admin ≤ 24h):');
      if (!lyDo || !lyDo.trim()) return Promise.reject(new Error('HUY_BO_HOP_THOAI'));
      return guiPostApi(`/api/thanh-toan-cong-no/${id}/huy`, { lyDo: lyDo.trim() });
    },
    onSuccess: () => {
      toast.success('Đã hủy phiếu thanh toán và hoàn lại công nợ NCC.');
      datDangMoHopThoai(false);
      boNhoTruyVan.invalidateQueries({ queryKey: ['debt-payments'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-suppliers-all'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['report-bc02'] });
    },
    onError: (loiXayRa) => {
      if (loiXayRa instanceof Error && loiXayRa.message === 'HUY_BO_HOP_THOAI') return;
      toast.error(loiXayRa instanceof LoiApi ? loiXayRa.message : 'Không thể hủy phiếu thanh toán.');
    },
  });

  const cacCot: CotBangDuLieu<PhieuThanhToanCongNoDto>[] = [
    {
      khoa: 'maPhieu',
      tieuDe: 'Mã Phiếu Chi',
      giaTriLoc: (dong) => dong.maPhieuThanhToan,
      goiYLoc: 'Tìm mã phiếu chi...',
      hienThi: (dong) => <span className="font-mono-data font-bold text-primary whitespace-nowrap">{dong.maPhieuThanhToan}</span>,
    },
    {
      khoa: 'nhaCungCap',
      tieuDe: 'Nhà cung cấp',
      giaTriLoc: (dong) => banDoTenNcc.get(dong.idNhaCungCap) || `NCC #${dong.idNhaCungCap}`,
      goiYLoc: 'Tìm nhà cung cấp...',
      hienThi: (dong) => <span className="font-medium text-xs">{banDoTenNcc.get(dong.idNhaCungCap) || `NCC #${dong.idNhaCungCap}`}</span>,
    },
    {
      khoa: 'ngayThanhToan',
      tieuDe: 'Ngày thanh toán',
      giaTriLoc: (dong) => dinhDangNgayGio(dong.ngayThanhToan),
      goiYLoc: 'Tìm ngày thanh toán...',
      hienThi: (dong) => <span className="font-mono-data text-xs whitespace-nowrap">{dinhDangNgayGio(dong.ngayThanhToan)}</span>,
    },
    {
      khoa: 'phuongThuc',
      tieuDe: 'Hình thức / Tham chiếu',
      giaTriLoc: (dong) => `${dichPhuongThucThanhToan(dong.phuongThucThanhToan)} ${dong.soChungTuThamChieu ?? ''}`.trim(),
      goiYLoc: 'Tìm hình thức, UNC...',
      hienThi: (dong) => (
        <div className="text-xs">
          <div>{dichPhuongThucThanhToan(dong.phuongThucThanhToan)}</div>
          {dong.soChungTuThamChieu && <div className="font-mono-data text-[11px] text-outline">{dong.soChungTuThamChieu}</div>}
        </div>
      ),
    },
    {
      khoa: 'soTien',
      tieuDe: 'Số tiền chi (VNĐ)',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data font-bold text-on-surface whitespace-nowrap">{dinhDangSo(dong.soTienThanhToan)}</span>,
    },
    {
      khoa: 'trangThai',
      tieuDe: 'Trạng thái',
      giaTriLoc: (dong) => dichTrangThaiChungTu(dong.trangThai),
      goiYLoc: 'Tìm trạng thái...',
      hienThi: (dong) => (
        <NhanTrangThai
          nhan={dichTrangThaiChungTu(dong.trangThai)}
          sacThai={dong.trangThai === 'HoanTat' ? 'safe' : dong.trangThai === 'DaHuy' ? 'danger' : 'mint'}
        />
      ),
    },
    {
      khoa: 'thaoTac',
      tieuDe: 'Thao tác',
      canLe: 'center',
      hienThi: (dong) =>
        laQuanTriVien && dong.trangThai === 'HoanTat' ? (
          <button
            type="button"
            disabled={thaoTacHuy.isPending}
            onClick={(suKien) => {
              suKien.stopPropagation();
              thaoTacHuy.mutate(dong.id);
            }}
            className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-50 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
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
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Thanh toán Công nợ Nhà cung cấp</h2>
        </div>
        <button
          type="button"
          onClick={batDauLapPhieuMoi}
          className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
        >
          <Plus className="w-4 h-4" /> Lập phiếu thanh toán
        </button>
      </div>

      {/* Bộ lọc */}
      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={tuKhoaLoc}
            onChange={(suKien) => datTuKhoaLoc(suKien.target.value)}
            placeholder="Tìm mã phiếu chi, NCC, UNC..."
            className="h-9 pl-8 pr-3 w-56 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={locIdNhaCungCap}
          onChange={(suKien) => datLocIdNhaCungCap(suKien.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs max-w-[220px] cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả nhà cung cấp</option>
          {danhSachNhaCungCap.map((ncc) => (
            <option key={ncc.id} value={ncc.id}>
              {ncc.tenNhaCungCap}
            </option>
          ))}
        </select>
        <select
          value={locTrangThai}
          onChange={(suKien) => datLocTrangThai(suKien.target.value)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="HoanTat">Hoàn tất</option>
          <option value="DaHuy">Đã hủy</option>
        </select>
        <span className="text-[11px] text-outline ml-auto">
          Nhấp vào một phiếu chi để xem chi tiết
        </span>
      </div>

      {biLoi && (
        <BieuNguLoiBieuMau
          thongBao={
            loiTruyVan instanceof LoiApi || loiTruyVan instanceof Error
              ? loiTruyVan.message
              : 'Không thể tải danh sách phiếu thanh toán công nợ.'
          }
        />
      )}

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={danhSachDaLoc}
          khoaDong={(dong) => dong.id}
          dangTai={dangTai}
          khiNhanDong={(dong) => {
            datPhieuDangChon(dong);
            datLoi(null);
            datDangMoHopThoai(true);
          }}
          lopDong={(dong) => (phieuDangChon?.id === dong.id && dangMoHopThoai ? 'bg-secondary-fixed/25' : '')}
          kichThuocTrang={12}
          hienThiChanBang={(cacDong) => {
            const cacPhieuHoanTat = cacDong.filter((muc) => muc.trangThai === 'HoanTat');
            const tongTien = cacPhieuHoanTat.reduce((tong, muc) => tong + muc.soTienThanhToan, 0);
            return (
              <tr>
                <td colSpan={4} className="py-3 px-4 font-bold text-on-surface">
                  Tổng tiền chi (Trạng thái Hoàn tất: {cacPhieuHoanTat.length} phiếu)
                </td>
                <td className="py-3 px-4 text-right font-mono-data font-bold text-primary whitespace-nowrap">
                  {dinhDangSo(tongTien)}
                </td>
                <td colSpan={2} className="py-3 px-4 text-xs text-outline">VNĐ</td>
              </tr>
            );
          }}
        />
      </div>

      <HopThoai
        dangMo={dangMoHopThoai}
        khiDong={() => datDangMoHopThoai(false)}
        tieuDe={phieuDangChon ? `Chi tiết Phiếu chi ${phieuDangChon.maPhieuThanhToan}` : 'Lập phiếu thanh toán công nợ'}
        lopChieuRongToiDa="max-w-xl"
        noiDung={
          phieuDangChon ? (
            <div className="space-y-4">
              <div className="flex items-center justify-between border-b border-surface-container pb-3">
                <div className="flex items-center gap-2">
                  <CreditCard className="w-4 h-4 text-primary" />
                  <span className="font-mono-data text-sm font-bold text-primary">{phieuDangChon.maPhieuThanhToan}</span>
                </div>
                <NhanTrangThai
                  nhan={dichTrangThaiChungTu(phieuDangChon.trangThai)}
                  sacThai={phieuDangChon.trangThai === 'HoanTat' ? 'safe' : phieuDangChon.trangThai === 'DaHuy' ? 'danger' : 'mint'}
                />
              </div>

              <div className="grid grid-cols-2 gap-3 text-xs bg-surface-low p-3.5 rounded-lg border border-border-hairline">
                <div className="col-span-2">
                  <span className="text-on-surface-variant block text-[11px]">Nhà cung cấp</span>
                  <span className="font-semibold text-on-surface">
                    {banDoTenNcc.get(phieuDangChon.idNhaCungCap) || `NCC #${phieuDangChon.idNhaCungCap}`}
                  </span>
                </div>
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Ngày thanh toán</span>
                  <span className="font-mono-data font-semibold">{dinhDangNgayGio(phieuDangChon.ngayThanhToan)}</span>
                </div>
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Hình thức</span>
                  <span className="font-medium">{dichPhuongThucThanhToan(phieuDangChon.phuongThucThanhToan)}</span>
                </div>
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Số UNC / Tham chiếu</span>
                  <span className="font-mono-data">{phieuDangChon.soChungTuThamChieu || '—'}</span>
                </div>
                <div>
                  <span className="text-on-surface-variant block text-[11px]">Số tiền chi</span>
                  <span className="font-mono-data text-sm font-bold text-primary">{dinhDangTienVnd(phieuDangChon.soTienThanhToan)}</span>
                </div>
                {phieuDangChon.ghiChu && (
                  <div className="col-span-2">
                    <span className="text-on-surface-variant block text-[11px]">Ghi chú</span>
                    <span>{phieuDangChon.ghiChu}</span>
                  </div>
                )}
                {phieuDangChon.trangThai === 'DaHuy' && phieuDangChon.lyDoHuy && (
                  <div className="col-span-2 p-2.5 rounded-md bg-rose-50 border border-rose-200 text-error">
                    <span className="block text-[11px] font-semibold">Lý do hủy</span>
                    <span>{phieuDangChon.lyDoHuy}</span>
                    {phieuDangChon.thoiDiemHuy && (
                      <span className="block text-[11px] font-mono-data text-rose-700 mt-0.5">
                        Thời điểm hủy: {dinhDangNgayGio(phieuDangChon.thoiDiemHuy)}
                      </span>
                    )}
                  </div>
                )}
              </div>

              {laQuanTriVien && phieuDangChon.trangThai === 'HoanTat' && (
                <div className="flex justify-end">
                  <button
                    type="button"
                    disabled={thaoTacHuy.isPending}
                    onClick={() => {
                      thaoTacHuy.mutate(phieuDangChon.id);
                    }}
                    className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-md bg-rose-50 border border-rose-200 text-error text-xs font-semibold hover:bg-rose-100 cursor-pointer disabled:opacity-50"
                  >
                    <Ban className="w-3.5 h-3.5" /> Hủy phiếu (Admin, 24h)
                  </button>
                </div>
              )}
            </div>
          ) : (
            <div className="space-y-3.5">
              <BieuNguLoiBieuMau thongBao={loi} />

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Nhà cung cấp *</label>
                <select
                  value={idNhaCungCap}
                  onChange={(suKien) => datIdNhaCungCap(Number(suKien.target.value))}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
                >
                  <option value={0}>-- Chọn nhà cung cấp --</option>
                  {danhSachNhaCungCapHoatDong.map((ncc) => (
                    <option key={ncc.id} value={ncc.id}>
                      {ncc.tenNhaCungCap} (Nợ: {dinhDangTienVnd(ncc.congNoHienTai)})
                    </option>
                  ))}
                </select>
              </div>

              {nhaCungCapDangChon && (
                <div className="p-3 rounded-lg bg-surface-low border border-border-hairline flex items-center justify-between">
                  <span className="text-xs text-on-surface-variant">Dư nợ hiện tại:</span>
                  <span className="font-mono-data text-sm font-bold text-error">{dinhDangTienVnd(nhaCungCapDangChon.congNoHienTai)}</span>
                </div>
              )}

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Mã phiếu chi *</label>
                  <input
                    type="text"
                    value={maPhieuThanhToan}
                    onChange={(suKien) => datMaPhieuThanhToan(suKien.target.value)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ngày chi</label>
                  <OChonNgayVi
                    giaTri={ngayThanhToan}
                    khiThayDoi={datNgayThanhToan}
                    lopCss="w-full"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số tiền chi (đ) *</label>
                  <ONhapSo
                    min={0}
                    giaTri={soTienThanhToan}
                    khiThayDoiGiaTri={(giaTriMoi) => datSoTienThanhToan(Math.max(0, giaTriMoi))}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Phương thức</label>
                  <select
                    value={phuongThucThanhToan}
                    onChange={(suKien) => datPhuongThucThanhToan(suKien.target.value as PhuongThucThanhToan)}
                    className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs bg-surface-lowest"
                  >
                    <option value="ChuyenKhoan">Chuyển khoản</option>
                    <option value="TienMat">Tiền mặt</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Số UNC / Tham chiếu</label>
                <input
                  type="text"
                  value={soChungTuThamChieu}
                  onChange={(suKien) => datSoChungTuThamChieu(suKien.target.value)}
                  className="w-full h-9 px-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              <div>
                <label className="block text-[11px] font-semibold text-on-surface-variant mb-1">Ghi chú</label>
                <textarea
                  rows={2}
                  value={ghiChu}
                  onChange={(suKien) => datGhiChu(suKien.target.value)}
                  className="w-full p-2.5 rounded-md border border-input-border text-xs"
                />
              </div>

              <button
                type="button"
                disabled={thaoTacThanhToan.isPending}
                onClick={() => {
                  datLoi(null);
                  thaoTacThanhToan.mutate();
                }}
                className="btn-primary-gradient btn-shine w-full h-9 rounded-lg text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
              >
                {thaoTacThanhToan.isPending ? 'Đang xử lý...' : 'Xác nhận Thanh toán Công nợ'}
              </button>
            </div>
          )
        }
      />
    </div>
  );
}
