import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Trash2 } from 'lucide-react';
import { toast } from 'sonner';
import { layApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { HopThoai } from '../../../thanhPhan/giaoDien/HopThoai';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import type { QuyDoiDonViThuocDto } from '../useQuyTacKho';

interface DongDonViCoTheSua {
  tenDonVi: string;
  heSoQuyDoi: string;
  giaBan: string;
  laDonViCoSo: boolean;
}

export function HopThoaiQuyDoiDonVi({
  dangMo,
  khiDong,
  idThuoc,
  tenThuoc,
  donViCoSo,
  giaCoSo,
  danhSachDonViChuan,
  coQuyenSua,
}: {
  dangMo: boolean;
  khiDong: () => void;
  idThuoc: number;
  tenThuoc: string;
  donViCoSo: string;
  giaCoSo: number;
  danhSachDonViChuan: string[];
  coQuyenSua: boolean;
}) {
  const boNhoTruyVan = useQueryClient();
  const [cacDong, datCacDong] = useState<DongDonViCoTheSua[]>([]);
  const [loi, datLoi] = useState<string | null>(null);
  const daKhoiTaoIdRef = useRef<number | null>(null);

  const { data: duLieuHienCo, isLoading: dangTai } = useQuery({
    queryKey: ['drug-unit-conversions', idThuoc],
    queryFn: () => layApi<QuyDoiDonViThuocDto[]>(`/api/danh-muc/thuoc/${idThuoc}/quy-doi-don-vi`),
    enabled: dangMo && idThuoc > 0,
  });

  useEffect(() => {
    if (!dangMo) {
      daKhoiTaoIdRef.current = null;
      return;
    }
    if (dangTai || daKhoiTaoIdRef.current === idThuoc) return;
    daKhoiTaoIdRef.current = idThuoc;
    datLoi(null);
    if (duLieuHienCo && duLieuHienCo.length > 0) {
      datCacDong(
        duLieuHienCo.map((muc) => ({
          tenDonVi: muc.tenDonVi,
          heSoQuyDoi: String(muc.heSoQuyDoi),
          giaBan: String(muc.giaBan),
          laDonViCoSo: muc.laDonViCoSo,
        }))
      );
    } else {
      datCacDong([
        {
          tenDonVi: donViCoSo || 'Viên',
          heSoQuyDoi: '1',
          giaBan: String(giaCoSo > 0 ? giaCoSo : 1000),
          laDonViCoSo: true,
        },
      ]);
    }
  }, [dangMo, dangTai, idThuoc, duLieuHienCo, donViCoSo, giaCoSo]);

  const thaoTacLuu = useMutation({
    mutationFn: () => {
      const danhSachGui = cacDong.map((dong) => {
        const heSo = Number(dong.heSoQuyDoi);
        const gia = Number(dong.giaBan);
        if (!dong.tenDonVi.trim()) throw new Error('Tên đơn vị không được để trống.');
        if (!Number.isInteger(heSo) || heSo < 1) throw new Error(`Hệ số quy đổi của "${dong.tenDonVi}" phải >= 1.`);
        if (Number.isNaN(gia) || gia <= 0) throw new Error(`Giá bán của "${dong.tenDonVi}" phải > 0.`);
        return {
          tenDonVi: dong.tenDonVi.trim(),
          heSoQuyDoi: dong.laDonViCoSo ? 1 : heSo,
          giaBan: gia,
          laDonViCoSo: dong.laDonViCoSo,
        };
      });

      return guiPutApi<QuyDoiDonViThuocDto[]>(`/api/danh-muc/thuoc/${idThuoc}/quy-doi-don-vi`, { cacMuc: danhSachGui });
    },
    onSuccess: () => {
      datLoi(null);
      toast.success('Đã lưu bảng quy đổi đơn vị tính.');
      boNhoTruyVan.invalidateQueries({ queryKey: ['drug-unit-conversions', idThuoc] });
      boNhoTruyVan.invalidateQueries({ queryKey: ['all-drug-unit-conversions'] });
      khiDong();
    },
    onError: (loiXayRa) => {
      datLoi(loiXayRa instanceof LoiApi || loiXayRa instanceof Error ? loiXayRa.message : 'Không thể lưu quy đổi đơn vị.');
    },
  });

  const donViChuanHoa = (donViCoSo || '').trim().toLowerCase();
  const laDonViDongGoi = ['hộp', 'chai', 'tuýp', 'lọ', 'thùng'].includes(donViChuanHoa);
  const chuoiViDu = laDonViDongGoi
    ? `VD: 1 Lốc = 5 ${donViCoSo}, 1 Thùng = 20 ${donViCoSo}`
    : `VD: 1 Vỉ = 10 ${donViCoSo || 'Viên'}, 1 Hộp = 100 ${donViCoSo || 'Viên'}`;

  return (
    <HopThoai
      dangMo={dangMo}
      khiDong={khiDong}
      tieuDe="Quy đổi Đơn vị tính đa cấp"
      phuDe={`${tenThuoc} • Đơn vị cơ bản: ${donViCoSo}`}
      lopChieuRongToiDa="max-w-2xl"
      noiDung={
        <div className="space-y-3">
          <BieuNguLoiBieuMau thongBao={loi} />
          <p className="text-xs text-outline">
            Thiết lập các đơn vị đóng gói lớn hơn đơn vị cơ bản <strong>{donViCoSo || 'ĐVT'}</strong> ({chuoiViDu}) kèm giá bán.
            {laDonViDongGoi && (
              <span className="block mt-0.5 text-[11px] text-amber-700">
                Lưu ý: Đơn vị cơ bản hiện tại là &ldquo;{donViCoSo}&rdquo; (hệ số 1). Nếu muốn quy đổi từ Viên/Vỉ lên Hộp, hãy đổi Đơn vị cơ bản của thuốc về &ldquo;Viên&rdquo;.
              </span>
            )}
          </p>

          {dangTai ? (
            <div className="py-6 text-center text-xs text-outline">Đang tải quy đổi đơn vị...</div>
          ) : (
            <div className="space-y-2 max-h-80 overflow-y-auto">
              {cacDong.map((dong, chiSo) => (
                <div
                  key={chiSo}
                  className="grid grid-cols-12 gap-2 items-center p-2.5 rounded-lg border border-border-hairline bg-surface-base text-xs"
                >
                  <div className="col-span-4">
                    <label className="block text-[10px] text-outline mb-0.5">Đơn vị</label>
                    <input
                      type="text"
                      list="modal-standard-units"
                      disabled={!coQuyenSua}
                      value={dong.tenDonVi}
                      onChange={(suKien) => {
                        const danhSachTiep = [...cacDong];
                        danhSachTiep[chiSo] = { ...dong, tenDonVi: suKien.target.value };
                        datCacDong(danhSachTiep);
                      }}
                      className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs"
                    />
                  </div>
                  <div className="col-span-3">
                    <label className="block text-xs text-outline mb-0.5">Quy đổi</label>
                    <input
                      type="number"
                      min={1}
                      disabled={!coQuyenSua || dong.laDonViCoSo}
                      value={dong.laDonViCoSo ? '1' : dong.heSoQuyDoi}
                      onChange={(suKien) => {
                        const danhSachTiep = [...cacDong];
                        danhSachTiep[chiSo] = { ...dong, heSoQuyDoi: suKien.target.value };
                        datCacDong(danhSachTiep);
                      }}
                      className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data disabled:bg-surface-low"
                    />
                  </div>
                  <div className="col-span-4">
                    <label className="block text-[10px] text-outline mb-0.5">Giá bán (đ)</label>
                    <input
                      type="number"
                      min={1}
                      disabled={!coQuyenSua}
                      value={dong.giaBan}
                      onChange={(suKien) => {
                        const danhSachTiep = [...cacDong];
                        danhSachTiep[chiSo] = { ...dong, giaBan: suKien.target.value };
                        datCacDong(danhSachTiep);
                      }}
                      className="w-full h-8 px-2 rounded border border-input-border bg-white text-xs font-mono-data"
                    />
                  </div>
                  <div className="col-span-1 flex justify-end pt-4">
                    {coQuyenSua && !dong.laDonViCoSo && (
                      <button
                        type="button"
                        onClick={() => datCacDong(cacDong.filter((_, chiSoMuc) => chiSoMuc !== chiSo))}
                        className="p-1.5 text-error hover:bg-rose-50 rounded cursor-pointer"
                        title="Xóa đơn vị"
                      >
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    )}
                  </div>
                </div>
              ))}
              <datalist id="modal-standard-units">
                {danhSachDonViChuan.map((donVi) => (
                  <option key={donVi} value={donVi} />
                ))}
              </datalist>
            </div>
          )}

          {coQuyenSua && (
            <div className="flex items-center justify-between pt-2 border-t border-surface-container">
              <button
                type="button"
                onClick={() => {
                  const thuTuUuTien = laDonViDongGoi
                    ? ['Lốc', 'Thùng', 'Kiện', ...danhSachDonViChuan]
                    : ['Vỉ', 'Hộp', 'Thùng', ...danhSachDonViChuan];
                  const donViTiepTheo =
                    thuTuUuTien.find(
                      (donVi) =>
                        donVi.trim().toLowerCase() !== donViChuanHoa &&
                        !cacDong.some((dong) => dong.tenDonVi.trim().toLowerCase() === donVi.trim().toLowerCase())
                    ) ?? 'Thùng';
                  datCacDong([
                    ...cacDong,
                    {
                      tenDonVi: donViTiepTheo,
                      heSoQuyDoi: '10',
                      giaBan: String((giaCoSo || 1000) * 10),
                      laDonViCoSo: false,
                    },
                  ]);
                }}
                className="h-8 px-3 rounded-md border border-border-hairline text-xs font-semibold hover:bg-surface-container cursor-pointer inline-flex items-center gap-1"
              >
                <Plus className="w-3.5 h-3.5" /> Thêm đơn vị quy đổi
              </button>

              <div className="flex gap-2">
                <button
                  type="button"
                  onClick={khiDong}
                  className="h-8 px-3 rounded-md border border-input-border text-xs font-semibold cursor-pointer"
                >
                  Đóng
                </button>
                <button
                  type="button"
                  disabled={thaoTacLuu.isPending}
                  onClick={() => thaoTacLuu.mutate()}
                  className="h-8 px-4 rounded-md bg-primary text-white text-xs font-semibold cursor-pointer disabled:opacity-60"
                >
                  {thaoTacLuu.isPending ? 'Đang lưu...' : 'Lưu quy đổi'}
                </button>
              </div>
            </div>
          )}
        </div>
      }
    />
  );
}
