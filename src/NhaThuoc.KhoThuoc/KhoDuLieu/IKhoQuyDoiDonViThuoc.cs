using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.MienNghiepVu;

namespace NhaThuoc.KhoThuoc.KhoDuLieu;

public interface IKhoQuyDoiDonViThuoc
{
    IReadOnlyList<QuyDoiDonViThuoc> LayTheoIdThuoc(int idThuoc, IDonViCongViec? donViCongViec = null);

    IReadOnlyDictionary<int, IReadOnlyList<QuyDoiDonViThuoc>> LayTatCaNhomTheoIdThuoc(IDonViCongViec? donViCongViec = null);

    void ThayTheChoThuoc(int idThuoc, IReadOnlyList<QuyDoiDonViThuoc> danhSachQuyDoi, IDonViCongViec? donViCongViec = null);
}
