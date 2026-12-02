import React, { useEffect, useState } from 'react';
import { Clock, KeyRound, Mail, Phone, RefreshCw, ShieldCheck, User as UserIcon } from 'lucide-react';
import { toast } from 'sonner';
import { apiPost, ApiError } from '../../lib/apiClient';
import { cn } from '../../lib/cn';
import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';

type OtpChannel = 'Email' | 'Sms';

interface OtpRequestResponse {
  maskedDestination: string;
  expiresInSeconds: number;
  isDemoFallback: boolean;
  demoOtpCode: string | null;
}

interface ForgotPasswordModalProps {
  open: boolean;
  initialUsername?: string;
  onClose: () => void;
}

export function ForgotPasswordModal({ open, initialUsername = '', onClose }: ForgotPasswordModalProps) {
  const [step, setStep] = useState<'request' | 'reset'>('request');
  const [username, setUsername] = useState(initialUsername);
  const [channel, setChannel] = useState<OtpChannel>('Email');
  const [maskedDestination, setMaskedDestination] = useState('');
  const [demoOtpCode, setDemoOtpCode] = useState<string | null>(null);
  const [expiresLeft, setExpiresLeft] = useState(0);
  const [resendLeft, setResendLeft] = useState(0);

  const [otpCode, setOtpCode] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setStep('request');
    setUsername(initialUsername);
    setChannel('Email');
    setMaskedDestination('');
    setDemoOtpCode(null);
    setExpiresLeft(0);
    setResendLeft(0);
    setOtpCode('');
    setNewPassword('');
    setConfirmPassword('');
    setError(null);
  }, [open, initialUsername]);

  useEffect(() => {
    if (!open || step !== 'reset') return;
    const timer = window.setInterval(() => {
      setExpiresLeft((prev) => (prev > 0 ? prev - 1 : 0));
      setResendLeft((prev) => (prev > 0 ? prev - 1 : 0));
    }, 1000);
    return () => window.clearInterval(timer);
  }, [open, step]);

  const requestOtp = async () => {
    setError(null);
    if (!username.trim()) {
      setError('Vui lòng nhập tên đăng nhập.');
      return;
    }

    setLoading(true);
    try {
      const res = await apiPost<OtpRequestResponse>('/api/auth/forgot-password/request-otp', {
        username: username.trim(),
        channel,
      });
      setMaskedDestination(res.maskedDestination);
      setDemoOtpCode(res.isDemoFallback ? res.demoOtpCode : null);
      setExpiresLeft(res.expiresInSeconds);
      setResendLeft(60);
      setStep('reset');
      toast.success(`Đã gửi mã OTP tới ${res.maskedDestination}.`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Không thể gửi mã OTP.');
    } finally {
      setLoading(false);
    }
  };

  const handleRequestSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await requestOtp();
  };

  const handleResetSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!otpCode.trim()) {
      setError('Vui lòng nhập mã OTP.');
      return;
    }
    if (newPassword.length < 6) {
      setError('Mật khẩu mới phải có ít nhất 6 ký tự.');
      return;
    }
    if (newPassword !== confirmPassword) {
      setError('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    setLoading(true);
    try {
      await apiPost('/api/auth/forgot-password/reset', {
        username: username.trim(),
        otpCode: otpCode.trim(),
        newPassword,
      });
      toast.success('Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại.');
      onClose();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Không thể đặt lại mật khẩu.');
    } finally {
      setLoading(false);
    }
  };

  const formatCountdown = (seconds: number) => {
    const m = Math.floor(seconds / 60);
    const s = seconds % 60;
    return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  };

  return (
    <Modal open={open} onClose={onClose} title="Quên mật khẩu" maxWidthClass="max-w-md">
      {step === 'request' ? (
        <form onSubmit={handleRequestSubmit} className="space-y-4">
          <p className="text-xs text-on-surface-variant">
            Nhập tên đăng nhập và chọn kênh nhận mã OTP (hiệu lực trong 2 phút) để đặt lại mật khẩu.
          </p>

          <FormErrorBanner message={error} />

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1.5">
              Tên đăng nhập <span className="text-error">*</span>
            </label>
            <div className="relative">
              <UserIcon className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                autoFocus
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="Ví dụ: admin, kho01, banhang01..."
                className="w-full h-10 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-sm outline-none focus:border-primary"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1.5">
              Kênh nhận mã OTP
            </label>
            <div className="grid grid-cols-2 gap-2.5">
              <button
                type="button"
                onClick={() => setChannel('Email')}
                className={cn(
                  'flex items-center justify-center gap-2 h-10 rounded-lg border text-xs font-semibold transition-all cursor-pointer',
                  channel === 'Email'
                    ? 'border-primary bg-primary/5 text-primary'
                    : 'border-input-border bg-surface-lowest text-on-surface-variant hover:bg-surface-low'
                )}
              >
                <Mail className="w-4 h-4" />
                <span>Email</span>
              </button>
              <button
                type="button"
                onClick={() => setChannel('Sms')}
                className={cn(
                  'flex items-center justify-center gap-2 h-10 rounded-lg border text-xs font-semibold transition-all cursor-pointer',
                  channel === 'Sms'
                    ? 'border-primary bg-primary/5 text-primary'
                    : 'border-input-border bg-surface-lowest text-on-surface-variant hover:bg-surface-low'
                )}
              >
                <Phone className="w-4 h-4" />
                <span>Số điện thoại</span>
              </button>
            </div>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold text-on-surface-variant hover:bg-surface-low cursor-pointer"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={loading}
              className="h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
            >
              {loading ? 'Đang gửi OTP...' : 'Gửi mã OTP'}
            </button>
          </div>
        </form>
      ) : (
        <form onSubmit={handleResetSubmit} className="space-y-4">
          <div className="p-3 rounded-lg bg-surface-low border border-border-hairline text-xs space-y-1.5">
            <div className="flex items-center justify-between">
              <span className="text-on-surface-variant">
                Đã gửi tới: <strong className="text-on-surface">{maskedDestination}</strong>
              </span>
              <span
                className={cn(
                  'inline-flex items-center gap-1 font-mono-data font-bold',
                  expiresLeft > 0 ? 'text-primary' : 'text-error'
                )}
              >
                <Clock className="w-3.5 h-3.5" />
                {expiresLeft > 0 ? formatCountdown(expiresLeft) : 'Hết hạn'}
              </span>
            </div>
            {demoOtpCode && (
              <div className="flex items-center gap-1.5 text-[11px] font-semibold text-primary bg-primary/10 px-2.5 py-1.5 rounded-md">
                <ShieldCheck className="w-3.5 h-3.5 shrink-0" />
                <span>
                  Chế độ Demo: Mã OTP là <strong className="font-mono-data tracking-widest">{demoOtpCode}</strong>
                </span>
              </div>
            )}
          </div>

          <FormErrorBanner message={error} />

          <div>
            <div className="flex items-center justify-between mb-1">
              <label className="block text-xs font-semibold text-on-surface-variant">
                Mã OTP (6 chữ số) <span className="text-error">*</span>
              </label>
              <button
                type="button"
                disabled={loading || resendLeft > 0}
                onClick={() => void requestOtp()}
                className="inline-flex items-center gap-1 text-[11px] font-semibold text-primary hover:underline disabled:text-outline disabled:no-underline cursor-pointer disabled:cursor-not-allowed"
              >
                <RefreshCw className="w-3 h-3" />
                {resendLeft > 0 ? `Gửi lại (${resendLeft}s)` : 'Gửi lại OTP'}
              </button>
            </div>
            <div className="relative">
              <KeyRound className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                inputMode="numeric"
                maxLength={6}
                autoFocus
                value={otpCode}
                onChange={(e) => setOtpCode(e.target.value.replace(/\D/g, ''))}
                placeholder="Nhập 6 số OTP..."
                className="w-full h-10 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-sm font-mono-data tracking-widest outline-none focus:border-primary"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1">
              Mật khẩu mới (≥ 6 ký tự) <span className="text-error">*</span>
            </label>
            <input
              type="password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              placeholder="Nhập mật khẩu mới..."
              className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-sm outline-none focus:border-primary"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-on-surface-variant mb-1">
              Nhập lại mật khẩu mới <span className="text-error">*</span>
            </label>
            <input
              type="password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              placeholder="Xác nhận mật khẩu mới..."
              className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-sm outline-none focus:border-primary"
            />
          </div>

          <div className="flex items-center justify-between gap-2 pt-2">
            <button
              type="button"
              onClick={() => {
                setStep('request');
                setError(null);
              }}
              className="text-xs font-semibold text-on-surface-variant hover:text-on-surface cursor-pointer"
            >
              ← Đổi tài khoản / kênh
            </button>
            <div className="flex gap-2">
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-input-border text-xs font-semibold text-on-surface-variant hover:bg-surface-low cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="submit"
                disabled={loading}
                className="h-9 px-4 rounded-md bg-primary hover:bg-primary-container text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {loading ? 'Đang xử lý...' : 'Xác nhận đổi mật khẩu'}
              </button>
            </div>
          </div>
        </form>
      )}
    </Modal>
  );
}
