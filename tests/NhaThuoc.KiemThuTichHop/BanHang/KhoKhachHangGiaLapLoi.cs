using NhaThuoc.BanHang.MienNghiepVu;
using NhaThuoc.BanHang.KhoDuLieu;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;
using NhaThuoc.DungChung.NgoaiLe;

namespace NhaThuoc.KiemThuTichHop.BanHang;

/// <summary>
/// GoF Decorator bọc IKhoKhachHang thật (KhoKhachHangSql) để tiêm lỗi NgoaiLeTruyCapDuLieu
/// có chủ đích tại bước cuối CapNhatDiemVaHang (sau khi TV1 đã trừ/hoàn LoThuoc và TV2 đã ghi HoaDon trong cùng SqlTransaction).
/// Dùng kiểm chứng ACID Rollback xuyên phân hệ TV1 ↔ TV2 cho IT04, IT06 và IT13.
/// </summary>
public sealed class KhoKhachHangGiaLapLoi : IKhoKhachHang
{
    private readonly IKhoKhachHang _khoGoc;

    public bool LoiKhiCapNhatDiem { get; set; }
    public string ThongDiepLoi { get; set; } =
        "FAULT_INJECTION: Mô phỏng sự cố CSDL có chủ đích ở bước cập nhật điểm tích lũy khách hàng.";

    public int SoLanGoiCapNhatDiem { get; private set; }
    public int SoLanTiemLoi { get; private set; }

    public KhoKhachHangGiaLapLoi(IKhoKhachHang khoGoc, bool loiKhiCapNhatDiem = true)
    {
        ArgumentNullException.ThrowIfNull(khoGoc);
        _khoGoc = khoGoc;
        LoiKhiCapNhatDiem = loiKhiCapNhatDiem;
    }

    public KhachHang? LayTheoId(int idKhachHang, IDonViCongViec? donViCongViec = null)
        => _khoGoc.LayTheoId(idKhachHang, donViCongViec);

    public KhachHang? LayTheoMa(string maKhachHang, IDonViCongViec? donViCongViec = null)
        => _khoGoc.LayTheoMa(maKhachHang, donViCongViec);

    public KhachHang? LayTheoSoDienThoai(string soDienThoai, IDonViCongViec? donViCongViec = null)
        => _khoGoc.LayTheoSoDienThoai(soDienThoai, donViCongViec);

    public IReadOnlyList<KhachHang> TimKiem(
        string? tuKhoa = null,
        HangKhachHang? hangKhachHang = null,
        bool? dangHoatDong = null,
        IDonViCongViec? donViCongViec = null)
        => _khoGoc.TimKiem(tuKhoa, hangKhachHang, dangHoatDong, donViCongViec);

    public int ThemMoi(KhachHang khachHang, IDonViCongViec? donViCongViec = null)
        => _khoGoc.ThemMoi(khachHang, donViCongViec);

    public void CapNhat(KhachHang khachHang, IDonViCongViec? donViCongViec = null)
        => _khoGoc.CapNhat(khachHang, donViCongViec);

    public void CapNhatDiemVaHang(
        int idKhachHang,
        int diemTichLuy,
        HangKhachHang hangKhachHang,
        DateTime ngayCapNhat,
        IDonViCongViec? donViCongViec = null)
    {
        SoLanGoiCapNhatDiem++;

        if (LoiKhiCapNhatDiem)
        {
            SoLanTiemLoi++;
            throw new NgoaiLeTruyCapDuLieu(ThongDiepLoi);
        }

        _khoGoc.CapNhatDiemVaHang(idKhachHang, diemTichLuy, hangKhachHang, ngayCapNhat, donViCongViec);
    }
}
