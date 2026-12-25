import type { CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { KeyRound, Lock, Plus, Search, ShieldCheck, Trash2, Unlock } from 'lucide-react';
import { dichVaiTro } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { NhanTrangThai } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuMauNguoiDung } from './nguoiDung/BieuMauNguoiDung';
import { HopThoaiNguoiDung } from './nguoiDung/HopThoaiNguoiDung';
import { useQuanLyNguoiDung } from './nguoiDung/useQuanLyNguoiDung';
import type { NguoiDungDto } from './nguoiDung/kieuNguoiDung';

export function TrangQuanLyNguoiDung() {
  const qlnd = useQuanLyNguoiDung();

  const cacCot: CotBangDuLieu<NguoiDungDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã NV',
      hienThi: (nguoi) => <span className="font-mono-data font-bold text-primary">{nguoi.maNguoiDung}</span>,
    },
    {
      khoa: 'user',
      tieuDe: 'Tài khoản & Họ tên',
      hienThi: (nguoi) => (
        <div>
          <div className="font-semibold text-on-surface">{nguoi.hoTen}</div>
          <div className="font-mono-data text-[11px] text-outline">@{nguoi.tenDangNhap}</div>
        </div>
      ),
    },
    {
      khoa: 'role',
      tieuDe: 'Vai trò',
      hienThi: (nguoi) => (
        <NhanTrangThai
          nhan={dichVaiTro(nguoi.vaiTro)}
          sacThai={nguoi.vaiTro === 'QuanTriVien' ? 'primary' : nguoi.vaiTro === 'ThuKho' ? 'mint' : 'safe'}
        />
      ),
    },
    {
      khoa: 'degree',
      tieuDe: 'Bằng cấp / Chứng chỉ',
      hienThi: (nguoi) => {
        if (!nguoi.bangCap && !nguoi.duongDanAnhBangCap) {
          return <span className="text-xs text-outline">—</span>;
        }
        return (
          <div className="flex items-center gap-2">
            {nguoi.duongDanAnhBangCap && (
              <button
                type="button"
                onClick={(suKien) => {
                  suKien.stopPropagation();
                  qlnd.setAnhXemTruoc({
                    url: nguoi.duongDanAnhBangCap!,
                    tieuDe: `${nguoi.hoTen}${nguoi.bangCap ? ` — ${nguoi.bangCap}` : ''}`,
                  });
                }}
                title="Xem ảnh bằng cấp / chứng chỉ"
                className="w-8 h-8 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
              >
                <img
                  src={nguoi.duongDanAnhBangCap}
                  alt={nguoi.bangCap || 'Bằng cấp'}
                  className="w-full h-full object-cover"
                />
              </button>
            )}
            <div className="text-xs font-medium text-on-surface truncate">
              {nguoi.bangCap || 'Đã có ảnh chứng chỉ'}
            </div>
          </div>
        );
      },
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (nguoi) => (
        <NhanTrangThai
          nhan={nguoi.dangHoatDong ? 'Hoạt động' : 'Đã khóa'}
          sacThai={nguoi.dangHoatDong ? 'safe' : 'danger'}
        />
      ),
    },
    {
      khoa: 'actions',
      tieuDe: 'Thao tác',
      canLe: 'center',
      hienThi: (nguoi) => (
        <div className="inline-flex items-center gap-1.5" onClick={(suKien) => suKien.stopPropagation()}>
          <button
            type="button"
            onClick={() => {
              qlnd.setNguoiCanDatLaiMk(nguoi);
              qlnd.setMatKhauDatLaiMoi('');
            }}
            title="Đặt lại mật khẩu"
            className="p-1.5 rounded bg-surface-low hover:bg-surface-container text-primary cursor-pointer"
          >
            <KeyRound className="w-3.5 h-3.5" />
          </button>
          {qlnd.nguoiDungHienTai?.idNguoiDung !== nguoi.id && (
            <>
              <button
                type="button"
                disabled={qlnd.thaoTacDoiKhoa.isPending}
                onClick={() => qlnd.thaoTacDoiKhoa.mutate(nguoi)}
                title={nguoi.dangHoatDong ? 'Khóa tài khoản' : 'Mở khóa'}
                className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
              >
                {nguoi.dangHoatDong ? (
                  <Lock className="w-3.5 h-3.5" />
                ) : (
                  <Unlock className="w-3.5 h-3.5 text-tertiary" />
                )}
              </button>
              <button
                type="button"
                disabled={qlnd.thaoTacXoa.isPending}
                onClick={() => qlnd.setNguoiCanXoa(nguoi)}
                title="Xóa tài khoản"
                className="p-1.5 rounded bg-surface-low hover:bg-rose-50 text-on-surface-variant hover:text-error cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
              >
                <Trash2 className="w-3.5 h-3.5" />
              </button>
            </>
          )}
        </div>
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Quản lý Tài khoản</h2>
        </div>
        <div className="flex items-center gap-2.5">
          <button
            type="button"
            onClick={qlnd.batDauTaoMoi}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
          >
            <Plus className="w-4 h-4" />
            <span>Thêm mới</span>
          </button>
          <Link
            to="/permissions"
            className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200"
          >
            <ShieldCheck className="w-4 h-4" />
            <span>Đi tới Phân quyền</span>
          </Link>
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={qlnd.tuKhoa}
            onChange={(suKien) => qlnd.setTuKhoa(suKien.target.value)}
            placeholder="Tìm mã NV, tên đăng nhập, họ tên..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
      </div>

      <div
        className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start animate-intro-reveal"
        style={{ '--stagger-delay': '80ms' } as CSSProperties}
      >
        <div className={qlnd.dangTaoMoi || qlnd.idDangChon !== null ? 'lg:col-span-8' : 'lg:col-span-12'}>
          <BangDuLieu
            cacCot={cacCot}
            duLieu={qlnd.danhSachNguoiDung.filter((nguoi) => nguoi.vaiTro !== 'QuanTriVien')}
            khoaDong={(nguoi) => nguoi.id}
            dangTai={qlnd.dangTai}
            khiNhanDong={qlnd.chonNguoiDung}
            lopDong={(nguoi) => (qlnd.idDangChon === nguoi.id ? 'bg-secondary-fixed/25' : '')}
          />
        </div>

        {(qlnd.dangTaoMoi || qlnd.idDangChon !== null) && (
          <BieuMauNguoiDung
            idDangChon={qlnd.idDangChon}
            loiBieuMau={qlnd.loiBieuMau}
            tenDangNhap={qlnd.tenDangNhap}
            khiThayDoiTenDangNhap={qlnd.setTenDangNhap}
            matKhau={qlnd.matKhau}
            khiThayDoiMatKhau={qlnd.setMatKhau}
            hienMatKhau={qlnd.hienMatKhau}
            khiDaoHienMatKhau={() => qlnd.setHienMatKhau((truocDo) => !truocDo)}
            hoTen={qlnd.hoTen}
            khiThayDoiHoTen={qlnd.setHoTen}
            vaiTro={qlnd.vaiTro}
            khiThayDoiVaiTro={qlnd.setVaiTro}
            soDienThoai={qlnd.soDienThoai}
            khiThayDoiSoDienThoai={qlnd.setSoDienThoai}
            email={qlnd.email}
            khiThayDoiEmail={qlnd.setEmail}
            bangCap={qlnd.bangCap}
            khiThayDoiBangCap={qlnd.setBangCap}
            duongDanAnhBangCap={qlnd.duongDanAnhBangCap}
            khiXoaAnhBangCap={() => qlnd.setDuongDanAnhBangCap(null)}
            khiXemTruocAnhBangCap={qlnd.setAnhXemTruoc}
            thamChieuOChonTepBangCap={qlnd.thamChieuOChonTepBangCap}
            khiChonTepBangCap={qlnd.xuLyChonTepBangCap}
            dangTaiAnhBangCap={qlnd.thaoTacTaiAnhBangCap.isPending}
            dangLuu={qlnd.thaoTacLuu.isPending}
            khiDong={qlnd.dongKhung}
            khiLuu={() => {
              qlnd.setLoiBieuMau(null);
              qlnd.thaoTacLuu.mutate();
            }}
          />
        )}
      </div>

      <HopThoaiNguoiDung
        nguoiCanDatLaiMk={qlnd.nguoiCanDatLaiMk}
        matKhauDatLaiMoi={qlnd.matKhauDatLaiMoi}
        dangDatLaiMk={qlnd.thaoTacDatLaiMk.isPending}
        khiThayDoiMatKhauDatLaiMoi={qlnd.setMatKhauDatLaiMoi}
        khiDongDatLaiMk={() => qlnd.setNguoiCanDatLaiMk(null)}
        khiXacNhanDatLaiMk={() => qlnd.thaoTacDatLaiMk.mutate()}
        nguoiCanXoa={qlnd.nguoiCanXoa}
        dangXoa={qlnd.thaoTacXoa.isPending}
        khiDongXoa={() => qlnd.setNguoiCanXoa(null)}
        khiXacNhanXoa={(nguoi) => qlnd.thaoTacXoa.mutate(nguoi)}
        anhXemTruoc={qlnd.anhXemTruoc}
        khiDongXemTruoc={() => qlnd.setAnhXemTruoc(null)}
      />
    </div>
  );
}
