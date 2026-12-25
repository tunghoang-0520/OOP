using NhaThuoc.DungChung.HopDong;
using NhaThuoc.DungChung.HopDong.DuLieuTruyen;
using NhaThuoc.DungChung.NgoaiLe;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NhaThuoc.HaTang.XuatBaoCao;

/// <summary>
/// Bộ xuất báo cáo PDF (.pdf) sử dụng QuestPDF có nhúng font Arial Unicode sạch dấu tiếng Việt.
/// </summary>
public sealed class BoXuatPdf : IBoXuatBaoCao
{
    private static readonly object KhoaFont = new();
    private static volatile bool _daKhoiTaoFont;
    private static string _tenFontDaDangKy = "Arial";

    public string MaDinhDang => "PDF";
    public string TenHienThi => "PDF (.pdf)";
    public string PhanMoRongTep => ".pdf";

    public void XuatBaoCao(YeuCauXuatBaoCao yeuCau, string duongDanTepXuat)
    {
        ArgumentNullException.ThrowIfNull(yeuCau);

        if (string.IsNullOrWhiteSpace(duongDanTepXuat))
        {
            throw new NgoaiLeDuLieuKhongHopLe("Đường dẫn tệp xuất PDF không được để trống.");
        }

        if (yeuCau.TieuDeCot is null || yeuCau.TieuDeCot.Count == 0)
        {
            throw new NgoaiLeDuLieuKhongHopLe("Báo cáo xuất PDF phải có ít nhất một cột tiêu đề.");
        }

        IReadOnlyList<IReadOnlyList<string>> cacDong = yeuCau.CacDong ?? [];
        string dongThongTinXuat = string.IsNullOrWhiteSpace(yeuCau.NguoiTao)
            ? $"Ngày xuất: {yeuCau.ThoiDiemTao:dd/MM/yyyy HH:mm}"
            : $"Ngày xuất: {yeuCau.ThoiDiemTao:dd/MM/yyyy HH:mm} | Người xuất: {yeuCau.NguoiTao}";

        DamBaoCauHinhQuestPdf();

        try
        {
            string? thuMuc = Path.GetDirectoryName(Path.GetFullPath(duongDanTepXuat));
            if (!string.IsNullOrWhiteSpace(thuMuc))
            {
                Directory.CreateDirectory(thuMuc);
            }

            Document.Create(vungChua =>
            {
                vungChua.Page(trang =>
                {
                    trang.Size(yeuCau.TieuDeCot.Count >= 7 ? PageSizes.A4.Landscape() : PageSizes.A4);
                    trang.Margin(24);
                    trang.DefaultTextStyle(kieuChu => kieuChu
                        .FontFamily(_tenFontDaDangKy)
                        .FontSize(9f)
                        .FontColor("#0F172A"));

                    trang.Header().Column(cotTieuDe =>
                    {
                        cotTieuDe.Item().Text(yeuCau.TieuDeBaoCao)
                            .FontSize(15)
                            .Bold()
                            .FontColor("#0F766E");

                        if (!string.IsNullOrWhiteSpace(yeuCau.PhuDe))
                        {
                            cotTieuDe.Item().PaddingTop(2).Text(yeuCau.PhuDe)
                                .FontSize(10)
                                .Italic()
                                .FontColor("#334155");
                        }

                        cotTieuDe.Item().PaddingTop(4).PaddingBottom(6).BorderBottom(1).BorderColor("#CBD5E1")
                            .Text(dongThongTinXuat)
                            .FontSize(8.5f)
                            .FontColor("#64748B");
                    });

                    trang.Content().PaddingVertical(10).Column(cotNoiDung =>
                    {
                        cotNoiDung.Item().Table(bang =>
                        {
                            bang.ColumnsDefinition(cacCot =>
                            {
                                for (int chiSo = 0; chiSo < yeuCau.TieuDeCot.Count; chiSo++)
                                {
                                    cacCot.RelativeColumn();
                                }
                            });

                            bang.Header(tieuDeBang =>
                            {
                                foreach (string tieuDe in yeuCau.TieuDeCot)
                                {
                                    tieuDeBang.Cell()
                                        .Background("#0F766E")
                                        .Padding(5)
                                        .Text(tieuDe)
                                        .Bold()
                                        .FontSize(8.5f)
                                        .FontColor(Colors.White);
                                }
                            });

                            for (int chiSo = 0; chiSo < cacDong.Count; chiSo++)
                            {
                                string mauNenDong = chiSo % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                                IReadOnlyList<string> duLieuDong = cacDong[chiSo] ?? [];

                                for (int chiSoPhu = 0; chiSoPhu < yeuCau.TieuDeCot.Count; chiSoPhu++)
                                {
                                    string giaTri = chiSoPhu < duLieuDong.Count ? (duLieuDong[chiSoPhu] ?? string.Empty) : string.Empty;
                                    bang.Cell()
                                        .Background(mauNenDong)
                                        .BorderBottom(0.5f)
                                        .BorderColor("#E2E8F0")
                                        .Padding(4)
                                        .Text(giaTri)
                                        .FontSize(8.5f);
                                }
                            }
                        });

                        if (yeuCau.TongHopSoLieu is { Count: > 0 })
                        {
                            cotNoiDung.Item().PaddingTop(12).Background("#F0FDFA").Border(0.75f).BorderColor("#99F6E4").Padding(8)
                                .Column(cotTongHop =>
                                {
                                    cotTongHop.Item().Text("TỔNG HỢP SỐ LIỆU").Bold().FontColor("#0F766E").FontSize(9.5f);
                                    foreach (KeyValuePair<string, string> mucTongHop in yeuCau.TongHopSoLieu)
                                    {
                                        cotTongHop.Item().PaddingTop(2).Row(dong =>
                                        {
                                            dong.RelativeItem(2).Text(mucTongHop.Key).SemiBold();
                                            dong.RelativeItem(1).AlignRight().Text(mucTongHop.Value).Bold();
                                        });
                                    }
                                });
                        }
                    });

                    trang.Footer().AlignRight().Text(vanBan =>
                    {
                        vanBan.Span("Hệ thống Quản lý Nhà thuốc MI4090 — Trang ").FontSize(8).FontColor("#64748B");
                        vanBan.CurrentPageNumber().FontSize(8).FontColor("#64748B");
                        vanBan.Span(" / ").FontSize(8).FontColor("#64748B");
                        vanBan.TotalPages().FontSize(8).FontColor("#64748B");
                    });
                });
            }).GeneratePdf(duongDanTepXuat);
        }
        catch (IOException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không thể ghi tệp PDF '{duongDanTepXuat}': {ngoaiLe.Message}", ngoaiLe);
        }
        catch (UnauthorizedAccessException ngoaiLe)
        {
            throw new NgoaiLeTruyCapDuLieu($"Không có quyền ghi tệp PDF '{duongDanTepXuat}': {ngoaiLe.Message}", ngoaiLe);
        }
    }

    private static void DamBaoCauHinhQuestPdf()
    {
        if (_daKhoiTaoFont)
        {
            return;
        }

        lock (KhoaFont)
        {
            if (_daKhoiTaoFont)
            {
                return;
            }

            QuestPDF.Settings.License = LicenseType.Community;

            string thuMucFontUngDung = Path.Combine(AppContext.BaseDirectory, "TaiNguyen", "PhongChu");
            string thuMucFontHeThong = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

            string? fontThuong = TimTepFont("arial.ttf", thuMucFontUngDung, thuMucFontHeThong);
            string? fontDam = TimTepFont("arialbd.ttf", thuMucFontUngDung, thuMucFontHeThong);

            if (fontThuong is not null)
            {
                using FileStream luongFontThuong = File.OpenRead(fontThuong);
                FontManager.RegisterFontFromStream(luongFontThuong);

                if (fontDam is not null)
                {
                    using FileStream luongFontDam = File.OpenRead(fontDam);
                    FontManager.RegisterFontFromStream(luongFontDam);
                }

                _tenFontDaDangKy = "Arial";
            }
            else
            {
                _tenFontDaDangKy = "Calibri";
            }

            _daKhoiTaoFont = true;
        }
    }

    private static string? TimTepFont(string tenTep, params string[] cacThuMucTimKiem)
    {
        foreach (string thuMuc in cacThuMucTimKiem)
        {
            if (string.IsNullOrWhiteSpace(thuMuc))
            {
                continue;
            }

            string ungVien = Path.Combine(thuMuc, tenTep);
            if (File.Exists(ungVien))
            {
                return ungVien;
            }
        }

        return null;
    }
}
