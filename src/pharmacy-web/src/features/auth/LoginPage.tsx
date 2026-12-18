import React, { useState } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { Activity, Eye, EyeOff, Lock, ShieldCheck, Sparkles, User as UserIcon } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { ApiError } from '../../lib/apiClient';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { ForgotPasswordModal } from './ForgotPasswordModal';
import { usePharmacyProfile } from '../system/usePharmacyProfile';

export function LoginPage() {
  const { user, login } = useAuth();
  const { profile: pharmacyProfile } = usePharmacyProfile();
  const navigate = useNavigate();

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [forgotOpen, setForgotOpen] = useState(false);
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
      className="min-h-screen flex items-center justify-center p-4 relative overflow-hidden"
      style={{
        background:
          'radial-gradient(circle at 12% 18%, rgba(0, 104, 95, 0.12) 0%, transparent 45%), radial-gradient(circle at 88% 82%, rgba(109, 245, 225, 0.22) 0%, transparent 45%), #f8f9ff',
      }}
    >
      <div className="w-full max-w-[940px] bg-surface-lowest rounded-3xl border border-border-hairline/90 shadow-clinical-lg overflow-hidden grid grid-cols-1 md:grid-cols-12 animate-fade-slide-in">
        {/* Left Hero Brand Panel */}
        <div
          className="md:col-span-5 p-7 text-white flex flex-col justify-between relative overflow-hidden"
          style={{ background: 'linear-gradient(180deg, #00685F 0%, #004740 100%)' }}
        >
          <div className="absolute -right-14 -top-12 w-48 h-48 rounded-full bg-secondary-fixed/10 pointer-events-none" />
          <div className="absolute -left-16 -bottom-16 w-52 h-52 rounded-full bg-secondary-fixed/10 pointer-events-none" />

          <div className="relative">
            <div className="flex items-center gap-3">
              {pharmacyProfile.pharmacyLogoUrl ? (
                <img
                  src={pharmacyProfile.pharmacyLogoUrl}
                  alt={pharmacyProfile.pharmacyName}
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
                  {pharmacyProfile.pharmacyName}
                </h1>
                <p className="text-[10px] font-bold tracking-widest uppercase text-teal-200 truncate">
                  {pharmacyProfile.gppCertificateNumber
                    ? `CHUẨN GPP: ${pharmacyProfile.gppCertificateNumber}`
                    : 'HỆ THỐNG NHÀ THUỐC GPP'}
                </p>
              </div>
            </div>

            <div className="mt-6 space-y-3">
              <FeatureBadge
                icon={<ShieldCheck className="w-4 h-4 text-secondary-fixed" />}
                title="Kho thuốc chuẩn GPP"
                subtitle="Quản lý lô nhập, xuất hủy FEFO"
              />
              <FeatureBadge
                icon={<Sparkles className="w-4 h-4 text-secondary-fixed" />}
                title="Bán hàng thông minh"
                subtitle="Tư vấn lâm sàng, cảnh báo dị ứng"
              />
              <FeatureBadge
                icon={<Activity className="w-4 h-4 text-secondary-fixed" />}
                title="Báo cáo thời gian thực"
                subtitle="Cảnh báo tồn kho, cận date tức thì"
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

        {/* Right Login Form Panel */}
        <div className="md:col-span-7 p-8 sm:p-10 flex flex-col justify-center bg-surface-lowest">
          <div className="mb-6">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full bg-surface-low text-primary text-[11px] font-bold uppercase tracking-wider">
              Đăng nhập hệ thống
            </span>
            <h2 className="font-headline text-2xl font-bold text-on-surface mt-2">
              Chào mừng trở lại
            </h2>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4">
            <FormErrorBanner message={error} />

            <div>
              <label className="block text-xs font-semibold text-on-surface-variant mb-1.5">
                Tên đăng nhập
              </label>
              <div className="relative">
                <UserIcon className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  type="text"
                  autoFocus
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="Ví dụ: admin, kho01, banhang01..."
                  className="w-full h-10 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-sm text-on-surface outline-none focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
              </div>
            </div>

            <div>
              <div className="flex items-center justify-between mb-1.5">
                <label className="block text-xs font-semibold text-on-surface-variant">
                  Mật khẩu
                </label>
                <button
                  type="button"
                  onClick={() => setForgotOpen(true)}
                  className="text-xs font-semibold text-primary hover:underline cursor-pointer"
                >
                  Quên mật khẩu?
                </button>
              </div>
              <div className="relative">
                <Lock className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  type={showPassword ? 'text' : 'password'}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Nhập mật khẩu..."
                  className="w-full h-10 pl-9 pr-10 rounded-md border border-input-border bg-surface-lowest text-sm text-on-surface outline-none focus:border-primary focus:ring-2 focus:ring-primary/20"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((s) => !s)}
                  className="absolute right-2.5 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface p-1 cursor-pointer"
                  tabIndex={-1}
                >
                  {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full h-11 rounded-xl btn-primary-gradient text-white font-semibold text-sm cursor-pointer disabled:opacity-60 mt-2"
            >
              {submitting ? 'Đang xác thực PBKDF2...' : 'Đăng nhập vào hệ thống'}
            </button>
          </form>
        </div>
      </div>

      <ForgotPasswordModal
        open={forgotOpen}
        initialUsername={username}
        onClose={() => setForgotOpen(false)}
      />
    </div>
  );
}

function FeatureBadge({ icon, title, subtitle }: { icon: React.ReactNode; title: string; subtitle: string }) {
  return (
    <div className="group flex items-center gap-3 p-2.5 rounded-xl bg-white/10 border border-white/10 transition-all duration-300 hover:translate-x-1.5 hover:bg-white/15 hover:border-white/25 hover:shadow-md cursor-default">
      <div className="w-8 h-8 rounded-lg bg-secondary-fixed/20 flex items-center justify-center shrink-0 transition-all duration-300 group-hover:scale-110 group-hover:bg-secondary-fixed/30">
        {icon}
      </div>
      <div className="min-w-0">
        <div className="text-xs font-bold text-white truncate transition-colors duration-300 group-hover:text-teal-50">{title}</div>
        <div className="text-[11px] text-teal-100/80 truncate">{subtitle}</div>
      </div>
    </div>
  );
}
