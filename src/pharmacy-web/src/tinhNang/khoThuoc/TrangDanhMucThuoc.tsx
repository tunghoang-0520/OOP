import type { CSSProperties } from 'react';
import { Layers, Plus, RefreshCw, Search } from 'lucide-react';
import { dinhDangSo, dinhDangTienVnd } from '../../thuVien/dinhDang';
import { gopLop } from '../../thuVien/gopLop';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { dinhDangTonDaCap } from './useQuyTacKho';
import { HopThoaiQuyDoiDonVi } from './danhMuc/HopThoaiQuyDoiDonVi';
import { HopThoaiThuoc } from './danhMuc/HopThoaiThuoc';
import { useDanhMucThuoc } from './danhMuc/useDanhMucThuoc';
import type { TomTatThuocDto, BoLocKeDon } from './danhMuc/kieuDanhMuc';

export function TrangDanhMucThuoc() {
  const trangThai = useDanhMucThuoc();
  const {
    coQuyenSua,
    quyTac,
    tuKhoa,
    datTuKhoa,
    boLocKeDon,
    datBoLocKeDon,
    chiDuoiDinhMuc,
    datChiDuoiDinhMuc,
    baoGomNgungHoatDong,
    datBaoGomNgungHoatDong,
    idDangChon,
    tenThuoc,
    donViTinh,
    giaNiemYet,
    dangMoHopThoaiBieuMau,
    dangMoHopThoaiDonVi,
    datDangMoHopThoaiDonVi,
    danhSachThuoc,
    dangTai,
    biLoi,
    loiTruyVan,
    quyDoiTheoThuoc,
    batDauThemMoi,
    chonDong,
    moHopThoaiDonViChoThuoc,
  } = trangThai;

  const cacCot: CotBangDuLieu<TomTatThuocDto>[] = [
    {
      khoa: 'maThuoc',
      tieuDe: 'Mã thuốc',
      hienThi: (dong) => (
        <div>
          <div className="flex items-center gap-2">
            <span className="font-mono-data text-base font-bold text-primary">{dong.maThuoc}</span>
            <span
              className={gopLop(
                'px-2 py-0.5 rounded-md text-xs font-bold leading-none',
                dong.laThuocKeDon ? 'bg-rose-100 text-rose-700' : 'bg-sky-100 text-sky-700'
              )}
            >
              {dong.laThuocKeDon ? 'Kê đơn' : 'Không đơn'}
            </span>
          </div>
          {dong.maVach && <div className="text-xs font-mono-data text-outline mt-0.5">{dong.maVach}</div>}
        </div>
      ),
    },
    {
      khoa: 'tenThuoc',
      tieuDe: 'Tên thuốc & Hoạt chất',
      hienThi: (dong) => (
        <div>
          <div className="text-base font-semibold text-on-surface">{dong.tenThuoc}</div>
          <div className="text-xs text-outline mt-0.5">
            {dong.hoatChat}
            {dong.soDangKy ? ` • SĐK: ${dong.soDangKy}` : ''}
          </div>
        </div>
      ),
    },
    {
      khoa: 'tonKho',
      tieuDe: 'Tồn / Định mức',
      canLe: 'right',
      hienThi: (dong) => {
        const duoiDinhMuc = dong.tongTonKhaDung <= dong.dinhMucTonToiThieu;
        const tonDaCap = dinhDangTonDaCap(dong.tongTonKhaDung, dong.donViTinh, quyDoiTheoThuoc[dong.idThuoc]);
        return (
          <div className="text-right">
            {tonDaCap ? (
              <>
                <div className={gopLop('font-mono-data font-bold text-sm', duoiDinhMuc ? 'text-error' : 'text-on-surface')}>
                  {tonDaCap}
                </div>
                <div className="text-xs text-outline font-mono-data">
                  {dinhDangSo(dong.tongTonKhaDung)} / ĐM {dinhDangSo(dong.dinhMucTonToiThieu)} {dong.donViTinh}
                </div>
              </>
            ) : (
              <span className={gopLop('font-mono-data text-sm font-bold', duoiDinhMuc ? 'text-error' : 'text-on-surface')}>
                {dinhDangSo(dong.tongTonKhaDung)} / {dinhDangSo(dong.dinhMucTonToiThieu)} {dong.donViTinh}
              </span>
            )}
          </div>
        );
      },
    },
    {
      khoa: 'giaNiemYet',
      tieuDe: 'Giá niêm yết',
      canLe: 'right',
      hienThi: (dong) => <span className="font-mono-data text-base font-semibold text-primary">{dinhDangTienVnd(dong.giaNiemYet)}</span>,
    },
    {
      khoa: 'trangThai',
      tieuDe: 'Trạng thái',
      hienThi: (dong) => <NhanTrangThai nhan={dong.dangHoatDong ? 'Đang dùng' : 'Đã khóa'} sacThai={dong.dangHoatDong ? 'safe' : 'neutral'} />,
    },
    {
      khoa: 'thaoTac',
      tieuDe: 'Quy đổi ĐVT',
      canLe: 'center',
      hienThi: (dong) => (
        <button
          type="button"
          title="Bảng quy đổi đơn vị (Hộp/Vỉ/Viên)"
          onClick={(suKien) => {
            suKien.stopPropagation();
            moHopThoaiDonViChoThuoc(dong);
          }}
          className="inline-flex items-center justify-center w-8 h-8 rounded-lg border border-border-hairline bg-surface-lowest text-primary hover:bg-secondary-fixed/50 hover:border-primary/40 transition-colors cursor-pointer"
        >
          <Layers className="w-4 h-4" />
        </button>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <h2 className="font-headline text-xl font-bold text-on-surface">Thuốc</h2>
        {coQuyenSua && (
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={batDauThemMoi}
              className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm thuốc</span>
            </button>
          </div>
        )}
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-3.5 h-3.5 text-outline absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={tuKhoa}
            onChange={(suKien) => datTuKhoa(suKien.target.value)}
            placeholder="Tìm mã, tên thuốc, hoạt chất, mã vạch..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={boLocKeDon}
          onChange={(suKien) => datBoLocKeDon(suKien.target.value as BoLocKeDon)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="tatCa">Tất cả loại</option>
          <option value="keDon">Thuốc kê đơn</option>
          <option value="khongDon">Thuốc không đơn</option>
        </select>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={chiDuoiDinhMuc}
            onChange={(suKien) => datChiDuoiDinhMuc(suKien.target.checked)}
          />
          <span>Dưới định mức</span>
        </label>
        <label className="inline-flex items-center gap-1.5 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={baoGomNgungHoatDong}
            onChange={(suKien) => datBaoGomNgungHoatDong(suKien.target.checked)}
          />
          <span>Đã khóa</span>
        </label>
        {(tuKhoa || boLocKeDon !== 'tatCa' || chiDuoiDinhMuc || baoGomNgungHoatDong) && (
          <button
            type="button"
            onClick={() => {
              datTuKhoa('');
              datBoLocKeDon('tatCa');
              datChiDuoiDinhMuc(false);
              datBaoGomNgungHoatDong(false);
            }}
            className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline cursor-pointer"
          >
            <RefreshCw className="w-3.5 h-3.5" /> Đặt lại
          </button>
        )}
      </div>

      {biLoi && (
        <BieuNguLoiBieuMau
          thongBao={loiTruyVan instanceof Error ? loiTruyVan.message : 'Không thể tải danh mục thuốc.'}
        />
      )}

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '120ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={danhSachThuoc}
          khoaDong={(dong) => dong.idThuoc}
          dangTai={dangTai}
          khiNhanDong={chonDong}
          lopDong={(dong) =>
            gopLop(
              idDangChon === dong.idThuoc && dangMoHopThoaiBieuMau && 'bg-secondary-fixed/25',
              dong.tongTonKhaDung <= dong.dinhMucTonToiThieu && 'bg-amber-50/50'
            )
          }
        />
      </div>

      <HopThoaiThuoc trangThai={trangThai} />
      {idDangChon && (
        <HopThoaiQuyDoiDonVi
          dangMo={dangMoHopThoaiDonVi}
          khiDong={() => datDangMoHopThoaiDonVi(false)}
          idThuoc={idDangChon}
          tenThuoc={tenThuoc}
          donViCoSo={donViTinh}
          giaCoSo={Number(giaNiemYet) || 0}
          danhSachDonViChuan={quyTac.danhSachDonViChuan}
          coQuyenSua={coQuyenSua}
        />
      )}
    </div>
  );
}
