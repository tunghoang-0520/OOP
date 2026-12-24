using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.SuKien;

namespace NhaThuoc.WebApi.DichVu;

/// <summary>
/// Cầu nối GoF Observer (ITrucSuKienNhaThuoc) sang Server-Sent Events (SSE) cho React UI.
/// Tự động hủy đăng ký trong Dispose để không rò rỉ tài nguyên.
/// </summary>
public sealed class BoPhatSuKienThoiGianThuc :
    IBoQuanSatSuKien<SuKienTonKhoThayDoi>,
    IBoQuanSatSuKien<SuKienHoaDonHoanTat>,
    IBoQuanSatSuKien<SuKienHoaDonDaHuy>,
    IDisposable
{
    private readonly ITrucSuKienNhaThuoc _trucSuKien;
    private readonly ConcurrentDictionary<Guid, Channel<string>> _danhSachKhach = new();
    private bool _daGiaiPhong;

    public BoPhatSuKienThoiGianThuc(ITrucSuKienNhaThuoc trucSuKien)
    {
        ArgumentNullException.ThrowIfNull(trucSuKien);
        _trucSuKien = trucSuKien;
        _trucSuKien.DangKy<SuKienTonKhoThayDoi>(this);
        _trucSuKien.DangKy<SuKienHoaDonHoanTat>(this);
        _trucSuKien.DangKy<SuKienHoaDonDaHuy>(this);
    }

    public (Guid IdKhach, ChannelReader<string> BoDoc) DangKyNhan()
    {
        var id = Guid.NewGuid();
        var kenh = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        _danhSachKhach[id] = kenh;
        return (id, kenh.Reader);
    }

    public void HuyDangKyNhan(Guid idKhach)
    {
        if (_danhSachKhach.TryRemove(idKhach, out var kenh))
        {
            kenh.Writer.TryComplete();
        }
    }

    public void XuLy(SuKienTonKhoThayDoi suKienMien)
    {
        PhatSong("cap-nhat-canh-bao", new
        {
            loai = "ton-kho-thay-doi",
            idThuoc = suKienMien.IdThuoc,
            tenThuoc = suKienMien.TenThuoc,
            soLuongTonHienTai = suKienMien.SoLuongTonHienTai,
            lyDo = suKienMien.LyDo,
            thoiDiemPhatSinh = suKienMien.ThoiDiemPhatSinh
        });
    }

    public void XuLy(SuKienHoaDonHoanTat suKienMien)
    {
        PhatSong("cap-nhat-chi-so", new
        {
            loai = "hoa-don-hoan-tat",
            idHoaDon = suKienMien.IdHoaDon,
            maHoaDon = suKienMien.MaHoaDon,
            tongThanhToan = suKienMien.TongThanhToan,
            thoiDiemPhatSinh = suKienMien.ThoiDiemHoanTat
        });
    }

    public void XuLy(SuKienHoaDonDaHuy suKienMien)
    {
        PhatSong("cap-nhat-chi-so", new
        {
            loai = "hoa-don-da-huy",
            idHoaDon = suKienMien.IdHoaDon,
            maHoaDon = suKienMien.MaHoaDon,
            tongThanhToan = suKienMien.TongThanhToan,
            thoiDiemPhatSinh = suKienMien.ThoiDiemHuy
        });
    }

    private void PhatSong(string tenSuKien, object duLieu)
    {
        string json = JsonSerializer.Serialize(new { tenSuKien, duLieu });
        foreach (var cap in _danhSachKhach)
        {
            cap.Value.Writer.TryWrite(json);
        }
    }

    public void Dispose()
    {
        if (_daGiaiPhong)
        {
            return;
        }

        _trucSuKien.HuyDangKy<SuKienTonKhoThayDoi>(this);
        _trucSuKien.HuyDangKy<SuKienHoaDonHoanTat>(this);
        _trucSuKien.HuyDangKy<SuKienHoaDonDaHuy>(this);

        foreach (var cap in _danhSachKhach)
        {
            cap.Value.Writer.TryComplete();
        }
        _danhSachKhach.Clear();
        _daGiaiPhong = true;
    }
}
