import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import jsQR from 'jsqr';
import {
  AlertTriangle,
  Camera,
  CheckCircle2,
  ClipboardPaste,
  FileUp,
  Loader2,
  RotateCcw,
  ScanLine,
  Sparkles,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiPost, apiPostForm, ApiError } from '../../lib/apiClient';
import { formatVnd } from '../../lib/formatters';
import { Modal } from '../../components/ui/Modal';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';

export interface CatalogDrugOption {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
}

interface MatchedPrescriptionItemDto {
  extractedName: string;
  extractedDosage: string | null;
  quantity: number;
  usageInstructions: string | null;
  matchedDrugId: number | null;
  matchedDrugCode: string | null;
  matchedDrugName: string | null;
  matchedActiveIngredient: string | null;
  matchedUnit: string | null;
  matchedListPrice: number | null;
  availableStock: number | null;
  matchConfidence: string;
  matchReason: string | null;
}

interface PrescriptionScanResultDto {
  sourceMode: string;
  prescribingDoctor: string | null;
  medicalFacility: string | null;
  diagnosis: string | null;
  items: MatchedPrescriptionItemDto[];
  isDemoFallback: boolean;
  warningMessage: string | null;
}

interface EditableScanRow {
  key: string;
  extractedName: string;
  extractedDosage: string | null;
  usageInstructions: string | null;
  selectedDrugId: number;
  quantity: number;
  selected: boolean;
  matchConfidence: string;
  matchReason: string | null;
}

export interface ScannedCartItem {
  drug: CatalogDrugOption;
  quantity: number;
}

interface PrescriptionScannerModalProps {
  open: boolean;
  onClose: () => void;
  drugs: CatalogDrugOption[];
  onApplyToCart: (items: ScannedCartItem[], summaryNote?: string) => void;
}

type CaptureTab = 'upload' | 'camera';

export function PrescriptionScannerModal({
  open,
  onClose,
  drugs,
  onApplyToCart,
}: PrescriptionScannerModalProps) {
  const [step, setStep] = useState<'capture' | 'review'>('capture');
  const [captureTab, setCaptureTab] = useState<CaptureTab>('upload');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [imagePreviewUrl, setImagePreviewUrl] = useState<string | null>(null);

  const [scanResult, setScanResult] = useState<PrescriptionScanResultDto | null>(null);
  const [rows, setRows] = useState<EditableScanRow[]>([]);

  const videoRef = useRef<HTMLVideoElement | null>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const rafRef = useRef<number | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const [cameraError, setCameraError] = useState<string | null>(null);
  const [cameraReady, setCameraReady] = useState(false);

  const drugMap = useMemo(() => new Map(drugs.map((d) => [d.drugId, d])), [drugs]);

  const stopCamera = useCallback(() => {
    if (rafRef.current !== null) {
      cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }
    if (streamRef.current) {
      streamRef.current.getTracks().forEach((track) => track.stop());
      streamRef.current = null;
    }
    setCameraReady(false);
  }, []);

  const resetAll = useCallback(() => {
    stopCamera();
    setImagePreviewUrl((prev) => {
      if (prev) URL.revokeObjectURL(prev);
      return null;
    });
    setStep('capture');
    setCaptureTab('upload');
    setLoading(false);
    setError(null);
    setScanResult(null);
    setRows([]);
  }, [stopCamera]);

  useEffect(() => {
    if (!open) {
      resetAll();
    }
  }, [open, resetAll]);

  useEffect(() => {
    return () => {
      stopCamera();
    };
  }, [stopCamera]);

  const applyResultToReview = useCallback((res: PrescriptionScanResultDto) => {
    setScanResult(res);
    setRows(
      res.items.map((item, idx) => ({
        key: `${idx}-${item.extractedName}`,
        extractedName: item.extractedName,
        extractedDosage: item.extractedDosage,
        usageInstructions: item.usageInstructions,
        selectedDrugId: item.matchedDrugId || 0,
        quantity: Math.max(1, item.quantity),
        selected: Boolean(item.matchedDrugId),
        matchConfidence: item.matchConfidence,
        matchReason: item.matchReason,
      }))
    );
    setStep('review');
  }, []);

  const handleParseQrText = useCallback(
    async (payload: string) => {
      const trimmed = payload.trim();
      if (!trimmed) {
        setError('Vui lòng nhập hoặc quét nội dung mã QR đơn thuốc.');
        return;
      }

      setLoading(true);
      setError(null);
      try {
        const res = await apiPost<PrescriptionScanResultDto>('/api/sales/parse-prescription-qr', {
          qrPayload: trimmed,
        });
        toast.success('Đã giải mã QR đơn thuốc thành công.');
        applyResultToReview(res);
      } catch (e) {
        setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể phân tích mã QR.');
      } finally {
        setLoading(false);
      }
    },
    [applyResultToReview]
  );

  const processImageBlob = useCallback(
    async (fileOrBlob: Blob, fileName = 'prescription.jpg') => {
      setError(null);
      setLoading(true);
      try {
        const objectUrl = URL.createObjectURL(fileOrBlob);
        setImagePreviewUrl((prev) => {
          if (prev) URL.revokeObjectURL(prev);
          return objectUrl;
        });

        const img = await new Promise<HTMLImageElement>((resolve, reject) => {
          const el = new Image();
          el.onload = () => resolve(el);
          el.onerror = () => reject(new Error('Không thể đọc tệp ảnh này.'));
          el.src = objectUrl;
        });

        const maxDim = 1600;
        const scale = Math.min(1, maxDim / Math.max(img.width, img.height));
        const width = Math.max(1, Math.round(img.width * scale));
        const height = Math.max(1, Math.round(img.height * scale));

        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const ctx = canvas.getContext('2d');
        if (!ctx) throw new Error('Trình duyệt không hỗ trợ xử lý ảnh Canvas.');

        ctx.drawImage(img, 0, 0, width, height);
        const imageData = ctx.getImageData(0, 0, width, height);
        const detectedQr = jsQR(imageData.data, width, height)?.data ?? null;

        const uploadBlob = await new Promise<Blob>((resolve, reject) => {
          canvas.toBlob(
            (b) => (b ? resolve(b) : reject(new Error('Không thể nén ảnh đơn thuốc.'))),
            'image/jpeg',
            0.9
          );
        });

        const fd = new FormData();
        fd.append('image', uploadBlob, fileName.replace(/\.\w+$/, '.jpg'));
        if (detectedQr) {
          fd.append('extractedQrText', detectedQr);
        }

        const res = await apiPostForm<PrescriptionScanResultDto>('/api/sales/scan-prescription-image', fd);
        if (res.isDemoFallback) {
          toast.info('Đang dùng dữ liệu Demo (chưa cấu hình Gemini API Key).');
        } else {
          toast.success(
            res.sourceMode === 'QrCode'
              ? 'Đã nhận diện mã QR trong ảnh đơn thuốc!'
              : 'AI đã đọc xong đơn thuốc!'
          );
        }
        applyResultToReview(res);
      } catch (e) {
        setError(e instanceof ApiError || e instanceof Error ? e.message : 'Không thể quét ảnh đơn thuốc.');
      } finally {
        setLoading(false);
      }
    },
    [applyResultToReview]
  );

  // Dán ảnh trực tiếp bằng Ctrl+V khi đang ở tab Upload
  useEffect(() => {
    if (!open || step !== 'capture' || captureTab !== 'upload') return;

    const handlePaste = (event: ClipboardEvent) => {
      const items = event.clipboardData?.items;
      if (!items) return;
      for (const item of items) {
        if (item.type.startsWith('image/')) {
          const blob = item.getAsFile();
          if (blob) {
            event.preventDefault();
            void processImageBlob(blob, 'pasted-prescription.jpg');
            return;
          }
        }
      }
    };

    window.addEventListener('paste', handlePaste);
    return () => window.removeEventListener('paste', handlePaste);
  }, [open, step, captureTab, processImageBlob]);

  // Mở/đóng Webcam khi chuyển sang tab Camera
  useEffect(() => {
    if (!open || step !== 'capture' || captureTab !== 'camera') {
      stopCamera();
      return;
    }

    let cancelled = false;
    setCameraError(null);

    const startCamera = async () => {
      if (!navigator.mediaDevices?.getUserMedia) {
        setCameraError('Trình duyệt không hỗ trợ truy cập Camera/Webcam.');
        return;
      }

      try {
        const stream = await navigator.mediaDevices.getUserMedia({
          video: { facingMode: 'environment', width: { ideal: 1280 }, height: { ideal: 720 } },
          audio: false,
        });

        if (cancelled) {
          stream.getTracks().forEach((t) => t.stop());
          return;
        }

        streamRef.current = stream;
        if (videoRef.current) {
          videoRef.current.srcObject = stream;
          await videoRef.current.play();
          setCameraReady(true);

          const scanCanvas = document.createElement('canvas');
          const tick = () => {
            if (cancelled || !videoRef.current || videoRef.current.readyState < 2) {
              rafRef.current = requestAnimationFrame(tick);
              return;
            }

            const v = videoRef.current;
            scanCanvas.width = v.videoWidth;
            scanCanvas.height = v.videoHeight;
            const ctx = scanCanvas.getContext('2d');
            if (ctx) {
              ctx.drawImage(v, 0, 0, scanCanvas.width, scanCanvas.height);
              const imgData = ctx.getImageData(0, 0, scanCanvas.width, scanCanvas.height);
              const qr = jsQR(imgData.data, scanCanvas.width, scanCanvas.height);
              if (qr?.data && !loading) {
                stopCamera();
                void handleParseQrText(qr.data);
                return;
              }
            }
            rafRef.current = requestAnimationFrame(tick);
          };

          rafRef.current = requestAnimationFrame(tick);
        }
      } catch (err) {
        setCameraError(
          err instanceof Error ? `Không thể mở Camera: ${err.message}` : 'Không có quyền truy cập Camera.'
        );
      }
    };

    void startCamera();

    return () => {
      cancelled = true;
      stopCamera();
    };
  }, [open, step, captureTab, loading, stopCamera, handleParseQrText]);

  const handleCaptureCameraFrame = () => {
    const video = videoRef.current;
    if (!video || video.readyState < 2) return;

    const canvas = document.createElement('canvas');
    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
    canvas.toBlob(
      (blob) => {
        if (blob) {
          stopCamera();
          void processImageBlob(blob, 'camera-prescription.jpg');
        }
      },
      'image/jpeg',
      0.92
    );
  };

  const handleApply = () => {
    setError(null);
    const chosen: ScannedCartItem[] = [];
    for (const row of rows) {
      if (!row.selected || !row.selectedDrugId) continue;
      const drug = drugMap.get(row.selectedDrugId);
      if (!drug || drug.totalAvailableStock <= 0) continue;
      chosen.push({
        drug,
        quantity: Math.min(Math.max(1, row.quantity), drug.totalAvailableStock),
      });
    }

    if (chosen.length === 0) {
      setError('Chưa có thuốc hợp lệ nào được chọn (hoặc thuốc đã hết tồn kho).');
      return;
    }

    const noteParts = [
      scanResult?.prescribingDoctor ? `BS: ${scanResult.prescribingDoctor}` : '',
      scanResult?.medicalFacility ? `CSYT: ${scanResult.medicalFacility}` : '',
      scanResult?.diagnosis ? `CĐ: ${scanResult.diagnosis}` : '',
    ].filter(Boolean);

    onApplyToCart(chosen, noteParts.length > 0 ? `Đơn quét (${noteParts.join(' | ')})` : undefined);
    onClose();
  };

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={step === 'capture' ? 'Quét Đơn thuốc bằng AI / Mã QR' : 'Đối chiếu & Xác nhận Đơn thuốc'}
      maxWidthClass="max-w-5xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={error} />

        {step === 'capture' ? (
          <>
            <div className="flex flex-wrap gap-2 border-b border-border-hairline pb-3">
              <button
                type="button"
                onClick={() => setCaptureTab('upload')}
                className={`inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg text-xs font-semibold cursor-pointer ${
                  captureTab === 'upload'
                    ? 'bg-primary text-white'
                    : 'bg-surface-low text-on-surface-variant hover:bg-surface-container'
                }`}
              >
                <FileUp className="w-4 h-4" />
                <span>Tải ảnh / Dán Ctrl+V</span>
              </button>
              <button
                type="button"
                onClick={() => setCaptureTab('camera')}
                className={`inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg text-xs font-semibold cursor-pointer ${
                  captureTab === 'camera'
                    ? 'bg-primary text-white'
                    : 'bg-surface-low text-on-surface-variant hover:bg-surface-container'
                }`}
              >
                <Camera className="w-4 h-4" />
                <span>Chụp / Quét QR qua Webcam</span>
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
                      if (file) void processImageBlob(file, file.name);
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
                        if (file) void processImageBlob(file, file.name);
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
                      <span>Chọn ảnh JPG / PNG / WEBP</span>
                    </button>
                  </div>
                )}

                {captureTab === 'camera' && (
                  <div className="space-y-3">
                    {cameraError ? (
                      <div className="p-4 rounded-lg bg-rose-50 border border-rose-200 text-error text-xs">
                        {cameraError}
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
                            onClick={handleCaptureCameraFrame}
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
        ) : (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2 bg-surface-low px-3 py-2 rounded-lg border border-border-hairline">
              <div className="flex flex-wrap items-center gap-2 text-xs">
                <StatusBadge
                  label={
                    scanResult?.isDemoFallback
                      ? 'Chế độ Demo Fallback'
                      : scanResult?.sourceMode === 'QrCode'
                        ? 'Nhận diện từ Mã QR'
                        : 'Gemini Vision AI'
                  }
                  tone={scanResult?.isDemoFallback ? 'warning' : 'safe'}
                />
                {scanResult?.prescribingDoctor && (
                  <span>
                    Bác sĩ: <strong>{scanResult.prescribingDoctor}</strong>
                  </span>
                )}
                {scanResult?.medicalFacility && (
                  <span>
                    CSYT: <strong>{scanResult.medicalFacility}</strong>
                  </span>
                )}
                {scanResult?.diagnosis && (
                  <span>
                    Chẩn đoán: <strong>{scanResult.diagnosis}</strong>
                  </span>
                )}
              </div>
              <button
                type="button"
                onClick={() => {
                  setStep('capture');
                  setError(null);
                }}
                className="inline-flex items-center gap-1 h-7 px-2.5 rounded border border-border-hairline bg-surface-lowest text-xs font-semibold cursor-pointer"
              >
                <RotateCcw className="w-3.5 h-3.5" />
                <span>Quét lại</span>
              </button>
            </div>

            {scanResult?.warningMessage && (
              <div className="p-2.5 rounded-lg bg-warning-soft border border-warning-border text-warning-text text-xs flex items-start gap-2">
                <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
                <span>{scanResult.warningMessage}</span>
              </div>
            )}

            <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
              {imagePreviewUrl && (
                <div className="lg:col-span-4 rounded-xl border border-border-hairline bg-surface-low p-2">
                  <div className="text-[11px] font-semibold text-outline mb-1.5">Ảnh đơn thuốc gốc</div>
                  <img
                    src={imagePreviewUrl}
                    alt="Ảnh đơn thuốc đã quét"
                    className="w-full max-h-[340px] object-contain rounded-lg bg-white"
                  />
                </div>
              )}

              <div className={`${imagePreviewUrl ? 'lg:col-span-8' : 'lg:col-span-12'} border border-border-hairline rounded-lg overflow-x-auto`}>
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-surface-low text-outline uppercase text-[10px]">
                      <th className="py-2 px-2 text-center">Chọn</th>
                      <th className="py-2 px-3">Đọc từ đơn</th>
                      <th className="py-2 px-3">Khớp thuốc trong kho</th>
                      <th className="py-2 px-2 text-center">SL</th>
                      <th className="py-2 px-2 text-center">Độ khớp</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-surface-container">
                    {rows.map((row, idx) => {
                      const chosenDrug = drugMap.get(row.selectedDrugId);
                      return (
                        <tr key={row.key} className={!row.selected ? 'opacity-50' : ''}>
                          <td className="py-2 px-2 text-center">
                            <input
                              type="checkbox"
                              checked={row.selected}
                              onChange={(e) =>
                                setRows((prev) =>
                                  prev.map((r, i) => (i === idx ? { ...r, selected: e.target.checked } : r))
                                )
                              }
                            />
                          </td>
                          <td className="py-2 px-3">
                            <div className="font-semibold text-on-surface">{row.extractedName}</div>
                            <div className="text-[11px] text-outline">
                              {[row.extractedDosage, row.usageInstructions].filter(Boolean).join(' • ') || '—'}
                            </div>
                          </td>
                          <td className="py-2 px-3">
                            <select
                              value={row.selectedDrugId}
                              onChange={(e) => {
                                const nextId = Number(e.target.value);
                                setRows((prev) =>
                                  prev.map((r, i) =>
                                    i === idx ? { ...r, selectedDrugId: nextId, selected: nextId > 0 } : r
                                  )
                                );
                              }}
                              className="w-full h-8 px-2 rounded border border-input-border bg-surface-lowest text-xs"
                            >
                              <option value={0}>-- Chưa khớp (chọn thủ công) --</option>
                              {drugs.map((d) => (
                                <option key={d.drugId} value={d.drugId} disabled={d.totalAvailableStock <= 0}>
                                  {d.drugCode} - {d.drugName} ({formatVnd(d.listPrice)} | Tồn: {d.totalAvailableStock})
                                </option>
                              ))}
                            </select>
                            {chosenDrug && chosenDrug.totalAvailableStock <= 0 && (
                              <div className="text-[11px] text-error mt-0.5">Thuốc đã hết tồn kho</div>
                            )}
                          </td>
                          <td className="py-2 px-2 text-center">
                            <input
                              type="number"
                              min={1}
                              max={chosenDrug?.totalAvailableStock || 999}
                              value={row.quantity}
                              onChange={(e) => {
                                const val = Math.max(1, Number(e.target.value) || 1);
                                setRows((prev) => prev.map((r, i) => (i === idx ? { ...r, quantity: val } : r)));
                              }}
                              className="w-16 h-8 px-2 rounded border border-input-border text-center font-mono-data"
                            />
                          </td>
                          <td className="py-2 px-2 text-center">
                            <StatusBadge
                              label={
                                row.matchConfidence === 'Exact' || row.matchConfidence === 'High'
                                  ? 'Khớp cao'
                                  : row.matchConfidence === 'Medium'
                                    ? 'Gợi ý'
                                    : 'Chưa khớp'
                              }
                              tone={
                                row.matchConfidence === 'Exact' || row.matchConfidence === 'High'
                                  ? 'safe'
                                  : row.matchConfidence === 'Medium'
                                    ? 'warning'
                                    : 'danger'
                              }
                            />
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-2 border-t border-border-hairline">
              <button
                type="button"
                onClick={onClose}
                className="h-9 px-4 rounded-md border border-border-hairline bg-surface-low text-xs font-semibold cursor-pointer"
              >
                Đóng
              </button>
              <button
                type="button"
                onClick={handleApply}
                className="inline-flex items-center gap-1.5 h-9 px-4 rounded-md bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold cursor-pointer"
              >
                <CheckCircle2 className="w-4 h-4" />
                <span>Nạp vào giỏ hàng POS</span>
              </button>
            </div>
          </div>
        )}
      </div>
    </Modal>
  );
}
