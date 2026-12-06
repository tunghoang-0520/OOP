export interface CameraErrorInfo {
  title: string;
  hints: string[];
}

export function getCameraErrorInfo(err: unknown): CameraErrorInfo {
  if (typeof window !== 'undefined' && !window.isSecureContext) {
    return {
      title: 'Trình duyệt chặn Camera do kết nối chưa bảo mật (HTTP)',
      hints: [
        'Hãy truy cập ứng dụng qua địa chỉ localhost hoặc HTTPS để trình duyệt cho phép bật Webcam.',
        'Hoặc chuyển sang tab "Tải ảnh lên" (hỗ trợ kéo thả và dán ảnh bằng Ctrl+V).',
      ],
    };
  }

  const name = err instanceof DOMException || err instanceof Error ? err.name : '';
  const message = err instanceof Error ? err.message : String(err ?? '');

  if (
    name === 'NotAllowedError' ||
    name === 'PermissionDeniedError' ||
    /permission denied|not allowed|permission dismissed/i.test(message)
  ) {
    return {
      title: 'Không thể mở Camera: Trình duyệt đang từ chối quyền truy cập',
      hints: [
        'Bấm vào biểu tượng ổ khóa hoặc camera ở góc trái thanh địa chỉ trình duyệt → chọn "Cho phép" (Allow) cho Camera, sau đó bấm "Thử lại".',
        'Kiểm tra Windows Settings → Privacy & security → Camera: đảm bảo đã bật quyền truy cập Camera cho trình duyệt.',
        'Nếu máy không có Webcam hoặc chưa muốn cấp quyền, bạn có thể chuyển sang tab "Tải ảnh lên" (hỗ trợ dán ảnh bằng Ctrl+V).',
      ],
    };
  }

  if (
    name === 'NotFoundError' ||
    name === 'DevicesNotFoundError' ||
    /requested device not found|no.*camera|no.*device/i.test(message)
  ) {
    return {
      title: 'Không tìm thấy Camera / Webcam trên thiết bị',
      hints: [
        'Kiểm tra lại kết nối Webcam hoặc driver camera trên máy.',
        'Bạn vẫn có thể chuyển sang tab "Tải ảnh lên" hoặc nhấn Ctrl+V để dán ảnh.',
      ],
    };
  }

  if (
    name === 'NotReadableError' ||
    name === 'TrackStartError' ||
    /could not start video source|in use|already in use/i.test(message)
  ) {
    return {
      title: 'Camera đang bận hoặc bị ứng dụng khác chiếm dụng',
      hints: [
        'Hãy đóng các ứng dụng hoặc tab trình duyệt khác đang dùng Webcam (Zoom, Teams, Meet, OBS...) rồi bấm "Thử lại".',
      ],
    };
  }

  return {
    title: message ? `Không thể mở Camera: ${message}` : 'Không có quyền truy cập Camera.',
    hints: [
      'Kiểm tra lại quyền Camera của trình duyệt hoặc chuyển sang tab "Tải ảnh lên" để tiếp tục.',
    ],
  };
}
