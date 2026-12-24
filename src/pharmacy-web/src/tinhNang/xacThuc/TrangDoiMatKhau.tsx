import React, { useState, type CSSProperties } from 'react';
import { Eye, EyeOff, KeyRound } from 'lucide-react';
import { toast } from 'sonner';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';
import { LoiApi } from '../../thuVien/khachHangApi';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';

export function TrangDoiMatKhau() {
  const { doiMatKhauCaNhan } = useXacThuc();

  const [matKhauHienTai, setMatKhauHienTai] = useState('');
  const [matKhauMoi, setMatKhauMoi] = useState('');
  const [xacNhanMatKhau, setXacNhanMatKhau] = useState('');
  const [hienMatKhauHienTai, setHienMatKhauHienTai] = useState(false);
  const [hienMatKhauMoi, setHienMatKhauMoi] = useState(false);
  const [hienXacNhan, setHienXacNhan] = useState(false);
  const [dangLuu, setDangLuu] = useState(false);
  const [thongBaoLoi, setThongBaoLoi] = useState<string | null>(null);

  const xuLyGui = async (suKien: React.FormEvent) => {
    suKien.preventDefault();
    setThongBaoLoi(null);

    if (!matKhauHienTai) {
      setThongBaoLoi('Vui lòng nhập mật khẩu hiện tại.');
      return;
    }
    if (matKhauMoi.length < 6) {
      setThongBaoLoi('Mật khẩu mới phải có ít nhất 6 ký tự.');
      return;
    }
    if (matKhauMoi !== xacNhanMatKhau) {
      setThongBaoLoi('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    setDangLuu(true);
    try {
      await doiMatKhauCaNhan(matKhauHienTai, matKhauMoi);
      toast.success('Đổi mật khẩu thành công.');
      setMatKhauHienTai('');
      setMatKhauMoi('');
      setXacNhanMatKhau('');
    } catch (loi) {
      setThongBaoLoi(loi instanceof LoiApi ? loi.message : 'Không thể đổi mật khẩu.');
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <div className="max-w-xl mx-auto space-y-4 pt-2">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Đổi mật khẩu
          </h2>
        </div>
      </div>

      <form
        onSubmit={xuLyGui}
        style={{ '--stagger-delay': '60ms' } as CSSProperties}
        className="w-full bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden animate-intro-reveal"
      >
        <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2.5">
            <div className="w-7 h-7 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
              <KeyRound className="w-3.5 h-3.5" />
            </div>
            <div>
              <h3 className="font-headline text-sm font-bold text-on-surface">
                Cập nhật mật khẩu tài khoản
              </h3>
              <p className="text-[11px] text-on-surface-variant">
                Sử dụng mật khẩu tối thiểu 6 ký tự để bảo vệ tài khoản của bạn
              </p>
            </div>
          </div>
        </div>

        <div className="p-4 sm:p-5 space-y-4">
          <BieuNguLoiBieuMau thongBao={thongBaoLoi} />

          <div>
            <label className="block text-[11px] font-semibold uppercase tracking-wide text-outline mb-1.5">
              Mật khẩu hiện tại
            </label>
            <div className="relative">
              <input
                type={hienMatKhauHienTai ? 'text' : 'password'}
                value={matKhauHienTai}
                onChange={(suKien) => setMatKhauHienTai(suKien.target.value)}
                placeholder="Nhập mật khẩu hiện tại..."
                className="w-full h-9 pl-3 pr-10 rounded-md border border-input-border bg-surface-lowest text-xs text-on-surface transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
              <button
                type="button"
                onClick={() => setHienMatKhauHienTai((trangThai) => !trangThai)}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface p-1 cursor-pointer transition-colors"
                tabIndex={-1}
              >
                {hienMatKhauHienTai ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
              </button>
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold uppercase tracking-wide text-outline mb-1.5">
              Mật khẩu mới (≥ 6 ký tự)
            </label>
            <div className="relative">
              <input
                type={hienMatKhauMoi ? 'text' : 'password'}
                value={matKhauMoi}
                onChange={(suKien) => setMatKhauMoi(suKien.target.value)}
                placeholder="Nhập mật khẩu mới..."
                className="w-full h-9 pl-3 pr-10 rounded-md border border-input-border bg-surface-lowest text-xs text-on-surface transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
              <button
                type="button"
                onClick={() => setHienMatKhauMoi((trangThai) => !trangThai)}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface p-1 cursor-pointer transition-colors"
                tabIndex={-1}
              >
                {hienMatKhauMoi ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
              </button>
            </div>
          </div>

          <div>
            <label className="block text-[11px] font-semibold uppercase tracking-wide text-outline mb-1.5">
              Nhập lại mật khẩu mới
            </label>
            <div className="relative">
              <input
                type={hienXacNhan ? 'text' : 'password'}
                value={xacNhanMatKhau}
                onChange={(suKien) => setXacNhanMatKhau(suKien.target.value)}
                placeholder="Xác nhận mật khẩu mới..."
                className="w-full h-9 pl-3 pr-10 rounded-md border border-input-border bg-surface-lowest text-xs text-on-surface transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
              />
              <button
                type="button"
                onClick={() => setHienXacNhan((trangThai) => !trangThai)}
                className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface p-1 cursor-pointer transition-colors"
                tabIndex={-1}
              >
                {hienXacNhan ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
              </button>
            </div>
          </div>
        </div>

        <div className="px-4 py-3 border-t border-border-hairline bg-surface-low/60 flex justify-end">
          <button
            type="submit"
            disabled={dangLuu}
            className="btn-primary-gradient btn-shine h-9 px-4 rounded-lg text-white text-xs font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all duration-200"
          >
            {dangLuu ? 'Đang lưu...' : 'Cập nhật mật khẩu'}
          </button>
        </div>
      </form>
    </div>
  );
}
