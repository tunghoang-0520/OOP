import { useEffect, useState, type CSSProperties } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useSearchParams } from 'react-router-dom';
import { AlertTriangle, Boxes, Calendar, CheckCircle2, FileBarChart2, Search, Wallet } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, guiPostApi, LoiApi } from '../../thuVien/khachHangApi';
import {
  dinhDangNgay,
  dinhDangSo,
  dinhDangTienVnd,
  chuyenSangONhapNgayIso,
  dichTrangThaiLoThuoc,
  type TrangThaiLoThuoc,
} from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai, type SacThaiNhan } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { useLuongCanhBao } from '../../nguCanh/NguCanhCanhBao';
import { gopLop } from '../../thuVien/gopLop';
import { dinhDangTonDaCap, type QuyDoiDonViThuocDto } from './useQuyTacKho';

interface MucQuanLyLoThuocDto {
  dong: {
    idLoThuoc: number;
    idThuoc: number;
    maThuoc: string;
    tenThuoc: string;
    hoatChat: string;
    donViTinh: string;
    idPhieuNhap: number;
    maPhieuNhap: string;
    ngayNhap: string;
    maNhaCungCap: string;
    tenNhaCungCap: string;
    soLo: string;
    ngaySanXuat: string;
    hanSuDung: string;
    soLuongNhapBanDau: number;
    soLuongTon: number;
    giaVonLichSu: number;
    giaNiemYet: number;
    trangThai: TrangThaiLoThuoc;
    dinhMucTonToiThieu: number;
  };
  soNgayConLai: number;
  soLuongDaXuatDung: number;
  canHan: boolean;
  daHetHan: boolean;
  giaTriTon: number;
  biKhoaXuatBan?: boolean;
}

interface KetQuaQuanLyLoThuocDto {
  ngayThamChieu: string;
  soNgayCanhBao: number;
  soNgayKhoaXuatBan?: number;
  tongSoLo: number;
  soLoDangBan: number;
  soLoCanHan: number;
  soLoHetHan: number;
  soLoDaHuyHoacHetTon?: number;
  tongDonViTonKho: number;
  tongGiaTriVonTonKho: number;
  danhSachMuc: MucQuanLyLoThuocDto[];
}

export function TrangQuanLyLoThuoc() {
  const { coVaiTro } = useXacThuc();
  const { lamMoiNgay } = useLuongCanhBao();
  const coQuyenDanhDauHetHan = coVaiTro('QuanTriVien', 'ThuKho');
  const boNhoTruyVan = useQueryClient();
  const [thamSoUrl] = useSearchParams();

  const [tuKhoa, datTuKhoa] = useState(thamSoUrl.get('q') || '');
  const [ngayThamChieu, datNgayThamChieu] = useState(chuyenSangONhapNgayIso(new Date()));
  const [boLocTrangThai, datBoLocTrangThai] = useState<string>('');
  const [chiConTon, datChiConTon] = useState(false);
  const [chiCanHanHoacHetHan, datChiCanHanHoacHetHan] = useState(false);

  useEffect(() => {
    const tuKhoaUrl = thamSoUrl.get('q');
    if (tuKhoaUrl !== null) datTuKhoa(tuKhoaUrl);
  }, [thamSoUrl]);

  const { data: duLieu, isLoading: dangTai, isError: biLoi, error: loi } = useQuery({
    queryKey: ['batches', ngayThamChieu, tuKhoa, boLocTrangThai, chiConTon, chiCanHanHoacHetHan],
    queryFn: () => {
      const thamSo = new URLSearchParams();
      thamSo.set('ngayThamChieu', ngayThamChieu);
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      if (boLocTrangThai) thamSo.set('trangThai', boLocTrangThai);
      if (chiConTon) thamSo.set('chiConTon', 'true');
      if (chiCanHanHoacHetHan) thamSo.set('chiCanHanHoacHetHan', 'true');
      return layApi<KetQuaQuanLyLoThuocDto>(`/api/lo-thuoc?${thamSo.toString()}`);
    },
  });

  const { data: quyDoiTheoThuoc = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => layApi<Record<number, QuyDoiDonViThuocDto[]>>('/api/danh-muc/thuoc/quy-doi-don-vi'),
  });

  const thongBaoLoiTruyVan = biLoi
    ? loi instanceof LoiApi
      ? loi.message
      : 'Không thể tải danh sách lô thuốc. Vui lòng thử lại sau.'
    : null;

  const thaoTacDanhDauHetHan = useMutation({
    mutationFn: () => guiPostApi<{ soLoDaDanhDau: number }>('/api/lo-thuoc/danh-dau-het-han', { ngayThamChieu }),
    onSuccess: (phanHoi) => {
      toast.success(`Đã quét và đánh dấu ${phanHoi.soLoDaDanhDau} lô hết hạn.`);
      boNhoTruyVan.invalidateQueries({ queryKey: ['batches'] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['dashboard'] });
      void lamMoiNgay();
    },
    onError: (loiXayRa) => toast.error(loiXayRa instanceof LoiApi ? loiXayRa.message : 'Không thể đánh dấu lô hết hạn.'),
  });

  const cacCot: CotBangDuLieu<MucQuanLyLoThuocDto>[] = [
    {
      khoa: 'loThuoc',
      tieuDe: 'Mã Lô',
      giaTriLoc: (muc) => `${muc.dong.soLo} ${muc.dong.maPhieuNhap ?? ''}`.trim(),
      goiYLoc: 'Tìm mã lô, mã phiếu...',
      hienThi: (muc) => (
        <div>
          <span className="font-mono-data font-bold text-primary">{muc.dong.soLo}</span>
          <div className="font-mono-data text-[10px] text-outline">{muc.dong.maPhieuNhap}</div>
        </div>
      ),
    },
    {
      khoa: 'thuoc',
      tieuDe: 'Tên Biệt Dược & Hoạt Chất',
      giaTriLoc: (muc) => `${muc.dong.tenThuoc} (${muc.dong.hoatChat})`,
      goiYLoc: 'Tìm tên thuốc, hoạt chất...',
      hienThi: (muc) => (
        <div>
          <div className="font-semibold text-on-surface">{muc.dong.tenThuoc}</div>
          <div className="text-[11px] text-outline">{muc.dong.hoatChat}</div>
        </div>
      ),
    },
    {
      khoa: 'nhaCungCap',
      tieuDe: 'Nhà Cung Cấp',
      giaTriLoc: (muc) => muc.dong.tenNhaCungCap,
      goiYLoc: 'Tìm nhà cung cấp...',
      hienThi: (muc) => <span className="text-xs text-on-surface-variant">{muc.dong.tenNhaCungCap}</span>,
    },
    {
      khoa: 'soLuong',
      tieuDe: 'Tồn / Nhập',
      canLe: 'right',
      hienThi: (muc) => {
        const tonDaCap = dinhDangTonDaCap(
          muc.dong.soLuongTon,
          muc.dong.donViTinh,
          quyDoiTheoThuoc[muc.dong.idThuoc]
        );
        return tonDaCap ? (
          <div className="text-right">
            <div className="font-mono-data font-bold text-xs">{tonDaCap}</div>
            <div className="text-[10px] text-outline font-mono-data">
              ({dinhDangSo(muc.dong.soLuongTon)} / {dinhDangSo(muc.dong.soLuongNhapBanDau)} {muc.dong.donViTinh})
            </div>
          </div>
        ) : (
          <span className="font-mono-data font-bold">
            {dinhDangSo(muc.dong.soLuongTon)}{' '}
            <span className="font-normal text-outline">/ {dinhDangSo(muc.dong.soLuongNhapBanDau)} {muc.dong.donViTinh}</span>
          </span>
        );
      },
    },
    {
      khoa: 'hanSuDung',
      tieuDe: 'Hạn Sử Dụng (EXP)',
      giaTriLoc: (muc) => dinhDangNgay(muc.dong.hanSuDung),
      goiYLoc: 'Tìm ngày hết hạn (dd/MM/yyyy)...',
      hienThi: (muc) => {
        let nhan = dichTrangThaiLoThuoc(muc.dong.trangThai);
        let sacThai: SacThaiNhan = 'safe';
        if (muc.dong.trangThai === 'DaHuy' || muc.dong.trangThai === 'HetTon') {
          sacThai = 'neutral';
        } else if (muc.daHetHan || muc.dong.trangThai === 'HetHan') {
          nhan = 'Hết hạn';
          sacThai = 'danger';
        } else if (muc.biKhoaXuatBan) {
          nhan = `Khóa bán (${Math.max(0, muc.soNgayConLai)}n)`;
          sacThai = 'danger';
        } else if (muc.canHan) {
          nhan = `Cận date (${Math.max(0, muc.soNgayConLai)}n)`;
          sacThai = 'warning';
        } else {
          nhan = `Còn ${muc.soNgayConLai} ngày`;
          sacThai = 'safe';
        }

        return (
          <div className="flex flex-col gap-1 items-start">
            <span className="font-mono-data text-xs font-semibold">{dinhDangNgay(muc.dong.hanSuDung)}</span>
            <NhanTrangThai nhan={nhan} sacThai={sacThai} hienCham nhapNhay={sacThai === 'danger'} />
          </div>
        );
      },
    },
    {
      khoa: 'giaVon',
      tieuDe: 'Giá Vốn / Giá Trị',
      canLe: 'right',
      hienThi: (muc) => (
        <div className="font-mono-data text-xs">
          <div className="text-outline">{dinhDangTienVnd(muc.dong.giaVonLichSu)}</div>
          <div className="font-bold text-on-surface">{dinhDangTienVnd(muc.giaTriTon)}</div>
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Lô thuốc &amp; Hạn sử dụng (FEFO)</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Link
            to="/reports/inventory"
            className="inline-flex items-center gap-1.5 h-9 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary/50 hover:text-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-on-surface-variant transition-all duration-200"
          >
            <FileBarChart2 className="w-3.5 h-3.5" />
            <span>Báo cáo BC01</span>
          </Link>
          {coQuyenDanhDauHetHan && (
            <button
              type="button"
              disabled={thaoTacDanhDauHetHan.isPending}
              onClick={() => thaoTacDanhDauHetHan.mutate()}
              className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-rose-200 bg-rose-50 hover:border-error hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-error transition-all duration-200 cursor-pointer disabled:opacity-45"
            >
              <AlertTriangle className="w-4 h-4" />
              <span>{thaoTacDanhDauHetHan.isPending ? 'Đang quét...' : 'Quét & Đánh dấu lô hết hạn'}</span>
            </button>
          )}
        </div>
      </div>

      {/* 4 Thẻ KPI */}
      {!biLoi && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3.5">
          <div
            className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
            style={{ '--stagger-delay': '60ms' } as CSSProperties}
          >
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-[11px] font-semibold text-outline uppercase">Tổng số lô</span>
              <span className="w-7 h-7 rounded-lg bg-primary/10 flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <Boxes className="w-4 h-4 text-primary" />
              </span>
            </div>
            <div className="flex items-baseline gap-1.5">
              <span className="font-mono-data text-2xl font-bold text-on-surface">{dinhDangSo(duLieu?.tongSoLo)}</span>
              <span className="text-xs text-outline">lô</span>
            </div>
            <div className="text-[11px] text-outline mt-1">{dinhDangSo(duLieu?.soLoDangBan)} Đang bán</div>
          </div>

          <div
            className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
            style={{ '--stagger-delay': '120ms' } as CSSProperties}
          >
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-[11px] font-semibold text-outline uppercase">Tổng ĐVT tồn</span>
              <span className="w-7 h-7 rounded-lg bg-emerald-500/10 flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <CheckCircle2 className="w-4 h-4 text-emerald-600" />
              </span>
            </div>
            <div className="flex items-baseline gap-1.5">
              <span className="font-mono-data text-2xl font-bold text-on-surface">{dinhDangSo(duLieu?.tongDonViTonKho)}</span>
              <span className="text-xs text-outline">ĐVT</span>
            </div>
            <div className="text-[11px] text-outline mt-1">Theo sổ lô FEFO</div>
          </div>

          <div
            className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
            style={{ '--stagger-delay': '180ms' } as CSSProperties}
          >
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-[11px] font-semibold text-outline uppercase">Cận date / Hết hạn</span>
              <span
                className={gopLop(
                  'w-7 h-7 rounded-lg flex items-center justify-center transition-transform duration-200 group-hover:scale-110',
                  (duLieu?.soLoHetHan ?? 0) > 0 ? 'bg-rose-500/10' : 'bg-amber-500/10'
                )}
              >
                <Calendar
                  className={gopLop(
                    'w-4 h-4',
                    (duLieu?.soLoHetHan ?? 0) > 0 ? 'text-error' : 'text-amber-600'
                  )}
                />
              </span>
            </div>
            <div className="flex items-baseline gap-1.5">
              <span className="font-mono-data text-2xl font-bold text-on-surface">
                {dinhDangSo((duLieu?.soLoCanHan ?? 0) + (duLieu?.soLoHetHan ?? 0))}
              </span>
              <span className="text-xs text-outline">lô</span>
            </div>
            <div className={gopLop('text-[11px] mt-1', (duLieu?.soLoHetHan ?? 0) > 0 ? 'text-error font-medium' : 'text-outline')}>
              {duLieu?.soLoHetHan ?? 0} hết hạn
            </div>
          </div>

          <div
            className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal"
            style={{ '--stagger-delay': '240ms' } as CSSProperties}
          >
            <div className="flex items-center justify-between mb-1.5">
              <span className="text-[11px] font-semibold text-outline uppercase">Tổng giá trị tồn vốn</span>
              <span className="w-7 h-7 rounded-lg bg-primary-container/10 flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                <Wallet className="w-4 h-4 text-primary" />
              </span>
            </div>
            <div className="flex items-baseline gap-1.5">
              <span className="font-mono-data text-2xl font-bold text-primary">{dinhDangSo(duLieu?.tongGiaTriVonTonKho)}</span>
              <span className="text-xs text-outline">đ</span>
            </div>
            <div className="text-[11px] text-outline mt-1">Giá vốn nhập</div>
          </div>
        </div>
      )}

      {/* Thanh lọc */}
      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline grid grid-cols-1 md:grid-cols-12 gap-2.5 items-center shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '280ms' } as CSSProperties}
      >
        <div className="md:col-span-4 relative">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={tuKhoa}
            onChange={(suKien) => datTuKhoa(suKien.target.value)}
            placeholder="Tìm số lô, tên thuốc, hoạt chất, NCC..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <div className="md:col-span-2">
          <OChonNgayVi
            giaTri={ngayThamChieu}
            khiThayDoi={datNgayThamChieu}
            lopCss="w-full"
          />
        </div>
        <select
          value={boLocTrangThai}
          onChange={(suKien) => datBoLocTrangThai(suKien.target.value)}
          className="md:col-span-2 h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="DangBan">Đang lưu hành</option>
          <option value="HetHan">Hết hạn</option>
          <option value="HetTon">Hết tồn</option>
          <option value="DaHuy">Đã xuất hủy</option>
        </select>
        <div className="md:col-span-4 flex items-center gap-4 text-xs font-medium text-on-surface-variant">
          <label className="inline-flex items-center gap-1.5 cursor-pointer">
            <input type="checkbox" checked={chiConTon} onChange={(suKien) => datChiConTon(suKien.target.checked)} />
            <span>Chỉ lô còn tồn</span>
          </label>
          <label className="inline-flex items-center gap-1.5 cursor-pointer">
            <input
              type="checkbox"
              checked={chiCanHanHoacHetHan}
              onChange={(suKien) => datChiCanHanHoacHetHan(suKien.target.checked)}
            />
            <span>Chỉ cận date / hết hạn</span>
          </label>
        </div>
      </div>

      {biLoi ? (
        <BieuNguLoiBieuMau thongBao={thongBaoLoiTruyVan} />
      ) : (
        <div className="animate-intro-reveal" style={{ '--stagger-delay': '320ms' } as CSSProperties}>
          <BangDuLieu
            cacCot={cacCot}
            duLieu={duLieu?.danhSachMuc ?? []}
            khoaDong={(muc) => muc.dong.idLoThuoc}
            dangTai={dangTai}
            lopDong={(muc) =>
              gopLop(
                (muc.daHetHan || muc.biKhoaXuatBan) && muc.dong.trangThai !== 'DaHuy' && 'bg-rose-50/45',
                !muc.daHetHan && !muc.biKhoaXuatBan && muc.canHan && 'bg-amber-50/45'
              )
            }
          />
        </div>
      )}
    </div>
  );
}
