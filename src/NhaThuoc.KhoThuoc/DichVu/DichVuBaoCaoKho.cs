using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

public sealed record MucBaoCaoLoTonKho(
    DongBaoCaoLoTonKho Dong,
    int SoNgayConLai,
    bool CanHan,
    bool DaHetHan,
    decimal GiaTriTon);

public sealed record KetQuaBaoCaoTonKhoCanHan(
    DateTime NgayThamChieu,
    int SoNgayCanhBao,
    int TongSoLo,
    int SoLoCanHan,
    int SoLoHetHan,
    int TongDonViTonKho,
    decimal TongGiaTriVonTonKho,
    IReadOnlyList<MucBaoCaoLoTonKho> DanhSachMuc);

public sealed record TomTatCongNoNcc(
    int IdNhaCungCap,
    string MaNhaCungCap,
    string TenNhaCungCap,
    int SoPhieuNhapHoanTatTrongKy,
    decimal TongTienNhapTrongKy,
    decimal CongNoHienTai,
    decimal TongDaThanhToanTrongKy = 0m);

public sealed record KetQuaBaoCaoNhapHangCongNo(
    DateTime TuNgay,
    DateTime DenNgay,
    int TongSoPhieuNhapHoanTat,
    decimal TongTienNhap,
    decimal TongCongNoHienTai,
    IReadOnlyList<DongBaoCaoNhapHangNcc> DanhSachDongNhap,
    IReadOnlyList<TomTatCongNoNcc> TomTatNhaCungCap,
    decimal TongCongNoDaTraTrongKy = 0m);

/// <summary>
/// Dịch vụ tổng hợp Báo cáo Kho BC01 (Báo cáo Tồn kho) và BC02 (Nhập hàng &amp; Công nợ NCC).
/// </summary>
public sealed class DichVuBaoCaoKho
{
    private readonly IKhoLoThuoc _khoLoThuoc;
    private readonly IKhoPhieuNhap _khoPhieuNhap;
    private readonly IKhoNhaCungCap _khoNhaCungCap;
    private readonly IKhoPhieuThanhToanCongNo? _khoThanhToanCongNo;
    private readonly INguoiDungHienTai _nguoiDungHienTai;

    public DichVuBaoCaoKho(
        IKhoLoThuoc khoLoThuoc,
        IKhoPhieuNhap khoPhieuNhap,
        IKhoNhaCungCap khoNhaCungCap,
        INguoiDungHienTai nguoiDungHienTai,
        IKhoPhieuThanhToanCongNo? khoThanhToanCongNo = null)
    {
        ArgumentNullException.ThrowIfNull(khoLoThuoc);
        ArgumentNullException.ThrowIfNull(khoPhieuNhap);
        ArgumentNullException.ThrowIfNull(khoNhaCungCap);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoLoThuoc = khoLoThuoc;
        _khoPhieuNhap = khoPhieuNhap;
        _khoNhaCungCap = khoNhaCungCap;
        _nguoiDungHienTai = nguoiDungHienTai;
        _khoThanhToanCongNo = khoThanhToanCongNo;
    }

    public KetQuaBaoCaoTonKhoCanHan LayBaoCaoTonKhoVaCanHan(
        DateTime ngayThamChieu,
        int soNgayCanhBao = 30,
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        bool chiCanHanHoacHetHan = false)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        if (soNgayCanhBao <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        IReadOnlyList<DongBaoCaoLoTonKho> cacDongTho = _khoLoThuoc.LayDongBaoCaoTonKho(idThuoc, trangThai);
        DateTime ngayGoc = ngayThamChieu.Date;

        var danhSachMuc = new List<MucBaoCaoLoTonKho>(cacDongTho.Count);
        int soCanHan = 0;
        int soHetHan = 0;
        int tongDonVi = 0;
        decimal tongGiaTri = 0m;

        foreach (var dong in cacDongTho)
        {
            int soNgayConLai = (dong.HanSuDung.Date - ngayGoc).Days;
            bool daHetHan = dong.TrangThai != TrangThaiLoThuoc.DaHuy && dong.HanSuDung.Date <= ngayGoc;
            bool canHan = dong.TrangThai == TrangThaiLoThuoc.DangBan
                && dong.SoLuongTon > 0
                && !daHetHan
                && soNgayConLai <= soNgayCanhBao;

            if (chiCanHanHoacHetHan && !canHan && !(daHetHan && dong.SoLuongTon > 0))
            {
                continue;
            }

            decimal giaTriTon = dong.SoLuongTon * dong.GiaVonLichSu;
            danhSachMuc.Add(new MucBaoCaoLoTonKho(dong, soNgayConLai, canHan, daHetHan, giaTriTon));

            if (canHan)
            {
                soCanHan++;
            }

            if (daHetHan && dong.SoLuongTon > 0)
            {
                soHetHan++;
            }

            if (dong.TrangThai != TrangThaiLoThuoc.DaHuy && dong.SoLuongTon > 0)
            {
                tongDonVi += dong.SoLuongTon;
                tongGiaTri += giaTriTon;
            }
        }

        return new KetQuaBaoCaoTonKhoCanHan(
            NgayThamChieu: ngayGoc,
            SoNgayCanhBao: soNgayCanhBao,
            TongSoLo: danhSachMuc.Count,
            SoLoCanHan: soCanHan,
            SoLoHetHan: soHetHan,
            TongDonViTonKho: tongDonVi,
            TongGiaTriVonTonKho: tongGiaTri,
            DanhSachMuc: danhSachMuc.AsReadOnly());
    }

    public KetQuaBaoCaoNhapHangCongNo LayBaoCaoNhapHangVaCongNo(
        DateTime tuNgay,
        DateTime denNgay,
        int? idNhaCungCap = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        if (denNgay < tuNgay)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        IReadOnlyList<DongBaoCaoNhapHangNcc> cacDong = _khoPhieuNhap.LayDongBaoCaoNhapHang(tuNgay, denNgay, idNhaCungCap);
        var danhSachNcc = _khoNhaCungCap.LayTatCa(baoGomNgungHoatDong: true)
            .Where(nhaCungCap => idNhaCungCap is null || nhaCungCap.Id == idNhaCungCap.Value)
            .ToList();

        var nhomHoanTat = cacDong
            .Where(dong => dong.TrangThai == TrangThaiChungTu.HoanTat)
            .GroupBy(dong => dong.IdNhaCungCap)
            .ToDictionary(
                nhom => nhom.Key,
                nhom => (SoLuong: nhom.Count(), TongTien: nhom.Sum(dong => dong.TongTienNhap), TraTruoc: nhom.Sum(dong => dong.SoTienDaThanhToan)));

        IReadOnlyDictionary<int, decimal>? daTraTheoNcc = _khoThanhToanCongNo?
            .LayTongTienDaThanhToanHoanTatTheoNcc(tuNgay, denNgay, idNhaCungCap);

        var danhSachTomTat = new List<TomTatCongNoNcc>(danhSachNcc.Count);
        foreach (var ncc in danhSachNcc)
        {
            nhomHoanTat.TryGetValue(ncc.Id, out var thongKe);
            decimal tienChiNo = daTraTheoNcc is not null && daTraTheoNcc.TryGetValue(ncc.Id, out decimal daTra)
                ? daTra
                : 0m;
            decimal tongDaTraTrongKy = tienChiNo + thongKe.TraTruoc;

            danhSachTomTat.Add(new TomTatCongNoNcc(
                IdNhaCungCap: ncc.Id,
                MaNhaCungCap: ncc.MaNhaCungCap,
                TenNhaCungCap: ncc.TenNhaCungCap,
                SoPhieuNhapHoanTatTrongKy: thongKe.SoLuong,
                TongTienNhapTrongKy: thongKe.TongTien,
                CongNoHienTai: ncc.CongNoHienTai,
                TongDaThanhToanTrongKy: tongDaTraTrongKy));
        }

        int tongPhieuHoanTat = cacDong.Count(dong => dong.TrangThai == TrangThaiChungTu.HoanTat);
        decimal tongTienNhap = cacDong
            .Where(dong => dong.TrangThai == TrangThaiChungTu.HoanTat)
            .Sum(dong => dong.TongTienNhap);
        decimal tongCongNoHienTai = danhSachTomTat.Sum(tomTat => tomTat.CongNoHienTai);
        decimal tongDaTra = danhSachTomTat.Sum(tomTat => tomTat.TongDaThanhToanTrongKy);

        return new KetQuaBaoCaoNhapHangCongNo(
            TuNgay: tuNgay,
            DenNgay: denNgay,
            TongSoPhieuNhapHoanTat: tongPhieuHoanTat,
            TongTienNhap: tongTienNhap,
            TongCongNoHienTai: tongCongNoHienTai,
            DanhSachDongNhap: cacDong,
            TomTatNhaCungCap: danhSachTomTat.AsReadOnly(),
            TongCongNoDaTraTrongKy: tongDaTra);
    }
}
