import React, { useEffect } from 'react';
import { X } from 'lucide-react';
import { cn } from '../../lib/cn';

interface ModalProps {
  open: boolean;
  onClose: () => void;
  title: string;
  subtitle?: string;
  children: React.ReactNode;
  footer?: React.ReactNode;
  maxWidthClass?: string;
  closeOnBackdropClick?: boolean;
}

const openModalStack: symbol[] = [];

export function Modal({
  open,
  onClose,
  title,
  subtitle,
  children,
  footer,
  maxWidthClass = 'max-w-2xl',
  closeOnBackdropClick = false,
}: ModalProps) {
  useEffect(() => {
    if (!open) return;
    const token = Symbol('modal');
    openModalStack.push(token);
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && openModalStack[openModalStack.length - 1] === token) {
        onClose();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => {
      const idx = openModalStack.lastIndexOf(token);
      if (idx !== -1) openModalStack.splice(idx, 1);
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/45 backdrop-blur-sm animate-backdrop-fade"
      onClick={closeOnBackdropClick ? onClose : undefined}
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
        className={cn(
          'w-full bg-surface-lowest rounded-2xl border border-border-hairline/90 shadow-clinical-lg flex flex-col max-h-[90vh] overflow-hidden animate-modal-enter',
          maxWidthClass
        )}
      >
        <div className="px-6 py-4 border-b border-border-hairline/80 flex items-start justify-between gap-4 bg-gradient-to-r from-surface-low/80 via-surface-low/30 to-surface-lowest">
          <div className="min-w-0">
            <h3 className="font-headline text-lg font-bold text-on-surface leading-snug">{title}</h3>
            {subtitle && (
              <p className="text-xs text-on-surface-variant mt-0.5 leading-relaxed">{subtitle}</p>
            )}
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Đóng hộp thoại"
            className="p-1.5 rounded-lg text-outline hover:text-on-surface hover:bg-surface-container/80 transition-colors cursor-pointer shrink-0"
          >
            <X className="w-4 h-4" />
          </button>
        </div>
        <div className="p-6 overflow-y-auto custom-scroll flex-1">{children}</div>
        {footer && (
          <div className="px-6 py-3.5 border-t border-border-hairline/80 bg-surface-low/40 flex items-center justify-end gap-2">
            {footer}
          </div>
        )}
      </div>
    </div>
  );
}
