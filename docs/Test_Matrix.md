# Ma trận Ca kiểm thử Chung & Đối chứng Số liệu Báo cáo (Test Matrix — 85/85 PASS)

> Đáp ứng trọn vẹn tiêu chí **`5.1`**, **`5.2`**, **`1.3`** của [Checklist_BTL_HTTTQL_v2026.md](Checklist_BTL_HTTTQL_v2026.md) và **5/5 Test Quality Gates** trong [huongdanchamdiem.md](huongdanchamdiem.md).  
> Toàn bộ đường dẫn trong tệp sử dụng đường dẫn tương đối trong kho mã nguồn.

---

## 1. Tổng quan & Kiểm định 5/5 Test Quality Gates

| Hạng mục | Định mức N2 (Nhóm 02 SV) | Thực tế dự án | Phân bổ theo phân hệ | Trạng thái |
| :--- | :---: | :---: | :--- | :---: |
| **Unit Tests Headless** (`tests/NhaThuoc.KiemThuDonVi/`) | ≥ 18 ca (≥ 9/TV) | **68 ca** | `[TV1]` (`BanHang`): **30** · `[TV2]` (`KhoThuoc`): **35** · `[Shared]`: **3** | Đạt vượt mức |
| **Integration Tests SQL thật** (`tests/NhaThuoc.KiemThuTichHop/`) | ≥ 8 ca | **17 ca** | `[TV1↔TV2]`: **8** · `[TV2]`: **7** · `[Shared]`: **2** | Đạt vượt mức |
| **Tổng số ca kiểm thử** | ≥ 26 ca | **85 ca** | **0 Failed · 0 Skipped · 0 Warning** | **85/85 PASS** |

### Kiểm định 5/5 Test Quality Gates (`huongdanchamdiem.md`)

| Gate | Nội dung kiểm định | Bằng chứng thực tế trong mã kiểm thử | Kết quả |
| :---: | :--- | :--- | :---: |
| **G1** | Truy vết 2 chiều `A ↔ TC ↔ B` | Toàn bộ 85 ca (68 ca Unit lõi + 17 ca tích hợp) ánh xạ đầy đủ Yêu cầu/BR ↔ TC-ID ↔ Lớp/Hàm tại Mục 2 | **PASS** |
| **G2** | Chuẩn `AAA` & `F.I.R.S.T.` | `NhaThuoc.KiemThuDonVi` dùng mốc thời gian cố định (`FixedDate`), 0 phụ thuộc SQL/mạng, chạy xong trong **~1 s** | **PASS** |
| **G3** | Assertion thực chất | `0` `[Ignore]`/`Skip`, `0` `catch {}` nuốt lỗi, tiền tệ kiểm tra chính xác bằng kiểu `decimal` | **PASS** |
| **G4** | Cô lập 100% qua Fake/Stub/Mock | `NhaThuoc.KiemThuDonVi.csproj` không tham chiếu `NhaThuoc.HaTang`; cả 2 phân hệ đều mock/stub chéo Interface của nhau (Mục 3) | **PASS** |
| **G5** | Diệt đột biến (*Mutation Check*) | Sửa `>=`→`>` tại biên hạn dùng/tồn kho/công nợ, tắt `HoanTacGiaoDich()`, bỏ `KiemTraVaiTro`, hoặc bỏ lọc `TrangThai = 2` ở BC01–BC05 đều làm test chuyển FAIL đỏ ngay | **PASS** |

---

## 2. Ma trận truy vết 2 chiều `A ↔ TC ↔ B` (85 test case)

> **Phân công dọc:** **TV1** = `202418868 – Lâm Quý Đô` (`lamquydo`, `NhaThuoc.BanHang`) · **TV2** = `202419012 – Hoàng Vũ Tùng` (`tunghoang-0520`, `NhaThuoc.KhoThuoc`).

### 2.1. Unit Tests Headless — 68 ca (`tests/NhaThuoc.KiemThuDonVi/`)

| TC-ID | Phân hệ | Yêu cầu / Quy tắc nghiệp vụ (A) | Lớp / Hàm kiểm thử (B) | Kỹ thuật kiểm thử | Tệp & tên hàm test |
| :---: | :---: | :--- | :--- | :--- | :--- |
| **UT-01** | `[TV2]` | BR03: Trừ đúng bằng tồn chuyển lô sang `HetTon` (`Qty = 0`) | `LoThuoc.TruTonKho` | BVA / State | `KhoThuoc/KiemThuLoThuoc.cs` — `UT01_TruTonKho_KhiSoLuongBangTon_PhaiDuaLoVeKhong` |
| **UT-02** | `[TV2]` | BR03: Trừ vượt tồn +1 phải ném `NgoaiLeKhongDuTonKho` | `LoThuoc.TruTonKho` | BVA / Exception | `KhoThuoc/KiemThuLoThuoc.cs` — `UT01_TruTonKho_KhiSoLuongVuotTonMotDonVi_PhaiNemNgoaiLeKhongDuTon` |
| **UT-03** | `[TV2]` | BR03: HSD == ngày bán (`2026-12-01`) tự chuyển `HetHan` & chặn bán | `LoThuoc.TruTonKho` | BVA / State | `KhoThuoc/KiemThuLoThuoc.cs` — `UT02_TruTonKho_KhiLoHetHanTruocHoacBangNgayBan_PhaiNemNgoaiLeQuyTacVaDanhDauHetHan("2026-12-01")` |
| **UT-04** | `[TV2]` | BR03: HSD < ngày bán (`2026-11-30`) tự chuyển `HetHan` & chặn bán | `LoThuoc.TruTonKho` | EP / State | `KhoThuoc/KiemThuLoThuoc.cs` — `UT02_TruTonKho_KhiLoHetHanTruocHoacBangNgayBan_PhaiNemNgoaiLeQuyTacVaDanhDauHetHan("2026-11-30")` |
| **UT-05** | `[TV2]` | State Guard: cấm trừ kho lô `HetHan` | `LoThuoc.TruTonKho` | State Guard / Exception | `KhoThuoc/KiemThuLoThuoc.cs` — `UT02_TruTonKho_KhiLoDaHuyHoacHetHan_PhaiNemNgoaiLeChuyenTrangThai(HetHan, 10)` |
| **UT-06** | `[TV2]` | State Guard: cấm trừ kho lô `DaHuy` | `LoThuoc.TruTonKho` | State Guard / Exception | `KhoThuoc/KiemThuLoThuoc.cs` — `UT02_TruTonKho_KhiLoDaHuyHoacHetHan_PhaiNemNgoaiLeChuyenTrangThai(DaHuy, 0)` |
| **UT-07** | `[TV2]` | Hoàn tồn lô `HetTon` phục hồi trạng thái `DangBan` | `LoThuoc.HoanTonKho` | State | `KhoThuoc/KiemThuLoThuoc.cs` — `UT03_HoanTonKho_KhiHopLeTrenLoHetTon_PhaiHoanVaKichHoatLai` |
| **UT-08** | `[TV2]` | Cấm hoàn tồn vượt quá `SoLuongBanDau` | `LoThuoc.HoanTonKho` | BVA / Exception | `KhoThuoc/KiemThuLoThuoc.cs` — `UT03_HoanTonKho_KhiVuotSoLuongNhapBanDau_PhaiNemNgoaiLeQuyTac` |
| **UT-09** | `[TV2]` | State Guard: cấm hoàn tồn lô `DaHuy` | `LoThuoc.HoanTonKho` | State Guard / Exception | `KhoThuoc/KiemThuLoThuoc.cs` — `UT03_HoanTonKho_KhiLoDaHuy_PhaiNemNgoaiLeChuyenTrangThai` |
| **UT-10** | `[TV2]` | BR15: Trừ ngược hoàn kho chặn lô `DaHuy`, thiếu tồn & xử lý biên `HetTon` | `LoThuoc.TruNguocTonDaHoan` | BVA / State Guard | `KhoThuoc/KiemThuLoThuoc.cs` — `TruNguocTonDaHoan_BaoVeLoDaHuyKhongDuTonVaBienHetTon` |
| **UT-11** | `[TV2]` | BR03: Phân bổ FEFO bỏ qua lô hết hạn, ưu tiên lô sớm nhất | `BoPhanBoFefo.PhanBo` | EP / FEFO | `KhoThuoc/KiemThuBoPhanBoFefo.cs` — `UT04_PhanBo_KhiMotLoHopLeSomNhatDuSoLuong_PhaiBoQuaLoHetHanVaTruLoSomNhat` |
| **UT-12** | `[TV2]` | BR03: Phân bổ FEFO tách đúng 2 lô tại biên bằng tổng tồn khả dụng | `BoPhanBoFefo.PhanBo` | BVA / FEFO | `KhoThuoc/KiemThuBoPhanBoFefo.cs` — `UT05_PhanBo_KhiTachQuaHaiLoDungBienTongTon_PhaiTuanThuFefoVaCanCaHaiLo` |
| **UT-13** | `[TV2]` | BR03: Thiếu 1 ĐVT phải ném ngoại lệ, không mutate bất kỳ lô nào | `BoPhanBoFefo.PhanBo` | BVA / Exception / Atomicity | `KhoThuoc/KiemThuBoPhanBoFefo.cs` — `UT05_PhanBo_KhiTongTonThieuMotDonVi_PhaiNemNgoaiLeKhongDuTonVaKhongSuaLo` |
| **UT-14** | `[TV2]` | BR01: HSD == NSX (`2026-06-01`) không hợp lệ | `PhieuNhap.ThemDongChiTiet` | BVA / Exception | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT06_ThemDongChiTiet_KhiHanSuDungTruocHoacBangNgaySanXuat_PhaiNemNgoaiLeDuLieu("2026-06-01", "2026-06-01")` |
| **UT-15** | `[TV2]` | BR01: HSD < NSX (`2026-05-30` < `2026-06-01`) không hợp lệ | `PhieuNhap.ThemDongChiTiet` | EP / Exception | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT06_ThemDongChiTiet_KhiHanSuDungTruocHoacBangNgaySanXuat_PhaiNemNgoaiLeDuLieu("2026-06-01", "2026-05-30")` |
| **UT-16** | `[TV2]` | BR01: Hạn dùng còn ≤ 30 ngày bị chặn; +31 ngày hợp lệ | `PhieuNhap.ThemDongChiTiet` | BVA | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT06_ThemDongChiTiet_KhiHanDungConLaiDuoiHoacBang30Ngay_PhaiNemNgoaiLeQuyTac` |
| **UT-17** | `[TV2]` | State Guard: cấm duyệt phiếu nhập 2 lần liên tiếp | `PhieuNhap.DuyetPhieu` | State Guard / Exception | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT07_DuyetPhieu_KhiGoiHaiLan_PhaiNemNgoaiLeChuyenTrangThai` |
| **UT-18** | `[TV2]` | BR02: Cấm hủy phiếu nhập đã duyệt khi lô đã xuất dùng | `PhieuNhap.HuyPhieu` | State Guard / Exception | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT07_HuyPhieu_KhiDaHoanTatVaCoLoDaSuDung_PhaiNemNgoaiLeQuyTac` |
| **UT-19** | `[TV2]` | GoF Factory Method & OCP: đăng ký động `IBoXuatBaoCao` mới không sửa Factory | `NhaMayXuatBaoCaoFactory` | GoF / OCP / Stub | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT08_TaoBoXuat_KhiDangKyVaMoRongDong_PhaiTraVeBoXuatKhop` |
| **UT-20** | `[TV2]` | Báo lỗi khi yêu cầu định dạng xuất báo cáo chưa đăng ký | `NhaMayXuatBaoCaoFactory` | EP / Exception | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT08_TaoBoXuat_KhiDinhDangKhongHoTro_PhaiNemNgoaiLeQuyTac` |
| **UT-21** | `[TV2]` | Trừ kho FEFO phát `SuKienTonKhoThayDoi` qua `ITrucSuKienNhaThuoc` | `DichVuKho.PhanBoVaTruKhoFefo` | Mock chéo (`ITrucSuKienNhaThuoc`) | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT09_PhanBoVaTruKhoFefo_VoiRepoVaTrucSuKienGia_PhaiTruKhoVaPhatSuKienTonKho` |
| **UT-22** | `[TV2]` | Cross-Module LSP: tổng hợp `PhieuNhap` & `ChungTuHoaDonGia` | `BoKiemToanChungTu.TaoTomTatKiemToan` | LSP / Stub chéo | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `UT10_TaoTomTatKiemToan_VoiPhieuNhapVaHoaDonGia_PhaiTongHopDaHinh` |
| **UT-23** | `[TV2]` | Cross-Module LSP: tổng hợp `PhieuNhap` & `ChungTuDoiTraGia` | `BoKiemToanChungTu.TaoTomTatKiemToan` | LSP / Stub chéo | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `BoKiemToanChungTu_VoiPhieuNhapVaPhieuDoiTraGia_TongHopDaHinh` |
| **UT-24** | `[TV2]` | Hoãn phát sự kiện sau Commit và hủy phát khi Rollback | `DichVuKho.PhanBoVaTruKhoFefo` | Fake UoW / Mock chéo | `KhoThuoc/KiemThuPhieuNhapVaMauThietKe.cs` — `PhanBoVaTruKhoFefo_VoiBoDangKySauCommit_HoanPhatSuKienDenKhiCommitVaBoKhiRollback` |
| **UT-25** | `[TV2]` | BR13: Số tiền trả nợ NCC = `0` bị từ chối | `DichVuCongNoNcc` | BVA / Exception | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT25_ThanhToanCongNoNcc_KhiSoTienKhongDuong_PhaiNemNgoaiLeDuLieu(0)` |
| **UT-26** | `[TV2]` | BR13: Số tiền trả nợ NCC âm (`-50,000`) bị từ chối | `DichVuCongNoNcc` | EP / Exception | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT25_ThanhToanCongNoNcc_KhiSoTienKhongDuong_PhaiNemNgoaiLeDuLieu(-50000)` |
| **UT-27** | `[TV2]` | BR13: Trả đúng bằng dư nợ hợp lệ; vượt nợ +1 bị chặn | `DichVuCongNoNcc` | BVA / Mock Repo & UoW | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT25_ThanhToanCongNoNcc_BienBangCongNoVaVuotCongNo_PhaiThucThiBr13` |
| **UT-28** | `[TV2]` | BR13: Hủy phiếu chi bắt buộc `QuanTriVien`, hạn ≤ 24h & hoàn công nợ NCC | `DichVuCongNoNcc` | RBAC / BVA / State / Mock | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT26_HuyPhieuThanhToan_PhaiThucThiRbacAdminGioiHan24GioVaHoanCongNo` |
| **UT-29** | `[TV2]` | Quét chuyển lô quá hạn → `HetHan`, phát event & chặn quyền `DuocSi` | `DichVuLoThuoc` | RBAC / State / Mock chéo | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT27_DanhDauCacLoHetHan_PhaiChuyenTrangThaiLoHetHanPhatSuKienVaKiemTraRbac` |
| **UT-30** | `[TV2]` | Cross-Module LSP: kiểm toán đồng thời PCN + PN & Stub HĐ | `BoKiemToanChungTu.TaoTomTatKiemToan` | LSP / Stub chéo | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT28_BoKiemToanChungTu_VoiPhieuThanhToanPhieuNhapVaHoaDon_PhaiHoTroLspLienPhanHe` |
| **UT-31** | `[TV2]` | Kiểm kê chênh lệch tồn kho & ràng buộc RBAC | `DichVuXuatHuy` | EP / RBAC / Mock chéo | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `UT36_DichVuXuatHuy_DanhGiaKiemKeKho_VaVongDoiThuoc_ThucThiChenhLechVaRbac` |
| **UT-32** | `[TV2]` | BR04: Chống tự lập tự duyệt phiếu xuất hủy | `PhieuXuatHuy.DuyetPhieu` | Exception / BR04 | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `PhieuXuatHuy_DuyetPhieu_PhaiChanNguoiLapTuDuyet` |
| **UT-33** | `[TV2]` | Duyệt phiếu hủy từ hàng lỗi đổi trả không trừ tồn lô lần 2 | `DichVuXuatHuy` | EP / Mock chéo | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `DuyetPhieuXuatHuy_TuPhieuDoiTraHangLoi_PhaiDuyetMaKhongTruTonLo` |
| **UT-34** | `[TV2]` | Tự tính lại VAT & chiết khấu khi sửa dòng phiếu nhập | `PhieuNhap.TongTienNhap` | EP / BVA | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `PhieuNhap_TongTienNhap_PhaiTinhLaiVatVaChietKhauKhiSuaDong` |
| **UT-35** | `[TV2]` | BC02 cộng cả số tiền thanh toán trước trên phiếu nhập | `DichVuBaoCaoKho` | Report / Mock Repo | `KhoThuoc/KiemThuThanhToanCongNoVaLoThuoc.cs` — `LayBaoCaoNhapHangVaCongNo_PhaiBaoGomSoTienDaTraTruocKhiNhap` |
| **UT-36** | `[TV1]` | BR08: Tính tổng tiền & lãi gộp theo snapshot giá lịch sử | `HoaDon` | EP / BR08 | `BanHang/KiemThuHoaDon.cs` — `UT11_HoaDon_TinhTongVaLoiNhuanGop_KhopVoiSoLieuTinhTay` |
| **UT-37** | `[TV1]` | BR08: Chặn giảm giá âm & giảm giá vượt tạm tính | `HoaDon` | BVA / Exception | `BanHang/KiemThuHoaDon.cs` — `UT12_HoaDon_ApDungSoTienGiam_TuChoiSoAmVaVuotTamTinh` |
| **UT-38** | `[TV1]` | BR09: State Guard cấm hủy hóa đơn đã ở trạng thái `DaHuy` | `HoaDon` | State Guard / Exception | `BanHang/KiemThuHoaDon.cs` — `UT13_HoaDon_Huy_KhiDaHuyRoi_NemNgoaiLeChuyenTrangThai` |
| **UT-39** | `[TV1]` | BR09: Biên hủy ≤ 24h & bắt buộc quyền `QuanTriVien` | `HoaDon` | BVA / RBAC | `BanHang/KiemThuHoaDon.cs` — `UT14_HoaDon_Huy_ThucThiBien24GioVaVaiTroQuanTriVien` |
| **UT-40** | `[TV1]` | BR10: Biên điểm thăng hạng (99/100 Bạc, 499/500 Vàng, 999/1000 VIP) | `KhachHang` | BVA | `BanHang/KiemThuKhachHangVaChienLuocGiamGia.cs` — `UT17_KhachHang_DiemVaBienHangThanhVien_ThucThiBR10` |
| **UT-41** | `[TV1]` | GoF Strategy: `KhongGiamGia`, `HangThanhVien` (3/5/8%), `DonLon` (≥ 1tr trần 200k) | `IChienLuocGiamGiaStrategy` | GoF / BVA | `BanHang/KiemThuKhachHangVaChienLuocGiamGia.cs` — `UT18_CacChienLuocGiamGia_TinhChinhXacDecimalVaCacBien` |
| **UT-42** | `[TV1]` | Tra cứu / tạo nhanh khách hàng & chặn trùng SĐT | `DichVuKhachHang` | EP / Exception / Mock | `BanHang/KiemThuKhachHangVaChienLuocGiamGia.cs` — `DichVuKhachHang_LayTheoSoDienThoaiVaTaoNhanh_HoatDongVaChanTrungSoDienThoai` |
| **UT-43** | `[TV1]` | Cập nhật hồ sơ KH giữ nguyên trường không truyền & cập nhật/xóa dị ứng | `DichVuKhachHang` | EP / Mock Repo | `BanHang/KiemThuKhachHangVaChienLuocGiamGia.cs` — `DichVuKhachHang_CapNhatKhachHang_GiuNguyenTruongKhongTruyenVaCapNhatHoacXoaDiUng` |
| **UT-44** | `[TV1]` | GoF Observer: cập nhật đúng KPI đổi trả, hủy `Nhap` vs `HoanTat` | `QuanSatDashboardObserver` | GoF Observer / State | `BanHang/KiemThuChiSoDashboardVaTrucSuKien.cs` — `QuanSatDashboardObserver_TheoDoiHoanTatDoiTraVaPhanBietHuyNhapVoiHoanTat` |
| **UT-45** | `[TV1]` | GoF Observer: 1 subscriber ném lỗi không chặn các subscriber còn lại | `TrucSuKienNhaThuoc` | Exception Isolation | `BanHang/KiemThuChiSoDashboardVaTrucSuKien.cs` — `TrucSuKienNhaThuoc_KhiMotBoQuanSatNemLoi_CoLapLoiVaTiepTucThongBaoCacBoQuanSatKhac` |
| **UT-46** | `[TV1]` | GoF Facade: bán tách 2 lô FEFO, tính lãi gộp & phát event sau Commit | `ThanhToanFacade` | GoF Facade / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `UT19_HoanTatBanHang_VoiHaiLoFefoGia_LuuHaiDongTinhChinhXacLoiNhuanGopVaPhatSuKien` |
| **UT-47** | `[TV1]` | ACID: khi `IDichVuKho` báo thiếu tồn → Rollback & 0 lưu hóa đơn | `ThanhToanFacade` | ACID Rollback / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `UT20_HoanTatBanHang_KhiDichVuKhoNemKhongDuTon_KhongLuuHoaDonVaHoanTac` |
| **UT-48** | `[TV1]` | Quy đổi điểm thưởng khi thanh toán trừ điểm & áp giảm giá đúng | `ThanhToanFacade` | EP / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `HoanTatBanHang_VoiDiemQuyDoi_TruDiemVaApDungGiamGia` |
| **UT-49** | `[TV1]` | Chặn kết hợp đồng thời nhiều chế độ giảm giá | `ThanhToanFacade` | Exception / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `HoanTatBanHang_VoiNhieuCheDoGiamGia_NemNgoaiLeQuyTac` |
| **UT-50** | `[TV1]` | RBAC: chặn `DuocSi` áp giảm giá tay khi cấu hình không cho phép | `ThanhToanFacade` | RBAC / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `HoanTatBanHang_GiamGiaThuCongBoiDuocSi_KhiKhongChoPhep_NemNgoaiLeKhongCoQuyen` |
| **UT-51** | `[TV1]` | Hủy HĐ ≤ 24h có đổi điểm: hoàn điểm đã dùng, trừ điểm đã cộng & gọi hoàn tồn | `ThanhToanFacade` | State / ACID / Mock chéo | `BanHang/KiemThuThanhToanFacade.cs` — `HuyHoaDon_Trong24GioSauKhiBanCoDoiDiem_HoanDiemDaTieuVaTruDiemDaCongTrongGiaoDich` |
| **UT-52** | `[TV1]` | BC04: từ chối khoảng ngày ngược (`tuNgay > denNgay`) | `DichVuBaoCaoTongHop` | BVA / Exception | `BanHang/KiemThuBaoCaoBanHangTheoDon.cs` — `LayBaoCaoDonThuoc_KhoangNgayKhongHopLe_NemNgoaiLeDuLieu` |
| **UT-53** | `[TV1]` | BC04: từ chối giá trị bộ lọc Rx/OTC không hợp lệ | `DichVuBaoCaoTongHop` | EP / Exception | `BanHang/KiemThuBaoCaoBanHangTheoDon.cs` — `LayBaoCaoDonThuoc_BoLocRxKhongHopLe_NemNgoaiLeDuLieu` |
| **UT-54** | `[TV1]` | BC04: chuẩn hóa bộ lọc & cho phép `QuanTriVien`, `DuocSi` | `DichVuBaoCaoTongHop` | EP / RBAC / Mock | `BanHang/KiemThuBaoCaoBanHangTheoDon.cs` — `LayBaoCaoDonThuoc_ChuanHoaBoLocVaChoPhepQuanTriVienVaDuocSi` |
| **UT-55** | `[TV1]` | BC04: chặn `ThuKho` truy cập báo cáo đơn thuốc | `DichVuBaoCaoTongHop` | RBAC / Exception | `BanHang/KiemThuBaoCaoBanHangTheoDon.cs` — `LayBaoCaoDonThuoc_ThuKho_NemNgoaiLeKhongCoQuyen` |
| **UT-56** | `[TV1]` | BC04: xây dựng `YeuCauXuatBaoCao` đúng tiêu đề, cột & tổng | `DichVuBaoCaoTongHop` | Report Export | `BanHang/KiemThuBaoCaoBanHangTheoDon.cs` — `TaoYeuCauXuatBc04_TraVeDungTieuDeCotDongVaTongHop` |
| **UT-57** | `[TV1]` | BR14: biên ngày hiệu lực, trần giảm giá %, đơn tối thiểu & `ChienLuocGiamTheoKhuyenMaiStrategy` | `KhuyenMai` / `ChienLuocGiamTheoKhuyenMaiStrategy` | BVA / GoF Strategy | `BanHang/KiemThuKhuyenMai.cs` — `UT29_KhuyenMai_ThucThiCacBienBR14NgayPhanTramTranVaChienLuocDanhMuc` |
| **UT-58** | `[TV1]` | BR14: RBAC quản trị CTKM & chặn CTKM hết hạn/hết lượt lúc checkout | `DichVuKhuyenMai` / `ThanhToanFacade` | RBAC / Mock chéo | `BanHang/KiemThuKhuyenMai.cs` — `UT30_DichVuKhuyenMai_VaThanhToanFacade_ThucThiRbacVaHieuLucBR14` |
| **UT-59** | `[TV1]` | BR15: biên hạn đổi trả 7 ngày, SL cộng dồn & Cross-Module LSP | `PhieuDoiTra` / `DichVuDoiTra` | BVA / LSP / Mock chéo | `BanHang/KiemThuDoiTra.cs` — `UT31_DoiTra_ThucThiBR15Han7NgaySoLuongCongDonVaLspLienPhanHe` |
| **UT-60** | `[TV1]` | BR15: hoàn lô FEFO, Rollback khi lỗi & chặn RBAC `ThuKho` | `DichVuDoiTra` | ACID Rollback / RBAC / Mock chéo | `BanHang/KiemThuDoiTra.cs` — `UT32_DichVuDoiTra_HoanTonLoFefoHoanTacKhiLoiVaThucThiRbac` |
| **UT-61** | `[TV1]` | BR15: hủy phiếu trả trừ ngược tồn, Rollback & chặn vượt biên lô | `DichVuDoiTra` | BVA / ACID Rollback / Mock chéo | `BanHang/KiemThuDoiTra.cs` — `UT33_DichVuDoiTra_HuyPhieuDoiTra_TruNguocTonDaHoanHoanTacKhiLoiVaBaoVeBienLo` |
| **UT-62** | `[TV1]` | BR15: chặn đổi trả thuốc bảo quản lạnh (`ChoPhepDoiTra = false`) | `DichVuDoiTra` | Exception / Mock chéo | `BanHang/KiemThuDoiTra.cs` — `TaoVaHoanTatDoiTra_ThuocBaoQuanLanhKhongChoDoiTra_NemNgoaiLeQuyTac` |
| **UT-63** | `[TV1]` | Xác thực mật khẩu cũ khi tự đổi mật khẩu & xóa phiên khi đăng xuất | `DichVuXacThucNguoiDung` | Security / State / Mock | `BanHang/KiemThuXacThucNguoiDung.cs` — `UT35_DichVuXacThucNguoiDung_DoiMatKhauCaNhanVaDangXuat_KiemTraMatKhauVaXoaPhien` |
| **UT-64** | `[TV1]` | RBAC: `DuocSi` bị chặn mọi thao tác quản trị tài khoản | `DichVuXacThucNguoiDung` | RBAC / Exception | `BanHang/KiemThuXacThucNguoiDung.cs` — `QuanLyNguoiDung_BoiKhongPhaiQuanTriVien_NemNgoaiLeKhongCoQuyen(DuocSi)` |
| **UT-65** | `[TV1]` | RBAC: `ThuKho` bị chặn mọi thao tác quản trị tài khoản | `DichVuXacThucNguoiDung` | RBAC / Exception | `BanHang/KiemThuXacThucNguoiDung.cs` — `QuanLyNguoiDung_BoiKhongPhaiQuanTriVien_NemNgoaiLeKhongCoQuyen(ThuKho)` |
| **UT-66** | `[Shared]` | Phạm vi quyền động tạm ghi đè và tự khôi phục khi `Dispose()` | `KiemTraVaiTro` | RBAC / State Scope | `HeThong/KiemThuKiemTraVaiTro.cs` — `KiemTraVaiTro_PhamViChucNangDong_GhiDeVaKhoiPhucKhiDispose` |
| **UT-67** | `[Shared]` | Không bao giờ leo thang quyền `QuanTriVien`-only cho `ThuKho` | `KiemTraVaiTro` | Security / RBAC Lock | `HeThong/KiemThuKiemTraVaiTro.cs` — `KiemTraVaiTro_PhamViChucNangDong_KhongBaoGioNangQuyenChiDanhChoQuanTriVien(ThuKho)` |
| **UT-68** | `[Shared]` | Không bao giờ leo thang quyền `QuanTriVien`-only cho `DuocSi` | `KiemTraVaiTro` | Security / RBAC Lock | `HeThong/KiemThuKiemTraVaiTro.cs` — `KiemTraVaiTro_PhamViChucNangDong_KhongBaoGioNangQuyenChiDanhChoQuanTriVien(DuocSi)` |

### 2.2. Integration Tests trên SQL Server thật — 17 ca (`tests/NhaThuoc.KiemThuTichHop/`)

Phủ đủ **4 nhóm bắt buộc** của Tiêu chí `5.2`: **(a) Luồng liên phân hệ** (`IT01`, `IT02`, `IT03`, `IT13`, `IT14`, `IT15`), **(b) Rollback tiêm lỗi xuyên phân hệ** (`IT04`, `IT05`, `IT06`, `IT11`, `IT13`, `IT15`), **(c) Báo cáo khớp tính tay** (`IT07`, `IT08`, `IT12`, `IT14`), **(d) RBAC 3 vai trò ở tầng Service** (`IT09`, `IT10`, `IT11`, `IT13`, `IT16`, `IT17`).

| TC-ID | Phân hệ | Yêu cầu / Quy tắc nghiệp vụ (A) | Lớp / Hàm kiểm thử (B) | Kỹ thuật kiểm thử | Tệp & tên hàm test |
| :---: | :---: | :--- | :--- | :--- | :--- |
| **IT01** | `[TV2]` | Duyệt phiếu nhập sinh lô SQL + tăng nợ NCC → trừ kho FEFO chính xác lô mới | `DichVuNhapKho`, `DichVuKho` | Luồng SQL Kho→FEFO | `KhoThuoc/KiemThuTichHopKho.cs` — `IT01_DuyetPhieuNhapRoiPhanBoFefo_TaoLoVaTruChinhXacLoTrongSql` |
| **IT02** | `[TV1↔TV2]` | BR09: Hủy HĐ `HoanTat` #8 ≤ 24h hoàn tồn lô #62 (45→50) & trừ điểm KH #2 (240→218); chặn hủy lần 2 | `DichVuBanHang` | Luồng liên PH / State Guard | `BanHang/KiemThuTichHopRollbackAcidBanHang.cs` — `IT02_HuyHoaDonHoanTat_HoanTonKhoTv1VaTruDiemKhachHangTrenDbThat` |
| **IT03** | `[TV2]` | Duyệt phiếu xuất hủy #2 lô hết hạn #103 → `DaHuy` & chặn bán FEFO vượt 57 | `DichVuXuatHuy`, `DichVuKho` | Luồng SQL / Exception | `KhoThuoc/KiemThuTichHopKho.cs` — `IT03_DuyetPhieuXuatHuyLoHetHan_DanhDauDaHuyVaChanPhanBoFefo` |
| **IT04** | `[TV1↔TV2]` | Tiêm lỗi `KhoKhachHangGiaLapLoi` bước cập nhật điểm → Rollback tồn lô #7/#8 & 0 HĐ mồ côi | `ThanhToanFacade` | ACID Rollback (tiêm lỗi xuyên PH) | `BanHang/KiemThuTichHopRollbackAcidBanHang.cs` — `IT04_HoanTatBanHang_KhiTiemLoiCapNhatDiem_HoanTacTonKhoTv1VaKhongDeLaiBanGhiMoCoi` |
| **IT05** | `[TV2]` | Tiêm lỗi bước tăng công nợ NCC → Rollback PN #5, 0 lô mồ côi, giữ nguyên nợ | `DichVuNhapKho` | ACID Rollback (tiêm lỗi) | `KhoThuoc/KiemThuTichHopKho.cs` — `IT05_DuyetPhieuNhapGapLoiCapNhatCongNoNcc_HoanTacGiaoDichSach` |
| **IT06** | `[TV1↔TV2]` | Tiêm lỗi bước trừ điểm khi hủy HĐ #8 → Rollback trạng thái `HoanTat` & không cộng đúp lô #62 | `DichVuBanHang` | ACID Rollback (tiêm lỗi xuyên PH) | `BanHang/KiemThuTichHopRollbackAcidBanHang.cs` — `IT06_HuyHoaDon_KhiTiemLoiCapNhatDiem_HoanTacTrangThaiHoaDonVaTonKhoTv1` |
| **IT07** | `[TV1↔TV2]` | Đối chứng số liệu tính tay BC05, BC03, BC04 & loại trừ HĐ `DaHuy` | `DichVuBaoCaoTongHop` | Report liên phân hệ | `BanHang/KiemThuTichHopBaoCaoVaPhanQuyen.cs` — `IT07_BaoCaoTongHop_BC05_KhopSoLieuTinhTayVaLoaiTruHoaDonDaHuy` |
| **IT08** | `[TV2]` | Đối chứng số liệu tính tay BC01, BC02 & xuất Excel/PDF sạch Unicode | `DichVuBaoCaoKho`, `BoXuatExcel`, `BoXuatPdf` | Report / Export Unicode | `KhoThuoc/KiemThuTichHopKho.cs` — `IT08_BaoCaoKhoBc01VaBc02_KhopDuLieuMauVaXuatUnicode` |
| **IT09** | `[TV2]` | RBAC tầng Service Kho: chặn `DuocSi` duyệt nhập/hủy & chặn `ThuKho` duyệt xuất hủy (BR04) | `DichVuNhapKho`, `DichVuXuatHuy` | RBAC 3 vai trò (vượt UI) | `KhoThuoc/KiemThuTichHopKho.cs` — `IT09_GoiTrucTiepDichVuKhongDuVaiTro_NemNgoaiLeKhongCoQuyenVaKhongDoiDb` |
| **IT10** | `[TV1↔TV2]` | RBAC tầng Service Bán hàng (vượt UI): chặn `ThuKho` bán/hủy/xem BC04, chặn `DuocSi` hủy/xem BC05 | `ThanhToanFacade`, `DichVuBanHang`, `DichVuBaoCaoTongHop` | RBAC 3 vai trò / Luồng liên PH | `BanHang/KiemThuTichHopBaoCaoVaPhanQuyen.cs` — `IT10_PhanQuyenTangDichVu_ThucThiQuyenQuanTriVienDuocSiVaThuKho` |
| **IT11** | `[TV2]` | BR13: RBAC + trả nợ NCC + `QuanTriVien` hủy ≤ 24h hoàn nợ + Rollback khi tiêm lỗi | `DichVuCongNoNcc` | RBAC / ACID Rollback | `KhoThuoc/KiemThuTichHopKho.cs` — `IT11_ThanhToanCongNoNcc_CommitHuyVaRollbackGiaLapLoi_BaoToanCongNoNcc` |
| **IT12** | `[TV2]` | BC02 từng NCC (loại `PCNCC-202611-002` `DaHuy`) & quét đánh dấu lô #103 `HetHan` | `DichVuBaoCaoKho`, `DichVuLoThuoc` | Report / State | `KhoThuoc/KiemThuTichHopKho.cs` — `IT12_Bc02CoThanhToanCongNoVaDanhDauLoHetHan_KhopDuLieuMauVaLuuTrangThaiHetHan` |
| **IT13** | `[TV1↔TV2]` | BR15: Đổi trả liên PH (RBAC + Rollback tiêm lỗi + hoàn tồn #62 45→47 + hủy trừ ngược 47→45) | `DichVuDoiTra` | Luồng liên PH / Rollback / RBAC | `BanHang/KiemThuTichHopDoiTraVaKhuyenMai.cs` — `IT13_DoiTra_HoanTonKhoTv1RollbackGiaLapLoiVaRbacTrenDbThat` |
| **IT14** | `[TV1↔TV2]` | BR14: CRUD CTKM + áp `ChienLuocGiamTheoKhuyenMaiStrategy` + đổi trả hoàn kho + đối chứng BC03/BC05 + xuất Excel/PDF | `DichVuKhuyenMai`, `ThanhToanFacade`, `DichVuDoiTra`, `DichVuBaoCaoTongHop` | Luồng liên PH / Report / Export | `BanHang/KiemThuTichHopDoiTraVaKhuyenMai.cs` — `IT14_KhuyenMaiCrudThanhToan_Bc03Bc05SauDoiTraVaXuatFile_ThanhCongDauCuoi` |
| **IT15** | `[TV1↔TV2]` | Rollback hủy đổi trả + chặn hủy thiếu tồn + đổi mật khẩu thật + `BoKiemToanChungTu` LSP trên 5 loại chứng từ thật | `DichVuDoiTra`, `DichVuXacThucNguoiDung`, `BoKiemToanChungTu` | Rollback / Security / Cross-Module LSP | `BanHang/KiemThuTichHopDoiTraVaKhuyenMai.cs` — `IT15_HuyDoiTraRollbackVaBaoVeTonKho_DoiMatKhau_VaKiemToanLienPhanHe_ThanhCongTrenDbThat` |
| **IT16** | `[Shared]` | Ma trận RBAC mặc định tách 2 nhóm `"Báo cáo Kho"` & `"Báo cáo Doanh Thu"` giữ nguyên route | `DichVuMaTranPhanQuyen.DanhSachMacDinh` | RBAC Config | `HeThong/KiemThuTachBaoCaoMaTranPhanQuyen.cs` — `IT16_DanhSachMacDinh_TachBaoCaoThanhKhoVaDoanhThu_KhongDoiTenHoacDuongDan` |
| **IT17** | `[Shared]` | Tự động chuyển đổi cấu hình RBAC nhóm cũ sang 2 nhóm mới bảo toàn quyền | `DichVuMaTranPhanQuyen` | Migration / RBAC | `HeThong/KiemThuTachBaoCaoMaTranPhanQuyen.cs` — `IT17_XayDungDanhSachBanDau_NhomBaoCaoCuDaLuu_DiChuyenSangNhomMoiVaGiuQuyen` |

---

## 3. Chứng minh Mock / Stub chéo 2 chiều giữa 2 phân hệ (Headless Unit Test)

Tệp [`NhaThuoc.KiemThuDonVi.csproj`](../tests/NhaThuoc.KiemThuDonVi/NhaThuoc.KiemThuDonVi.csproj) **chỉ tham chiếu** `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang` (**0** tham chiếu `NhaThuoc.HaTang`, không cần SQL Server).

| Hướng cô lập | Thành phần thật bị thay thế | Mock / Stub / Fake được dùng trong Unit Test | Các ca test áp dụng |
| :--- | :--- | :--- | :--- |
| **Kho cô lập khỏi Bán hàng & DB** | `TrucSuKienNhaThuoc` (`NhaThuoc.BanHang`) | `Mock<ITrucSuKienNhaThuoc>` | `UT-21`, `UT-24`, `UT-29`, `UT-31`, `UT-33` |
| **Kho cô lập khỏi Bán hàng** | `HoaDon`, `PhieuDoiTra` (`NhaThuoc.BanHang`) | `ChungTuHoaDonGia : ChungTuCoSo`, `ChungTuDoiTraGia : ChungTuCoSo` | `UT-22`, `UT-23`, `UT-30` |
| **Kho cô lập khỏi Hạ tầng** | `BoXuatExcel`, `BoXuatPdf`, `DonViCongViecSql` | `BoXuatBaoCaoGia : IBoXuatBaoCao`, `DonViCongViecGiaSauCommit`, `Mock<IDonViCongViec>` | `UT-19`, `UT-21`, `UT-24`, `UT-27`–`UT-29`, `UT-31`, `UT-33`, `UT-35` |
| **Bán hàng cô lập khỏi Kho & DB** | `DichVuKho` (`NhaThuoc.KhoThuoc`) | `Mock<IDichVuKho>` | `UT-46`–`UT-51`, `UT-58`–`UT-61` |
| **Bán hàng cô lập khỏi Kho** | `DichVuKho` (tra cứu thuốc, `NhaThuoc.KhoThuoc`) | `Mock<IDichVuTruyVanKho>` | `UT-46`–`UT-51`, `UT-58`, `UT-62` |

---

## 4. Dữ liệu mẫu (Seed Data) & Bảng đối chứng số liệu tính tay BC01–BC05

### 4.1. Phạm vi dữ liệu mẫu (`Database/`)
- **[`02_DuLieuMau_120Plus.sql`](../Database/02_DuLieuMau_120Plus.sql):** nạp tự động **15 bảng 3NF** (371+ bản ghi tổng thể gồm 5 tài khoản đủ 3 vai trò `admin`/`kho01`/`banhang01`/`banhang02` + `nv_nghi` bị khóa `DangHoatDong = 0`, 5 NCC gồm `NCC05` ngừng hợp tác, 102 thuốc, 104 lô, 6 phiếu nhập, 2 phiếu xuất hủy, 3 phiếu chi nợ NCC, 12 khách hàng, 4 CTKM, 8 hóa đơn, 2 phiếu đổi trả), trải đều kỳ **`01/09/2026 – 01/12/2026`**, đủ trạng thái `Nhap` (`TrangThai = 1`), `HoanTat` (`TrangThai = 2`), `DaHuy` (`TrangThai = 3`), `HetHan`.
- **[`04_DuLieuBienKiemThu.sql`](../Database/04_DuLieuBienKiemThu.sql):** bổ sung dữ liệu biên (idempotent): 2 thuốc đơn vị cơ bản `Viên` (`BOUND-PARA-500`, `BOUND-AMOX-500`) kèm 6 quy đổi ĐVT (`Viên → Vỉ → Hộp`), 6 lô biên (`-1d`, `30d`, `31d`, tồn `0`, tồn `5` dưới min, vượt max), 2 KH biên (dị ứng/nợ cao), 2 NCC biên (nợ 0/ngừng hợp tác), 2 KM biên (hết hạn hôm nay/hôm qua).

### 4.2. Bảng đối chứng số liệu tính tay BC01–BC05 (Kỳ `01/09/2026 – 01/12/2026`, mốc `01/12/2026`)

> **Quy tắc loại trừ bất biến (khớp SQL `WHERE TrangThai = 2`):** Toàn bộ báo cáo BC02–BC05 **CHỈ cộng chứng từ `HoanTat (TrangThai = 2)`**, **LOẠI TRỪ** hoàn toàn `Nhap (TrangThai = 1)` và `DaHuy (TrangThai = 3)`.

#### BC01 — Tồn kho & Cận hạn (`IT08`)
| Chỉ số | Giá trị tính tay & Assert | Ghi chú nguồn Seed |
| :--- | ---: | :--- |
| Tổng số lô | **104 lô** | 102 thuốc trong `02_DuLieuMau_120Plus.sql` |
| Số lô cận hạn (30 / 60 / 90 ngày) | **0 / 0 / 0** | Tại mốc `01/12/2026` |
| Số lô quá hạn | **1 lô** | Lô `#103` (`LC26-EXP-01`, HSD `15/11/2026`) |
| Tổng số lượng tồn | **5,591 ĐVT** | `SUM(SoLuongTon)` |
| Tổng giá trị vốn tồn kho | **392,805,375 VNĐ** | `SUM(SoLuongTon * GiaVonLichSu)` |

#### BC02 — Nhập hàng & Công nợ NCC (`IT08`, `IT12`)
| NCC | Phiếu nhập `HoanTat` (VNĐ) | Phiếu chi `HoanTat` (VNĐ) | Công nợ còn lại (VNĐ) | Chứng từ bị loại trừ |
| :--- | ---: | ---: | ---: | :--- |
| **NCC01** (DHG) | 97,375,500 | 20,000,000 | **77,375,500** | `PN-202612-005` (`Nhap`, 300,000); `PCNCC-202611-002` (`DaHuy`, 5,000,000) |
| **NCC02** (Traphaco) | 80,680,125 | 15,000,000 | **65,680,125** | — |
| **NCC03** (Zuellig) | 109,291,500 | 0 | **109,291,500** | — |
| **NCC04** (Imexpharm) | 106,926,000 | 0 | **106,926,000** | — |
| **NCC05** (Ngừng HT) | 0 | 0 | **0** | — |
| **Tổng cộng (5 PN)** | **394,273,125** | **35,000,000** | **359,273,125** | Loại `Nhap` & `DaHuy` |

#### BC03 — Doanh thu theo Nhân viên (`IT07`)
| Chỉ số | Công thức tính tay | Giá trị (VNĐ) | Ghi chú |
| :--- | :--- | ---: | :--- |
| Số HĐ `HoanTat` | HD #1, #2, #3, #4, #6, #7, #8 | **7 HĐ** | Loại HD #5 `HD-202611-001` (`DaHuy`, 150,000) |
| Tạm tính | 100k+135k+195k+240k+300k+200k+250k | **1,420,000** | |
| Chiết khấu | HD #6 (30k) + HD #8 (25k) | **55,000** | |
| Hoàn đổi trả | `TH-202611-001` (`HoanTat`, `HoanKho = 1`) | **60,000** | Loại `TH-202611-002` (`DaHuy`, 40,000) |
| **Doanh thu thuần** | `1,420,000 - 55,000 - 60,000` | **1,305,000** | NV `#1`: **200,000** · NV `#3`: **670,000** · NV `#5`: **435,000** |
| **Giá vốn thuần** | `1,062,750 - 45,000` (hoàn COGS `TH-202611-001`) | **1,017,750** | |
| **Lợi nhuận gộp BC03** | `1,305,000 - 1,017,750` | **287,250** | Chưa trừ xuất hủy kho |

#### BC04 — Đơn thuốc Rx / OTC (`IT07`)
| Nhóm | Số HĐ | Số ĐVT | Doanh thu (VNĐ) | Tỷ trọng | Ghi chú |
| :--- | :---: | :---: | ---: | :---: | :--- |
| **Thuốc kê đơn (Rx)** | 1 | 3 | **195,000** | **13.73%** | `HD-202610-001` — `TH101` |
| **Thuốc không kê đơn (OTC)** | 6 | — | **1,225,000** | 86.27% | Loại HD #5 `DaHuy` |
| **Tổng cộng** | **7** | — | **1,420,000** | 100.00% | Tính trước chiết khấu/đổi trả hóa đơn |

#### BC05 — Tổng hợp Lợi nhuận gộp liên phân hệ (`IT07` & `IT14`)
| Chỉ số | Kịch bản Seed gốc (`IT07`) | Kịch bản sau KM `-20%` trần 50k + Đổi trả 2 hộp (`IT14`) |
| :--- | ---: | ---: |
| Số HĐ `HoanTat` / `DaHuy` | **7 / 1** | **8 / 1** |
| Tạm tính / Chiết khấu / Hoàn trả | `1,420,000` / `55,000` / `60,000` | `1,820,000` / `105,000` / `95,000` |
| **Doanh thu thuần** | **1,305,000 VNĐ** | **1,620,000 VNĐ** |
| **Giá vốn thuần** | **1,017,750 VNĐ** | **1,287,750 VNĐ** |
| Tổn thất xuất hủy kho (`XH-202610-001`) | **450,000 VNĐ** *(loại `XH-202612-001` `Nhap` 480k)* | **450,000 VNĐ** |
| Giá trị nhập hàng (5 PN `HoanTat`) | **394,273,125 VNĐ** | **394,273,125 VNĐ** |
| **Lợi nhuận gộp** | **-162,750 VNĐ** | **-117,750 VNĐ** |
| **Biên lợi nhuận gộp** | **-12.47%** | **-7.27%** |

---

## 5. Kết quả thực thi thực tế

Lệnh kiểm chứng chạy trực tiếp trên nhánh `main` sau khi tái lập CSDL sạch (`.\Database\KhoiTaoLaiCSDL.ps1` — 17 bảng):

```powershell
dotnet test QuanLyNhaThuoc.sln --verbosity minimal
```

| Project kiểm thử | Tổng số | Passed | Failed | Skipped | Thời gian chạy |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `NhaThuoc.KiemThuDonVi` | **68** | **68** | 0 | 0 | `~1 s` |
| `NhaThuoc.KiemThuTichHop` | **17** | **17** | 0 | 0 | `55 s` |
| **Toàn Solution (`QuanLyNhaThuoc.sln`)** | **85** | **85** | **0** | **0** | **0 Failed · 0 Skipped** |
