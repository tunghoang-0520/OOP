import type { RefObject } from 'react';
import {
  AlertTriangle,
  Camera,
  ClipboardPaste,
  FileUp,
  Loader2,
  RotateCcw,
  ScanLine,
  Sparkles,
} from 'lucide-react';
import type { CameraErrorInfo } from '../../../lib/cameraUtils';
import type { CaptureTab } from './scannerTypes';

interface ScannerCaptureStepProps {
  captureTab: CaptureTab;
  onTabChange: (tab: CaptureTab) => void;
  loading: boolean;
  fileInputRef: RefObject<HTMLInputElement | null>;
  videoRef: RefObject<HTMLVideoElement | null>;
  cameraError: CameraErrorInfo | null;
  cameraReady: boolean;
  onRetryCamera: () => void;
  onProcessImage: (fileOrBlob: Blob, fileName?: string) => void;
  onCaptureFrame: () => void;
}

export function ScannerCaptureStep({
  captureTab,
  onTabChange,
  loading,
  fileInputRef,
  videoRef,
  cameraError,
  cameraReady,
  onRetryCamera,
  onProcessImage,
  onCaptureFrame,
}: ScannerCaptureStepProps) {
  return (
    <>
      <div className="flex flex-wrap gap-2 border-b border-border-hairline pb-3">
        <button
          type="button"
          onClick={() => onTabChange('upload')}
          className={`inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg text-xs font-semibold cursor-pointer ${
            captureTab === 'upload'
              ? 'bg-primary text-white'
              : 'bg-surface-low text-on-surface-variant hover:bg-surface-container'
          }`}
        >
          <FileUp className="w-4 h-4" />
          <span>Tải ảnh lên</span>
        </button>
        <button
          type="button"
          onClick={() => onTabChange('camera')}
          className={`inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg text-xs font-semibold cursor-pointer ${
            captureTab === 'camera'
              ? 'bg-primary text-white'
              : 'bg-surface-low text-on-surface-variant hover:bg-surface-container'
          }`}
        >
          <Camera className="w-4 h-4" />
          <span>Webcam</span>
        </button>
      </div>

      {loading ? (
        <div className="py-14 flex flex-col items-center justify-center gap-3 text-center">
          <Loader2 className="w-9 h-9 animate-spin text-primary" />
          <div className="text-sm font-semibold text-on-surface">
            Đang phân tích đơn thuốc và đối chiếu danh mục kho...
          </div>
          <div className="text-xs text-outline">
            Hệ thống tự động ưu tiên mã QR nhúng (nếu có) hoặc đọc chữ bằng Gemini Vision AI.
          </div>
        </div>
      ) : (
        <>
          {captureTab === 'upload' && (
            <div
              onDragOver={(e) => e.preventDefault()}
              onDrop={(e) => {
                e.preventDefault();
                const file = e.dataTransfer.files?.[0];
                if (file) onProcessImage(file, file.name);
              }}
              className="border-2 border-dashed border-primary/35 rounded-xl bg-surface-low p-8 text-center space-y-3"
            >
              <input
                ref={fileInputRef}
                type="file"
                accept="image/jpeg,image/png,image/webp"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) onProcessImage(file, file.name);
                  e.target.value = '';
                }}
              />
              <div className="mx-auto w-12 h-12 rounded-full bg-primary/10 text-primary flex items-center justify-center">
                <Sparkles className="w-6 h-6" />
              </div>
              <div className="space-y-1">
                <p className="text-sm font-semibold text-on-surface">
                  Kéo thả ảnh đơn thuốc vào đây hoặc bấm để chọn tệp
                </p>
                <p className="text-xs text-outline flex items-center justify-center gap-1">
                  <ClipboardPaste className="w-3.5 h-3.5" />
                  <span>
                    Mẹo: Bạn có thể nhấn <strong>Ctrl + V</strong> để dán trực tiếp ảnh chụp màn hình đơn thuốc!
                  </span>
                </p>
              </div>
              <button
                type="button"
                onClick={() => fileInputRef.current?.click()}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-lg bg-primary text-white text-xs font-semibold cursor-pointer"
              >
                <FileUp className="w-4 h-4" />
                <span>Chọn ảnh</span>
              </button>
            </div>
          )}

          {captureTab === 'camera' && (
            <div className="space-y-3">
              {cameraError ? (
                <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-error text-xs space-y-3">
                  <div className="flex items-start gap-2.5">
                    <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
                    <div className="space-y-1.5">
                      <p className="font-semibold text-sm">{cameraError.title}</p>
                      <ul className="list-disc pl-4 space-y-1 text-rose-700">
                        {cameraError.hints.map((hint, idx) => (
                          <li key={idx}>{hint}</li>
                        ))}
                      </ul>
                    </div>
                  </div>
                  <div className="flex flex-wrap items-center gap-2 pt-1">
                    <button
                      type="button"
                      onClick={onRetryCamera}
                      className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-primary text-white font-semibold cursor-pointer hover:opacity-95"
                    >
                      <RotateCcw className="w-3.5 h-3.5" />
                      <span>Thử lại mở Camera</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => onTabChange('upload')}
                      className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg bg-white border border-rose-200 text-on-surface font-semibold cursor-pointer hover:bg-surface-low"
                    >
                      <FileUp className="w-3.5 h-3.5" />
                      <span>Chuyển sang Tải ảnh lên</span>
                    </button>
                  </div>
                </div>
              ) : (
                <div className="relative rounded-xl overflow-hidden bg-black aspect-video max-h-[360px] flex items-center justify-center">
                  <video ref={videoRef} playsInline muted className="w-full h-full object-contain" />
                  <div className="absolute bottom-3 left-3 right-3 flex items-center justify-between gap-2 bg-black/65 backdrop-blur-sm text-white px-3 py-2 rounded-lg text-xs">
                    <span className="flex items-center gap-1.5">
                      <ScanLine className="w-4 h-4 text-emerald-400" />
                      Đưa mã QR vào khung hình để tự nhận diện, hoặc bấm chụp đơn giấy
                    </span>
                    <button
                      type="button"
                      disabled={!cameraReady}
                      onClick={onCaptureFrame}
                      className="inline-flex items-center gap-1.5 h-8 px-3 rounded-md bg-primary text-white font-semibold cursor-pointer disabled:opacity-50"
                    >
                      <Camera className="w-3.5 h-3.5" />
                      <span>Chụp ảnh đơn giấy</span>
                    </button>
                  </div>
                </div>
              )}
            </div>
          )}
        </>
      )}
    </>
  );
}
