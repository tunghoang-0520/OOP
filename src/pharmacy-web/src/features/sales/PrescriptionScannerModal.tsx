import { Modal } from '../../components/ui/Modal';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';
import { ScannerCaptureStep } from './scanner/ScannerCaptureStep';
import { ScannerReviewStep } from './scanner/ScannerReviewStep';
import { usePrescriptionScanner } from './scanner/usePrescriptionScanner';
import type { CatalogDrugOption, ScannedCartItem } from './scanner/scannerTypes';

export type { CatalogDrugOption, ScannedCartItem };

interface PrescriptionScannerModalProps {
  open: boolean;
  onClose: () => void;
  drugs: CatalogDrugOption[];
  onApplyToCart: (items: ScannedCartItem[], summaryNote?: string) => void;
}

export function PrescriptionScannerModal({
  open,
  onClose,
  drugs,
  onApplyToCart,
}: PrescriptionScannerModalProps) {
  const sc = usePrescriptionScanner({ open, onClose, drugs, onApplyToCart });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={sc.step === 'capture' ? 'Quét Đơn thuốc bằng AI / Mã QR' : 'Đối chiếu & Xác nhận Đơn thuốc'}
      maxWidthClass="max-w-5xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={sc.error} />

        {sc.step === 'capture' ? (
          <ScannerCaptureStep
            captureTab={sc.captureTab}
            onTabChange={sc.setCaptureTab}
            loading={sc.loading}
            fileInputRef={sc.fileInputRef}
            videoRef={sc.videoRef}
            cameraError={sc.cameraError}
            cameraReady={sc.cameraReady}
            onRetryCamera={sc.retryCamera}
            onProcessImage={(blob, name) => void sc.processImageBlob(blob, name)}
            onCaptureFrame={sc.handleCaptureCameraFrame}
          />
        ) : (
          <ScannerReviewStep
            scanResult={sc.scanResult}
            imagePreviewUrl={sc.imagePreviewUrl}
            rows={sc.rows}
            setRows={sc.setRows}
            drugs={drugs}
            drugMap={sc.drugMap}
            onRescan={() => {
              sc.setStep('capture');
              sc.setError(null);
            }}
            onClose={onClose}
            onApply={sc.handleApply}
          />
        )}
      </div>
    </Modal>
  );
}
