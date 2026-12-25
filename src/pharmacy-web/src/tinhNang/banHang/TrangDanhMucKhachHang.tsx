import { useState, type CSSProperties } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Lock, Plus, Search, Unlock } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, guiPatchApi, guiPostApi, guiPutApi, LoiApi } from '../../thuVien/khachHangApi';
import { dinhDangSo, type HangKhachHang } from '../../thuVien/dinhDang';
import { BangDuLieu, type CotBangDuLieu } from '../../thanhPhan/giaoDien/BangDuLieu';
import { HopThoai } from '../../thanhPhan/giaoDien/HopThoai';
import { NhanTrangThai, type SacThaiNhan } from '../../thanhPhan/giaoDien/NhanTrangThai';
import { BieuNguLoiBieuMau } from '../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import { useXacThuc } from '../../nguCanh/NguCanhXacThuc';

interface KhachHangDto {
  id: number;
  maKhachHang: string;
  hoTen: string;
  soDienThoai: string | null;
  diemTichLuy: number;
  hangKhachHang: HangKhachHang;
  ghiChuDiUng: string | null;
  dangHoatDong: boolean;
}

function layThongTinHang(hang: HangKhachHang): { nhan: string; sacThai: SacThaiNhan } {
  switch (hang) {
    case 'Bac':
      return { nhan: 'Bạc', sacThai: 'mint' };
    case 'Vang':
      return { nhan: 'Vàng', sacThai: 'warning' };
    case 'VIP':
      return { nhan: 'VIP', sacThai: 'safe' };
    case 'CoBan':
    default:
      return { nhan: 'Thường', sacThai: 'neutral' };
  }
}

export function TrangDanhMucKhachHang() {
  const { coVaiTro } = useXacThuc();
  const coTheSua = coVaiTro('QuanTriVien', 'DuocSi');
  const boDemTruyVan = useQueryClient();
  const [dangMoHopThoai, setDangMoHopThoai] = useState(false);

  const [tuKhoa, setTuKhoa] = useState('');
  const [locHang, setLocHang] = useState<'' | HangKhachHang>('');
  const [baoGomDaKhoa, setBaoGomDaKhoa] = useState(false);

  const [idDangChon, setIdDangChon] = useState<number | null>(null);
  const [maKhachHang, setMaKhachHang] = useState('');
  const [hoTen, setHoTen] = useState('');
  const [soDienThoai, setSoDienThoai] = useState('');
  const [ghiChuDiUng, setGhiChuDiUng] = useState('');
  const [diemDangChon, setDiemDangChon] = useState(0);
  const [hangDangChon, setHangDangChon] = useState<HangKhachHang>('CoBan');
  const [trangThaiHoatDongDangChon, setTrangThaiHoatDongDangChon] = useState(true);
  const [loiBieuMau, setLoiBieuMau] = useState<string | null>(null);

  const { data: danhSachKhachHang = [], isLoading: dangTai } = useQuery({
    queryKey: ['customers', tuKhoa, locHang, baoGomDaKhoa],
    queryFn: () => {
      const thamSo = new URLSearchParams();
      if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
      if (locHang) thamSo.set('hang', locHang);
      if (baoGomDaKhoa) thamSo.set('baoGomNgungHoatDong', 'true');
      return layApi<KhachHangDto[]>(`/api/khach-hang?${thamSo.toString()}`);
    },
  });

  const batDauTaoMoi = () => {
    setIdDangChon(null);
    setMaKhachHang('');
    setHoTen('');
    setSoDienThoai('');
    setGhiChuDiUng('');
    setDiemDangChon(0);
    setHangDangChon('CoBan');
    setTrangThaiHoatDongDangChon(true);
    setLoiBieuMau(null);
    setDangMoHopThoai(true);
  };

  const chonKhachHang = (khach: KhachHangDto) => {
    setIdDangChon(khach.id);
    setMaKhachHang(khach.maKhachHang);
    setHoTen(khach.hoTen);
    setSoDienThoai(khach.soDienThoai || '');
    setGhiChuDiUng(khach.ghiChuDiUng ?? '');
    setDiemDangChon(khach.diemTichLuy ?? 0);
    setHangDangChon(khach.hangKhachHang);
    setTrangThaiHoatDongDangChon(khach.dangHoatDong);
    setLoiBieuMau(null);
    setDangMoHopThoai(true);
  };

  const thaoTacLuu = useMutation({
    mutationFn: async () => {
      if (!hoTen.trim()) throw new Error('Họ tên khách hàng không được để trống.');
      if (!soDienThoai.trim()) throw new Error('Số điện thoại không được để trống.');

      if (!idDangChon) {
        const maTuDong = `KH-${Date.now().toString().slice(-6)}`;
        await guiPostApi('/api/khach-hang', {
          maKhachHang: maTuDong,
          hoTen: hoTen.trim(),
          soDienThoai: soDienThoai.trim(),
          ghiChuDiUng: ghiChuDiUng.trim() || null,
        });
        return;
      }

      await guiPutApi(`/api/khach-hang/${idDangChon}`, {
        hoTen: hoTen.trim(),
        soDienThoai: soDienThoai.trim(),
        ghiChuDiUng: ghiChuDiUng.trim(),
      });
    },
    onSuccess: () => {
      toast.success(idDangChon ? 'Cập nhật khách hàng thành công.' : 'Thêm khách hàng thành công.');
      boDemTruyVan.invalidateQueries({ queryKey: ['customers'] });
      setDangMoHopThoai(false);
    },
    onError: (loi) =>
      setLoiBieuMau(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi lưu khách hàng.'),
  });

  const thaoTacDoiTrangThai = useMutation({
    mutationFn: (duLieu: { id: number; trangThaiMoi: boolean }) =>
      guiPatchApi(`/api/khach-hang/${duLieu.id}/trang-thai`, { dangHoatDong: duLieu.trangThaiMoi }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khách hàng.');
      boDemTruyVan.invalidateQueries({ queryKey: ['customers'] });
      setTrangThaiHoatDongDangChon((giaTri) => !giaTri);
    },
    onError: (loi) => toast.error(loi instanceof LoiApi ? loi.message : 'Không thể đổi trạng thái.'),
  });

  const cacCot: CotBangDuLieu<KhachHangDto>[] = [
    {
      khoa: 'code',
      tieuDe: 'Mã KH',
      hienThi: (khach) => <span className="font-mono-data text-base font-bold text-primary">{khach.maKhachHang}</span>,
    },
    {
      khoa: 'name',
      tieuDe: 'Họ tên',
      hienThi: (khach) => (
        <div>
          <div className="text-base font-semibold text-on-surface">{khach.hoTen}</div>
          {khach.ghiChuDiUng && (
            <div className="text-xs font-medium text-error mt-0.5">Dị ứng: {khach.ghiChuDiUng}</div>
          )}
        </div>
      ),
    },
    {
      khoa: 'phone',
      tieuDe: 'Số điện thoại',
      hienThi: (khach) => <span className="font-mono-data text-sm text-on-surface-variant">{khach.soDienThoai || '—'}</span>,
    },
    {
      khoa: 'tier',
      tieuDe: 'Hạng thẻ',
      hienThi: (khach) => {
        const hang = layThongTinHang(khach.hangKhachHang);
        return <NhanTrangThai nhan={hang.nhan} sacThai={hang.sacThai} />;
      },
    },
    {
      khoa: 'points',
      tieuDe: 'Điểm',
      hienThi: (khach) => <span className="font-mono-data text-base font-bold">{dinhDangSo(khach.diemTichLuy)} điểm</span>,
    },
    {
      khoa: 'status',
      tieuDe: 'Trạng thái',
      hienThi: (khach) => (
        <NhanTrangThai
          nhan={khach.dangHoatDong ? 'Hoạt động' : 'Đã khóa'}
          sacThai={khach.dangHoatDong ? 'safe' : 'neutral'}
        />
      ),
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Khách hàng</h2>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {coTheSua && (
            <button
              type="button"
              onClick={batDauTaoMoi}
              className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
            >
              <Plus className="w-4 h-4" />
              <span>Thêm khách hàng</span>
            </button>
          )}
        </div>
      </div>

      <div
        className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap items-center gap-3 shadow-clinical animate-intro-reveal"
        style={{ '--stagger-delay': '40ms' } as CSSProperties}
      >
        <div className="relative flex-1 min-w-[240px]">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={tuKhoa}
            onChange={(suKien) => setTuKhoa(suKien.target.value)}
            placeholder="Tìm mã KH, SĐT, họ tên..."
            className="w-full h-9 pl-9 pr-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
          />
        </div>
        <select
          value={locHang}
          onChange={(suKien) => setLocHang(suKien.target.value as '' | HangKhachHang)}
          className="h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs text-on-surface transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none"
        >
          <option value="">Tất cả hạng</option>
          <option value="CoBan">Thường</option>
          <option value="Bac">Bạc</option>
          <option value="Vang">Vàng</option>
          <option value="VIP">VIP</option>
        </select>
        <label className="inline-flex items-center gap-2 text-xs font-medium text-on-surface-variant cursor-pointer">
          <input
            type="checkbox"
            checked={baoGomDaKhoa}
            onChange={(suKien) => setBaoGomDaKhoa(suKien.target.checked)}
          />
          <span>Đã khóa</span>
        </label>
      </div>

      <div className="animate-intro-reveal" style={{ '--stagger-delay': '80ms' } as CSSProperties}>
        <BangDuLieu
          cacCot={cacCot}
          duLieu={danhSachKhachHang}
          khoaDong={(khach) => khach.id}
          dangTai={dangTai}
          khiNhanDong={chonKhachHang}
          lopDong={(khach) => (idDangChon === khach.id && dangMoHopThoai ? 'bg-secondary-fixed/25' : '')}
        />
      </div>

      <HopThoai
        dangMo={dangMoHopThoai}
        khiDong={() => setDangMoHopThoai(false)}
        tieuDe={idDangChon ? 'Sửa khách hàng' : 'Thêm khách hàng'}
        lopChieuRongToiDa="max-w-lg"
        noiDung={
          <div className="space-y-4">
            <BieuNguLoiBieuMau thongBao={loiBieuMau} />

            {idDangChon && (
              <div>
                <label className="block text-[11px] font-semibold mb-1 text-on-surface">Mã khách hàng</label>
                <input
                  type="text"
                  disabled
                  value={maKhachHang}
                  className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low"
                />
              </div>
            )}

            <div>
              <label className="block text-[11px] font-semibold mb-1 text-on-surface">Họ tên *</label>
              <input
                type="text"
                disabled={!coTheSua}
                value={hoTen}
                onChange={(suKien) => setHoTen(suKien.target.value)}
                placeholder="Nhập họ tên khách hàng..."
                className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
              />
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1 text-on-surface">Số điện thoại *</label>
              <input
                type="tel"
                disabled={!coTheSua}
                value={soDienThoai}
                onChange={(suKien) => setSoDienThoai(suKien.target.value)}
                placeholder="Nhập số điện thoại..."
                className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low"
              />
            </div>

            <div>
              <label className="block text-[11px] font-semibold mb-1 text-on-surface">Tiền sử dị ứng</label>
              <textarea
                rows={2}
                disabled={!coTheSua}
                value={ghiChuDiUng}
                onChange={(suKien) => setGhiChuDiUng(suKien.target.value)}
                placeholder="VD: Dị ứng Penicillin, Aspirin..."
                className="w-full px-3 py-2 rounded-md border border-input-border bg-surface-lowest text-xs transition-all duration-150 hover:border-primary/50 focus:border-primary focus:ring-2 focus:ring-primary/15 focus:outline-none disabled:bg-surface-low resize-none"
              />
            </div>

            {idDangChon && (
              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block text-[11px] font-semibold mb-1 text-on-surface">Hạng thẻ</label>
                  <div className="h-9 flex items-center">
                    {(() => {
                      const hang = layThongTinHang(hangDangChon);
                      return <NhanTrangThai nhan={hang.nhan} sacThai={hang.sacThai} />;
                    })()}
                  </div>
                </div>
                <div>
                  <label className="block text-[11px] font-semibold mb-1 text-on-surface">Điểm tích lũy</label>
                  <input
                    type="text"
                    disabled
                    value={`${dinhDangSo(diemDangChon)} điểm`}
                    className="w-full h-9 px-3 rounded-md border border-input-border bg-surface-lowest text-xs font-mono-data disabled:bg-surface-low"
                  />
                </div>
                <div>
                  <label className="block text-[11px] font-semibold mb-1 text-on-surface">Trạng thái</label>
                  <div className="h-9 flex items-center">
                    <NhanTrangThai
                      nhan={trangThaiHoatDongDangChon ? 'Hoạt động' : 'Đã khóa'}
                      sacThai={trangThaiHoatDongDangChon ? 'safe' : 'neutral'}
                    />
                  </div>
                </div>
              </div>
            )}

            {coTheSua && (
              <div className="flex gap-2.5 pt-2 border-t border-surface-container">
                <button
                  type="button"
                  disabled={thaoTacLuu.isPending}
                  onClick={() => thaoTacLuu.mutate()}
                  className="btn-primary-gradient btn-shine flex-1 h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center justify-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
                >
                  {thaoTacLuu.isPending ? 'Đang lưu...' : idDangChon ? 'Lưu cập nhật' : 'Thêm khách hàng'}
                </button>
                {idDangChon && (
                  <button
                    type="button"
                    disabled={thaoTacDoiTrangThai.isPending || thaoTacLuu.isPending}
                    onClick={() =>
                      thaoTacDoiTrangThai.mutate({
                        id: idDangChon,
                        trangThaiMoi: !trangThaiHoatDongDangChon,
                      })
                    }
                    className="group inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary hover:-translate-y-0.5 hover:shadow-sm active:translate-y-0 text-xs font-semibold text-primary transition-all duration-200 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
                  >
                    {trangThaiHoatDongDangChon ? (
                      <Lock className="w-4 h-4 text-error" />
                    ) : (
                      <Unlock className="w-4 h-4 text-tertiary" />
                    )}
                    <span>{trangThaiHoatDongDangChon ? 'Khóa' : 'Mở'}</span>
                  </button>
                )}
              </div>
            )}
          </div>
        }
      />
    </div>
  );
}
