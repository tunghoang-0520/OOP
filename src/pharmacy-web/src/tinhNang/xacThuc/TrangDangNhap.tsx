import React, { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { Activity, Eye, EyeOff, Lock, ShieldCheck, Sparkles, User as UserIcon } from 'lucide-react';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { LoiApi } from '../../thuVien/khachHangApi';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { useHoSoNhaThuoc } from '../heThong/useHoSoNhaThuoc';

export function TrangDangNhap() {
  const { nguoiDung, dangNhap } = useXacThuc();
  const { hoSo: hoSoNhaThuoc } = useHoSoNhaThuoc();
  const dieuHuong = useNavigate();

  const [tenDangNhap, setTenDangNhap] = useState('');
  const [matKhau, setMatKhau] = useState('');
  const [hienMatKhau, setHienMatKhau] = useState(false);
  const [thongBaoLoi, setThongBaoLoi] = useState<string | null>(null);
  const [dangGui, setDangGui] = useState(false);

  if (nguoiDung) {
    return <Navigate to="/" replace />;
  }

  const xuLyGui = async (suKien: React.FormEvent) => {
    suKien.preventDefault();
    setThongBaoLoi(null);

    if (!tenDangNhap.trim()) {
      setThongBaoLoi('Vui lòng nhập tên đăng nhập.');
      return;
    }
    if (!matKhau) {
      setThongBaoLoi('Vui lòng nhập mật khẩu.');
      return;
    }

    setDangGui(true);
    try {
      await dangNhap(tenDangNhap.trim(), matKhau);
      dieuHuong('/', { replace: true });
    } catch (loi) {
      setThongBaoLoi(
        loi instanceof LoiApi ? loi.message : 'Không thể kết nối tới máy chủ xác thực.'
      );
    } finally {
      setDangGui(false);
    }
  };

  return (
    <div
      className="min-h-screen flex items-center justify-center p-4 relative overflow-hidden"
      style={{
        background:
          'radial-gradient(circle at 12% 18%, rgba(0, 104, 95, 0.12) 0%, transparent 45%), radial-gradient(circle at 88% 82%, rgba(109, 245, 225, 0.22) 0%, transparent 45%), #f8f9ff',
      }}
    >
      <div className="w-full max-w-[940px] bg-surface-lowest rounded-3xl border border-border-hairline/90 shadow-clinical-lg overflow-hidden grid grid-cols-1 md:grid-cols-12 animate-fade-slide-in">
        {/* Khung thương hiệu bên trái */}
        <div
          className="md:col-span-5 p-7 text-white flex flex-col justify-between relative overflow-hidden"
          style={{ background: 'linear-gradient(180deg, #00685F 0%, #004740 100%)' }}
        >
          <div className="absolute -right-14 -top-12 w-48 h-48 rounded-full bg-secondary-fixed/10 pointer-events-none" />
          <div className="absolute -left-16 -bottom-16 w-52 h-52 rounded-full bg-secondary-fixed/10 pointer-events-none" />

          <div className="relative">
            <div className="flex items-center gap-3">
              {hoSoNhaThuoc.duongDanLogoNhaThuoc ? (
                <img
                  src={hoSoNhaThuoc.duongDanLogoNhaThuoc}
                  alt={hoSoNhaThuoc.tenNhaThuoc}
                  className="w-11 h-11 rounded-xl bg-white object-contain p-1 border border-white/20 shrink-0"
                />
              ) : (
                <div className="w-11 h-11 rounded-xl bg-white/15 backdrop-blur flex items-center justify-center border border-white/20 shrink-0">
                  <svg className="w-6 h-6 text-secondary-fixed" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2">
                    <path d="M12 3v18M3 12h18" strokeLinecap="round" />
                    <rect x="4" y="4" width="16" height="16" rx="4" strokeOpacity="0.45" />
                  </svg>
                </div>
              )}
              <div className="min-w-0">
                <h1 className="font-headline text-xl font-bold tracking-tight text-white truncate">
                  {hoSoNhaThuoc.tenNhaThuoc}
                </h1>
                <p className="text-[10px] font-bold tracking-widest uppercase text-teal-200 truncate">
                  {hoSoNhaThuoc.soChungNhanGpp
                    ? `CHUẨN GPP: ${hoSoNhaThuoc.soChungNhanGpp}`
                    : 'HỆ THỐNG NHÀ THUỐC GPP'}
                </p>
              </div>
            </div>

            <div className="mt-6 space-y-3">
              <NhanTinhNang
                bieuTuong={<ShieldCheck className="w-4 h-4 text-secondary-fixed" />}
                tieuDe="Kho thuốc chuẩn GPP"
                phuDe="Quản lý lô nhập, xuất hủy FEFO"
              />
              <NhanTinhNang
                bieuTuong={<Sparkles className="w-4 h-4 text-secondary-fixed" />}
                tieuDe="Bán hàng thông minh"
                phuDe="Tư vấn lâm sàng, cảnh báo dị ứng"
              />
              <NhanTinhNang
                bieuTuong={<Activity className="w-4 h-4 text-secondary-fixed" />}
                tieuDe="Báo cáo thời gian thực"
                phuDe="Cảnh báo tồn kho, cận date tức thì"
              />
            </div>
          </div>

          <div className="relative mt-6 px-3.5 py-2 rounded-lg bg-white/10 border border-white/15 flex items-center gap-2 text-xs font-semibold transition-all duration-300 hover:bg-white/15">
            <span className="w-2 h-2 rounded-full bg-emerald-300 animate-pulse shrink-0" />
            <ShieldCheck className="w-4 h-4 text-secondary-fixed" />
            <span>GPP Verified</span>
            <span className="text-teal-200/70">•</span>
            <span className="font-mono-data text-teal-100">v3.2.0</span>
          </div>
        </div>

        {/* Biểu mẫu đăng nhập bên phải */}
        <div className="md:col-span-7 p-8 sm:p-10 flex flex-col justify-center bg-surface-lowest">
          <div className="mb-6">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full bg-surface-low text-primary text-[11px] font-bold uppercase tracking-wider">
              Đăng nhập hệ thống
            </span>
            <h2 className="font-headline text-2xl font-bold text-on-surface mt-2">
              Chào mừng trở lại
            </h2>
          </div>

          <form onSubmit={xuLyGui} className="space-y-4">
            <BieuNguLoiBieuMau thongBao={thongBaoLoi} />

            <div>
              <label className="block text-xs font-semibold text-on-surface-variant mb-1.5">
                Tên đăng nhập
              </label>
              <div className="relative">
                <UserIcon className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  type="text"
                  autoFocus
                  value={tenDangNhap}
                  onChange={(suKien) => setTenDangNhap(suKien.target.value)}
                  placeholder="Nhập tên đăng nhập..."
                  className="w-full h-10 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-sm text-on-surface outline-none focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-on-surface-variant mb-1.5">
                Mật khẩu
              </label>
              <div className="relative">
                <Lock className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  type={hienMatKhau ? 'text' : 'password'}
                  value={matKhau}
                  onChange={(suKien) => setMatKhau(suKien.target.value)}
                  placeholder="Nhập mật khẩu..."
                  className="w-full h-10 pl-9 pr-10 rounded-md border border-input-border bg-surface-lowest text-sm text-on-surface outline-none focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
                <button
                  type="button"
                  onClick={() => setHienMatKhau((trangThai) => !trangThai)}
                  className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface p-1 cursor-pointer"
                  tabIndex={-1}
                >
                  {hienMatKhau ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={dangGui}
              className="w-full h-11 rounded-xl btn-primary-gradient text-white font-semibold text-sm cursor-pointer disabled:opacity-60 mt-2"
            >
              {dangGui ? 'Đang xác thực PBKDF2...' : 'Đăng nhập vào hệ thống'}
            </button>
          </form>
        </div>
      </div>
    </div>
  );
}

function NhanTinhNang({
  bieuTuong,
  tieuDe,
  phuDe,
}: {
  bieuTuong: React.ReactNode;
  tieuDe: string;
  phuDe: string;
}) {
  return (
    <div className="group flex items-center gap-3 p-2.5 rounded-xl bg-white/10 border border-white/10 transition-all duration-300 hover:translate-x-1.5 hover:bg-white/15 hover:border-white/25 hover:shadow-md cursor-default">
      <div className="w-8 h-8 rounded-lg bg-secondary-fixed/20 flex items-center justify-center shrink-0 transition-all duration-300 group-hover:scale-110 group-hover:bg-secondary-fixed/30">
        {bieuTuong}
      </div>
      <div className="min-w-0">
        <div className="text-xs font-bold text-white truncate transition-colors duration-300 group-hover:text-teal-50">
          {tieuDe}
        </div>
        <div className="text-[11px] text-teal-100/80 truncate">{phuDe}</div>
      </div>
    </div>
  );
}
