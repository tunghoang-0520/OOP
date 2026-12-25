using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;
using NhaThuoc.DungChung.BaoMat;
using NhaThuoc.KhoThuoc.MienNghiepVu;
using NhaThuoc.KhoThuoc.KhoDuLieu;

namespace NhaThuoc.KhoThuoc.DichVu;

/// <summary>
/// Dịch vụ quản lý Danh mục Thuốc &amp; Nhà cung cấp (UC03/UC04) kèm kiểm tra RBAC.
/// </summary>
public sealed class DichVuDanhMuc
{
    private readonly IKhoThuoc _khoThuoc;
    private readonly IKhoNhaCungCap _khoNhaCungCap;
    private readonly INguoiDungHienTai _nguoiDungHienTai;
    private readonly IKhoQuyDoiDonViThuoc? _khoQuyDoiDonVi;
    private readonly IDonViCongViec? _donViCongViec;

    public DichVuDanhMuc(
        IKhoThuoc khoThuoc,
        IKhoNhaCungCap khoNhaCungCap,
        INguoiDungHienTai nguoiDungHienTai,
        IKhoQuyDoiDonViThuoc? khoQuyDoiDonVi = null,
        IDonViCongViec? donViCongViec = null)
    {
        ArgumentNullException.ThrowIfNull(khoThuoc);
        ArgumentNullException.ThrowIfNull(khoNhaCungCap);
        ArgumentNullException.ThrowIfNull(nguoiDungHienTai);

        _khoThuoc = khoThuoc;
        _khoNhaCungCap = khoNhaCungCap;
        _nguoiDungHienTai = nguoiDungHienTai;
        _khoQuyDoiDonVi = khoQuyDoiDonVi;
        _donViCongViec = donViCongViec;
    }

    public IReadOnlyList<ThongTinTomTatThuocDto> TimKiemThuoc(
        string? tuKhoa = null,
        bool chiDuoiDinhMucToiThieu = false,
        bool baoGomNgungHoatDong = false,
        bool? laThuocKeDon = null)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        return _khoThuoc.TimKiem(tuKhoa, chiDuoiDinhMucToiThieu, baoGomNgungHoatDong, laThuocKeDon: laThuocKeDon);
    }

    public IReadOnlyList<QuyDoiDonViThuoc> LayQuyDoiDonViThuoc(int idThuoc)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        if (_khoQuyDoiDonVi is null)
        {
            return [];
        }

        return _khoQuyDoiDonVi.LayTheoIdThuoc(idThuoc);
    }

    public IReadOnlyDictionary<int, IReadOnlyList<QuyDoiDonViThuoc>> LayTatCaQuyDoiDonViThuoc()
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        if (_khoQuyDoiDonVi is null)
        {
            return new Dictionary<int, IReadOnlyList<QuyDoiDonViThuoc>>();
        }

        return _khoQuyDoiDonVi.LayTatCaNhomTheoIdThuoc();
    }

    public IReadOnlyList<QuyDoiDonViThuoc> LuuQuyDoiDonViThuoc(
        int idThuoc,
        IReadOnlyList<QuyDoiDonViThuoc> danhSachMuc)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        if (_khoQuyDoiDonVi is null)
        {
            throw new NgoaiLeQuyTacNghiepVu("Kho lưu trữ quy đổi đơn vị chưa được cấu hình.");
        }

        Thuoc thuoc = _khoThuoc.LayTheoId(idThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy thuốc #{idThuoc}.");

        if (!thuoc.DangHoatDong)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Thuốc '{thuoc.TenThuoc}' đã ngừng kinh doanh, không thể cập nhật quy đổi đơn vị.");
        }

        ArgumentNullException.ThrowIfNull(danhSachMuc);

        var tapDonVi = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var danhSachChuanHoa = new List<QuyDoiDonViThuoc>(danhSachMuc.Count);
        int thuTu = 0;

        foreach (QuyDoiDonViThuoc muc in danhSachMuc)
        {
            if (muc is null)
            {
                throw new NgoaiLeDuLieuKhongHopLe("Danh sách quy đổi đơn vị chứa phần tử rỗng (null).");
            }

            if (!muc.LaDonViCoSo && muc.HeSoQuyDoi == 1)
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Đơn vị '{muc.TenDonVi}' không phải đơn vị cơ sở nên hệ số quy đổi phải lớn hơn 1.");
            }

            if (!tapDonVi.Add(muc.TenDonVi))
            {
                throw new NgoaiLeDuLieuKhongHopLe($"Đơn vị tính '{muc.TenDonVi}' bị trùng lặp trong bảng quy đổi.");
            }

            danhSachChuanHoa.Add(new QuyDoiDonViThuoc(
                idThuoc: thuoc.Id,
                tenDonVi: muc.TenDonVi,
                heSoQuyDoi: muc.HeSoQuyDoi,
                giaBan: muc.GiaBan,
                laDonViCoSo: muc.LaDonViCoSo,
                thuTuHienThi: thuTu++));
        }

        if (danhSachChuanHoa.Count > 0)
        {
            int soDonViCoSo = danhSachChuanHoa.Count(muc => muc.LaDonViCoSo);
            if (soDonViCoSo != 1)
            {
                throw new NgoaiLeDuLieuKhongHopLe(
                    $"Bảng quy đổi đơn vị phải có đúng 1 đơn vị cơ sở (hiện có {soDonViCoSo}).");
            }
        }

        if (_donViCongViec is not null)
        {
            _donViCongViec.BatDauGiaoDich();
            try
            {
                _khoQuyDoiDonVi.ThayTheChoThuoc(thuoc.Id, danhSachChuanHoa, _donViCongViec);
                _donViCongViec.XacNhanGiaoDich();
            }
            catch
            {
                _donViCongViec.HoanTacGiaoDich();
                throw;
            }
        }
        else
        {
            _khoQuyDoiDonVi.ThayTheChoThuoc(thuoc.Id, danhSachChuanHoa);
        }

        return _khoQuyDoiDonVi.LayTheoIdThuoc(thuoc.Id);
    }

    public IReadOnlyList<NhaCungCap> LayDanhSachNhaCungCap(
        string? tuKhoa = null,
        bool baoGomNgungHoatDong = false)
    {
        KiemTraVaiTro.YeuCauDaDangNhap(_nguoiDungHienTai);
        return _khoNhaCungCap.LayTatCa(tuKhoa, baoGomNgungHoatDong);
    }

    public int TaoThuoc(Thuoc thuoc)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(thuoc);

        if (_khoThuoc.LayTheoMa(thuoc.MaThuoc) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã thuốc '{thuoc.MaThuoc}' đã tồn tại trong hệ thống.");
        }

        if (!string.IsNullOrWhiteSpace(thuoc.MaVach))
        {
            if (_khoThuoc.LayTheoMaVach(thuoc.MaVach) is not null)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Mã vạch '{thuoc.MaVach}' đã được gán cho một thuốc khác.");
            }
        }

        return _khoThuoc.Them(thuoc);
    }

    public void CapNhatThuoc(
        int idThuoc,
        string tenThuoc,
        string hoatChat,
        string donViTinh,
        decimal giaNiemYet,
        int dinhMucTonToiThieu,
        string? dieuKienBaoQuan = null,
        bool? duocPhepDoiTra = null,
        string? maVach = null,
        int? dinhMucTonToiDa = null,
        string? soDangKy = null,
        string? dangBaoChe = null,
        string? hamLuong = null,
        string? nhaSanXuat = null,
        bool? laThuocKeDon = null,
        string? viTriLuuTru = null)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        Thuoc thuoc = _khoThuoc.LayTheoId(idThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy thuốc #{idThuoc}.");

        if (!string.IsNullOrWhiteSpace(maVach))
        {
            string maVachChuan = maVach.Trim();
            Thuoc? thuocTrungMaVach = _khoThuoc.LayTheoMaVach(maVachChuan);
            if (thuocTrungMaVach is not null && thuocTrungMaVach.Id != idThuoc)
            {
                throw new NgoaiLeQuyTacNghiepVu($"Mã vạch '{maVachChuan}' đã được gán cho thuốc '{thuocTrungMaVach.TenThuoc}'.");
            }
        }

        thuoc.CapNhatThongTin(
            tenThuoc,
            hoatChat,
            donViTinh,
            dieuKienBaoQuan: dieuKienBaoQuan,
            duocPhepDoiTra: duocPhepDoiTra,
            maVach: maVach,
            soDangKy: soDangKy,
            dangBaoChe: dangBaoChe,
            hamLuong: hamLuong,
            nhaSanXuat: nhaSanXuat,
            laThuocKeDon: laThuocKeDon,
            viTriLuuTru: viTriLuuTru);
        thuoc.DoiGiaNiemYet(giaNiemYet);
        int? dinhMucToiDaGiuLai = dinhMucTonToiDa
            ?? (thuoc.DinhMucTonToiDa.HasValue && thuoc.DinhMucTonToiDa.Value > dinhMucTonToiThieu
                ? thuoc.DinhMucTonToiDa
                : null);
        thuoc.CapNhatDinhMucTonToiDa(null);
        thuoc.CapNhatDinhMucTonToiThieu(dinhMucTonToiThieu);
        thuoc.CapNhatDinhMucTonToiDa(dinhMucToiDaGiuLai);
        _khoThuoc.CapNhat(thuoc);
    }

    public void DatTrangThaiHoatDongThuoc(int idThuoc, bool dangHoatDong)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        Thuoc thuoc = _khoThuoc.LayTheoId(idThuoc)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy thuốc #{idThuoc}.");

        if (dangHoatDong)
        {
            thuoc.KichHoat();
        }
        else
        {
            thuoc.VoHieuHoa();
        }

        _khoThuoc.CapNhat(thuoc);
    }

    public int TaoNhaCungCap(NhaCungCap nhaCungCap)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);
        ArgumentNullException.ThrowIfNull(nhaCungCap);

        if (_khoNhaCungCap.LayTheoMa(nhaCungCap.MaNhaCungCap) is not null)
        {
            throw new NgoaiLeQuyTacNghiepVu($"Mã nhà cung cấp '{nhaCungCap.MaNhaCungCap}' đã tồn tại.");
        }

        return _khoNhaCungCap.Them(nhaCungCap);
    }

    public void CapNhatNhaCungCap(
        int idNhaCungCap,
        string tenNhaCungCap,
        string? maSoThue,
        string? soDienThoai,
        string? email,
        string? diaChi,
        string? nguoiLienHe = null,
        int hanThanhToanNgay = 30)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(idNhaCungCap)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{idNhaCungCap}.");

        nhaCungCap.CapNhatHoSo(
            tenNhaCungCap,
            maSoThue,
            soDienThoai,
            email,
            diaChi,
            nguoiLienHe,
            hanThanhToanNgay);
        _khoNhaCungCap.CapNhat(nhaCungCap);
    }

    public void DatTrangThaiHoatDongNhaCungCap(int idNhaCungCap, bool dangHoatDong)
    {
        KiemTraVaiTro.YeuCauVaiTro(_nguoiDungHienTai, VaiTroNguoiDung.QuanTriVien, VaiTroNguoiDung.ThuKho);

        NhaCungCap nhaCungCap = _khoNhaCungCap.LayTheoId(idNhaCungCap)
            ?? throw new NgoaiLeDuLieuKhongHopLe($"Không tìm thấy nhà cung cấp #{idNhaCungCap}.");

        if (dangHoatDong)
        {
            nhaCungCap.KichHoat();
        }
        else
        {
            if (nhaCungCap.CongNoHienTai > 0m)
            {
                throw new NgoaiLeQuyTacNghiepVu(
                    $"Nhà cung cấp '{nhaCungCap.TenNhaCungCap}' còn công nợ {nhaCungCap.CongNoHienTai:#,##0} VNĐ. Vui lòng tất toán công nợ trước khi ngừng hợp tác.");
            }

            nhaCungCap.VoHieuHoa();
        }

        _khoNhaCungCap.CapNhat(nhaCungCap);
    }
}
