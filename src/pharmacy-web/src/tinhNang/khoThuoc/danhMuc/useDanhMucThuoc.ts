import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { layApi, guiPatchApi, guiPostApi, guiPutApi, LoiApi } from '../../../thuVien/khachHangApi';
import { useXacThuc } from '../../../nguCanh/NguCanhXacThuc';
import { useQuyTacKho, type QuyDoiDonViThuocDto } from '../useQuyTacKho';
import type {
  TomTatThuocDto,
  TabBieuMauThuoc,
  BoLocKeDon,
} from './kieuDanhMuc';

export function useDanhMucThuoc() {
  const { coVaiTro } = useXacThuc();
  const coQuyenSua = coVaiTro('QuanTriVien', 'ThuKho');
  const boNhoTruyVan = useQueryClient();
  const { quyTac } = useQuyTacKho();

  const [tuKhoa, datTuKhoa] = useState('');
  const [boLocKeDon, datBoLocKeDon] = useState<BoLocKeDon>('tatCa');
  const [chiDuoiDinhMuc, datChiDuoiDinhMuc] = useState(false);
  const [baoGomNgungHoatDong, datBaoGomNgungHoatDong] = useState(false);

  const [tabDangChon, datTabDangChon] = useState<TabBieuMauThuoc>('chung');
  const [idDangChon, datIdDangChon] = useState<number | null>(null);

  const [maThuoc, datMaThuoc] = useState('');
  const [tenThuoc, datTenThuoc] = useState('');
  const [maVach, datMaVach] = useState('');
  const [hoatChat, datHoatChat] = useState('');
  const [donViTinh, datDonViTinh] = useState('Hộp');
  const [giaNiemYet, datGiaNiemYet] = useState('0');
  const [dinhMucTonToiThieu, datDinhMucTonToiThieu] = useState('10');
  const [duocPhepDoiTra, datDuocPhepDoiTra] = useState(true);
  const [dangHoatDongDangChon, datDangHoatDongDangChon] = useState(true);

  const [laThuocKeDon, datLaThuocKeDon] = useState(false);
  const [soDangKy, datSoDangKy] = useState('');
  const [dangBaoChe, datDangBaoChe] = useState('');
  const [hamLuong, datHamLuong] = useState('');
  const [nhaSanXuat, datNhaSanXuat] = useState('');

  const [dieuKienBaoQuan, datDieuKienBaoQuan] = useState('');

  const [loiBieuMau, datLoiBieuMau] = useState<string | null>(null);
  const [dangMoHopThoaiBieuMau, datDangMoHopThoaiBieuMau] = useState(false);
  const [dangMoHopThoaiDonVi, datDangMoHopThoaiDonVi] = useState(false);

  const taoThamSoLoc = () => {
    const thamSo = new URLSearchParams();
    if (tuKhoa.trim()) thamSo.set('tuKhoa', tuKhoa.trim());
    if (boLocKeDon === 'keDon') thamSo.set('laThuocKeDon', 'true');
    if (boLocKeDon === 'khongDon') thamSo.set('laThuocKeDon', 'false');
    if (chiDuoiDinhMuc) thamSo.set('chiDuoiDinhMucToiThieu', 'true');
    if (baoGomNgungHoatDong) thamSo.set('baoGomNgungHoatDong', 'true');
    return thamSo;
  };

  const {
    data: danhSachThuoc = [],
    isLoading: dangTai,
    isError: biLoi,
    error: loiTruyVan,
  } = useQuery({
    queryKey: ['catalog-drugs', tuKhoa, boLocKeDon, chiDuoiDinhMuc, baoGomNgungHoatDong],
    queryFn: () => layApi<TomTatThuocDto[]>(`/api/danh-muc/thuoc?${taoThamSoLoc().toString()}`),
  });

  const { data: quyDoiTheoThuoc = {} } = useQuery({
    queryKey: ['all-drug-unit-conversions'],
    queryFn: () => layApi<Record<number, QuyDoiDonViThuocDto[]>>('/api/danh-muc/thuoc/quy-doi-don-vi'),
  });

  const batDauThemMoi = () => {
    datIdDangChon(null);
    datTabDangChon('chung');
    datMaThuoc('');
    datTenThuoc('');
    datMaVach('');
    datHoatChat('');
    datDonViTinh(quyTac.danhSachDonViChuan[0] || 'Hộp');
    datGiaNiemYet('0');
    datDinhMucTonToiThieu(String(quyTac.dinhMucTonToiThieuMacDinh));
    datDuocPhepDoiTra(true);
    datDangHoatDongDangChon(true);
    datLaThuocKeDon(false);
    datSoDangKy('');
    datDangBaoChe('');
    datHamLuong('');
    datNhaSanXuat('');
    datDieuKienBaoQuan('');
    datLoiBieuMau(null);
    datDangMoHopThoaiBieuMau(true);
  };

  const chonDong = (thuoc: TomTatThuocDto) => {
    datIdDangChon(thuoc.idThuoc);
    datTabDangChon('chung');
    datMaThuoc(thuoc.maThuoc);
    datTenThuoc(thuoc.tenThuoc);
    datMaVach(thuoc.maVach ?? '');
    datHoatChat(thuoc.hoatChat);
    datDonViTinh(thuoc.donViTinh);
    datGiaNiemYet(String(thuoc.giaNiemYet));
    datDinhMucTonToiThieu(String(thuoc.dinhMucTonToiThieu));
    datDuocPhepDoiTra(thuoc.duocPhepDoiTra ?? true);
    datDangHoatDongDangChon(thuoc.dangHoatDong);
    datLaThuocKeDon(Boolean(thuoc.laThuocKeDon));
    datSoDangKy(thuoc.soDangKy ?? '');
    datDangBaoChe(thuoc.dangBaoChe ?? '');
    datHamLuong(thuoc.hamLuong ?? '');
    datNhaSanXuat(thuoc.nhaSanXuat ?? '');
    datDieuKienBaoQuan(thuoc.dieuKienBaoQuan ?? '');
    datLoiBieuMau(null);
    datDangMoHopThoaiBieuMau(true);
  };

  const moHopThoaiDonViChoThuoc = (dong: TomTatThuocDto) => {
    datIdDangChon(dong.idThuoc);
    datTenThuoc(dong.tenThuoc);
    datDonViTinh(dong.donViTinh);
    datGiaNiemYet(String(dong.giaNiemYet));
    datDangMoHopThoaiBieuMau(false);
    datDangMoHopThoaiDonVi(true);
  };

  const thaoTacLuu = useMutation({
    mutationFn: async () => {
      const giaSo = Number(giaNiemYet);
      const dinhMucSo = Number(dinhMucTonToiThieu);
      if (!idDangChon && !maThuoc.trim()) throw new Error('Mã thuốc không được để trống.');
      if (!tenThuoc.trim()) throw new Error('Tên thuốc không được để trống.');
      if (!hoatChat.trim()) throw new Error('Hoạt chất không được để trống.');
      if (!donViTinh.trim()) throw new Error('Đơn vị tính cơ bản không được để trống.');
      if (Number.isNaN(giaSo) || giaSo <= 0) throw new Error('Giá niêm yết phải lớn hơn 0.');
      if (!Number.isInteger(dinhMucSo) || dinhMucSo < 0) throw new Error('Định mức tồn tối thiểu phải là số nguyên không âm.');

      const thuocHienTai = idDangChon ? danhSachThuoc.find((muc) => muc.idThuoc === idDangChon) : undefined;
      const duLieuCoBan = {
        tenThuoc: tenThuoc.trim(),
        hoatChat: hoatChat.trim(),
        donViTinh: donViTinh.trim(),
        giaNiemYet: giaSo,
        dinhMucTonToiThieu: dinhMucSo,
        dinhMucTonToiDa: thuocHienTai?.dinhMucTonToiDa ?? null,
        viTriLuuTru: thuocHienTai?.viTriLuuTru ?? null,
        duocPhepDoiTra,
        laThuocKeDon,
      };

      if (idDangChon) {
        await guiPutApi(`/api/danh-muc/thuoc/${idDangChon}`, {
          ...duLieuCoBan,
          maVach: maVach.trim(),
          soDangKy: soDangKy.trim(),
          dangBaoChe: dangBaoChe.trim(),
          hamLuong: hamLuong.trim(),
          nhaSanXuat: nhaSanXuat.trim(),
          dieuKienBaoQuan: dieuKienBaoQuan.trim(),
        });
      } else {
        await guiPostApi('/api/danh-muc/thuoc', {
          maThuoc: maThuoc.trim(),
          ...duLieuCoBan,
          maVach: maVach.trim() || null,
          soDangKy: soDangKy.trim() || null,
          dangBaoChe: dangBaoChe.trim() || null,
          hamLuong: hamLuong.trim() || null,
          nhaSanXuat: nhaSanXuat.trim() || null,
          dieuKienBaoQuan: dieuKienBaoQuan.trim() || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(idDangChon ? 'Cập nhật thuốc thành công.' : 'Thêm thuốc mới thành công.');
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-drugs'] });
      datDangMoHopThoaiBieuMau(false);
    },
    onError: (loi) => datLoiBieuMau(loi instanceof LoiApi || loi instanceof Error ? loi.message : 'Lỗi lưu thuốc.'),
  });

  const thaoTacDoiTrangThai = useMutation({
    mutationFn: (duLieu: { id: number; trangThaiTiepTheo: boolean }) =>
      guiPatchApi(`/api/danh-muc/thuoc/${duLieu.id}/trang-thai`, { dangHoatDong: duLieu.trangThaiTiepTheo }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái thuốc.');
      boNhoTruyVan.invalidateQueries({ queryKey: ['catalog-drugs'] });
      datDangHoatDongDangChon((giaTriCu) => !giaTriCu);
    },
    onError: (loi) => toast.error(loi instanceof LoiApi ? loi.message : 'Không thể đổi trạng thái.'),
  });

  return {
    coQuyenSua,
    quyTac,
    tuKhoa,
    datTuKhoa,
    boLocKeDon,
    datBoLocKeDon,
    chiDuoiDinhMuc,
    datChiDuoiDinhMuc,
    baoGomNgungHoatDong,
    datBaoGomNgungHoatDong,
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
    dangMoHopThoaiDonVi,
    datDangMoHopThoaiDonVi,
    danhSachThuoc,
    dangTai,
    biLoi,
    loiTruyVan,
    quyDoiTheoThuoc,
    batDauThemMoi,
    chonDong,
    moHopThoaiDonViChoThuoc,
    thaoTacLuu,
    thaoTacDoiTrangThai,
  };
}
