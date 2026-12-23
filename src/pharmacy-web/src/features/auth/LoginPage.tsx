import React, { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import {
  ArrowRight,
  Boxes,
  Eye,
  EyeOff,
  Loader2,
  Lock,
  QrCode,
  ShieldCheck,
  User as UserIcon,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { usePharmacyProfile } from '../system/usePharmacyProfile';

export function LoginPage() {
  const { user, login } = useAuth();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const navigate = useNavigate();

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  if (user) {
    return <Navigate to="/" replace />;
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!username.trim()) {
      setError('Vui lòng nhập tên đăng nhập.');
      return;
    }
    if (!password) {
      setError('Vui lòng nhập mật khẩu.');
      return;
    }

    setSubmitting(true);
    try {
      await login(username.trim(), password);
      navigate('/', { replace: true });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Không thể kết nối tới máy chủ xác thực.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div
      className="min-h-screen flex items-center justify-center p-4 sm:p-6 relative overflow-hidden"
      style={{
        background:
          'radial-gradient(circle at 12% 18%, rgba(0, 104, 95, 0.14) 0%, transparent 46%), radial-gradient(circle at 88% 82%, rgba(16, 185, 129, 0.16) 0%, transparent 46%), #f4f8fb',
      }}
    >
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 intro-dot-grid opacity-45 [mask-image:radial-gradient(ellipse_at_center,black_30%,transparent_80%)]"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-28 -left-24 w-80 h-80 rounded-full bg-teal-400/15 blur-3xl animate-float-slow"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-28 -right-24 w-96 h-96 rounded-full bg-emerald-400/15 blur-3xl animate-float-reverse"
      />

      <div className="relative z-10 w-full max-w-[980px] bg-surface-lowest rounded-3xl border border-border-hairline/90 shadow-clinical-lg overflow-hidden grid grid-cols-1 lg:grid-cols-12 animate-fade-slide-in">
        {/* Left Hero Brand Panel */}
        <div
          className="lg:col-span-5 p-7 sm:p-8 text-white flex flex-col justify-between relative overflow-hidden"
          style={{ background: 'linear-gradient(155deg, #00685F 0%, #00524B 52%, #003E38 100%)' }}
        >
          <div aria-hidden="true" className="absolute -right-16 -top-14 w-52 h-52 rounded-full bg-secondary-fixed/15 blur-xl pointer-events-none" />
          <div aria-hidden="true" className="absolute -left-20 -bottom-20 w-60 h-60 rounded-full bg-emerald-300/10 blur-2xl pointer-events-none" />

          <div className="relative">
            <div className="flex items-center gap-3.5">
              {pharmacyProfile.pharmacyLogoUrl ? (
                <img
                  src={pharmacyProfile.pharmacyLogoUrl}
                  alt={pharmacyProfile.pharmacyName}
                  className="w-12 h-12 rounded-2xl bg-white object-contain p-1.5 border border-white/25 shadow-sm shrink-0"
                />
              ) : (
                <div className="w-12 h-12 rounded-2xl bg-white/15 backdrop-blur-md flex items-center justify-center border border-white/25 shadow-sm shrink-0">
                  <svg className="w-6 h-6 text-secondary-fixed" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.3">
                    <path d="M12 4v16M4 12h16" strokeLinecap="round" />
                    <rect x="3" y="3" width="18" height="18" rx="5" strokeOpacity="0.45" />
                  </svg>
                </div>
              )}
              <div className="min-w-0">
                <h1 className="font-headline text-xl font-extrabold tracking-tight text-white truncate">
                  {pharmacyProfile.pharmacyName}
                </h1>
                <p className="text-[10px] font-bold tracking-widest uppercase text-teal-200 truncate mt-0.5">
                  {pharmacyProfile.gppCertificateNumber
                    ? `CHUẨN GPP: ${pharmacyProfile.gppCertificateNumber}`
                    : 'HỆ THỐNG QUẢN LÝ NHÀ THUỐC GPP'}
                </p>
              </div>
            </div>

            <p className="text-xs text-teal-50/85 leading-relaxed mt-5">
              Nền tảng quản trị kho dược phẩm, bán lẻ POS và kiểm soát chất lượng đạt chuẩn Thực hành tốt Nhà thuốc (GPP).
            </p>

            <div className="mt-6 space-y-3">
              <FeatureBadge
                icon={<Boxes className="w-4 h-4 text-secondary-fixed" />}
                title="Quản lý Lô FEFO"
                subtitle="Ưu tiên xuất hạn gần nhất, kiểm soát cận date & tồn tối thiểu"
              />
              <FeatureBadge
                icon={<QrCode className="w-4 h-4 text-secondary-fixed" />}
                title="Bán thuốc POS & VietQR"
                subtitle="Lập hóa đơn đa ĐVT, chiết khấu khuyến mãi & thanh toán VietQR"
              />
              <FeatureBadge
                icon={<ShieldCheck className="w-4 h-4 text-secondary-fixed" />}
                title="Kiểm soát RBAC 3 vai trò"
                subtitle="Phân quyền Admin • Thủ kho • Dược sĩ & kiểm soát kép BR04"
              />
            </div>
          </div>

          <div className="relative mt-7 px-3.5 py-2.5 rounded-xl bg-white/10 backdrop-blur-sm border border-white/15 flex items-center justify-between gap-2 text-[11px] font-semibold">
            <span className="inline-flex items-center gap-2 text-teal-50">
              <span className="w-2 h-2 rounded-full bg-emerald-300 animate-pulse shrink-0" />
              GPP Verified
            </span>
            <span className="font-mono-data text-teal-100/90">JWT + PBKDF2 • v3.2.0</span>
          </div>
        </div>

        {/* Right Login Form Panel */}
        <div className="lg:col-span-7 p-7 sm:p-10 lg:p-11 flex flex-col justify-center bg-surface-lowest">
          <div className="mb-6">
            <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-teal-50 border border-teal-200/80 text-primary text-[11px] font-bold uppercase tracking-wider">
              <ShieldCheck className="w-3.5 h-3.5" />
              Cổng đăng nhập bảo mật
            </span>
            <h2 className="font-headline text-2xl sm:text-3xl font-extrabold text-on-surface mt-3 tracking-tight">
              Chào mừng trở lại
            </h2>
            <p className="text-xs sm:text-sm text-outline mt-1">
              Đăng nhập để truy cập phân hệ Kho, Bán hàng POS và Báo cáo GPP.
            </p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4">
            <FormErrorBanner message={error} />

            <div>
              <label htmlFor="login-username" className="block text-xs font-semibold text-on-surface-variant mb-1.5">
                Tên đăng nhập
              </label>
              <div className="relative">
                <UserIcon className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  id="login-username"
                  type="text"
                  autoFocus
                  autoComplete="username"
                  disabled={submitting}
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="Nhập tên đăng nhập..."
                  className="w-full h-11 pl-10 pr-3.5 rounded-xl border border-input-border bg-surface-low/40 text-sm text-on-surface outline-none transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-3 focus:ring-primary/15 disabled:opacity-60"
                />
              </div>
            </div>

            <div>
              <label htmlFor="login-password" className="block text-xs font-semibold text-on-surface-variant mb-1.5">
                Mật khẩu
              </label>
              <div className="relative">
                <Lock className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2 pointer-events-none" />
                <input
                  id="login-password"
                  type={showPassword ? 'text' : 'password'}
                  autoComplete="current-password"
                  disabled={submitting}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Nhập mật khẩu..."
                  className="w-full h-11 pl-10 pr-11 rounded-xl border border-input-border bg-surface-low/40 text-sm text-on-surface outline-none transition-all duration-150 hover:border-primary/50 focus:bg-surface-lowest focus:border-primary focus:ring-3 focus:ring-primary/15 disabled:opacity-60"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((s) => !s)}
                  aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-primary p-1.5 rounded-lg hover:bg-surface-low transition-colors cursor-pointer"
                  tabIndex={-1}
                >
                  {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full h-11 rounded-xl btn-primary-gradient btn-shine text-white font-semibold text-sm inline-flex items-center justify-center gap-2 cursor-pointer shadow-sm active:scale-[0.985] transition-all disabled:opacity-65 disabled:cursor-not-allowed mt-2"
            >
              {submitting ? (
                <>
                  <Loader2 className="w-4 h-4 animate-spin" />
                  <span>Đang xác thực PBKDF2...</span>
                </>
              ) : (
                <>
                  <span>Đăng nhập vào hệ thống</span>
                  <ArrowRight className="w-4 h-4" />
                </>
              )}
            </button>
          </form>

          <div className="mt-7 pt-5 border-t border-surface-container flex flex-wrap items-center justify-between gap-2 text-[11px]">
            <span className="text-outline font-medium">Phân quyền truy cập theo vai trò (RBAC):</span>
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="px-2 py-0.5 rounded-md bg-teal-50 border border-teal-200/70 text-primary font-semibold">
                Admin
              </span>
              <span className="px-2 py-0.5 rounded-md bg-amber-50 border border-amber-200/80 text-amber-800 font-semibold">
                Thủ kho
              </span>
              <span className="px-2 py-0.5 rounded-md bg-sky-50 border border-sky-200/80 text-sky-800 font-semibold">
                Dược sĩ bán hàng
              </span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

function FeatureBadge({ icon, title, subtitle }: { icon: React.ReactNode; title: string; subtitle: string }) {
  return (
    <div className="group flex items-start gap-3 p-3 rounded-xl bg-white/10 border border-white/12 transition-all duration-200 hover:translate-x-1 hover:bg-white/15 hover:border-white/25 cursor-default">
      <div className="w-9 h-9 rounded-lg bg-secondary-fixed/20 flex items-center justify-center shrink-0 transition-transform duration-200 group-hover:scale-105">
        {icon}
      </div>
      <div className="min-w-0">
        <div className="text-xs font-bold text-white leading-snug">{title}</div>
        <div className="text-[11px] text-teal-100/85 leading-relaxed mt-0.5">{subtitle}</div>
      </div>
    </div>
  );
}
