# PHIẾU ĐÁNH GIÁ BÀI TẬP LỚN CUỐI KỲ – LẬP TRÌNH HƯỚNG ĐỐI TƯỢNG (MI4090)

**Loại đề tài:** Xây dựng Hệ thống Thông tin Quản lý (HTTTQL) – Nhóm 02 người  
**Cấu trúc điểm:**
- **Trục I:** Hoàn thiện Sản phẩm (4.00đ – 40%)
- **Trục II:** Độ hiểu sâu Phân tích – Thiết kế – Kiểm thử ↔ Code (6.00đ – 60%)

---

## Thông tin nhóm

| Trường | Thông tin |
|---|---|
| **Mã nhóm** | `Nhóm 6 — Mã lớp 174374` |
| **Tên đề tài** | `Xây dựng Hệ thống Thông tin Quản lý Nhà thuốc Chuẩn GPP (PharmCare Pro)` |
| **TV1 (MSSV – Họ tên)** | `202418868 – Lâm Quý Đô (lamquydo) — Phân hệ POS, Hóa đơn, Đổi/Trả, Khuyến mãi, Báo cáo` |
| **TV2 (MSSV – Họ tên)** | `202419012 – Hoàng Vũ Tùng (tunghoang-0520) — Phân hệ Kho, Nhập/Hủy, Lô FEFO, Công nợ NCC` |
| **Git** | `https://github.com/tunghoang-0520/OOP.git` |

## Tự kê khai khối lượng (Nhóm 2 SV điền)

| Hạng mục | Kê khai |
|---|---|
| BFD cấp 2 | `6` nhánh (`21` chức năng lá — TV1: `3` / TV2: `3`) — [01_BFD_Diagram.md](Diagrams/01_BFD_Diagram.md) |
| UC | `12` (`4` liên PH chính: UC07, UC08, UC09, UC11 + UC12 SSE) — [02_UseCase_Diagram.md](Diagrams/02_UseCase_Diagram.md) |
| Form NV | `21` màn hình React (`5` M-D: Nhập kho, Xuất hủy, POS, Hóa đơn, Đổi/Trả) |
| Báo cáo | `5` báo cáo (`BC01–BC05`) + `1` Dashboard Realtime SSE |
| Entity / UML | `19` Domain (`0` Anemic) / `50` lớp & interface — [04_UML_Class_Diagram.md](Diagrams/04_UML_Class_Diagram.md) |
| Bảng 3NF | `17` bảng (`27` FK, `6` nullable FK, `34` index tường minh, `4` n–n, `5` cross-FK TV1→TV2, danh mục `6/17 = 35.3% ≤ 40%`) |
| Sơ đồ | `8` file Mermaid (`01–08`) + `diagram.drawio` (`20` tab) + `20` PDF vector sắc nét trong `docs/Diagrams/` |
| Quy tắc | `BR01–BR15` (13 quy tắc lõi + 2 kiểm soát an toàn/cảnh báo) & `3` vai trò RBAC động |
| GoF | `5` mẫu (Factory Method, Observer, Facade, Strategy, Builder — cầu nối: Observer/Facade) |
| Seed | `120+` dòng (`02_DuLieuMau_120Plus.sql`, `04_DuLieuBienKiemThu.sql`, `05_ChuanHoaDonViCoSoVien.sql`) |
| Tests | `68` Unit + `17` Int (`85/85 PASS`, `0` failed, `0` skipped), diệt `3/3` đột biến — [Test_Matrix.md](Test_Matrix.md) |
| Git | `151` commits (`124` non-merge — TV1: `60` / `48.4%`, TV2: `64` / `51.6%`, `27` merge/PR, `5 tuần`: `21/11–25/12/2026`) |

---

## I. Phiếu đánh giá chi tiết (20 tiêu chí)

### TRỤC I: HOÀN THIỆN SẢN PHẨM (4.00 điểm – 40%)

#### 1) Khối lượng Công việc & Hoàn thiện Chức năng (2.00 điểm)

| Mã | Tiêu chí đánh giá chi tiết (Khối lượng, Chất lượng & Độ hiểu sâu A ↔ B) | Điểm chữ | Điểm số (/0.50) | Check (X) | Minh chứng (Trang BC \| Tệp/Lớp \| Chỉ số) |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **1.1** | **QUY MÔ & HOÀN THIỆN CHỨC NĂNG LIÊN PHÂN HỆ:** Đủ ≥6 nhánh BFD cấp 2 (≥3/TV), ≥8 UC cốt lõi (≥4/TV, gồm ≥4 giao dịch phức hợp & ≥2 luồng liên phân hệ TV1↔TV2), ≥9 Form nghiệp vụ thực chất (≥4/TV, chung 1 Shell, ≤40% danh mục đơn) và ≥3 vai trò RBAC. | A | 0.500 | [x] | [TV1 & TV2] Tr.10, 12 \| [01_BFD_Diagram.md](Diagrams/01_BFD_Diagram.md), [02_UseCase_Diagram.md](Diagrams/02_UseCase_Diagram.md), `KhungGiaoDienChinh.tsx`, `BoLocMaTranPhanQuyenFilter.cs` \| 6 nhánh BFD (21 lá), 12 UC (4 liên PH + SSE), 21 trang, 3 vai trò RBAC |
| **1.2** | **CHỨC NĂNG NÂNG CAO, MASTER-DETAIL & BÁO CÁO TỔNG HỢP:** Đủ ≥4 Form Master-Detail (≥2/TV, nạp chi tiết & tính tổng động), lọc đa tiêu chí trên cả 2 phân hệ và ≥5 báo cáo thống kê (≥2/TV + ≥1 báo cáo/Dashboard tổng hợp liên phân hệ) khớp 100% nguồn, xuất Excel/PDF sạch font. | A | 0.500 | [x] | [TV1 & TV2] Tr.44, 69 \| `TrangPhieuNhapKho.tsx`, `TrangXuatHuyKho.tsx`, `TrangBanHangTaiQuay.tsx`, `TrangQuanLyHoaDon.tsx`, `TrangDoiTraHang.tsx`, `BaoCaoController.cs` \| 5 M-D, 5 BC (`BC01–BC05`) + Dashboard SSE, xuất Excel/PDF |
| **1.3** | **DỮ LIỆU MẪU (SEED DATA) LIÊN THÔNG 2 PHÂN HỆ:** Có script SQL/Seed tự động tạo ≥120 bản ghi liên thông xuyên suốt ≥11 bảng 3NF của 2 phân hệ TV1–TV2, trải dài ≥2–3 kỳ/tháng, phủ đủ ≥3 vai trò và đủ trạng thái (hoàn thành, hủy, quá hạn, công nợ) kiểm chứng báo cáo tổng hợp. | A | 0.500 | [x] | [TV1 & TV2] Tr.60 \| [Test_Matrix.md](Test_Matrix.md), `Database/02_DuLieuMau_120Plus.sql`, `Database/04_DuLieuBienKiemThu.sql`, `Database/05_ChuanHoaDonViCoSoVien.sql` \| >120 bản ghi trên 15+ bảng, 3 vai trò, 3 kỳ (`01/09–01/12/2026`), đủ trạng thái |
| **1.4** | **ĐÓNG GÓI CLEAN-ROOM, HỒ SƠ & GIT NHÓM (BRANCH/PR/MERGE):** Build/run máy sạch ≤3 phút (0 hard-code), đủ README, gói thực thi, Slide, Video 3–5p, `.gitignore` chuẩn; Git Branch/PR/Merge ≥24 commits thực chất rải ≥3 tuần, đóng góp 40–60% mã logic/TV theo `git blame`, phân công dọc. | A | 0.500 | [x] | [TV1 & TV2] Tr.i, Tr.60 \| Đã có đủ [baocao/main.pdf](baocao/main.pdf), [slide/main.pdf](slide/main.pdf), `README.md`, `.gitignore`, `KhoiTaoLaiCSDL.ps1`, Video Demo Full-HD 3–5p [Demo_PharmCarePro.mp4](Demo_PharmCarePro.mp4) (có phụ đề & thuyết minh tiếng Việt), gói nộp sạch `Nhom6_174374_PharmCarePro.zip`, 151 commits (124 non-merge: TV1 `48.4%` / TV2 `51.6%`, 27 merge/PR, rải `5 tuần`: `21/11–25/12/2026`) |

#### 2) Chất lượng Sản phẩm, Trải nghiệm & Độ tin cậy (2.00 điểm)

| Mã | Tiêu chí đánh giá chi tiết (Khối lượng, Chất lượng & Độ hiểu sâu A ↔ B) | Điểm chữ | Điểm số (/0.50) | Check (X) | Minh chứng (Trang BC \| Tệp/Lớp \| Chỉ số) |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **2.1** | **CHẤT LƯỢNG UI/UX ĐỒNG NHẤT 2 PHÂN HỆ & VALIDATION 2 LỚP:** Hai phân hệ hợp nhất mượt trên 1 Main Shell (chung font/màu/bố cục, tiền `#,##0`, ngày `dd/MM/yyyy`), tách rõ Form Danh mục (Master-Detail) vs Form Nghiệp vụ; Validation 2 lớp tại Form & Domain/Service đồng bộ cả biên TV1↔TV2. | A | 0.500 | [x] | [TV1 & TV2] Tr.44 \| `KhungGiaoDienChinh.tsx`, `ChungTuCoSo.cs`, `NhaThuoc.WebApi/DieuKhien/` \| 21 trang React+TS chung 1 Shell + Validation 2 lớp |
| **2.2** | **ĐỘ ỔN ĐỊNH END-TO-END, NGOẠI LỆ, BẢO MẬT & ACID XUYÊN PHÂN HỆ:** Chạy thông suốt luồng TV1↔TV2 0 crash/freeze; cây `CustomException` thống nhất (0 `catch {}` rỗng); mật khẩu lưu hash; SQL Parameterized 100%; ACID Transaction có Rollback sạch xuyên bảng của cả 2 phân hệ. | A | 0.500 | [x] | [TV1 & TV2] Tr.50 \| `NgoaiLeNghiepVuNhaThuoc.cs`, `BoXuLyNgoaiLeNghiepVuMiddleware.cs`, `BoBamMatKhauPbkdf2.cs`, `DonViCongViecSql.cs` \| 0 `catch {}` rỗng, PBKDF2-SHA256, 14/14 Repo Parameterized, ACID |
| **2.3** | **HIỆU NĂNG LIÊN PHÂN HỆ, CẤU HÌNH THỐNG NHẤT & TÁI LẬP:** Truy vấn JOIN, lọc đa tiêu chí và báo cáo tổng hợp trên ≥120 bản ghi phản hồi mượt (0 treo UI, 0 N+1 query); 1 hệ cấu hình ngoài duy nhất (`appsettings.json`/`App.config`) cho cả 2 phân hệ + script tái lập CSDL 1-click. | A | 0.500 | [x] | [TV1 & TV2] Tr.43, 50 \| `Database/01_TaoLuocDo_3NF.sql`, `Database/KhoiTaoLaiCSDL.ps1`, `src/NhaThuoc.WebApi/appsettings.example.json` \| 34 Indexes tường minh, 1 config chung, 1-click KhoiTaoLaiCSDL |
| **2.4** | **CHẤT LƯỢNG MÃ NGUỒN, CLEAN CODE & ĐỒNG NHẤT 2 THÀNH VIÊN:** Tuân thủ đồng bộ Solution/Naming Convention theo `HuongdanXDHTTTQL` (`Database`, `Resource`, `frm_dm_`, `frm_nv_`) trên toàn repo; mã nguồn TV1 & TV2 nhất quán như 1 người thiết kế, DRY, 0 dead code/mã AI thừa, có PR review. | A | 0.500 | [x] | [TV1 & TV2] Tr.48 \| `QuanLyNhaThuoc.sln`, `src/NhaThuoc.*`, `src/pharmacy-web/` \| 7 `.csproj`, Web API + React (chuẩn hóa nhất quán TrangDanhMuc*/Trang* theo React 19 thay cho tiền tố WinForms) |

---

### TRỤC II: ĐỘ HIỂU SÂU PHÂN TÍCH – THIẾT KẾ – KIỂM THỬ ↔ CODE (6.00 điểm – 60%)

#### 3) Độ hiểu sâu Phân tích gắn với Cài đặt Code (1.50 điểm)

| Mã | Tiêu chí đánh giá chi tiết (Khối lượng, Chất lượng & Độ hiểu sâu A ↔ B) | Điểm chữ | Điểm số (/0.50) | Check (X) | Minh chứng (Trang BC \| Tệp/Lớp \| Chỉ số) |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **3.1** | **KHẢO SÁT (4W+1H, BIỂU MẪU), BFD ≥6 NHÁNH & ≥8 UC ↔ CODE:** [A→B] Ánh xạ khảo sát 4W+1H, biểu mẫu thật, BFD ≥6 nhánh cấp 2 (≥3/TV) & ≥8 UC (≥2 liên phân hệ TV1↔TV2) thành Menu/Form/Service; [B→A] Cả 2 TV truy vết ngược Form/cột Grid về biểu mẫu & nút BFD; [Δ] Đổi luồng duyệt. | A | 0.500 | [x] | [TV1 & TV2] Tr.3, 6, 10, 12 \| [01_BFD_Diagram.md](Diagrams/01_BFD_Diagram.md), [02_UseCase_Diagram.md](Diagrams/02_UseCase_Diagram.md), `KhungGiaoDienChinh.tsx` \| 4W+1H, `BM01–04`, 6 nhánh BFD (21 lá), 12 UC |
| **3.2** | **MÔ HÌNH MIỀN CHUNG (ERD ≥3 n–n) ↔ ≥13 LỚP ENTITY THỐNG NHẤT:** [A→B] Chuyển ERD hợp nhất (≥3 liên kết n–n có thuộc tính) thành ≥13 lớp Entity/Domain thực chất dùng chung TV1–TV2 (không trùng tên/lệch đơn vị); [B→A] Giải thích thuộc tính lịch sử; [Δ] Đổi bản số tại biên TV1↔TV2. | A | 0.500 | [x] | [TV1 & TV2] Tr.19 \| [03_ERD_Diagram.md](Diagrams/03_ERD_Diagram.md), `src/NhaThuoc.DungChung/MienNghiepVu/`, `Database/01_TaoLuocDo_3NF.sql` \| 17 bảng 3NF (4 n–n lịch sử), 19 lớp Domain chung TV1–TV2 |
| **3.3** | **QUY TẮC NGHIỆP VỤ (≥8 QUY TẮC) & RBAC (≥3 VAI TRÒ) ↔ CODE:** [A→B] Cài ≥8 quy tắc nghiệp vụ (≥4/TV, ≥2 liên phân hệ TV1↔TV2) & ≥3 vai trò RBAC vào đúng Domain/Service (chống Anemic); [B→A] Đọc tiền/hậu điều kiện & ranh giới quyền; [Δ] Vượt UI gọi Service hoặc đổi luật liên phân hệ. | A | 0.500 | [x] | [TV1 & TV2] Tr.18, 23 \| `KiemTraVaiTro.cs`, `BoPhanBoFefo.cs`, `DichVuNhapKho` (file `DichVuNhapHang.cs`), `DichVuXuatHuy` (file `DichVuXuatHuyKho.cs`), `DichVuCongNoNcc` (file `DichVuThanhToanCongNo.cs`), `DichVuDoiTra.cs` \| RBAC 3 vai trò tại Service + Web, `BR01–BR15` |

#### 4) Độ hiểu sâu Thiết kế, UML, OOP/SOLID & Design Pattern ↔ Code (3.00 điểm)

| Mã | Tiêu chí đánh giá chi tiết (Khối lượng, Chất lượng & Độ hiểu sâu A ↔ B) | Điểm chữ | Điểm số (/0.50) | Check (X) | Minh chứng (Trang BC \| Tệp/Lớp \| Chỉ số) |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **4.1** | **UML TỔNG (≥20 LỚP), 6 QUAN HỆ & CSDL 3NF (≥11 BẢNG) ↔ CODE:** [A→B] 01 UML tổng ≥20 lớp thực chất đồng bộ 2 TV, 6 quan hệ chuẩn & CSDL 3NF ≥11 bảng (≥3 n–n/giao dịch, ≥2 FK nối 2 phân hệ); [B→A] Kiểm toán ngược 3 lớp bất kỳ 2 TV khớp 100% + FK nối; [Δ/W] Xóa cha xuyên PH. | A | 0.500 | [x] | [TV1 & TV2] Tr.30, 43 \| [04_UML_Class_Diagram.md](Diagrams/04_UML_Class_Diagram.md), [03_ERD_Diagram.md](Diagrams/03_ERD_Diagram.md), `01_TaoLuocDo_3NF.sql` \| UML tổng 50 lớp/interface (6 quan hệ), 17 bảng 3NF, 27 FK, 5 cross-FK TV1→TV2 |
| **4.2** | **SƠ ĐỒ HÀNH VI ĐỘNG (≥4 SƠ ĐỒ) ↔ DEBUGGER XUYÊN PHÂN HỆ:** [A→B] ≥4 sơ đồ Sequence/State (≥2/TV, ≥1 xuyên phân hệ TV1↔TV2) ánh xạ sang chuỗi hàm & State Guard; [B→A] Cả TV1 & TV2 đặt Breakpoint đọc Call Stack xuyên phân hệ khớp 100%; [Δ] Kích hoạt chuyển trạng thái cấm hoặc lỗi giữa chừng. | A | 0.500 | [x] | [TV1 & TV2] Tr.33 \| [05_Sequence_Diagrams.md](Diagrams/05_Sequence_Diagrams.md), [06_State_Diagrams.md](Diagrams/06_State_Diagrams.md), `ThanhToanFacade.cs`, `DichVuDoiTra.cs` \| 4 Sequence + 2 State khớp Call Stack & State Guards |
| **4.3** | **KIẾN TRÚC PHÂN TẦNG, CHIA MODULE TV1–TV2 & ĐÁNH ĐỔI:** [A→B] Package Diagram ≥3 tầng phân tách sạch module TV1, TV2 & Shared Domain; [B→A] Soi `using`/`import` chứng minh 0 SQL/UI trong lõi, 0 Circular Dependency giữa tầng & giữa 2 phân hệ, chạy Headless Test; [W] Phản biện ranh giới. | A | 0.500 | [x] | [TV1 & TV2] Tr.26 \| [07_Package_Architecture_Diagram.md](Diagrams/07_Package_Architecture_Diagram.md), `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang`, `NhaThuoc.HaTang`, `NhaThuoc.WebApi` \| Package ≥3 tầng, 0 Circular Dep, 0 SQL/UI trong lõi |
| **4.4** | **ĐÓNG GÓI BẤT BIẾN CHUNG, ĐA HÌNH & CROSS-MODULE LSP:** [A→B] Bảo toàn bất biến trên Domain chung (`IReadOnlyList`, validate Constructor/Method) & ≥2 nhánh kế thừa/đa hình thỏa LSP; [B→A] Chứng minh Cross-Module LSP (lớp con TV2 chạy qua khung kiểu cha TV1 không `is`/`as`/cast); [Δ] Kiểm bất biến biên. | A | 0.500 | [x] | [TV1 & TV2] Tr.38 \| [04_UML_Class_Diagram.md](Diagrams/04_UML_Class_Diagram.md), `ChungTuCoSo.cs`, `DoiTuongNguoiCoSo.cs`, `BoKiemToanChungTu.cs` \| Kế thừa đa hình 5 chứng từ xuyên TV1↔TV2 thỏa LSP (0 cast) |
| **4.5** | **SOLID CẤU TRÚC (SRP, ISP, DIP/DI) & HỢP ĐỒNG TV1↔TV2:** [A→B] SRP, ISP, DIP/DI toàn dự án; TV1↔TV2 giao tiếp 100% qua Interface/Event + Constructor Injection (cấm gọi cứng lớp Concrete hay bảng nội bộ của bạn); [B→A] Soi hợp đồng ghép nối; [Δ] Đổi cài đặt trong TV2 không gãy TV1. | A | 0.500 | [x] | [TV1 & TV2] Tr.38, 52, 56 \| [04_UML_Class_Diagram.md](Diagrams/04_UML_Class_Diagram.md), `NhaThuoc.DungChung/HopDong/`, `CauHinhPhuThuoc.cs` \| 100% giao tiếp qua Interface/Event + DI |
| **4.6** | **DESIGN PATTERN GoF (≥3 MẪU, CẦU NỐI TV1↔TV2) & LIVE OCP:** [A→B] ≥3 mẫu GoF (≥2 nhóm, khuyến khích đủ 3; mỗi TV ≥1, ≥1 cầu nối TV1↔TV2); [B→A + Live OCP] Cả 2 TV gọi đúng Role GoF (kể cả của bạn) + mỗi TV tự thêm 1 Concrete class (2–3p tại chỗ / 5–7p cuốn chiếu tắt AI, 0 sửa cũ); [W] Phản biện đánh đổi. | A | 0.500 | [x] | [TV1 & TV2] Tr.40 \| [04_UML_Class_Diagram.md](Diagrams/04_UML_Class_Diagram.md), `IChienLuocGiamGiaStrategy`, `TrucSuKienNhaThuoc`, `ThanhToanFacade.cs`, `NhaMayXuatBaoCaoFactory.cs`, `BoTaoChuoiVietQrBuilder.cs` \| 5 GoF đủ 3 nhóm + 2 điểm Live OCP (0 sửa lớp cũ) |

#### 5) Độ hiểu sâu Kiểm thử & Kiểm chứng gắn với Code (1.50 điểm)

| Mã | Tiêu chí đánh giá chi tiết (Khối lượng, Chất lượng & Độ hiểu sâu A ↔ B) | Điểm chữ | Điểm số (/0.50) | Check (X) | Minh chứng (Trang BC \| Tệp/Lớp \| Chỉ số) |
| :---: | :--- | :---: | :---: | :---: | :--- |
| **5.1** | **MA TRẬN CA TEST CHUNG & ≥18 UNIT TESTS AAA (MOCK CHÉO):** [A→B] Ma trận truy vết 2 phân hệ (EP/BVA/State/Ngoại lệ) & ≥18 Unit Tests AAA (≥9/TV, tổng ≥26 tests), mỗi TV ≥2 ca Mock/Stub Interface phân hệ bạn; [B→A] TV1 chạy PASS không cần DB & code thật TV2 (và ngược lại), khớp `git blame`. | A | 0.500 | [x] | [TV1 & TV2] Tr.63, 65 \| [Test_Matrix.md](Test_Matrix.md), `tests/NhaThuoc.KiemThuDonVi/` \| 68 Unit Tests PASS + Mock chéo |
| **5.2** | **INTEGRATION TEST LIÊN PHÂN HỆ (≥8 CA), ROLLBACK & RBAC:** [A→B] ≥8 Integration Tests trên Seed ≥120 dòng (≥2 luồng TV1↔TV2, ≥2 Rollback tiêm lỗi xuyên phân hệ, ≥2 báo cáo liên phân hệ khớp tính tay, ≥2 RBAC ≥3 vai trò); [B→A] Rollback sạch xuyên bảng & chặt quyền ở tầng Service. | A | 0.500 | [x] | [TV1 & TV2] Tr.65 \| [Test_Matrix.md](Test_Matrix.md), `tests/NhaThuoc.KiemThuTichHop/` \| 17 Integration Tests PASS trên SQL thật |
| **5.3** | **LIVE FAULT-INJECTION, DEBUG XUYÊN PHÂN HỆ & HỎI CHÉO:** [A→B] Chạy trực tiếp toàn bộ ≥26 tests PASS 100%; GV tiêm lỗi vào TV1 hoặc TV2; [B→A] Cả 2 TV chứng minh Unit/Integration Test bắt lỗi (hoặc viết Regression Test 3–5p), dùng Debugger Call Stack xuyên phân hệ sửa lỗi & trả lời câu hỏi chéo. | A | 0.500 | [x] | [TV1 & TV2] Tr.68, 70 \| [Test_Matrix.md](Test_Matrix.md), `dotnet test QuanLyNhaThuoc.sln` \| 85/85 PASS, diệt 3/3 đột biến, Call Stack TV1→TV2 & kịch bản hỏi chéo đầy đủ |

**Trạng thái phiếu:** Hoàn thành `20/20` mục đạt **A** (`100%`) | Tổng điểm: `10.000 / 10.000` (chốt `10.0 / 10.0`) | Số mục đã check: `20 / 20`

---

## II. Bảng đối chiếu 2 chiều (A ↔ B) & Kiểm định độ hiểu sâu

| Mã | Thành phần A (Mô hình / Đặc tả / Chỉ tiêu) | Thành phần B (Cài đặt Code / Sản phẩm thực chạy) | Kiểm chứng 2 chiều (A→B, B→A) & Thử nghiệm Độ hiểu sâu (Δ / W / Live) | Lưu ý chấm & Khóa chống đối phó |
| :---: | :--- | :--- | :--- | :--- |
| **1.1** | A 1.1 - Phạm vi BFD (≥6 nhánh), ≥8 UC Liên phân hệ & ≥3 Vai trò | 1 Main Shell chung, ≥9 Form nghiệp vụ (TV1 & TV2), các Service liên thông & phân quyền ≥3 vai trò | A→B: Đủ ≥8 UC chạy thông suốt luồng TV1↔TV2 \| B→A: Cấm ghép 2 bài 1 người rời rạc chung Menu \| Live: Đăng nhập 3 vai trò kiểm thử chéo phân hệ | Mỗi TV sở hữu dọc ≥4 Form & ≥4 UC; rõ `[TV1]`/`[TV2]` ở Minh chứng |
| **1.2** | A 1.2 - ≥4 Form Master-Detail, Lọc đa tiêu chí & ≥5 Báo cáo | ≥4 Form M-D (TV1 & TV2), bộ lọc đa điều kiện, ≥5 báo cáo BLL (có tổng hợp TV1↔TV2) & xuất Excel/PDF | A→B: Đủ 4 M-D & 5 báo cáo xuất Excel/PDF không lỗi font \| B→A: Giao dịch ở TV1 cập nhật tức thì báo cáo TV2 \| Live: Mở báo cáo tổng hợp đối chiếu | Cấm nhân bản Form CRUD 1 bảng; báo cáo tổng hợp phải nối thật 2 phân hệ |
| **1.3** | A 1.3 - Seed Data ≥120 Bản ghi Liên thông TV1–TV2 & ≥3 Vai trò | Script SQL/Seed thống nhất ≥120 bản ghi phủ 11+ bảng & bảng đối chứng số liệu báo cáo tính tay | A→B: 1 lệnh khởi tạo đủ ≥120 bản ghi khớp PK/FK liên phân hệ \| B→A: Dữ liệu phủ đủ 3 vai trò & biên trạng thái \| Live: Nạp sạch DB mở Dashboard xem ngay | Không chia 2 file Seed rời rạc; khóa ngoại nối TV1–TV2 phải đầy đủ |
| **1.4** | A 1.4 - Đóng gói Clean-Room & Git Branch/PR/Merge (40–60%/TV) | README, gói thực thi, Video 3–5p, `.gitignore`, ≥24 commits rải ≥3 tuần & lịch sử PR/Merge | A→B: Build/run sạch ≤3p, có ≥2 PR merge thực \| B→A: Soi `git shortlog`/`blame` tỷ lệ 40–60%, không dồn >60% 48h cuối \| Live: Kiểm bảng phân công dọc | Cấm rửa commit hoặc chia 1 người code – 1 người làm báo cáo/slide |
| **2.1** | A 2.1 - UI/UX Hợp nhất 1 Shell, Master-Detail & Validation 2 Lớp | Main Shell dùng chung, style/control đồng bộ TV1–TV2, ErrorProvider & validator tầng Domain/Service | A→B: Giao diện 2 phân hệ đồng bộ như 1 tác giả \| B→A: Dữ liệu bẩn ở TV1 không lọt sang TV2 \| Live: Thử nhập sai biên trên Form của cả TV1 & TV2 | Phát hiện ngay nếu giao diện TV1 & TV2 lệch chuẩn như 2 app ghép lại |
| **2.2** | A 2.2 - Độ tin cậy TV1↔TV2, Ngoại lệ, Bảo mật & ACID Xuyên bảng | Cây `CustomException` dùng chung, Hash mật khẩu, Parameterized SQL & Transaction xuyên bảng TV1–TV2 | A→B: 0 crash, 0 SQL nối chuỗi, mật khẩu đã băm \| B→A: Lỗi bước sau ở TV2 Rollback trọn vẹn dữ liệu TV1 \| Live: Mở DB kiểm hash & trạng thái sau lỗi | Cấm mỗi TV tự viết kiểu bắt lỗi riêng hoặc mở Transaction rời rạc |
| **2.3** | A 2.3 - Hiệu năng JOIN Liên phân hệ & Cấu hình Ngoài Thống nhất | 1 tệp cấu hình chung (+ mẫu) cho TV1–TV2, truy vấn JOIN/Index tối ưu & script tái lập CSDL sạch | A→B: Báo cáo tổng hợp & lọc 2 phân hệ chạy mượt \| B→A: Đổi chuỗi kết nối tại 1 chỗ duy nhất, 0 hard-code \| Live: Kiểm tra config & tốc độ tổng hợp | Cấm để 2 chuỗi kết nối rời rạc cho 2 phân hệ hoặc cứng đường dẫn máy |
| **2.4** | A 2.4 - Chuẩn Solution, Naming & Clean Code Đồng nhất TV1–TV2 | Cây Solution chuẩn Thầy Thăng, quy ước đặt tên thống nhất toàn repo & lịch sử PR review chéo | A→B: Tên Form/Class/Method giữa TV1 & TV2 nhất quán 100% \| B→A: 0 trùng lặp helper/dead code AI giữa 2 phân hệ \| Live: So sánh 1 file TV1 vs 1 file TV2 | Kiểm chứng kỷ luật nhóm qua chuẩn code chung & lịch sử review PR |
| **3.1** | A 3.1 - Khảo sát 4W+1H, Biểu mẫu, BFD (≥6 nhánh) & ≥8 UC | Menu chung, ≥9 Form (TV1 & TV2), cột Grid, DTO & chuỗi hàm Service liên phân hệ TV1↔TV2 | A→B: 100% nút BFD/UC ánh xạ đủ sang Form/Service 2 TV \| B→A: Đọc ngược cột Grid/Service về biểu mẫu & `F1.x.y` \| Δ: Đổi bước duyệt TV1→TV2 sửa chỗ nào? | Cả TV1 & TV2 đều phải nắm luồng đầu–cuối của 2 UC liên phân hệ |
| **3.2** | A 3.2 - ERD Thống nhất (≥3 n–n có thuộc tính) & Domain Chung | ≥13 lớp Domain/Entity thực chất dùng chung TV1–TV2, Enum trạng thái & ≥3 lớp liên kết n–n | A→B: 1 mô hình Domain chung, không tạo 2 lớp trùng nghĩa \| B→A: Giải thích thuộc tính lịch sử lớp liên kết \| Δ: Đổi 1–n thành n–n tại biên TV1↔TV2 gãy đâu? | Cấm TV1 & TV2 tự tạo 2 bản sao Entity trùng nhau trong 2 thư mục |
| **3.3** | A 3.3 - DFD, ≥8 Quy tắc Nghiệp vụ (Liên PH) & RBAC ≥3 Vai trò | Hàm quy tắc trong Domain/Service (TV1, TV2 & liên phân hệ) + kiểm soát quyền RBAC tại BLL | A→B: Đủ ≥4 quy tắc/TV & ≥2 quy tắc nối TV1↔TV2 \| B→A: Đọc hàm nêu pre/post-condition & actor hợp lệ \| Δ: Vượt UI gọi hàm quản trị có bị BLL chặn? | Chống Anemic Model & chống kiểm tra quyền giả chỉ ẩn nút trên UI |
| **4.1** | A 4.1 - UML Tổng (≥20 lớp), 6 Quan hệ & CSDL 3NF (≥11 bảng) | Khai báo class/interface 2 phân hệ, Constructor vs tham số & Script SQL ≥11 bảng (≥2 FK nối) | A→B: 3/3 lớp kiểm toán (gồm cả 2 TV) khớp 100% UML; ≥2 FK nối PH \| B→A: Suy Aggregation/Composition từ code & FK \| Δ/W: Xóa cha ở TV1 ảnh hưởng TV2? | Chỉ dùng 01 UML tổng & 01 Schema CSDL chung; ≤40% bảng danh mục đơn |
| **4.2** | A 4.2 - ≥4 Sơ đồ Sequence/State (≥2/TV, ≥1 Xuyên phân hệ) | Chuỗi hàm xuyên phân hệ `Form→Service1→Service2→Repo`, alt/loop & cơ chế State Guard 2 phân hệ | A→B: Cả 2 TV có sơ đồ khớp chuỗi gọi thực tế \| B→A: Đặt Breakpoint đọc Call Stack xuyên TV1↔TV2 khớp 100% \| Δ: Thử chuyển trạng thái cấm bị Guard chặn đứng | Mỗi TV phải tự thao tác Breakpoint & giải thích luồng xuyên phân hệ |
| **4.3** | A 4.3 - Package Diagram ≥3 Tầng & Ranh giới Module TV1–TV2 | Cây namespace 3 tầng + Module TV1/TV2/Shared, khối `using`/`import` đầu tệp lõi & bộ Headless Test | A→B: 0 SQL trong Form, 0 UI/SQL trong lõi \| B→A: 0 Circular Dependency giữa TV1↔TV2, chạy Headless Test \| W: Bảo vệ quyết định phân chia ranh giới 2 phân hệ | Kiểm trực tiếp Project Reference & `using`/`import` trong IDE chống vòng lặp |
| **4.4** | A 4.4 - Bất biến Domain Chung & Cross-Module LSP (TV1 ↔ TV2) | Encapsulation trên Shared Domain, ≥2 cây kế thừa/đa hình & lời gọi đa hình xuyên phân hệ TV1–TV2 | A→B: 0 mutable public, 0 `is`/`as`/cast thay đa hình \| B→A: Truyền lớp con TV2 vào hàm nhận kiểu cha TV1 chạy chuẩn \| Δ: Dữ liệu sai từ TV2 có phá bất biến TV1? | Chứng minh LSP thực chất xuyên module thay vì kế thừa hình thức |
| **4.5** | A 4.5 - SRP, ISP, DIP/DI & Hợp đồng Interface/Event TV1 ↔ TV2 | Interface giao tiếp liên phân hệ (VD: `IDichVuKho`), Event, Constructor Injection & Composition Root | A→B: 0 God Class/Fat Interface, 0 `new` cứng lớp của bạn \| B→A: Soi Constructor chứng minh tiêm Interface \| Δ: Thay cài đặt nội bộ TV2 không gãy biên dịch TV1 | Cấm TV1 truy vấn thẳng bảng nội bộ hoặc gọi Concrete class của TV2 |
| **4.6** | A 4.6 - ≥3 Mẫu GoF (Cầu nối TV1↔TV2), Live OCP & Đánh đổi (W) | ≥3 mẫu GoF (mỗi TV ≥1 + 1 mẫu cầu nối Observer/Facade/Strategy...), điểm mở rộng OCP 2 phân hệ | A→B: Đổi hành vi Runtime, gọi đúng Role GoF chéo 2 TV \| Live OCP: Cả TV1 & TV2 mỗi người tự thêm 1 lớp (0 sửa cũ) \| W: Nêu nhược điểm & chống Over-engineering | Không chấp nhận 1 TV code Live OCP thay cho cả nhóm; loại Repository/MVC |
| **5.1** | A 5.1 - Ma trận Ca test Chung & ≥18 Unit Tests (Mock Chéo) | Ma trận TC-ID (rõ TV1/TV2), ≥18 Unit Tests AAA (≥9/TV) & Fake/Mock cho Repo + Interface của bạn | A→B: Phủ đủ biên/ngoại lệ 2 phân hệ, 0 test hình thức \| B→A: TV1 test độc lập bằng Mock phần TV2 (và ngược lại) \| Live: Soi `git blame Tests/` cả 2 TV đều viết | Cấm 1 người viết hộ toàn bộ test; chứng minh DIP chống chờ code nhóm |
| **5.2** | A 5.2 - ≥8 Integration Tests Liên phân hệ, Rollback & RBAC | Bộ ≥8 Integration Tests nối code thật TV1↔TV2, Seed ≥120 dòng, test Rollback xuyên PH & RBAC 3 vai trò | A→B: Đủ 4 nhóm ca tích hợp liên phân hệ PASS 100% \| B→A: Lỗi phân hệ sau Rollback sạch dữ liệu phân hệ trước; báo cáo khớp tính tay \| Live: Kiểm assert RBAC | Kiểm chứng nhất quán dữ liệu tại biên TV1↔TV2 & loại đơn `DaHuy` |
| **5.3** | A 5.3 - Live Fault-Injection, Debug Liên phân hệ & Hỏi chéo | Test Runner trực tiếp, IDE Debugger xuyên module TV1↔TV2, Regression Test bổ sung & hỏi chéo TV1–TV2 | A→B: Lỗi tiêm TV1 bị test (hoặc Int Test TV2) bắt ngay \| B→A: TV1 giải thích được code/test của TV2 & ngược lại, dùng Debugger sửa Root Cause 100% PASS | Căn cứ trực tiếp chốt Hệ số cá nhân TV1/TV2 chống gánh team |

---

## III. Tổng hợp điểm & Cổng chặn

### Cổng chặn & Chốt điểm

| Hạng mục | Trạng thái / Giá trị | Trần / Điểm | Ghi chú |
| :--- | :---: | :---: | :--- |
| **Cổng 1 — Cổng Sản phẩm** (`G_Product`: chọn `PASS`=10 \| `WARN_SCOPE`=6 \| `FAIL_RUN`=3.5) | `PASS` | `10.00` | Trần điểm Sản phẩm |
| **Cổng 2 — Cổng Hiểu sâu** (`G_Epistemic` tự động từ Trục II: <1.8→3.5 \| <3.0→6.5 \| ≥3.0→10) | `ĐẠT` | `10.00` | Trần điểm Hiểu sâu (Trục II = `6.000`) |
| **ĐIỂM TỔNG KẾT NHÓM** (Thực tính sau cổng chặn) / 10.00 | `Không bị chặn` | `10.000` | Hoàn thành `20/20` mục đạt **A** (`100%`) |
| **ĐIỂM CHỐT NHÓM LÀM TRÒN** (Thang 10 – Bước 0.5 ĐHBK) | `Chốt /10` | `10.0` | Chốt **`10.0`** — `20/20` mục đạt **A**, sẵn sàng bảo vệ (đủ Video Demo, Live OCP & Fault-Injection) |
| **Tách điểm cá nhân TV1** — Hệ số đóng góp Git & Vấn đáp chéo (nhập 0.00–1.00) | `1.00` | `10.0` | TV1 `lamquydo`: `60/124` commits (`48.4%`) |
| **Tách điểm cá nhân TV2** — Hệ số đóng góp Git & Vấn đáp chéo (nhập 0.00–1.00) | `1.00` | `10.0` | TV2 `tunghoang-0520`: `64/124` commits (`51.6%`) |

### Bảng tổng hợp điểm theo 2 trục & 5 nhóm tiêu chí (tự động)

| Mã | Trục / Nhóm tiêu chí | Điểm đạt | Tối đa | Tỷ lệ % |
| :---: | :--- | :---: | :---: | :---: |
| **TRỤC I** | **Hoàn thiện Sản phẩm (Khối lượng & Chất lượng)** | `4.000` | `4.000` | `100.0%` |
| Nhóm 1 | Khối lượng Công việc & Hoàn thiện Chức năng (1.1–1.4) | `2.000` | `2.000` | `100.0%` |
| Nhóm 2 | Chất lượng Sản phẩm, Trải nghiệm & Độ tin cậy (2.1–2.4) | `2.000` | `2.000` | `100.0%` |
| **TRỤC II** | **Độ hiểu sâu Phân tích – Thiết kế – Kiểm thử ↔ Code** | `6.000` | `6.000` | `100.0%` |
| Nhóm 3 | Độ hiểu sâu Phân tích gắn với Cài đặt Code (3.1–3.3) | `1.500` | `1.500` | `100.0%` |
| Nhóm 4 | Độ hiểu sâu Thiết kế, UML, OOP/SOLID & Pattern (4.1–4.6) | `3.000` | `3.000` | `100.0%` |
| Nhóm 5 | Độ hiểu sâu Kiểm thử & Kiểm chứng gắn với Code (5.1–5.3) | `1.500` | `1.500` | `100.0%` |

---

## IV. Thang điểm chữ & Quy tắc

### Quy đổi điểm chữ

| Điểm chữ | Điểm /0.5 | Tỷ lệ | Tóm tắt mức đạt |
| :---: | :---: | :---: | :--- |
| **A** | `0.500` | 100% | Xuất sắc – Làm chủ toàn diện |
| **B** | `0.375` | 75% | Khá/Tốt – Vững chuẩn, sót nhỏ |
| **C** | `0.250` | 50% | Trung bình – Hiểu nông/thiếu biên |
| **D** | `0.125` | 25% | Yếu – Sơ sài/đối phó/lệch nặng |
| **F** | `0.000` | 0% | Kém – Hỏng/gian lận/AI làm hộ |

### Quy tắc áp cổng chặn & chống AI làm hộ

1. Ô Điểm chữ để trống = chưa chấm (không tự tính 0); ô `E28` cảnh báo số mục còn thiếu.
2. **Cổng Sản phẩm (`G_Product`):** `PASS` (≥80% khối lượng) = trần `10.0` | `WARN_SCOPE` (thiếu >20% / lỗi nặng) = trần `6.0` | `FAIL_RUN` (không chạy được) = trần `3.5` (F ĐHBK).
3. **Cổng Hiểu sâu (`G_Epistemic`):** tự kích hoạt khi chấm đủ 12 mục Trục II; nếu Trục II `<1.80/6.0` (<30%) → trần `3.5` (F); nếu `<3.00/6.0` (<50%) → trần `6.5`.
4. Chi tiết Rubric 5 mức A–F, quy đổi phân nhánh đề tài K69 & ngân hàng câu hỏi kiểm định sống xem tại Sheet 3: `'Rubric A-F & Vấn đáp'`.

### Hướng dẫn điền phiếu & đối chiếu hai chiều A ↔ B

- **Điểm chữ (cột E):** chọn `A / B / C / D / F` từ danh sách thả xuống; Điểm mỗi mục (cột F) và Bảng tổng hợp 2 Trục / 5 Nhóm tự động tính.
- **Check (cột G):** chọn `X` khi đã hoàn thiện tiêu chí; ô `G28` tự đếm số mục hoàn thành / 20.
- **Minh chứng (cột H):** ghi thêm tiền tố `[TV1]`/`[TV2]` ở đầu ô, ghi `[Trang BC | Tệp/Lớp | Chỉ số]`, VD: `[TV1] Tr.14-18 | BLL/OrderService.cs; GUI/frm002_nv_hoadon.cs | 10 Form (4 M-D), 5 BC, 28/28 PASS`.
- **Bảng phải (cột J–N) & Sheet 3:** đối chiếu 2 chiều A ↔ B, thử nghiệm nhiễu loạn (Δ), đánh đổi (W), Micro-OCP/Live OCP & Fault-Injection khi vấn đáp.

---

> *Chuyển đổi từ [Checklist_BTL_HTTTQL_v2026.pdf](require/Checklist_BTL_HTTTQL_v2026.pdf).*
