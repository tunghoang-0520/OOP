import React, { useEffect, useMemo, useRef, useState } from 'react';
import { ChevronLeft, ChevronRight, Filter, Search, X } from 'lucide-react';
import { gopLop } from '../../thuVien/gopLop';

export interface CotBangDuLieu<T> {
  khoa: string;
  tieuDe: string;
  canLe?: 'left' | 'right' | 'center';
  lopCss?: string;
  lopTieuDe?: string;
  giaTriLoc?: (dong: T) => string | number | null | undefined;
  goiYLoc?: string;
  hienThi: (dong: T, chiSo: number) => React.ReactNode;
}

interface TrangThaiLocCot {
  vanBan: string;
  daChon: string[];
}

export interface ThuocTinhBangDuLieu<T> {
  cacCot: CotBangDuLieu<T>[];
  duLieu: T[];
  khoaDong: (dong: T, chiSo: number) => string | number;
  lopDong?: (dong: T, chiSo: number) => string;
  khiNhanDong?: (dong: T) => void;
  vanBanRong?: string;
  kichThuocTrang?: number;
  dangTai?: boolean;
  hienThiChanBang?: (cacDongDaLoc: T[]) => React.ReactNode;
}

export function BangDuLieu<T>({
  cacCot,
  duLieu,
  khoaDong,
  lopDong,
  khiNhanDong,
  vanBanRong = 'Không có dữ liệu phù hợp.',
  kichThuocTrang = 15,
  dangTai = false,
  hienThiChanBang,
}: ThuocTinhBangDuLieu<T>) {
  const [trang, setTrang] = useState(1);
  const [boLocCot, setBoLocCot] = useState<Record<string, TrangThaiLocCot>>({});
  const [khoaLocDangMo, setKhoaLocDangMo] = useState<string | null>(null);
  const [viTriHopLoc, setViTriHopLoc] = useState<{ top: number; left: number } | null>(null);
  const thamChieuHopLoc = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!khoaLocDangMo) return;
    const xuLyNhanChuot = (suKien: MouseEvent) => {
      const phanTuDich = suKien.target as HTMLElement | null;
      if (thamChieuHopLoc.current?.contains(phanTuDich)) return;
      if (phanTuDich?.closest('[data-column-filter-trigger]')) return;
      setKhoaLocDangMo(null);
    };
    const xuLyNhanPhim = (suKien: KeyboardEvent) => {
      if (suKien.key === 'Escape') setKhoaLocDangMo(null);
    };
    document.addEventListener('mousedown', xuLyNhanChuot);
    document.addEventListener('keydown', xuLyNhanPhim);
    return () => {
      document.removeEventListener('mousedown', xuLyNhanChuot);
      document.removeEventListener('keydown', xuLyNhanPhim);
    };
  }, [khoaLocDangMo]);

  const soBoLocDangBat = useMemo(
    () =>
      Object.values(boLocCot).filter(
        (loc) => loc.vanBan.trim().length > 0 || loc.daChon.length > 0
      ).length,
    [boLocCot]
  );

  const duLieuDaLoc = useMemo(() => {
    const cacMucDangBat = cacCot
      .filter((cot) => cot.giaTriLoc && boLocCot[cot.khoa])
      .map((cot) => ({ cot, boLoc: boLocCot[cot.khoa] }))
      .filter(({ boLoc }) => boLoc.vanBan.trim().length > 0 || boLoc.daChon.length > 0);

    if (cacMucDangBat.length === 0) return duLieu;

    return duLieu.filter((dong) =>
      cacMucDangBat.every(({ cot, boLoc }) => {
        const giaTriTho = cot.giaTriLoc?.(dong);
        const giaTriChuoi = giaTriTho == null ? '' : String(giaTriTho).trim();
        const giaTriThuong = giaTriChuoi.toLowerCase();
        const tuKhoa = boLoc.vanBan.trim().toLowerCase();
        if (tuKhoa && !giaTriThuong.includes(tuKhoa)) return false;
        if (boLoc.daChon.length > 0 && !boLoc.daChon.includes(giaTriChuoi)) return false;
        return true;
      })
    );
  }, [duLieu, cacCot, boLocCot]);

  const tongSoTrang = Math.max(1, Math.ceil(duLieuDaLoc.length / kichThuocTrang));
  const trangAnToan = Math.min(trang, tongSoTrang);

  const cacDongTrang = useMemo(() => {
    const batDau = (trangAnToan - 1) * kichThuocTrang;
    return duLieuDaLoc.slice(batDau, batDau + kichThuocTrang);
  }, [duLieuDaLoc, trangAnToan, kichThuocTrang]);

  const chiSoBatDau = duLieuDaLoc.length === 0 ? 0 : (trangAnToan - 1) * kichThuocTrang + 1;
  const chiSoKetThuc = Math.min(duLieuDaLoc.length, trangAnToan * kichThuocTrang);

  const cotDangMo = useMemo(
    () => cacCot.find((cot) => cot.khoa === khoaLocDangMo) ?? null,
    [cacCot, khoaLocDangMo]
  );

  const cacGiaTriDuyNhatCotDangMo = useMemo(() => {
    if (!cotDangMo?.giaTriLoc) return [];
    const tapGiaTri = new Set<string>();
    for (const dong of duLieu) {
      const giaTriTho = cotDangMo.giaTriLoc(dong);
      const giaTri = giaTriTho == null ? '' : String(giaTriTho).trim();
      if (giaTri) tapGiaTri.add(giaTri);
    }
    return Array.from(tapGiaTri).sort((trai, phai) => trai.localeCompare(phai, 'vi'));
  }, [duLieu, cotDangMo]);

  const capNhatBoLocCot = (
    khoa: string,
    hamCapNhat: (truoc: TrangThaiLocCot) => TrangThaiLocCot
  ) => {
    setTrang(1);
    setBoLocCot((truoc) => {
      const hienTai = truoc[khoa] ?? { vanBan: '', daChon: [] };
      const tiepTheo = hamCapNhat(hienTai);
      if (!tiepTheo.vanBan.trim() && tiepTheo.daChon.length === 0) {
        const banSao = { ...truoc };
        delete banSao[khoa];
        return banSao;
      }
      return { ...truoc, [khoa]: tiepTheo };
    });
  };

  const xuLyBatTatLoc = (khoaCot: string, suKien: React.MouseEvent<HTMLButtonElement>) => {
    suKien.stopPropagation();
    if (khoaLocDangMo === khoaCot) {
      setKhoaLocDangMo(null);
      return;
    }
    const hinhChuNhat = suKien.currentTarget.getBoundingClientRect();
    const chieuRongHop = 264;
    const left = Math.max(12, Math.min(hinhChuNhat.left, window.innerWidth - chieuRongHop - 12));
    const top = Math.min(hinhChuNhat.bottom + 6, window.innerHeight - 320);
    setViTriHopLoc({ top, left });
    setKhoaLocDangMo(khoaCot);
  };

  return (
    <div className="bg-surface-lowest rounded-2xl border border-border-hairline shadow-clinical overflow-hidden flex flex-col">
      <div className="overflow-x-auto w-full">
        <table className="w-full text-left border-collapse">
          <thead>
            <tr className="bg-surface-low/90 text-outline text-xs font-bold uppercase tracking-wider border-b border-border-hairline">
              {cacCot.map((cot) => {
                const trangThaiLoc = boLocCot[cot.khoa];
                const dangLoc = Boolean(
                  trangThaiLoc &&
                    (trangThaiLoc.vanBan.trim().length > 0 || trangThaiLoc.daChon.length > 0)
                );
                return (
                  <th
                    key={cot.khoa}
                    className={gopLop(
                      'py-3.5 px-4 whitespace-nowrap',
                      cot.canLe === 'right' && 'text-right',
                      cot.canLe === 'center' && 'text-center',
                      cot.lopTieuDe
                    )}
                  >
                    <span className="inline-flex items-center gap-1.5">
                      <span>{cot.tieuDe}</span>
                      {cot.giaTriLoc && (
                        <button
                          type="button"
                          data-column-filter-trigger="true"
                          onClick={(suKien) => xuLyBatTatLoc(cot.khoa, suKien)}
                          title={`Lọc theo ${cot.tieuDe}`}
                          className={gopLop(
                            'p-1 rounded-md transition-colors cursor-pointer',
                            dangLoc
                              ? 'bg-primary text-white shadow-xs'
                              : khoaLocDangMo === cot.khoa
                                ? 'bg-primary/15 text-primary'
                                : 'text-outline/70 hover:text-primary hover:bg-surface-container'
                          )}
                        >
                          <Filter className="w-3 h-3" />
                        </button>
                      )}
                    </span>
                  </th>
                );
              })}
            </tr>
          </thead>
          <tbody className="divide-y divide-surface-container/80 text-sm text-on-surface">
            {dangTai ? (
              Array.from({ length: 5 }).map((_, chiSoDong) => (
                <tr key={`skeleton-${chiSoDong}`}>
                  {cacCot.map((cot) => (
                    <td key={cot.khoa} className="py-3.5 px-4">
                      <div className="h-4 rounded-md skeleton-shimmer w-4/5" />
                    </td>
                  ))}
                </tr>
              ))
            ) : cacDongTrang.length === 0 ? (
              <tr>
                <td colSpan={cacCot.length} className="py-10 text-center text-outline">
                  {vanBanRong}
                </td>
              </tr>
            ) : (
              cacDongTrang.map((dong, chiSo) => {
                const chiSoTuyetDoi = (trangAnToan - 1) * kichThuocTrang + chiSo;
                return (
                  <tr
                    key={khoaDong(dong, chiSoTuyetDoi)}
                    onClick={khiNhanDong ? () => khiNhanDong(dong) : undefined}
                    className={gopLop(
                      'hover:bg-surface-low/60 transition-colors',
                      khiNhanDong && 'cursor-pointer',
                      lopDong?.(dong, chiSoTuyetDoi)
                    )}
                  >
                    {cacCot.map((cot) => (
                      <td
                        key={cot.khoa}
                        className={gopLop(
                          'py-3 px-4 align-middle',
                          cot.canLe === 'right' && 'text-right',
                          cot.canLe === 'center' && 'text-center',
                          cot.lopCss
                        )}
                      >
                        {cot.hienThi(dong, chiSoTuyetDoi)}
                      </td>
                    ))}
                  </tr>
                );
              })
            )}
          </tbody>
          {hienThiChanBang && duLieuDaLoc.length > 0 && (
            <tfoot className="bg-surface-low/95 border-t-2 border-border-hairline text-xs">
              {hienThiChanBang(duLieuDaLoc)}
            </tfoot>
          )}
        </table>
      </div>

      {(duLieuDaLoc.length > 0 || soBoLocDangBat > 0) && (
        <div className="px-4 py-3 border-t border-surface-container flex flex-col sm:flex-row items-center justify-between gap-2 bg-surface-lowest">
          <div className="flex flex-wrap items-center gap-2 text-xs text-outline">
            <span>
              Hiển thị <strong className="text-on-surface">{chiSoBatDau} - {chiSoKetThuc}</strong> trên tổng số{' '}
              <strong className="text-on-surface">{duLieuDaLoc.length.toLocaleString('vi-VN')}</strong> bản ghi
              {soBoLocDangBat > 0 && duLieu.length !== duLieuDaLoc.length && (
                <span> (lọc từ {duLieu.length.toLocaleString('vi-VN')})</span>
              )}
            </span>
            {soBoLocDangBat > 0 && (
              <button
                type="button"
                onClick={() => {
                  setBoLocCot({});
                  setTrang(1);
                }}
                className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-primary/10 text-primary font-semibold hover:bg-primary/20 cursor-pointer"
              >
                <X className="w-3 h-3" /> Xóa {soBoLocDangBat} bộ lọc cột
              </button>
            )}
          </div>
          {tongSoTrang > 1 && (
            <div className="flex items-center gap-1">
              <button
                type="button"
                disabled={trangAnToan <= 1}
                onClick={() => setTrang((trangTruoc) => Math.max(1, trangTruoc - 1))}
                className="inline-flex items-center gap-1 px-2.5 py-1 rounded text-xs font-medium text-on-surface-variant hover:bg-surface-container disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
              >
                <ChevronLeft className="w-3.5 h-3.5" /> Trước
              </button>
              <span className="font-mono-data text-xs px-2.5 py-1 rounded bg-primary text-white font-bold">
                {trangAnToan} / {tongSoTrang}
              </span>
              <button
                type="button"
                disabled={trangAnToan >= tongSoTrang}
                onClick={() => setTrang((trangTruoc) => Math.min(tongSoTrang, trangTruoc + 1))}
                className="inline-flex items-center gap-1 px-2.5 py-1 rounded text-xs font-medium text-on-surface-variant hover:bg-surface-container disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
              >
                Sau <ChevronRight className="w-3.5 h-3.5" />
              </button>
            </div>
          )}
        </div>
      )}

      {cotDangMo && viTriHopLoc && (
        <div
          ref={thamChieuHopLoc}
          style={{ top: viTriHopLoc.top, left: viTriHopLoc.left }}
          className="fixed z-50 w-[264px] bg-surface-lowest rounded-xl border border-border-hairline shadow-2xl p-3 text-left normal-case tracking-normal"
        >
          <div className="flex items-center justify-between mb-2">
            <span className="text-xs font-bold text-on-surface truncate">
              Lọc: {cotDangMo.tieuDe}
            </span>
            <button
              type="button"
              onClick={() => setKhoaLocDangMo(null)}
              className="p-0.5 rounded text-outline hover:text-on-surface hover:bg-surface-container cursor-pointer"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          </div>

          <div className="relative mb-2">
            <Search className="w-3.5 h-3.5 text-outline absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              autoFocus
              value={boLocCot[cotDangMo.khoa]?.vanBan ?? ''}
              onChange={(suKien) =>
                capNhatBoLocCot(cotDangMo.khoa, (truoc) => ({
                  ...truoc,
                  vanBan: suKien.target.value,
                }))
              }
              placeholder={cotDangMo.goiYLoc ?? 'Tìm trong cột...'}
              className="w-full h-8 pl-8 pr-7 rounded-lg bg-surface-low border border-border-hairline text-xs text-on-surface focus:outline-none focus:ring-2 focus:ring-primary/30"
            />
            {(boLocCot[cotDangMo.khoa]?.vanBan ?? '').length > 0 && (
              <button
                type="button"
                onClick={() =>
                  capNhatBoLocCot(cotDangMo.khoa, (truoc) => ({
                    ...truoc,
                    vanBan: '',
                  }))
                }
                className="absolute right-2 top-1/2 -translate-y-1/2 text-outline hover:text-on-surface cursor-pointer"
              >
                <X className="w-3 h-3" />
              </button>
            )}
          </div>

          {cacGiaTriDuyNhatCotDangMo.length > 0 && (
            <div className="max-h-44 overflow-y-auto border border-border-hairline rounded-lg divide-y divide-border-hairline/50 mb-2 bg-surface-low/40">
              {cacGiaTriDuyNhatCotDangMo
                .filter((giaTri) => {
                  const tuKhoa = (boLocCot[cotDangMo.khoa]?.vanBan ?? '').trim().toLowerCase();
                  return !tuKhoa || giaTri.toLowerCase().includes(tuKhoa);
                })
                .slice(0, 60)
                .map((giaTri) => {
                  const daTich = boLocCot[cotDangMo.khoa]?.daChon.includes(giaTri) ?? false;
                  return (
                    <label
                      key={giaTri}
                      className="flex items-center gap-2 px-2.5 py-1.5 text-xs text-on-surface hover:bg-surface-container/60 cursor-pointer select-none"
                    >
                      <input
                        type="checkbox"
                        checked={daTich}
                        onChange={() =>
                          capNhatBoLocCot(cotDangMo.khoa, (truoc) => ({
                            ...truoc,
                            daChon: truoc.daChon.includes(giaTri)
                              ? truoc.daChon.filter((muc) => muc !== giaTri)
                              : [...truoc.daChon, giaTri],
                          }))
                        }
                        className="rounded border-border-hairline text-primary focus:ring-primary/30"
                      />
                      <span className="truncate" title={giaTri}>
                        {giaTri}
                      </span>
                    </label>
                  );
                })}
            </div>
          )}

          <div className="flex items-center justify-between gap-2 pt-1">
            <button
              type="button"
              onClick={() =>
                capNhatBoLocCot(cotDangMo.khoa, () => ({ vanBan: '', daChon: [] }))
              }
              className="px-2.5 py-1 rounded-lg text-xs font-semibold text-outline hover:text-on-surface hover:bg-surface-container cursor-pointer"
            >
              Xóa lọc
            </button>
            <button
              type="button"
              onClick={() => setKhoaLocDangMo(null)}
              className="px-3 py-1 rounded-lg text-xs font-bold bg-primary text-white hover:bg-primary-dark cursor-pointer"
            >
              Áp dụng
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
