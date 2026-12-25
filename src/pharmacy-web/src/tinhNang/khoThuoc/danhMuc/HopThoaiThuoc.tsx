import { Layers, Lock, Sparkles, Unlock } from 'lucide-react';
import { gopLop } from '../../../thuVien/gopLop';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import { NhanTrangThai } from '../../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { sinhMaVachEan13 } from './kieuDanhMuc';
import type { useDanhMucThuoc } from './useDanhMucThuoc';

type TrangThaiDanhMucThuoc = ReturnType<typeof useDanhMucThuoc>;

export function HopThoaiThuoc({ trangThai }: { trangThai: TrangThaiDanhMucThuoc }) {
  const {
    coQuyenSua,
    tabDangChon,
    datTabDangChon,
    idDangChon,
    maThuoc,
    datMaThuoc,
    tenThuoc,
    datTenThuoc,
    maVach,
    datMaVach,
    hoatChat,
    datHoatChat,
    donViTinh,
    datDonViTinh,
    giaNiemYet,
    datGiaNiemYet,
    dinhMucTonToiThieu,
    datDinhMucTonToiThieu,
    duocPhepDoiTra,
    datDuocPhepDoiTra,
    dangHoatDongDangChon,
    laThuocKeDon,
    datLaThuocKeDon,
    soDangKy,
    datSoDangKy,
    dangBaoChe,
    datDangBaoChe,
    hamLuong,
    datHamLuong,
    nhaSanXuat,
    datNhaSanXuat,
    dieuKienBaoQuan,
    datDieuKienBaoQuan,
    loiBieuMau,
    datLoiBieuMau,
    dangMoHopThoaiBieuMau,
    datDangMoHopThoaiBieuMau,
    datDangMoHopThoaiDonVi,
    thaoTacLuu,
    thaoTacDoiTrangThai,
  } = trangThai;

  return (
    <HopThoai
      dangMo={dangMoHopThoaiBieuMau}
      khiDong={() => datDangMoHopThoaiBieuMau(false)}
      tieuDe={idDangChon ? 'Sửa thông tin thuốc' : 'Thêm thuốc mới'}
      lopChieuRongToiDa="max-w-2xl"
      noiDung={
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-1 p-1 rounded-xl bg-surface-low border border-border-hairline">
            {(
              [
                { ma: 'chung', nhan: 'Thông tin chung' },
                { ma: 'gpp', nhan: 'Thông tin GPP' },
              ] as const
            ).map((tab) => (
              <button
                key={tab.ma}
                type="button"
                onClick={() => datTabDangChon(tab.ma)}
                className={gopLop(
                  'h-9 px-3 rounded-lg text-sm font-semibold transition-all cursor-pointer truncate',
                  tabDangChon === tab.ma
                    ? 'bg-surface-lowest text-primary shadow-sm border border-border-hairline'
                    : 'text-outline hover:text-on-surface'
                )}
              >
                {tab.nhan}
              </button>
            ))}
          </div>

          <BieuNguLoiBieuMau thongBao={loiBieuMau} />

          {tabDangChon === 'chung' && (
            <div className="space-y-3.5">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Mã thuốc *</label>
                  <input
                    type="text"
                    disabled={Boolean(idDangChon) || !coQuyenSua}
                    value={maThuoc}
                    onChange={(suKien) => datMaThuoc(suKien.target.value)}
                    placeholder="TH015"
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data disabled:bg-surface-low"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">ĐVT cơ bản *</label>
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={donViTinh}
                    onChange={(suKien) => datDonViTinh(suKien.target.value)}
                    placeholder="Hộp / Chai / Viên"
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Tên thuốc *</label>
                <input
                  type="text"
                  disabled={!coQuyenSua}
                  value={tenThuoc}
                  onChange={(suKien) => datTenThuoc(suKien.target.value)}
                  placeholder="Nhập tên thuốc..."
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                />
              </div>

              <div>
                <label className="block text-sm font-semibold mb-1.5 text-on-surface">Mã vạch</label>
                <div className="flex gap-1.5">
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={maVach}
                    onChange={(suKien) => datMaVach(suKien.target.value)}
                    placeholder="8934567890123"
                    className="flex-1 h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data focus:border-primary focus:ring-2 focus:ring-primary/15 outline-none transition-all"
                  />
                  {coQuyenSua && (
                    <button
                      type="button"
                      onClick={() => datMaVach(sinhMaVachEan13())}
                      title="Tự sinh mã vạch EAN-13"
                      className="h-10 px-3 rounded-lg bg-secondary-fixed text-primary text-xs font-semibold inline-flex items-center gap-1 hover:opacity-90 cursor-pointer shrink-0"
                    >
                      <Sparkles className="w-3.5 h-3.5" />
                      <span>Tự sinh</span>
                    </button>
                  )}
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hoạt chất chính *</label>
                <input
                  type="text"
                  disabled={!coQuyenSua}
                  value={hoatChat}
                  onChange={(suKien) => datHoatChat(suKien.target.value)}
                  placeholder="Nhập hoạt chất chính..."
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Giá niêm yết *</label>
                  <input
                    type="number"
                    min={0}
                    disabled={!coQuyenSua}
                    value={giaNiemYet}
                    onChange={(suKien) => datGiaNiemYet(suKien.target.value)}
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Tồn tối thiểu *</label>
                  <input
                    type="number"
                    min={0}
                    step={1}
                    disabled={!coQuyenSua}
                    value={dinhMucTonToiThieu}
                    onChange={(suKien) => datDinhMucTonToiThieu(suKien.target.value)}
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                  />
                </div>
              </div>

              {idDangChon !== null && (
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Trạng thái</label>
                  <div className="h-10 flex items-center">
                    <NhanTrangThai
                      nhan={dangHoatDongDangChon ? 'Hoạt động' : 'Đã khóa'}
                      sacThai={dangHoatDongDangChon ? 'safe' : 'neutral'}
                    />
                  </div>
                </div>
              )}

              <label className="inline-flex items-center gap-2 text-sm text-on-surface cursor-pointer pt-1">
                <input
                  type="checkbox"
                  disabled={!coQuyenSua}
                  checked={duocPhepDoiTra}
                  onChange={(suKien) => datDuocPhepDoiTra(suKien.target.checked)}
                />
                <span>Cho phép trả hàng</span>
              </label>
            </div>
          )}

          {tabDangChon === 'gpp' && (
            <div className="space-y-3.5">
              <div className="p-3 rounded-lg bg-surface-low border border-border-hairline">
                <label className="inline-flex items-center gap-2 text-sm font-medium text-on-surface cursor-pointer">
                  <input
                    type="checkbox"
                    disabled={!coQuyenSua}
                    checked={laThuocKeDon}
                    onChange={(suKien) => datLaThuocKeDon(suKien.target.checked)}
                  />
                  <span>Thuốc kê đơn</span>
                </label>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Số đăng ký</label>
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={soDangKy}
                    onChange={(suKien) => datSoDangKy(suKien.target.value)}
                    placeholder="VD: VD-12345-21"
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm font-mono-data"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Dạng bào chế</label>
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={dangBaoChe}
                    onChange={(suKien) => datDangBaoChe(suKien.target.value)}
                    placeholder="Viên nén, Hỗn dịch..."
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hàm lượng</label>
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={hamLuong}
                    onChange={(suKien) => datHamLuong(suKien.target.value)}
                    placeholder="500mg, 250mg/5ml..."
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold mb-1.5 text-on-surface">Hãng sản xuất</label>
                  <input
                    type="text"
                    disabled={!coQuyenSua}
                    value={nhaSanXuat}
                    onChange={(suKien) => datNhaSanXuat(suKien.target.value)}
                    placeholder="DHG Pharma, Sanofi..."
                    className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold mb-1.5 text-on-surface">Điều kiện bảo quản</label>
                <input
                  type="text"
                  disabled={!coQuyenSua}
                  value={dieuKienBaoQuan}
                  onChange={(suKien) => datDieuKienBaoQuan(suKien.target.value)}
                  placeholder="Nơi khô mát, dưới 30°C"
                  className="w-full h-10 px-3 rounded-lg border border-input-border text-sm"
                />
              </div>

              <div className="border-t border-surface-container pt-3 space-y-2.5">
                <div className="flex items-center justify-between">
                  <h4 className="text-xs font-bold text-on-surface">Quy đổi đơn vị tính đa cấp</h4>
                  {idDangChon !== null && <span className="text-xs text-outline">ĐVT gốc: {donViTinh || '—'}</span>}
                </div>

                {idDangChon === null ? (
                  <div className="p-3.5 rounded-xl bg-surface-low border border-border-hairline text-sm text-outline">
                    Vui lòng lưu thuốc mới trước để cấu hình bảng đơn vị quy đổi.
                  </div>
                ) : (
                  <button
                    type="button"
                    onClick={() => {
                      datDangMoHopThoaiBieuMau(false);
                      datDangMoHopThoaiDonVi(true);
                    }}
                    className="w-full h-11 px-4 rounded-xl border border-primary/40 bg-secondary-fixed/50 text-primary text-base font-semibold inline-flex items-center justify-center gap-2 hover:bg-secondary-fixed active:scale-[0.99] transition-all cursor-pointer"
                  >
                    <Layers className="w-4 h-4" />
                    <span>Mở bảng quy đổi đơn vị</span>
                  </button>
                )}
              </div>
            </div>
          )}

          {coQuyenSua && (
            <div className="flex gap-2.5 pt-2 border-t border-surface-container">
              <button
                type="button"
                disabled={thaoTacLuu.isPending}
                onClick={() => {
                  datLoiBieuMau(null);
                  thaoTacLuu.mutate();
                }}
                className="btn-primary-gradient btn-shine flex-1 h-11 rounded-xl text-white text-base font-semibold cursor-pointer disabled:opacity-60 active:scale-[0.98]"
              >
                {thaoTacLuu.isPending ? 'Đang lưu...' : idDangChon ? 'Lưu cập nhật' : 'Thêm thuốc'}
              </button>
              {idDangChon && (
                <button
                  type="button"
                  disabled={thaoTacDoiTrangThai.isPending || thaoTacLuu.isPending}
                  onClick={() => thaoTacDoiTrangThai.mutate({ id: idDangChon, trangThaiTiepTheo: !dangHoatDongDangChon })}
                  className="h-11 px-4 rounded-xl border border-input-border hover:border-primary text-sm font-semibold inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-60 active:scale-[0.98] transition-all"
                >
                  {dangHoatDongDangChon ? <Lock className="w-4 h-4 text-error" /> : <Unlock className="w-4 h-4 text-tertiary" />}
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
