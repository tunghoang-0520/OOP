import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import jsQR from 'jsqr';
import { toast } from 'sonner';
import { apiPost, apiPostForm, ApiError } from '../../../lib/apiClient';
import { getCameraErrorInfo, type CameraErrorInfo } from '../../../lib/cameraUtils';
import type {
  CaptureTab,
  CatalogDrugOption,
  EditableScanRow,
  PrescriptionScanResultDto,
  ScannedCartItem,
} from './scannerTypes';

interface UsePrescriptionScannerParams {
  open: boolean;
  onClose: () => void;
  drugs: CatalogDrugOption[];
  onApplyToCart: (items: ScannedCartItem[], summaryNote?: string) => void;
}

export function usePrescriptionScanner({
  open,
  onClose,
  drugs,
  onApplyToCart,
}: UsePrescriptionScannerParams) {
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
  const loadingRef = useRef(loading);
  loadingRef.current = loading;
  const [cameraError, setCameraError] = useState<CameraErrorInfo | null>(null);
  const [cameraReady, setCameraReady] = useState(false);
  const [cameraRetryKey, setCameraRetryKey] = useState(0);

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
    if (!open) resetAll();
  }, [open, resetAll]);

  useEffect(() => () => stopCamera(), [stopCamera]);

  const applyResultToReview = useCallback(
    (res: PrescriptionScanResultDto) => {
      setScanResult(res);
      setRows(
        res.items.map((item, idx) => {
          const matchedId = item.matchedDrugId || 0;
          const matchedDrug = matchedId > 0 ? drugMap.get(matchedId) : undefined;
          const hasStock = Boolean(matchedDrug && matchedDrug.totalAvailableStock > 0);
          return {
            key: `${idx}-${item.extractedName}`,
            extractedName: item.extractedName,
            extractedDosage: item.extractedDosage,
            usageInstructions: item.usageInstructions,
            selectedDrugId: matchedId,
            quantity: Math.max(1, item.quantity),
            selected: hasStock,
            matchConfidence: item.matchConfidence,
            matchReason: item.matchReason,
            extractedQuantity: Math.max(1, item.extractedQuantity ?? item.quantity),
            extractedUnit: item.extractedUnit ?? null,
            conversionNote: item.conversionNote ?? null,
          };
        })
      );
      setStep('review');
    },
    [drugMap]
  );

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
        setError(
          e instanceof ApiError || e instanceof Error ? e.message : 'Không thể phân tích mã QR.'
        );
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
        if (detectedQr) fd.append('extractedQrText', detectedQr);

        const res = await apiPostForm<PrescriptionScanResultDto>(
          '/api/sales/scan-prescription-image',
          fd
        );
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
        setError(
          e instanceof ApiError || e instanceof Error
            ? e.message
            : 'Không thể quét ảnh đơn thuốc.'
        );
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

  // Mở/đóng Webcam và tự động quét QR mỗi frame
  useEffect(() => {
    if (!open || step !== 'capture' || captureTab !== 'camera') {
      stopCamera();
      return;
    }

    let cancelled = false;
    setCameraError(null);

    const requestStream = async () => {
      try {
        return await navigator.mediaDevices.getUserMedia({
          video: { facingMode: 'environment', width: { ideal: 1280 }, height: { ideal: 720 } },
          audio: false,
        });
      } catch (err) {
        const name = err instanceof DOMException || err instanceof Error ? err.name : '';
        if (name === 'OverconstrainedError' || name === 'ConstraintNotSatisfiedError') {
          return navigator.mediaDevices.getUserMedia({ video: true, audio: false });
        }
        throw err;
      }
    };

    const startCamera = async () => {
      if (!navigator.mediaDevices?.getUserMedia) {
        setCameraError(
          getCameraErrorInfo(new Error('Trình duyệt không hỗ trợ truy cập Camera/Webcam.'))
        );
        return;
      }

      try {
        const stream = await requestStream();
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
              if (qr?.data && !loadingRef.current) {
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
        if (!cancelled) setCameraError(getCameraErrorInfo(err));
      }
    };

    void startCamera();

    return () => {
      cancelled = true;
      stopCamera();
    };
  }, [open, step, captureTab, cameraRetryKey, stopCamera, handleParseQrText]);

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
    const skippedNames: string[] = [];
    const cappedNames: string[] = [];

    for (const row of rows) {
      if (!row.selected) continue;
      if (!row.selectedDrugId) {
        skippedNames.push(row.extractedName);
        continue;
      }
      const drug = drugMap.get(row.selectedDrugId);
      if (!drug || drug.totalAvailableStock <= 0) {
        skippedNames.push(drug?.drugName || row.extractedName);
        continue;
      }

      const requestedQty = Math.max(1, row.quantity);
      const finalQty = Math.min(requestedQty, drug.totalAvailableStock);
      if (finalQty < requestedQty) {
        cappedNames.push(`${drug.drugName} (${requestedQty} → ${finalQty})`);
      }
      chosen.push({ drug, quantity: finalQty });
    }

    if (chosen.length === 0) {
      setError('Chưa có thuốc hợp lệ nào được chọn (hoặc thuốc đã hết tồn kho).');
      return;
    }

    if (skippedNames.length > 0) {
      toast.warning(
        `Bỏ qua ${skippedNames.length} thuốc chưa khớp hoặc hết tồn kho: ${skippedNames.join(', ')}`
      );
    }
    if (cappedNames.length > 0) {
      toast.info(`Đã điều chỉnh số lượng theo tồn kho tối đa: ${cappedNames.join(', ')}`);
    }

    const noteParts = [
      scanResult?.prescribingDoctor ? `BS: ${scanResult.prescribingDoctor}` : '',
      scanResult?.medicalFacility ? `CSYT: ${scanResult.medicalFacility}` : '',
      scanResult?.diagnosis ? `CĐ: ${scanResult.diagnosis}` : '',
    ].filter(Boolean);

    onApplyToCart(
      chosen,
      noteParts.length > 0 ? `Đơn quét (${noteParts.join(' | ')})` : undefined
    );
    onClose();
  };

  return {
    step,
    setStep,
    captureTab,
    setCaptureTab,
    loading,
    error,
    setError,
    imagePreviewUrl,
    scanResult,
    rows,
    setRows,
    drugMap,
    videoRef,
    fileInputRef,
    cameraError,
    cameraReady,
    retryCamera: () => setCameraRetryKey((k) => k + 1),
    processImageBlob,
    handleCaptureCameraFrame,
    handleApply,
  };
}
