import { Fragment, useMemo, useState } from 'react';
import { ChevronDown, ChevronsDownUp, ChevronsUpDown, Lock, RotateCcw, Save, Undo2 } from 'lucide-react';
import { dinhDangNgayGio } from '../../../thuVien/dinhDang';
import { BieuNguLoiBieuMau } from '../../../thanhPhan/giaoDien/BieuNguLoiBieuMau';
import type { AnhChupMaTranPhanQuyenDto, MucMaTranPhanQuyenDto } from '../useMaTranPhanQuyen';
import {
  TUY_CHON_MUC_TRUY_CAP,
  chuyenVeTuyChonQuyenDonGian,
  dinhDangTenChucNangMaTran,
  kiemTraDongMaTranDaSua,
  layLopOChonQuyenMaTran,
  type TruongVaiTroMaTran,
} from './kieuPhanQuyen';

interface ThuocTinhOMaTranChinhSua {
  giaTri: string | null;
  giaTriDaLuu: string | null;
  daKhoa?: boolean;
  voHieuHoa?: boolean;
  khiThayDoi: (giaTriMoi: string | null) => void;
}

function OMaTranChinhSua({
  giaTri,
  giaTriDaLuu,
  daKhoa,
  voHieuHoa,
  khiThayDoi,
}: ThuocTinhOMaTranChinhSua) {
  const giaTriChuanHoa = giaTri?.trim() || '';
  const giaTriLuuChuanHoa = giaTriDaLuu?.trim() || '';
  const daThayDoi = giaTriChuanHoa !== giaTriLuuChuanHoa;

  if (daKhoa) {
    return (
      <span
        title="Quyền Quản trị viên được khóa để tránh tự khóa tài khoản quản trị."
        className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md bg-emerald-50 text-emerald-700 border border-emerald-200 text-[11px] font-semibold"
      >
        <Lock className="w-3 h-3 shrink-0" />
        <span>{giaTriChuanHoa || 'Toàn quyền'}</span>
      </span>
    );
  }

  const giaTriChon = chuyenVeTuyChonQuyenDonGian(giaTriChuanHoa);

  return (
    <select
      value={giaTriChon}
      disabled={voHieuHoa}
      onChange={(suKien) => {
        const tiepTheo = suKien.target.value.trim();
        khiThayDoi(tiepTheo.length > 0 ? tiepTheo : null);
      }}
      className={layLopOChonQuyenMaTran(daThayDoi, giaTriChuanHoa)}
    >
      <option value="">Không</option>
      {TUY_CHON_MUC_TRUY_CAP.map((tuyChon) => (
        <option key={tuyChon} value={tuyChon}>
          {tuyChon}
        </option>
      ))}
    </select>
  );
}

interface ThuocTinhBangMaTranPhanQuyen {
  anhChupMaTran: AnhChupMaTranPhanQuyenDto | undefined;
  cacDongMaTran: MucMaTranPhanQuyenDto[];
  cacDongMaTranHieuLuc: MucMaTranPhanQuyenDto[];
  soDongChuaLuu: number;
  dangTai: boolean;
  dangBan: boolean;
  dangLuu: boolean;
  dangKhoiPhuc: boolean;
  thongBaoLoi: string | null;
  khiDoiO: (maChucNang: string, truong: TruongVaiTroMaTran, giaTriMoi: string | null) => void;
  khiHuyBanNhap: () => void;
  khiKhoiPhuc: () => void;
  khiLuu: () => void;
}

/** Bảng ma trận phân quyền RBAC tương tác với theo dõi dòng chưa lưu, hủy, khôi phục và lưu. */
export function BangMaTranPhanQuyen({
  anhChupMaTran,
  cacDongMaTran,
  cacDongMaTranHieuLuc,
  soDongChuaLuu,
  dangTai,
  dangBan,
  dangLuu,
  dangKhoiPhuc,
  thongBaoLoi,
  khiDoiO,
  khiHuyBanNhap,
  khiKhoiPhuc,
  khiLuu,
}: ThuocTinhBangMaTranPhanQuyen) {
  const [cacNhomThuGon, setCacNhomThuGon] = useState<Record<string, boolean>>({});

  const dongGocTheoMa = useMemo(() => {
    const banDo = new Map<string, MucMaTranPhanQuyenDto>();
    for (const dong of cacDongMaTran) {
      banDo.set(dong.maChucNang, dong);
    }
    return banDo;
  }, [cacDongMaTran]);

  const cacNhomDaGom = useMemo(() => {
    const banDoNhom = new Map<string, MucMaTranPhanQuyenDto[]>();
    for (const dong of cacDongMaTranHieuLuc) {
      const danhSach = banDoNhom.get(dong.tenNhom);
      if (danhSach) {
        danhSach.push(dong);
      } else {
        banDoNhom.set(dong.tenNhom, [dong]);
      }
    }
    return Array.from(banDoNhom.entries()).map(([nhom, cacDong]) => ({ nhom, cacDong }));
  }, [cacDongMaTranHieuLuc]);

  const tatCaDaThuGon =
    cacNhomDaGom.length > 0 && cacNhomDaGom.every(({ nhom }) => Boolean(cacNhomThuGon[nhom]));

  const batTatNhom = (nhom: string) => {
    setCacNhomThuGon((truoc) => ({
      ...truoc,
      [nhom]: !truoc[nhom],
    }));
  };

  const batTatTatCaNhom = () => {
    if (tatCaDaThuGon) {
      setCacNhomThuGon({});
      return;
    }
    const tiepTheo: Record<string, boolean> = {};
    for (const { nhom } of cacNhomDaGom) {
      tiepTheo[nhom] = true;
    }
    setCacNhomThuGon(tiepTheo);
  };

  return (
    <div className="space-y-3 animate-fade-slide-in">
      <BieuNguLoiBieuMau thongBao={thongBaoLoi} />

      <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
        <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="font-headline text-sm font-bold text-on-surface">
              Ma trận phân quyền theo vai trò
            </h3>
            {anhChupMaTran?.capNhatLanCuoiLuc && (
              <p className="text-[11px] text-outline mt-0.5">
                Cập nhật gần nhất: {dinhDangNgayGio(anhChupMaTran.capNhatLanCuoiLuc)}
                {anhChupMaTran.tenNguoiCapNhatCuoi
                  ? ` bởi ${anhChupMaTran.tenNguoiCapNhatCuoi}`
                  : ''}
              </p>
            )}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {cacNhomDaGom.length > 0 && !dangTai && (
              <button
                type="button"
                onClick={batTatTatCaNhom}
                className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
              >
                {tatCaDaThuGon ? (
                  <ChevronsUpDown className="w-3.5 h-3.5" />
                ) : (
                  <ChevronsDownUp className="w-3.5 h-3.5" />
                )}
                <span>{tatCaDaThuGon ? 'Mở rộng tất cả' : 'Thu gọn tất cả'}</span>
              </button>
            )}

            {soDongChuaLuu > 0 && (
              <>
                <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold animate-fade-slide-in">
                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500 animate-pulse" />
                  {soDongChuaLuu} dòng chưa lưu
                </span>
                <button
                  type="button"
                  disabled={dangBan}
                  onClick={khiHuyBanNhap}
                  className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:bg-surface-low active:scale-95 text-xs font-semibold text-on-surface-variant cursor-pointer transition-all duration-150"
                >
                  <Undo2 className="w-3.5 h-3.5" />
                  <span>Hủy thay đổi</span>
                </button>
              </>
            )}

            <button
              type="button"
              disabled={dangBan || dangTai}
              onClick={khiKhoiPhuc}
              className="inline-flex items-center gap-1.5 h-8 px-3 rounded-lg border border-border-hairline bg-surface-lowest hover:border-amber-400 hover:text-amber-700 disabled:opacity-50 text-xs font-semibold text-on-surface-variant cursor-pointer transition-colors"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              <span>{dangKhoiPhuc ? 'Đang khôi phục...' : 'Khôi phục mặc định'}</span>
            </button>

            <button
              type="button"
              disabled={soDongChuaLuu === 0 || dangBan || dangTai}
              onClick={khiLuu}
              className={`inline-flex items-center gap-1.5 h-8 px-3.5 rounded-lg disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-all duration-150 active:scale-95 ${
                soDongChuaLuu > 0 && !dangBan && !dangTai
                  ? 'btn-primary-gradient btn-shine'
                  : 'bg-primary hover:bg-primary-container'
              }`}
            >
              <Save className="w-3.5 h-3.5" />
              <span>{dangLuu ? 'Đang lưu...' : 'Lưu ma trận'}</span>
            </button>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="border-b border-border-hairline bg-surface-low text-[11px] font-bold uppercase text-on-surface-variant">
                <th className="py-2.5 px-4">Nhóm chức năng</th>
                <th className="py-2.5 px-4">Chức năng</th>
                <th className="py-2.5 px-4">Quản trị viên</th>
                <th className="py-2.5 px-4">Thủ kho</th>
                <th className="py-2.5 px-4">Dược sĩ</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border-hairline text-xs">
              {dangTai ? (
                <tr>
                  <td colSpan={5} className="py-8 text-center text-outline">
                    Đang tải ma trận phân quyền...
                  </td>
                </tr>
              ) : (
                cacNhomDaGom.map(({ nhom, cacDong }) => {
                  const daThuGon = Boolean(cacNhomThuGon[nhom]);
                  const soThayDoiTrongNhom = cacDong.reduce((dem, dong) => {
                    const dongGoc = dongGocTheoMa.get(dong.maChucNang);
                    return kiemTraDongMaTranDaSua(dong, dongGoc) ? dem + 1 : dem;
                  }, 0);

                  return (
                    <Fragment key={nhom}>
                      <tr className="bg-surface-low/80 hover:bg-surface-low transition-colors">
                        <td colSpan={5} className="p-0">
                          <button
                            type="button"
                            aria-expanded={!daThuGon}
                            onClick={() => batTatNhom(nhom)}
                            className="w-full flex items-center justify-between gap-3 py-2.5 px-4 text-left cursor-pointer focus:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary/40"
                          >
                            <div className="flex items-center gap-2.5">
                              <ChevronDown
                                className={`w-4 h-4 text-on-surface-variant transition-transform duration-150 ${
                                  daThuGon ? '-rotate-90' : ''
                                }`}
                              />
                              <span className="font-semibold text-on-surface">{nhom}</span>
                              <span className="inline-flex items-center px-2 py-0.5 rounded-full bg-surface-container text-[11px] font-medium text-on-surface-variant">
                                {cacDong.length} chức năng
                              </span>
                              {soThayDoiTrongNhom > 0 && (
                                <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-amber-100 text-amber-800 text-[11px] font-semibold">
                                  <span className="w-1.5 h-1.5 rounded-full bg-amber-500" />
                                  {soThayDoiTrongNhom} thay đổi
                                </span>
                              )}
                            </div>
                          </button>
                        </td>
                      </tr>

                      {!daThuGon &&
                        cacDong.map((dong) => {
                          const dongGoc = dongGocTheoMa.get(dong.maChucNang);
                          const dongDaSua = kiemTraDongMaTranDaSua(dong, dongGoc);
                          return (
                            <tr
                              key={dong.maChucNang}
                              className={`transition-colors duration-150 ${
                                dongDaSua
                                  ? 'bg-amber-50/40 hover:bg-amber-50/60'
                                  : 'hover:bg-surface-low/60'
                              }`}
                            >
                              <td className="py-2.5 px-4 text-outline/50 select-none">
                                <span className="inline-block w-3 border-l border-b border-border-hairline h-3 -mt-1.5 ml-1.5 rounded-bl-xs" />
                              </td>
                              <td className="py-2.5 px-4 font-medium text-on-surface">
                                {dinhDangTenChucNangMaTran(dong.tenChucNang)}
                              </td>
                              <td className="py-2 px-4">
                                <OMaTranChinhSua
                                  giaTri={dong.quyenQuanTriVien}
                                  giaTriDaLuu={dongGoc?.quyenQuanTriVien ?? null}
                                  daKhoa={dong.khoaQuanTriVien}
                                  voHieuHoa={dangBan}
                                  khiThayDoi={(giaTri) =>
                                    khiDoiO(dong.maChucNang, 'quyenQuanTriVien', giaTri)
                                  }
                                />
                              </td>
                              <td className="py-2 px-4">
                                <OMaTranChinhSua
                                  giaTri={dong.quyenThuKho}
                                  giaTriDaLuu={dongGoc?.quyenThuKho ?? null}
                                  voHieuHoa={dangBan}
                                  khiThayDoi={(giaTri) =>
                                    khiDoiO(dong.maChucNang, 'quyenThuKho', giaTri)
                                  }
                                />
                              </td>
                              <td className="py-2 px-4">
                                <OMaTranChinhSua
                                  giaTri={dong.quyenDuocSi}
                                  giaTriDaLuu={dongGoc?.quyenDuocSi ?? null}
                                  voHieuHoa={dangBan}
                                  khiThayDoi={(giaTri) =>
                                    khiDoiO(dong.maChucNang, 'quyenDuocSi', giaTri)
                                  }
                                />
                              </td>
                            </tr>
                          );
                        })}
                    </Fragment>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
