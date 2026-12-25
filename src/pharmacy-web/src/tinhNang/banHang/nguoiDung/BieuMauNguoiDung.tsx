import type { ChangeEvent, RefObject } from 'react';
import {
  Award,
  Eye,
  EyeOff,
  Image as ImageIcon,
  Trash2,
  Upload,
  User,
  X,
} from 'lucide-react';
import type { VaiTroNguoiDung } from '../../../thuVien/dinhDang';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';

interface ThuocTinhBieuMauNguoiDung {
  idDangChon: number | null;
  loiBieuMau: string | null;
  tenDangNhap: string;
  khiThayDoiTenDangNhap: (giaTri: string) => void;
  matKhau: string;
  khiThayDoiMatKhau: (giaTri: string) => void;
  hienMatKhau: boolean;
  khiDaoHienMatKhau: () => void;
  hoTen: string;
  khiThayDoiHoTen: (giaTri: string) => void;
  vaiTro: VaiTroNguoiDung;
  khiThayDoiVaiTro: (giaTri: VaiTroNguoiDung) => void;
  soDienThoai: string;
  khiThayDoiSoDienThoai: (giaTri: string) => void;
  email: string;
  khiThayDoiEmail: (giaTri: string) => void;
  bangCap: string;
  khiThayDoiBangCap: (giaTri: string) => void;
  duongDanAnhBangCap: string | null;
  khiXoaAnhBangCap: () => void;
  khiXemTruocAnhBangCap: (anh: { url: string; tieuDe: string }) => void;
  thamChieuOChonTepBangCap: RefObject<HTMLInputElement | null>;
  khiChonTepBangCap: (suKien: ChangeEvent<HTMLInputElement>) => void;
  dangTaiAnhBangCap: boolean;
  dangLuu: boolean;
  khiDong: () => void;
  khiLuu: () => void;
}

export function BieuMauNguoiDung(props: ThuocTinhBieuMauNguoiDung) {
  const {
    idDangChon,
    loiBieuMau,
    tenDangNhap,
    khiThayDoiTenDangNhap,
    matKhau,
    khiThayDoiMatKhau,
    hienMatKhau,
    khiDaoHienMatKhau,
    hoTen,
    khiThayDoiHoTen,
    vaiTro,
    khiThayDoiVaiTro,
    soDienThoai,
    khiThayDoiSoDienThoai,
    email,
    khiThayDoiEmail,
    bangCap,
    khiThayDoiBangCap,
    duongDanAnhBangCap,
    khiXoaAnhBangCap,
    khiXemTruocAnhBangCap,
    thamChieuOChonTepBangCap,
    khiChonTepBangCap,
    dangTaiAnhBangCap,
    dangLuu,
    khiDong,
    khiLuu,
  } = props;

  return (
    <div className="lg:col-span-4 bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-fade-slide-in">
      <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
        <h3 className="font-headline text-sm font-bold text-on-surface">
          {idDangChon ? `Sửa tài khoản #${idDangChon}` : 'Tạo tài khoản mới'}
        </h3>
        <button
          type="button"
          onClick={khiDong}
          title="Đóng"
          className="p-1 rounded-md text-outline hover:text-on-surface hover:bg-surface-container transition-colors cursor-pointer"
        >
          <X className="w-4 h-4" />
        </button>
      </div>

      <div className="p-4 space-y-3">
        <BieuNguLoiBieuMau thongBao={loiBieuMau} />

        <div className="rounded-lg border border-border-hairline bg-surface-low/40 p-3 space-y-2.5">
          <div className="flex items-center gap-1.5 text-xs font-semibold text-on-surface">
            <User className="w-3.5 h-3.5 text-primary" />
            <span>Thông tin cá nhân</span>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Tên đăng nhập *</label>
            <input
              type="text"
              disabled={Boolean(idDangChon)}
              value={tenDangNhap}
              onChange={(suKien) => khiThayDoiTenDangNhap(suKien.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
            />
          </div>

          {!idDangChon && (
            <div>
              <label className="block text-[11px] font-semibold mb-1">
                Mật khẩu khởi tạo (≥ 6 ký tự) *
              </label>
              <div className="relative">
                <input
                  type={hienMatKhau ? 'text' : 'password'}
                  value={matKhau}
                  onChange={(suKien) => khiThayDoiMatKhau(suKien.target.value)}
                  className="w-full h-9 pl-2.5 pr-9 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
                />
                <button
                  type="button"
                  onClick={khiDaoHienMatKhau}
                  title={hienMatKhau ? 'Ẩn mật khẩu' : 'Xem mật khẩu'}
                  className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface cursor-pointer"
                >
                  {hienMatKhau ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                </button>
              </div>
            </div>
          )}

          <div>
            <label className="block text-[11px] font-semibold mb-1">Họ tên *</label>
            <input
              type="text"
              value={hoTen}
              onChange={(suKien) => khiThayDoiHoTen(suKien.target.value)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Vai trò *</label>
            <select
              value={vaiTro}
              disabled={vaiTro === 'QuanTriVien'}
              onChange={(suKien) => khiThayDoiVaiTro(suKien.target.value as VaiTroNguoiDung)}
              className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
            >
              {vaiTro === 'QuanTriVien' && <option value="QuanTriVien">Admin</option>}
              <option value="DuocSi">Dược sĩ bán hàng</option>
              <option value="ThuKho">Thủ kho GPP</option>
            </select>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-[11px] font-semibold mb-1">Số điện thoại</label>
              <input
                type="text"
                value={soDienThoai}
                onChange={(suKien) => khiThayDoiSoDienThoai(suKien.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>
            <div>
              <label className="block text-[11px] font-semibold mb-1">Email</label>
              <input
                type="email"
                value={email}
                onChange={(suKien) => khiThayDoiEmail(suKien.target.value)}
                className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
            </div>
          </div>
        </div>

        <div className="rounded-lg border border-border-hairline bg-surface-low/40 p-3 space-y-2.5">
          <div className="flex items-center gap-1.5 text-xs font-semibold text-on-surface">
            <Award className="w-3.5 h-3.5 text-primary" />
            <span>Bằng cấp / Chứng chỉ chuyên môn</span>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Tên bằng cấp / Chứng chỉ</label>
            <input
              type="text"
              list="degree-suggestions"
              value={bangCap}
              onChange={(suKien) => khiThayDoiBangCap(suKien.target.value)}
              placeholder="VD: Dược sĩ Đại học, Chứng chỉ hành nghề Dược..."
              className="w-full h-9 px-2.5 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
            />
            <datalist id="degree-suggestions">
              <option value="Dược sĩ Đại học" />
              <option value="Dược sĩ Cao đẳng" />
              <option value="Dược sĩ Trung cấp" />
              <option value="Thạc sĩ Dược" />
              <option value="Chứng chỉ hành nghề Dược" />
              <option value="Cử nhân Kinh tế / Kế toán" />
            </datalist>
          </div>

          <div>
            <label className="block text-[11px] font-semibold mb-1">Ảnh bằng cấp / Chứng chỉ</label>
            <input
              ref={thamChieuOChonTepBangCap}
              type="file"
              accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
              onChange={khiChonTepBangCap}
              className="hidden"
            />
            {duongDanAnhBangCap ? (
              <div className="flex items-center gap-3 p-2 rounded-md border border-border-hairline bg-surface-lowest">
                <button
                  type="button"
                  onClick={() =>
                    khiXemTruocAnhBangCap({
                      url: duongDanAnhBangCap,
                      tieuDe: bangCap || 'Ảnh bằng cấp / chứng chỉ',
                    })
                  }
                  className="w-14 h-14 rounded border border-border-hairline overflow-hidden shrink-0 hover:border-primary cursor-pointer bg-surface-low"
                  title="Nhấn để phóng to"
                >
                  <img
                    src={duongDanAnhBangCap}
                    alt="Ảnh bằng cấp"
                    className="w-full h-full object-cover"
                  />
                </button>
                <div className="flex-1 min-w-0 space-y-1.5">
                  <div className="text-[11px] text-on-surface-variant truncate">
                    Đã đính kèm ảnh chứng chỉ
                  </div>
                  <div className="flex flex-wrap items-center gap-1.5">
                    <button
                      type="button"
                      disabled={dangTaiAnhBangCap}
                      onClick={() => thamChieuOChonTepBangCap.current?.click()}
                      className="inline-flex items-center gap-1 h-7 px-2 rounded border border-input-border bg-surface-low hover:border-primary text-[11px] font-semibold cursor-pointer"
                    >
                      <Upload className="w-3 h-3 text-primary" />
                      <span>{dangTaiAnhBangCap ? 'Đang tải...' : 'Đổi ảnh'}</span>
                    </button>
                    <button
                      type="button"
                      onClick={khiXoaAnhBangCap}
                      className="inline-flex items-center gap-1 h-7 px-2 rounded text-[11px] font-medium text-error hover:bg-rose-50 cursor-pointer"
                    >
                      <Trash2 className="w-3 h-3" />
                      <span>Xóa</span>
                    </button>
                  </div>
                </div>
              </div>
            ) : (
              <button
                type="button"
                disabled={dangTaiAnhBangCap}
                onClick={() => thamChieuOChonTepBangCap.current?.click()}
                className="w-full h-16 rounded-md border border-dashed border-input-border bg-surface-lowest hover:border-primary hover:bg-surface-low/60 flex flex-col items-center justify-center gap-1 text-xs text-on-surface-variant cursor-pointer transition-colors"
              >
                <div className="inline-flex items-center gap-1.5 font-semibold text-primary">
                  <ImageIcon className="w-3.5 h-3.5" />
                  <span>
                    {dangTaiAnhBangCap ? 'Đang tải ảnh lên...' : 'Tải ảnh bằng cấp / chứng chỉ lên'}
                  </span>
                </div>
                <span className="text-[10px] text-outline">
                  PNG, JPG, JPEG hoặc WEBP (tối đa 5 MB)
                </span>
              </button>
            )}
          </div>
        </div>

        <button
          type="button"
          disabled={dangLuu}
          onClick={khiLuu}
          className="btn-primary-gradient btn-shine w-full h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
        >
          {dangLuu ? 'Đang lưu...' : idDangChon ? 'Cập nhật tài khoản' : 'Tạo tài khoản'}
        </button>
      </div>
    </div>
  );
}
