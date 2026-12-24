import React, { useEffect, useState } from 'react';

export interface ThuocTinhONhapSo
  extends Omit<React.InputHTMLAttributes<HTMLInputElement>, 'type' | 'value' | 'onChange'> {
  giaTri: number;
  khiThayDoiGiaTri: (giaTriMoi: number) => void;
  giaTriDuPhong?: number;
}

/**
 * Ô nhập số có kiểm soát: tự xóa số `0` ban đầu khi focus, loại bỏ các
 * số 0 thừa ở đầu (ví dụ `050000` -> `50000`) và cho phép xóa trống khi đang gõ.
 */
export function ONhapSo({
  giaTri,
  khiThayDoiGiaTri,
  giaTriDuPhong = 0,
  onFocus,
  onBlur,
  placeholder,
  ...phanConLai
}: ThuocTinhONhapSo) {
  const [dangTapTrung, setDangTapTrung] = useState(false);
  const [banNhap, setBanNhap] = useState(() => String(giaTri));

  useEffect(() => {
    if (!dangTapTrung) {
      setBanNhap(String(giaTri));
    }
  }, [giaTri, dangTapTrung]);

  const xuLyFocus = (suKien: React.FocusEvent<HTMLInputElement>) => {
    setDangTapTrung(true);
    if (giaTri === 0) {
      setBanNhap('');
    } else {
      setBanNhap(String(giaTri));
      suKien.currentTarget.select();
    }
    onFocus?.(suKien);
  };

  const xuLyThayDoi = (suKien: React.ChangeEvent<HTMLInputElement>) => {
    const daLamSach = suKien.target.value.replace(/^0+(?=\d)/, '');
    setBanNhap(daLamSach);
    if (daLamSach === '' || daLamSach === '-' || daLamSach === '.') {
      khiThayDoiGiaTri(giaTriDuPhong);
      return;
    }
    const daChuyenSo = Number(daLamSach);
    if (!Number.isNaN(daChuyenSo)) {
      khiThayDoiGiaTri(daChuyenSo);
    }
  };

  const xuLyBlur = (suKien: React.FocusEvent<HTMLInputElement>) => {
    setDangTapTrung(false);
    setBanNhap(String(giaTri));
    onBlur?.(suKien);
  };

  return (
    <input
      {...phanConLai}
      type="number"
      value={dangTapTrung ? banNhap : String(giaTri)}
      placeholder={placeholder ?? '0'}
      onFocus={xuLyFocus}
      onChange={xuLyThayDoi}
      onBlur={xuLyBlur}
    />
  );
}
