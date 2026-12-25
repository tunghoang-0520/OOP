import { AlertTriangle, Lock, Unlock } from 'lucide-react';
import { dinhDangTienVnd } from '../../../thuVien/dinhDang';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import { NhanTrangThai } from '../../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';

interface ThuocTinhHopThoaiNhaCungCap {
  dangMo: boolean;
  khiDong: () => void;
  coQuyenSua: boolean;
  idDangChon: number | null;
  loiBieuMau: string | null;
  congNoDangChon: number;
  dangHoatDongDangChon: boolean;
  maNhaCungCap: string;
  khiDoiMaNhaCungCap: (giaTri: string) => void;
  maSoThue: string;
  khiDoiMaSoThue: (giaTri: string) => void;
  tenNhaCungCap: string;
  khiDoiTenNhaCungCap: (giaTri: string) => void;
  nguoiLienHe: string;
  khiDoiNguoiLienHe: (giaTri: string) => void;
  soDienThoai: string;
  khiDoiSoDienThoai: (giaTri: string) => void;
  email: string;
  khiDoiEmail: (giaTri: string) => void;
  diaChi: string;
  khiDoiDiaChi: (giaTri: string) => void;
  dangLuu: boolean;
  khiLuu: () => void;
  khiDoiTrangThai: () => void;
}

export function HopThoaiNhaCungCap(thuocTinh: ThuocTinhHopThoaiNhaCungCap) {
  const {
    dangMo,
    khiDong,
    coQuyenSua,
    idDangChon,
    loiBieuMau,
    congNoDangChon,
    dangHoatDongDangChon,
    maNhaCungCap,
    khiDoiMaNhaCungCap,
    maSoThue,
    khiDoiMaSoThue,
    tenNhaCungCap,
    khiDoiTenNhaCungCap,
    nguoiLienHe,
    khiDoiNguoiLienHe,
    soDienThoai,
    khiDoiSoDienThoai,
    email,
    khiDoiEmail,
    diaChi,
    khiDoiDiaChi,
    dangLuu,
    khiLuu,
    khiDoiTrangThai,
  } = thuocTinh;

  return (
    <HopThoai
      dangMo={dangMo}
      khiDong={khiDong}
      tieuDe={idDangChon ? 'Sửa nhà cung cấp' : 'Thêm nhà cung cấp'}
      lopChieuRongToiDa="max-w-xl"
      noiDung={
        <div className="space-y-4">
          <BieuNguLoiBieuMau thongBao={loiBieuMau} />

          {idDangChon && congNoDangChon > 0 && (
            <div className="p-3 rounded-xl border text-sm flex items-start gap-2.5 bg-amber-50 border-amber-200 text-amber-800">
              <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
              <div className="font-semibold">
                Công nợ hiện tại: {dinhDangTienVnd(congNoDangChon)}
              </div>
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã NCC *</label>
              <input
                type="text"
                disabled={Boolean(idDangChon) || !coQuyenSua}
                value={maNhaCungCap}
                onChange={(suKien) => khiDoiMaNhaCungCap(suKien.target.value)}
                placeholder="NCC001"
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã số thuế</label>
              <input
                type="text"
                disabled={!coQuyenSua}
                value={maSoThue}
                onChange={(suKien) => khiDoiMaSoThue(suKien.target.value)}
                placeholder="Nhập MST..."
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Tên nhà cung cấp *</label>
            <input
              type="text"
              disabled={!coQuyenSua}
              value={tenNhaCungCap}
              onChange={(suKien) => khiDoiTenNhaCungCap(suKien.target.value)}
              placeholder="Nhập tên nhà cung cấp..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Người liên hệ</label>
            <input
              type="text"
              disabled={!coQuyenSua}
              value={nguoiLienHe}
              onChange={(suKien) => khiDoiNguoiLienHe(suKien.target.value)}
              placeholder="Nhập tên người liên hệ..."
              className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Số điện thoại</label>
              <input
                type="tel"
                disabled={!coQuyenSua}
                value={soDienThoai}
                onChange={(suKien) => khiDoiSoDienThoai(suKien.target.value)}
                placeholder="Nhập SĐT..."
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
            <div>
              <label className="block text-sm font-semibold mb-1.5 text-on-surface">Email</label>
              <input
                type="email"
                disabled={!coQuyenSua}
                value={email}
                onChange={(suKien) => khiDoiEmail(suKien.target.value)}
                placeholder="ten@nhathuoc.vn"
                className="w-full h-11 px-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold mb-1.5 text-on-surface">Địa chỉ</label>
            <textarea
              rows={2}
              disabled={!coQuyenSua}
              value={diaChi}
              onChange={(suKien) => khiDoiDiaChi(suKien.target.value)}
              placeholder="Nhập địa chỉ..."
              className="w-full p-3 rounded-lg border border-input-border text-base focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
            />
          </div>

          {idDangChon && (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Công nợ</label>
                <input
                  type="text"
                  disabled
                  value={dinhDangTienVnd(congNoDangChon)}
                  className="w-full h-11 px-3 rounded-lg border border-input-border text-base font-mono-data disabled:bg-surface-low"
                />
              </div>
              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Trạng thái</label>
                <div className="h-11 flex items-center">
                  <NhanTrangThai
                    nhan={dangHoatDongDangChon ? 'Hoạt động' : 'Đã khóa'}
                    sacThai={dangHoatDongDangChon ? 'safe' : 'neutral'}
                  />
                </div>
              </div>
            </div>
          )}

          {coQuyenSua && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={dangLuu}
                onClick={khiLuu}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {dangLuu ? 'Đang lưu...' : idDangChon ? 'Lưu cập nhật' : 'Thêm nhà cung cấp'}
              </button>
              {idDangChon && (
                <button
                  type="button"
                  disabled={dangLuu}
                  onClick={khiDoiTrangThai}
                  className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
                >
                  {dangHoatDongDangChon ? (
                    <Lock className="w-4 h-4 text-error" />
                  ) : (
                    <Unlock className="w-4 h-4 text-tertiary" />
                  )}
                  <span>{dangHoatDongDangChon ? 'Khóa' : 'Mở'}</span>
                </button>
              )}
            </div>
          )}
        </div>
      }
    />
  );
}
