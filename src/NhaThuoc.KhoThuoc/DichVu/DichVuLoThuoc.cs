using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.SuKien;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

public sealed record MucQuanLyLoThuoc(
    DongQuanLyLoThuoc Dong,
    int SoNgayConLai,
    int SoLuongDaXuatDung,
    bool CanHan,
    bool DaHetHan,
    decimal GiaTriTon,
    bool BiKhoaXuatBan = false);

public sealed record KetQuaQuanLyLoThuoc(
    DateTime NgayThamChieu,
    int SoNgayCanhBao,
    int TongSoLo,
    int SoLoDangBan,
    int SoLoCanHan,
    int SoLoHetHan,
    int SoLoDaHuyHoacHetTon,
    int TongDonViTonKho,
    decimal TongGiaTriVonTonKho,
    IReadOnlyList<MucQuanLyLoThuoc> DanhSachMuc,
    int SoNgayKhoaXuatBan = 0);

/// <summary>
/// Dịch vụ Quản lý Lô thuốc chuyên biệt (Mục 3.2 BFD.pdf):
/// tra cứu/lọc đa tiêu chí nguồn nhập – hạn sử dụng và quét chuyển lô quá hạn (DangBan -> HetHan).
/// </summary>
public sealed class DichVuLoThuoc
{
    private readonly IKhoLoThuoc _khoLoThuoc;
    private readonly IKhoThuoc _khoThuoc;
    private readonly IDonViCongViec _donViCongViec;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly ITrucSuKienNhaThuoc _trucSuKien;

    public DichVuLoThuoc(
        IKhoLoThuoc khoLoThuoc,
        IKhoThuoc khoThuoc,
        IDonViCongViec donViCongViec,
        INguoiDungHienTai nguoiDungHienTai,
        ITrucSuKienNhaThuoc trucSuKien)
    {
        ArgumentNullException.ThrowIfNull(khoLoThuoc);
        ArgumentNullException.ThrowIfNull(khoThuoc);
        ArgumentNullException.ThrowIfNull(donViCongViec);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);
        ArgumentNullException.ThrowIfNull(trucSuKien);

        _khoLoThuoc = khoLoThuoc;
        _khoThuoc = khoThuoc;
        _donViCongViec = donViCongViec;
        _nguoiDungHienTai = nguoiDungHienTai;
        _trucSuKien = trucSuKien;
    }

    public KetQuaQuanLyLoThuoc TimKiemLo(
        DateTime ngayThamChieu,
        int soNgayCanhBao = 30,
        string? tuKhoa = null,
        int? idThuoc = null,
        TrangThaiLoThuoc? trangThai = null,
        bool chiConTon = false,
        bool chiCanHanHoacHetHan = false,
        int soNgayKhoaXuatBan = 0)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);

        if (soNgayCanhBao <= 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngưỡng ngày cảnh báo cận date phải lớn hơn 0.");
        }

        if (soNgayKhoaXuatBan < 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Ngưỡng khóa xuất bán cận hạn không được âm.");
        }

        IReadOnlyList<DongQuanLyLoThuoc> cacDongTho = _khoLoThuoc.LayDongQuanLyLo(
            tuKhoa: tuKhoa,
            idThuoc: idThuoc,
            trangThai: trangThai,
            chiConTon: chiConTon);

        DateTime ngayGoc = ngayThamChieu.Date;
        var danhSachMuc = new List<MucQuanLyLoThuoc>(cacDongTho.Count);
        int soDangBan = 0;
        int soCanHan = 0;
        int soHetHan = 0;
        int soDaHuyHoacHetTon = 0;
        int tongDonVi = 0;
        decimal tongGiaTri = 0m;

        foreach (DongQuanLyLoThuoc dong in cacDongTho)
        {
            int soNgayConLai = (dong.HanSuDung.Date - ngayGoc).Days;
            bool daHetHan = dong.TrangThai != TrangThaiLoThuoc.DaHuy && dong.HanSuDung.Date <= ngayGoc;
            bool canHan = dong.TrangThai == TrangThaiLoThuoc.DangBan
                && dong.SoLuongTon > 0
                && !daHetHan
                && soNgayConLai <= soNgayCanhBao;
            bool biKhoaXuatBan = dong.TrangThai == TrangThaiLoThuoc.DangBan
                && dong.SoLuongTon > 0
                && !daHetHan
                && soNgayKhoaXuatBan > 0
                && soNgayConLai <= soNgayKhoaXuatBan;

            if (chiCanHanHoacHetHan
                && (dong.TrangThai == TrangThaiLoThuoc.HetTon || dong.SoLuongTon <= 0 || (!canHan && !daHetHan)))
            {
                continue;
            }

            int daSuDung = Math.Max(0, dong.SoLuongNhapBanDau - dong.SoLuongTon);
            decimal giaTriTon = dong.SoLuongTon * dong.GiaVonLichSu;
            danhSachMuc.Add(new MucQuanLyLoThuoc(dong, soNgayConLai, daSuDung, canHan, daHetHan, giaTriTon, biKhoaXuatBan));

            if (dong.TrangThai == TrangThaiLoThuoc.DangBan)
            {
                soDangBan++;
            }
            else if (dong.TrangThai is TrangThaiLoThuoc.DaHuy or TrangThaiLoThuoc.HetTon)
            {
                soDaHuyHoacHetTon++;
            }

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

        return new KetQuaQuanLyLoThuoc(
            NgayThamChieu: ngayGoc,
            SoNgayCanhBao: soNgayCanhBao,
            TongSoLo: danhSachMuc.Count,
            SoLoDangBan: soDangBan,
            SoLoCanHan: soCanHan,
            SoLoHetHan: soHetHan,
            SoLoDaHuyHoacHetTon: soDaHuyHoacHetTon,
            TongDonViTonKho: tongDonVi,
            TongGiaTriVonTonKho: tongGiaTri,
            DanhSachMuc: danhSachMuc.AsReadOnly(),
            SoNgayKhoaXuatBan: soNgayKhoaXuatBan);
    }

    /// <summary>
    /// Quét toàn bộ lô đang DangBan nhưng đã quá hạn tại ngayThamChieu và chuyển sang HetHan trong 1 ACID Transaction.
    /// </summary>
    public int DanhDauCacLoHetHan(DateTime ngayThamChieu, DateTime? thoiDiemHienTai = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        DateTime thoiDiemHieuLuc = thoiDiemHienTai ?? DateTime.Now;
        var cacIdThuocBiAnhHuong = new HashSet<int>();
        int soLoCapNhat = 0;

        _donViCongViec.BatDauGiaoDich();
        try
        {
            IReadOnlyList<LoThuoc> cacLoQuaHan = _khoLoThuoc.LayCacLoDangBanDaHetHan(ngayThamChieu, _donViCongViec);
            foreach (LoThuoc lo in cacLoQuaHan)
            {
                lo.DanhDauHetHan(ngayThamChieu, thoiDiemHieuLuc);
                _khoLoThuoc.CapNhat(lo, _donViCongViec);
                cacIdThuocBiAnhHuong.Add(lo.IdThuoc);
                soLoCapNhat++;
            }

            _donViCongViec.XacNhanGiaoDich();
        }
        catch
        {
            _donViCongViec.HoanTacGiaoDich();
            throw;
        }

        foreach (int idThuoc in cacIdThuocBiAnhHuong)
        {
            Thuoc? thuoc = _khoThuoc.LayTheoId(idThuoc);
            if (thuoc is null)
            {
                continue;
            }

            IReadOnlyList<LoThuoc> loDuocPhepBan = _khoLoThuoc.LayCacLoDuocPhepBanTheoThuoc(idThuoc, ngayThamChieu, null);
            int tonConLai = loDuocPhepBan.Sum(lo => lo.SoLuongTon);
            DateTime? hanDungGanNhat = loDuocPhepBan.Select(lo => (DateTime?)lo.HanSuDung).Min();

            _trucSuKien.PhatSuKien(new SuKienTonKhoThayDoi(
                IdThuoc: thuoc.Id,
                TenThuoc: thuoc.TenThuoc,
                SoLuongTonHienTai: tonConLai,
                DinhMucTonToiThieu: thuoc.DinhMucTonToiThieu,
                LyDo: "Cập nhật lô hết hạn sử dụng",
                ThoiDiemPhatSinh: thoiDiemHieuLuc,
                HanSuDungGanNhat: hanDungGanNhat));
        }

        return soLoCapNhat;
    }
}
