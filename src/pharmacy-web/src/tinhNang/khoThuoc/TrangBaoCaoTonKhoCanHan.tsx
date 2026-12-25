import { useEffect, useMemo, useState, type CSSProperties } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Boxes, Calendar, Layers, List, PackageCheck, Wallet } from 'lucide-react';
import { layApi, LoiApi } from '../../thuVien/khachHangApi';
import { gopLop } from '../../thuVien/gopLop';
import { dinhDangNgay, dinhDangSo, dinhDangTienVnd, chuyenSangONhapNgayIso } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { ThanhXuatBaoCao } from '../../thanhPhan/giaoDien/ThanhXuatBaoCao';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { OChonNgayVi } from '../../thanhPhan/giaoDien/OChonNgayVi';
import { useQuyTacKho } from './useQuyTacKho';

interface KetQuaBc01 {
  ngayThamChieu: string;
  soNgayCanhBao: number;
  tongSoLo: number;
  soLoCanHan: number;
  soLoHetHan: number;
  tongDonViTonKho: number;
  tongGiaTriVonTonKho: number;
  danhSachMuc: {
    dong: {
      idLoThuoc: number;
      maThuoc: string;
      tenThuoc: string;
      donViTinh: string;
      soLo: string;
      ngaySanXuat: string;
      hanSuDung: string;
      soLuongTon: number;
      giaVonLichSu: number;
    };
    soNgayConLai: number;
    canHan: boolean;
    daHetHan: boolean;
    giaTriTon: number;
  }[];
}

type CheDoXemBc01 = 'thuoc' | 'lo';
type MucRuiRo = 'hetHan' | 'canHan' | 'anToan';

interface DongTongHopThuoc {
  maThuoc: string;
  tenThuoc: string;
  donViTinh: string;
  soLo: number;
  tongSoLuong: number;
  tongGiaTriTon: number;
  hanSuDungGanNhat: string;
  soNgayConLaiNhoNhat: number;
  mucRuiRoCaoNhat: MucRuiRo;
}

interface NhomHanDung {
  khoa: 'hetHan' | 'n30' | 'n60' | 'n90' | 'anToan';
  nhan: string;
  soLuong: number;
  giaTri: number;
  lopMau: string;
  lopCham: string;
}

export function TrangBaoCaoTonKhoCanHan() {
  const { quyTac } = useQuyTacKho();
  const [ngayThamChieu, datNgayThamChieu] = useState(chuyenSangONhapNgayIso(new Date()));
  const [soNgayCanhBao, datSoNgayCanhBao] = useState<number>(quyTac.soNgayCanhBaoCanHan || 30);
  const [daDoiSoNgayCanhBao, datDaDoiSoNgayCanhBao] = useState(false);
  const [chiCanHanHoacHetHan, datChiCanHanHoacHetHan] = useState(false);
  const [cheDoXem, datCheDoXem] = useState<CheDoXemBc01>('thuoc');

  useEffect(() => {
    if (!daDoiSoNgayCanhBao && quyTac.soNgayCanhBaoCanHan > 0) {
      datSoNgayCanhBao(quyTac.soNgayCanhBaoCanHan);
    }
  }, [quyTac.soNgayCanhBaoCanHan, daDoiSoNgayCanhBao]);

  const { data: bc01, isLoading: dangTai, isError: biLoi, error: loi } = useQuery({
    queryKey: ['report-bc01', ngayThamChieu, soNgayCanhBao, chiCanHanHoacHetHan],
    queryFn: () => {
      const thamSo = new URLSearchParams({
        ngayThamChieu,
        soNgayCanhBao: String(soNgayCanhBao),
        chiCanHanHoacHetHan: String(chiCanHanHoacHetHan),
      });
      return layApi<KetQuaBc01>(`/api/bao-cao/bc01?${thamSo.toString()}`);
    },
  });

  const cacNhomHanDung = useMemo<NhomHanDung[]>(() => {
    const danhSach = bc01?.danhSachMuc ?? [];
    const cacNhom: NhomHanDung[] = [
      { khoa: 'hetHan', nhan: 'Đã hết hạn', soLuong: 0, giaTri: 0, lopMau: 'border-rose-200/80 bg-rose-50/45 text-error', lopCham: 'bg-error' },
      { khoa: 'n30', nhan: '≤ 30 ngày', soLuong: 0, giaTri: 0, lopMau: 'border-orange-200/80 bg-orange-50/45 text-orange-700', lopCham: 'bg-orange-500' },
      { khoa: 'n60', nhan: '31–60 ngày', soLuong: 0, giaTri: 0, lopMau: 'border-amber-200/80 bg-amber-50/45 text-amber-700', lopCham: 'bg-amber-500' },
      { khoa: 'n90', nhan: '61–90 ngày', soLuong: 0, giaTri: 0, lopMau: 'border-sky-200/80 bg-sky-50/45 text-sky-700', lopCham: 'bg-sky-500' },
      { khoa: 'anToan', nhan: 'An toàn > 90 ngày', soLuong: 0, giaTri: 0, lopMau: 'border-emerald-200/80 bg-emerald-50/45 text-emerald-700', lopCham: 'bg-emerald-500' },
    ];

    for (const muc of danhSach) {
      let nhomDich: NhomHanDung;
      if (muc.daHetHan || muc.soNgayConLai < 0) {
        nhomDich = cacNhom[0];
      } else if (muc.soNgayConLai <= 30) {
        nhomDich = cacNhom[1];
      } else if (muc.soNgayConLai <= 60) {
        nhomDich = cacNhom[2];
      } else if (muc.soNgayConLai <= 90) {
        nhomDich = cacNhom[3];
      } else {
        nhomDich = cacNhom[4];
      }
      nhomDich.soLuong += 1;
      nhomDich.giaTri += muc.giaTriTon;
    }

    return cacNhom;
  }, [bc01?.danhSachMuc]);

  const tongHopTheoThuoc = useMemo<DongTongHopThuoc[]>(() => {
    const danhSach = bc01?.danhSachMuc ?? [];
    const banDo = new Map<string, DongTongHopThuoc>();

    for (const muc of danhSach) {
      const ruiRo: MucRuiRo = muc.daHetHan ? 'hetHan' : muc.canHan ? 'canHan' : 'anToan';
      const hienCo = banDo.get(muc.dong.maThuoc);
      if (!hienCo) {
        banDo.set(muc.dong.maThuoc, {
          maThuoc: muc.dong.maThuoc,
          tenThuoc: muc.dong.tenThuoc,
          donViTinh: muc.dong.donViTinh,
          soLo: 1,
          tongSoLuong: muc.dong.soLuongTon,
          tongGiaTriTon: muc.giaTriTon,
          hanSuDungGanNhat: muc.dong.hanSuDung,
          soNgayConLaiNhoNhat: muc.soNgayConLai,
          mucRuiRoCaoNhat: ruiRo,
        });
      } else {
        hienCo.soLo += 1;
        hienCo.tongSoLuong += muc.dong.soLuongTon;
        hienCo.tongGiaTriTon += muc.giaTriTon;
        if (muc.soNgayConLai < hienCo.soNgayConLaiNhoNhat) {
          hienCo.soNgayConLaiNhoNhat = muc.soNgayConLai;
          hienCo.hanSuDungGanNhat = muc.dong.hanSuDung;
        }
        if (ruiRo === 'hetHan' || (ruiRo === 'canHan' && hienCo.mucRuiRoCaoNhat === 'anToan')) {
          hienCo.mucRuiRoCaoNhat = ruiRo;
        }
      }
    }

    return Array.from(banDo.values()).sort((a, b) => a.soNgayConLaiNhoNhat - b.soNgayConLaiNhoNhat);
  }, [bc01?.danhSachMuc]);

  const cotThuoc: CotBangDuLieu<DongTongHopThuoc>[] = [
    {
      khoa: 'thuoc',
      tieuDe: 'Thuốc',
      giaTriLoc: (dong) => `${dong.tenThuoc} ${dong.maThuoc}`,
      goiYLoc: 'Tìm tên thuốc, mã thuốc...',
      hienThi: (dong) => (
        <div>
          <div className="font-semibold text-on-surface">{dong.tenThuoc}</div>
          <div className="text-[11px] text-outline font-mono-data">{dong.maThuoc}</div>
        </div>
      ),
    },
    {
      khoa: 'soLo',
      tieuDe: 'Số lô đang tồn',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data font-semibold">{dinhDangSo(dong.soLo)} lô</span>,
    },
    {
      khoa: 'soLuong',
      tieuDe: 'Tổng SL tồn',
      canLe: 'right',
      hienThi: (dong) => (
        <span className="font-mono-data font-bold">
          {dinhDangSo(dong.tongSoLuong)} <span className="font-sans text-[11px] font-medium text-outline">{dong.donViTinh}</span>
        </span>
      ),
    },
    {
      khoa: 'hanGanNhat',
      tieuDe: 'HSD gần nhất',
      hienThi: (dong) => (
        <div className="flex flex-col">
          <span className="font-mono-data text-xs font-semibold">{dinhDangNgay(dong.hanSuDungGanNhat)}</span>
          <span
            className={gopLop(
              'font-mono-data text-[11px]',
              dong.soNgayConLaiNhoNhat <= 0 ? 'text-error font-semibold' : dong.mucRuiRoCaoNhat === 'canHan' ? 'text-amber-700' : 'text-outline'
            )}
          >
            {dong.soNgayConLaiNhoNhat < 0
              ? `Quá hạn ${Math.abs(dong.soNgayConLaiNhoNhat)} ngày`
              : dong.soNgayConLaiNhoNhat === 0
                ? 'Hết hạn hôm nay'
                : `Còn ${dong.soNgayConLaiNhoNhat} ngày`}
          </span>
        </div>
      ),
    },
    {
      khoa: 'giaTriTon',
      tieuDe: 'Tổng giá trị vốn tồn',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data font-bold text-primary">{dinhDangTienVnd(dong.tongGiaTriTon)}</span>,
    },
    {
      khoa: 'trangThai',
      tieuDe: 'Mức cảnh báo cao nhất',
      hienThi: (dong) => (
        <NhanTrangThai
          nhan={dong.mucRuiRoCaoNhat === 'hetHan' ? 'Hết hạn' : dong.mucRuiRoCaoNhat === 'canHan' ? 'Cận hạn' : 'An toàn'}
          sacThai={dong.mucRuiRoCaoNhat === 'hetHan' ? 'danger' : dong.mucRuiRoCaoNhat === 'canHan' ? 'warning' : 'safe'}
          hienCham
        />
      ),
    },
  ];

  const cotLo: CotBangDuLieu<KetQuaBc01['danhSachMuc'][number]>[] = [
    { khoa: 'soLo', tieuDe: 'Số Lô', hienThi: (muc) => <span className="font-mono-data font-bold text-primary">{muc.dong.soLo}</span> },
    {
      khoa: 'thuoc',
      tieuDe: 'Thuốc',
      hienThi: (muc) => (
        <div>
          <div className="font-semibold">{muc.dong.tenThuoc}</div>
          <div className="text-[11px] text-outline">{muc.dong.maThuoc}</div>
        </div>
      ),
    },
    { khoa: 'hanSuDung', tieuDe: 'HSD', hienThi: (muc) => <span className="font-mono-data text-xs">{dinhDangNgay(muc.dong.hanSuDung)}</span> },
    {
      khoa: 'conLai',
      tieuDe: 'Còn lại',
      canLe: 'right',
      hienThi: (muc) => (
        <span
          className={gopLop(
            'font-mono-data',
            muc.soNgayConLai <= 0 ? 'text-error font-semibold' : muc.canHan ? 'text-amber-700' : ''
          )}
        >
          {muc.soNgayConLai < 0
            ? `Quá hạn ${Math.abs(muc.soNgayConLai)} ngày`
            : muc.soNgayConLai === 0
              ? 'Hết hạn hôm nay'
              : `${muc.soNgayConLai} ngày`}
        </span>
      ),
    },
    {
      khoa: 'soLuong',
      tieuDe: 'SL Tồn',
      canLe: 'right',
      hienThi: (muc) => <span className="font-mono-data font-bold">{dinhDangSo(muc.dong.soLuongTon)} {muc.dong.donViTinh}</span>,
    },
    { khoa: 'giaTri', tieuDe: 'Giá trị tồn', canLe: 'right', hienThi: (muc) => <span className="font-mono-data font-bold">{dinhDangTienVnd(muc.giaTriTon)}</span> },
    {
      khoa: 'trangThai',
      tieuDe: 'Cảnh báo',
      hienThi: (muc) => (
        <NhanTrangThai
          nhan={muc.daHetHan ? 'Hết hạn' : muc.canHan ? 'Cận hạn' : 'An toàn'}
          sacThai={muc.daHetHan ? 'danger' : muc.canHan ? 'warning' : 'safe'}
          hienCham
        />
      ),
    },
  ];

  const coMucCanhBaoTuyChinh = ![30, 60, 90].includes(soNgayCanhBao);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">
          Báo cáo Tồn kho (BC01)
        </h2>
        <ThanhXuatBaoCao
          loaiBaoCao="bc01"
          thamSoTruyVan={{ ngayThamChieu, soNgayCanhBao, chiCanHanHoacHetHan }}
        />
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 text-xs shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <label className="inline-flex items-center gap-1.5">
          <span className="font-semibold text-on-surface-variant">Mốc kiểm tra:</span>
          <OChonNgayVi
            giaTri={ngayThamChieu}
            khiThayDoi={datNgayThamChieu}
            lopCss="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </label>
        <label className="inline-flex items-center gap-1.5">
          <span className="font-semibold text-on-surface-variant">Ngưỡng cận hạn:</span>
          <select
            value={soNgayCanhBao}
            onChange={(suKien) => {
              datDaDoiSoNgayCanhBao(true);
              datSoNgayCanhBao(Number(suKien.target.value));
            }}
            className="h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs cursor-pointer transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          >
            {coMucCanhBaoTuyChinh && (
              <option value={soNgayCanhBao}>{soNgayCanhBao} ngày (mặc định)</option>
            )}
            <option value={30}>30 ngày</option>
            <option value={60}>60 ngày</option>
            <option value={90}>90 ngày</option>
          </select>
        </label>
        <label className="inline-flex items-center gap-1.5 cursor-pointer text-on-surface-variant">
          <input
            type="checkbox"
            checked={chiCanHanHoacHetHan}
            onChange={(suKien) => datChiCanHanHoacHetHan(suKien.target.checked)}
            className="accent-primary"
          />
          <span>Chỉ hiện lô cận hạn / hết hạn</span>
        </label>
      </div>

      {biLoi ? (
        <BieuNguLoiBieuMau
          thongBao={loi instanceof LoiApi ? loi.message : 'Không thể tải báo cáo tồn kho. Vui lòng thử lại sau.'}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '60ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng số lô</div>
                <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Boxes className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{dinhDangSo(bc01?.tongSoLo)} <span className="font-sans text-xs font-medium text-outline">lô</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-tertiary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng ĐVT tồn</div>
                <div className="w-7 h-7 rounded-lg bg-tertiary/10 text-tertiary flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <PackageCheck className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{dinhDangSo(bc01?.tongDonViTonKho)} <span className="font-sans text-xs font-medium text-outline">ĐVT</span></div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-error/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '180ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Lô cận hạn / hết hạn</div>
                <div className="w-7 h-7 rounded-lg bg-error/10 text-error flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Calendar className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-error mt-1">{bc01?.soLoCanHan ?? 0} / {bc01?.soLoHetHan ?? 0}</div>
            </div>
            <div className="group card-elevated p-3.5 hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-md animate-intro-reveal" style={{ '--stagger-delay': '240ms' } as CSSProperties}>
              <div className="flex items-center justify-between">
                <div className="text-[11px] font-semibold text-outline uppercase">Tổng giá trị tồn</div>
                <div className="w-7 h-7 rounded-lg bg-surface-low text-on-surface-variant flex items-center justify-center transition-transform duration-200 group-hover:scale-110">
                  <Wallet className="w-3.5 h-3.5" />
                </div>
              </div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{dinhDangSo(bc01?.tongGiaTriVonTonKho)} <span className="font-sans text-xs font-medium text-outline">đ</span></div>
            </div>
          </div>

          {/* Phân bổ rủi ro hạn dùng */}
          <div
            className="bg-surface-low p-3 rounded-xl border border-border-hairline shadow-clinical animate-intro-reveal"
            style={{ '--stagger-delay': '260ms' } as CSSProperties}
          >
            <div className="text-[11px] font-semibold uppercase text-outline mb-2">
              Phân bổ rủi ro hạn dùng
            </div>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-2">
              {cacNhomHanDung.map((nhom) => (
                <div
                  key={nhom.khoa}
                  className={gopLop(
                    'rounded-lg border px-3 py-2 flex flex-col gap-0.5 transition-colors',
                    nhom.lopMau
                  )}
                >
                  <div className="flex items-center gap-1.5 text-[11px] font-semibold">
                    <span className={gopLop('w-2 h-2 rounded-full shrink-0', nhom.lopCham)} />
                    <span className="truncate">{nhom.nhan}</span>
                  </div>
                  <div className="font-mono-data text-sm font-bold text-on-surface">
                    {dinhDangSo(nhom.soLuong)} <span className="font-sans text-[11px] font-medium text-outline">lô</span>
                  </div>
                  <div className="font-mono-data text-[11px] font-medium text-on-surface-variant">
                    {dinhDangTienVnd(nhom.giaTri)}
                  </div>
                </div>
              ))}
            </div>
          </div>

          {/* Chuyển đổi 2 chế độ xem */}
          <div
            className="flex flex-wrap items-center justify-between gap-2 animate-intro-reveal"
            style={{ '--stagger-delay': '280ms' } as CSSProperties}
          >
            <div className="inline-flex items-center p-1 rounded-lg bg-surface-low border border-border-hairline">
              <button
                type="button"
                onClick={() => datCheDoXem('thuoc')}
                className={gopLop(
                  'inline-flex items-center gap-1.5 h-8 px-3 rounded-md text-xs font-semibold transition-all duration-150 cursor-pointer',
                  cheDoXem === 'thuoc'
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-on-surface-variant hover:text-on-surface'
                )}
              >
                <Layers className="w-3.5 h-3.5" />
                <span>Tổng hợp theo Thuốc</span>
                <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-low text-outline">
                  {dinhDangSo(tongHopTheoThuoc.length)}
                </span>
              </button>
              <button
                type="button"
                onClick={() => datCheDoXem('lo')}
                className={gopLop(
                  'inline-flex items-center gap-1.5 h-8 px-3 rounded-md text-xs font-semibold transition-all duration-150 cursor-pointer',
                  cheDoXem === 'lo'
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-on-surface-variant hover:text-on-surface'
                )}
              >
                <List className="w-3.5 h-3.5" />
                <span>Chi tiết theo Lô</span>
                <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-low text-outline">
                  {dinhDangSo(bc01?.danhSachMuc.length ?? 0)}
                </span>
              </button>
            </div>
          </div>

          <div className="animate-intro-reveal" style={{ '--stagger-delay': '300ms' } as CSSProperties}>
            {cheDoXem === 'thuoc' ? (
              <BangDuLieu
                cacCot={cotThuoc}
                duLieu={tongHopTheoThuoc}
                khoaDong={(dong) => dong.maThuoc}
                dangTai={dangTai}
              />
            ) : (
              <BangDuLieu
                cacCot={cotLo}
                duLieu={bc01?.danhSachMuc ?? []}
                khoaDong={(muc) => muc.dong.idLoThuoc}
                dangTai={dangTai}
              />
            )}
          </div>
        </>
      )}
    </div>
  );
}
