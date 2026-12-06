import { useCallback, useEffect, useRef, useState } from 'react';
import { BrowserMultiFormatReader, type IScannerControls } from '@zxing/browser';
import { NotFoundException } from '@zxing/library';
import * as pdfjsLib from 'pdfjs-dist';
import {
  AlertCircle,
  Camera,
  CheckCircle2,
  ClipboardPaste,
  FileUp,
  Loader2,
  RotateCcw,
  VideoOff,
} from 'lucide-react';
import { toast } from 'sonner';
import { cn } from '../../lib/cn';
import { formatVnd } from '../../lib/formatters';
import { getCameraErrorInfo, type CameraErrorInfo } from '../../lib/cameraUtils';

pdfjsLib.GlobalWorkerOptions.workerSrc = new URL(
  'pdfjs-dist/build/pdf.worker.min.mjs',
  import.meta.url
).toString();

export interface BarcodeDrugItem {
  drugId: number;
  drugCode: string;
  barcode: string | null;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
}

interface BarcodeScannerPanelProps {
  drugs: BarcodeDrugItem[];
  cartQuantities: Map<number, number>;
  onAddDrug: (drug: BarcodeDrugItem) => void;
}

type ScannerMode = 'file' | 'camera';

interface LastScanFeedback {
  code: string;
  status: 'added' | 'not_found' | 'out_of_stock';
  message: string;
  drugName?: string;
}

export function BarcodeScannerPanel({
  drugs,
  cartQuantities,
  onAddDrug,
}: BarcodeScannerPanelProps) {
  const [mode, setMode] = useState<ScannerMode>('file');
  const [decoding, setDecoding] = useState(false);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [decodeError, setDecodeError] = useState<string | null>(null);
  const [lastScan, setLastScan] = useState<LastScanFeedback | null>(null);

  const [cameraActive, setCameraActive] = useState(false);
  const [cameraError, setCameraError] = useState<CameraErrorInfo | null>(null);

  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const controlsRef = useRef<IScannerControls | null>(null);
  const lastCameraHitRef = useRef<{ code: string; at: number } | null>(null);

  const stopCamera = useCallback(() => {
    if (controlsRef.current) {
      try {
        controlsRef.current.stop();
      } catch {
        // ignore cleanup errors
      }
      controlsRef.current = null;
    }
    setCameraActive(false);
  }, []);

  useEffect(() => {
    return () => {
      stopCamera();
      setPreviewUrl((prev) => {
        if (prev) URL.revokeObjectURL(prev);
        return null;
      });
    };
  }, [stopCamera]);

  const handleDecodedCode = useCallback(
    (rawCode: string) => {
      const code = rawCode.trim();
      if (!code) return;

      const normalized = code.toLowerCase();
      const matched =
        drugs.find((d) => d.barcode && d.barcode.trim().toLowerCase() === normalized) ??
        drugs.find((d) => d.drugCode.trim().toLowerCase() === normalized);

      if (!matched) {
        const msg = `Không tìm thấy thuốc có mã vạch hoặc mã thuốc "${code}".`;
        setLastScan({ code, status: 'not_found', message: msg });
        toast.error(msg);
        return;
      }

      const inCart = cartQuantities.get(matched.drugId) ?? 0;
      if (matched.totalAvailableStock <= 0) {
        const msg = `Thuốc "${matched.drugName}" đã hết tồn kho khả dụng.`;
        setLastScan({ code, status: 'out_of_stock', message: msg, drugName: matched.drugName });
        toast.warning(msg);
        return;
      }

      if (inCart >= matched.totalAvailableStock) {
        const msg = `Thuốc "${matched.drugName}" đã đạt tối đa tồn kho (${matched.totalAvailableStock} ${matched.unit}).`;
        setLastScan({ code, status: 'out_of_stock', message: msg, drugName: matched.drugName });
        toast.warning(msg);
        return;
      }

      onAddDrug(matched);
      const msg = `Đã thêm ${matched.drugName} (${formatVnd(matched.listPrice)}) vào giỏ hàng.`;
      setLastScan({ code, status: 'added', message: msg, drugName: matched.drugName });
      toast.success(msg);
    },
    [cartQuantities, drugs, onAddDrug]
  );

  const decodeCanvas = useCallback(
    (canvas: HTMLCanvasElement) => {
      const reader = new BrowserMultiFormatReader();
      try {
        const result = reader.decodeFromCanvas(canvas);
        const text = result.getText();
        setDecodeError(null);
        handleDecodedCode(text);
      } catch (err) {
        if (err instanceof NotFoundException) {
          setDecodeError('Không phát hiện mã vạch / QR rõ nét trong tệp vừa tải. Vui lòng thử ảnh hoặc PDF rõ hơn.');
        } else {
          setDecodeError(err instanceof Error ? err.message : 'Không thể giải mã vạch từ tệp này.');
        }
      }
    },
    [handleDecodedCode]
  );

  const processFileOrBlob = useCallback(
    async (file: Blob, fileName = 'barcode.png') => {
      setDecoding(true);
      setDecodeError(null);
      try {
        const isPdf =
          file.type === 'application/pdf' || fileName.toLowerCase().endsWith('.pdf');

        if (isPdf) {
          const buffer = await file.arrayBuffer();
          const pdf = await pdfjsLib.getDocument({ data: new Uint8Array(buffer) }).promise;
          const page = await pdf.getPage(1);
          const viewport = page.getViewport({ scale: 2.2 });

          const canvas = document.createElement('canvas');
          canvas.width = Math.ceil(viewport.width);
          canvas.height = Math.ceil(viewport.height);
          const ctx = canvas.getContext('2d');
          if (!ctx) throw new Error('Trình duyệt không hỗ trợ Canvas.');

          ctx.fillStyle = '#ffffff';
          ctx.fillRect(0, 0, canvas.width, canvas.height);

          await page.render({ canvasContext: ctx, viewport, canvas }).promise;

          const previewBlob = await new Promise<Blob | null>((resolve) =>
            canvas.toBlob((b) => resolve(b), 'image/png')
          );
          if (previewBlob) {
            const url = URL.createObjectURL(previewBlob);
            setPreviewUrl((prev) => {
              if (prev) URL.revokeObjectURL(prev);
              return url;
            });
          }

          decodeCanvas(canvas);
          return;
        }

        const objectUrl = URL.createObjectURL(file);
        setPreviewUrl((prev) => {
          if (prev) URL.revokeObjectURL(prev);
          return objectUrl;
        });

        const img = await new Promise<HTMLImageElement>((resolve, reject) => {
          const el = new Image();
          el.onload = () => resolve(el);
          el.onerror = () => reject(new Error('Không thể đọc tệp ảnh này.'));
          el.src = objectUrl;
        });

        const canvas = document.createElement('canvas');
        canvas.width = img.naturalWidth || img.width;
        canvas.height = img.naturalHeight || img.height;
        const ctx = canvas.getContext('2d');
        if (!ctx) throw new Error('Trình duyệt không hỗ trợ Canvas.');

        ctx.fillStyle = '#ffffff';
        ctx.fillRect(0, 0, canvas.width, canvas.height);
        ctx.drawImage(img, 0, 0);

        decodeCanvas(canvas);
      } catch (err) {
        setDecodeError(err instanceof Error ? err.message : 'Lỗi xử lý tệp mã vạch.');
      } finally {
        setDecoding(false);
      }
    },
    [decodeCanvas]
  );

  // Hỗ trợ dán ảnh trực tiếp bằng Ctrl+V khi ở tab Tải ảnh / PDF
  useEffect(() => {
    if (mode !== 'file') return;

    const handlePaste = (event: ClipboardEvent) => {
      const items = event.clipboardData?.items;
      if (!items) return;

      for (const item of items) {
        if (item.type.startsWith('image/') || item.type === 'application/pdf') {
          const blob = item.getAsFile();
          if (blob) {
            event.preventDefault();
            void processFileOrBlob(blob, blob.name || 'pasted-barcode.png');
            return;
          }
        }
      }
    };

    window.addEventListener('paste', handlePaste);
    return () => window.removeEventListener('paste', handlePaste);
  }, [mode, processFileOrBlob]);

  const startCamera = useCallback(async () => {
    if (!videoRef.current) return;
    stopCamera();
    setCameraError(null);
    setDecodeError(null);

    try {
      const reader = new BrowserMultiFormatReader();
      setCameraActive(true);
      const controls = await reader.decodeFromConstraints(
        { video: { facingMode: 'environment' } },
        videoRef.current,
        (result, error) => {
          if (result) {
            const code = result.getText().trim();
            const now = Date.now();
            const prev = lastCameraHitRef.current;
            if (prev && prev.code === code && now - prev.at < 1800) {
              return;
            }
            lastCameraHitRef.current = { code, at: now };
            handleDecodedCode(code);
          } else if (error && !(error instanceof NotFoundException)) {
            // ignore transient frame decode misses
          }
        }
      );
      controlsRef.current = controls;
    } catch (err) {
      setCameraActive(false);
      setCameraError(getCameraErrorInfo(err));
    }
  }, [handleDecodedCode, stopCamera]);

  const switchMode = (next: ScannerMode) => {
    if (next !== 'camera') {
      stopCamera();
    }
    setMode(next);
    setDecodeError(null);
  };

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="inline-flex p-0.5 rounded-lg bg-surface-low border border-border-hairline gap-1">
          <button
            type="button"
            onClick={() => switchMode('file')}
            className={cn(
              'inline-flex items-center gap-1.5 px-3 py-1.5 rounded-md text-xs font-semibold cursor-pointer transition-colors',
              mode === 'file' ? 'bg-surface-lowest text-primary shadow-xs' : 'text-on-surface-variant hover:text-on-surface'
            )}
          >
            <FileUp className="w-3.5 h-3.5" />
            <span>Tải ảnh lên</span>
          </button>
          <button
            type="button"
            onClick={() => switchMode('camera')}
            className={cn(
              'inline-flex items-center gap-1.5 px-3 py-1.5 rounded-md text-xs font-semibold cursor-pointer transition-colors',
              mode === 'camera' ? 'bg-surface-lowest text-primary shadow-xs' : 'text-on-surface-variant hover:text-on-surface'
            )}
          >
            <Camera className="w-3.5 h-3.5" />
            <span>Webcam</span>
          </button>
        </div>
      </div>

      {mode === 'file' ? (
        <form onSubmit={(e) => e.preventDefault()} className="space-y-2.5">
          <input
            ref={fileInputRef}
            type="file"
            accept="image/*,application/pdf,.pdf"
            className="hidden"
            onChange={(e) => {
              const file = e.target.files?.[0];
              if (file) {
                void processFileOrBlob(file, file.name);
              }
              e.target.value = '';
            }}
          />

          <div
            onDragOver={(e) => e.preventDefault()}
            onDrop={(e) => {
              e.preventDefault();
              const file = e.dataTransfer.files?.[0];
              if (file) {
                void processFileOrBlob(file, file.name);
              }
            }}
            onClick={() => fileInputRef.current?.click()}
            className="border-2 border-dashed border-input-border hover:border-primary rounded-xl p-4 bg-surface-low/30 hover:bg-surface-low/60 transition-colors cursor-pointer flex flex-col sm:flex-row items-center justify-between gap-3"
          >
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-lg bg-primary/10 text-primary flex items-center justify-center shrink-0">
                {decoding ? <Loader2 className="w-5 h-5 animate-spin" /> : <FileUp className="w-5 h-5" />}
              </div>
              <div>
                <div className="text-xs font-bold text-on-surface">
                  Chọn hoặc kéo thả ảnh / file PDF mã vạch vào đây
                </div>
                <div className="text-[11px] text-outline flex items-center gap-1 mt-0.5">
                  <ClipboardPaste className="w-3 h-3" />
                  Hoặc nhấn <kbd className="px-1 py-0.5 rounded bg-surface-low border border-border-hairline font-mono-data text-[10px]">Ctrl+V</kbd> để dán ảnh mã vạch trực tiếp
                </div>
              </div>
            </div>
            <span className="px-3 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold shrink-0">
              Chọn tệp
            </span>
          </div>

          {previewUrl && (
            <div className="flex items-center gap-3 p-2.5 rounded-lg border border-border-hairline bg-surface-low/30">
              <img
                src={previewUrl}
                alt="Mã vạch vừa tải"
                className="h-14 w-24 object-contain rounded border border-border-hairline bg-white shrink-0"
              />
              <div className="text-[11px] text-on-surface-variant">
                Ảnh / trang PDF đang kiểm tra. Bạn có thể dán ảnh khác bằng <span className="font-semibold">Ctrl+V</span> hoặc chọn tệp mới để quét tiếp.
              </div>
            </div>
          )}
        </form>
      ) : (
        <div className="space-y-2.5">
          <div className="relative rounded-xl overflow-hidden bg-slate-950 border border-border-hairline aspect-video max-h-56 flex items-center justify-center">
            <video
              ref={videoRef}
              muted
              playsInline
              className={cn('w-full h-full object-cover', !cameraActive && 'hidden')}
            />
            {!cameraActive && (
              <div className="text-center p-4 space-y-2">
                <VideoOff className="w-7 h-7 text-slate-400 mx-auto" />
                <p className="text-xs text-slate-300">
                  Bật camera để quét mã vạch trực tiếp (tự động thêm vào giỏ, nghỉ 1.8s giữa các lần quét trùng).
                </p>
                <button
                  type="button"
                  onClick={() => void startCamera()}
                  className="px-3.5 py-1.5 rounded-lg bg-primary text-white text-xs font-semibold cursor-pointer hover:opacity-95"
                >
                  Bật Camera quét mã vạch
                </button>
              </div>
            )}
          </div>

          {cameraActive && (
            <div className="flex justify-end">
              <button
                type="button"
                onClick={stopCamera}
                className="px-3 py-1.5 rounded-lg border border-input-border text-xs font-semibold text-on-surface-variant hover:bg-surface-low cursor-pointer"
              >
                Tắt Camera
              </button>
            </div>
          )}

          {cameraError && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-xs text-error space-y-2">
              <div className="flex items-start gap-2">
                <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
                <div className="space-y-1">
                  <div className="font-semibold">{cameraError.title}</div>
                  <ul className="list-disc pl-4 space-y-0.5 text-rose-700">
                    {cameraError.hints.map((hint, idx) => (
                      <li key={idx}>{hint}</li>
                    ))}
                  </ul>
                </div>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  onClick={() => void startCamera()}
                  className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-primary text-white font-semibold cursor-pointer hover:opacity-95"
                >
                  <RotateCcw className="w-3 h-3" />
                  <span>Thử lại</span>
                </button>
                <button
                  type="button"
                  onClick={() => switchMode('file')}
                  className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-white border border-rose-200 text-on-surface font-semibold cursor-pointer hover:bg-surface-low"
                >
                  <FileUp className="w-3 h-3" />
                  <span>Chuyển sang Tải ảnh lên</span>
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {decodeError && (
        <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-xs text-amber-800 flex items-center gap-2">
          <AlertCircle className="w-4 h-4 shrink-0" />
          <span>{decodeError}</span>
        </div>
      )}

      {lastScan && (
        <div
          className={cn(
            'p-2.5 rounded-lg border text-xs flex items-center gap-2',
            lastScan.status === 'added'
              ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
              : lastScan.status === 'out_of_stock'
                ? 'bg-amber-50 border-amber-200 text-amber-800'
                : 'bg-rose-50 border-rose-200 text-error'
          )}
        >
          {lastScan.status === 'added' ? (
            <CheckCircle2 className="w-4 h-4 shrink-0" />
          ) : (
            <AlertCircle className="w-4 h-4 shrink-0" />
          )}
          <div className="min-w-0">
            <span className="font-mono-data font-bold mr-1.5">[{lastScan.code}]</span>
            <span>{lastScan.message}</span>
          </div>
        </div>
      )}
    </div>
  );
}
