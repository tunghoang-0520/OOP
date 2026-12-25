import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import type { NguoiDungDto } from './kieuNguoiDung';

interface ThuocTinhHopThoaiNguoiDung {
  nguoiCanDatLaiMk: NguoiDungDto | null;
  matKhauDatLaiMoi: string;
  dangDatLaiMk?: boolean;
  khiThayDoiMatKhauDatLaiMoi: (giaTri: string) => void;
  khiDongDatLaiMk: () => void;
  khiXacNhanDatLaiMk: () => void;
  nguoiCanXoa: NguoiDungDto | null;
  dangXoa: boolean;
  khiDongXoa: () => void;
  khiXacNhanXoa: (nguoi: NguoiDungDto) => void;
  anhXemTruoc: { url: string; tieuDe: string } | null;
  khiDongXemTruoc: () => void;
}

export function HopThoaiNguoiDung({
  nguoiCanDatLaiMk,
  matKhauDatLaiMoi,
  dangDatLaiMk = false,
  khiThayDoiMatKhauDatLaiMoi,
  khiDongDatLaiMk,
  khiXacNhanDatLaiMk,
  nguoiCanXoa,
  dangXoa,
  khiDongXoa,
  khiXacNhanXoa,
  anhXemTruoc,
  khiDongXemTruoc,
}: ThuocTinhHopThoaiNguoiDung) {
  return (
    <>
      <HopThoai
        dangMo={Boolean(nguoiCanDatLaiMk)}
        khiDong={khiDongDatLaiMk}
        tieuDe={`Đặt lại mật khẩu: ${nguoiCanDatLaiMk?.tenDangNhap}`}
        lopChieuRongToiDa="max-w-sm"
        noiDung={
          <div className="space-y-3">
            <input
              type="password"
              value={matKhauDatLaiMoi}
              onChange={(suKien) => khiThayDoiMatKhauDatLaiMoi(suKien.target.value)}
              placeholder="Nhập mật khẩu mới (≥ 6 ký tự)..."
              className="w-full h-9 px-3 rounded border border-input-border text-xs"
            />
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={khiDongDatLaiMk}
                className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="button"
                disabled={dangDatLaiMk}
                onClick={khiXacNhanDatLaiMk}
                className="h-8 px-4 rounded bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {dangDatLaiMk ? 'Đang xử lý...' : 'Xác nhận đặt lại'}
              </button>
            </div>
          </div>
        }
      />

      <HopThoai
        dangMo={Boolean(nguoiCanXoa)}
        khiDong={khiDongXoa}
        tieuDe={`Xóa tài khoản: ${nguoiCanXoa?.tenDangNhap}`}
        lopChieuRongToiDa="max-w-sm"
        noiDung={
          <div className="space-y-3">
            <p className="text-xs text-on-surface-variant">
              Bạn có chắc chắn muốn xóa tài khoản{' '}
              <span className="font-semibold text-on-surface">{nguoiCanXoa?.hoTen}</span> (@
              {nguoiCanXoa?.tenDangNhap})? Hành động này không thể hoàn tác.
            </p>
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={khiDongXoa}
                className="h-8 px-3 rounded border border-input-border text-xs cursor-pointer"
              >
                Hủy
              </button>
              <button
                type="button"
                disabled={dangXoa}
                onClick={() => nguoiCanXoa && khiXacNhanXoa(nguoiCanXoa)}
                className="h-8 px-4 rounded bg-error text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
              >
                {dangXoa ? 'Đang xóa...' : 'Xác nhận Xóa'}
              </button>
            </div>
          </div>
        }
      />

      <HopThoai
        dangMo={Boolean(anhXemTruoc)}
        khiDong={khiDongXemTruoc}
        tieuDe={anhXemTruoc?.tieuDe || 'Ảnh bằng cấp / chứng chỉ'}
        lopChieuRongToiDa="max-w-2xl"
        noiDung={
          anhXemTruoc ? (
            <div className="flex flex-col items-center gap-3">
              <div className="w-full max-h-[70vh] overflow-auto rounded-lg border border-border-hairline bg-surface-low flex items-center justify-center p-2">
                <img
                  src={anhXemTruoc.url}
                  alt={anhXemTruoc.tieuDe}
                  className="max-w-full max-h-[65vh] object-contain rounded"
                />
              </div>
              <div className="w-full flex justify-end">
                <button
                  type="button"
                  onClick={khiDongXemTruoc}
                  className="h-8 px-4 rounded border border-input-border text-xs font-medium cursor-pointer"
                >
                  Đóng
                </button>
              </div>
            </div>
          ) : null
        }
      />
    </>
  );
}
