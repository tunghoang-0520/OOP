# Mục lục Tài liệu Dự án (`docs/`)

> **Trung tâm tra cứu tài liệu cho Đồ án Quản lý Nhà thuốc GPP (`PharmacyManagement`)**  
> Toàn bộ tài liệu trong `docs/` được sắp xếp thành **4 thư mục chuyên biệt** theo đúng vòng đời phân tích → thiết kế → kiểm thử → bảo vệ, tương ứng **100%** với mã nguồn trên nhánh `main`.

---

## Lộ trình Đọc nhanh theo Mục tiêu

| Bạn là ai / Đang cần gì? | Bắt đầu đọc từ đây |
| :--- | :--- |
| **Giảng viên / Hội đồng chấm Rubric** | 1. [Phiếu tự kê khai & Bảng theo dõi nhóm](03_BaoCao_Va_BaoVe/Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md) → 2. [Khảo sát 5 hệ thống thực tế & Mở rộng đặc sắc](01_PhanTich_Va_PhanCong/KhaoSat_5HeThong_Va_MoRong_DacSac.md) → 3. [Bảng phân tích & phân công chuẩn mức A](01_PhanTich_Va_PhanCong/PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md) → 4. [Ma trận kiểm thử chung (45/45 PASS)](02_DuLieu_Va_KiemThu/TestMatrix_Chung.md) |
| **Người mới đọc hiểu kiến trúc & mã nguồn** | 1. [README gốc](../README.md) → 2. [BFD tổng hợp 60/40](Diagrams/BFD_TongHop.mmd), [ERD 14 bảng 3NF](Diagrams/ERD_TongHop.mmd) & [UML Class Diagram tổng](Diagrams/UML_ClassDiagram_Tong.mmd) → 3. [Phân tích TV1](01_PhanTich_Va_PhanCong/PhanTich_TV1_KhoNhapHuy.md) & [Phân tích TV2](01_PhanTich_Va_PhanCong/PhanTich_TV2_BanThuoc_Rx.md) |
| **Thành viên chuẩn bị Demo & Bảo vệ 15 phút** | 1. [Kịch bản Demo & Vấn đáp 6/6 Live Probes](03_BaoCao_Va_BaoVe/KichBan_Demo_Va_VanDap_TV1.md) → 2. [Báo cáo & Slide TV1](03_BaoCao_Va_BaoVe/BaoCao_Va_Slide_TV1.md) → 3. [Biên bản Mutation Check](02_DuLieu_Va_KiemThu/MutationCheck_Log.md) & [Số liệu kỳ vọng BC01–BC05](02_DuLieu_Va_KiemThu/SeedData_ExpectedReports.md) |

---

## 1. [`01_PhanTich_Va_PhanCong/`](01_PhanTich_Va_PhanCong) — Phân tích Nghiệp vụ & Phân công Nhóm

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [KhaoSat_5HeThong_Va_MoRong_DacSac.md](01_PhanTich_Va_PhanCong/KhaoSat_5HeThong_Va_MoRong_DacSac.md) | Chung | Hồ sơ Khảo sát chuẩn Slide 5–7 (4 mục bắt buộc + 4 Output), đối sánh **5 hệ thống nhà thuốc (`P1–P5`)** thang điểm 10, tỷ lệ **Admin 60% / User 40%**, ánh xạ BFD → ERD & 3 tính năng đột phá |
| [ThietKe_CSDL_GiaoDien_Va_QuyUoc.md](01_PhanTich_Va_PhanCong/ThietKe_CSDL_GiaoDien_Va_QuyUoc.md) | Chung | Thiết kế CSDL (Chuyển Conceptual ERD → 14 bảng 3NF, 22 FK & giải trình 4 đánh đổi 3NF), Thiết kế Giao diện 13 Forms & 9 Biểu mẫu, Chuẩn Naming Convention & Bảng tiến độ `T1–T5` (Slide 12–27) |
| [PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md](01_PhanTich_Va_PhanCong/PhanTich_Va_PhanCong_QuanLyNhaThuoc_DiemA.md) | Chung | Kiến trúc tổng thể 3-Layer + Modular Monolith, Business Rules (`BR01–BR12`), thiết kế 14 bảng 3NF, 4 mẫu GoF và ranh giới TV1 ↔ TV2 |
| [PhanTich_TV1_KhoNhapHuy.md](01_PhanTich_Va_PhanCong/PhanTich_TV1_KhoNhapHuy.md) | TV1 | Phân tích chi tiết `4W+1H`, ánh xạ Control → Service → DB cho phân hệ Kho thuốc, Lô FEFO, Nhập hàng & Xuất hủy |
| [PhanTich_TV2_BanThuoc_Rx.md](01_PhanTich_Va_PhanCong/PhanTich_TV2_BanThuoc_Rx.md) | TV2 | Phân tích chi tiết `4W+1H`, biểu mẫu `BM03` (Đơn thuốc Rx) & `BM04` (Hóa đơn bán lẻ), đặc tả `UC06–UC11` & ánh xạ Control → Service → DB |
| [NhiemVu_TV1_KhoThuoc_LoFEFO_NhapHang.md](01_PhanTich_Va_PhanCong/NhiemVu_TV1_KhoThuoc_LoFEFO_NhapHang.md) | TV1 | Bản đặc tả nhiệm vụ, đầu mục code, Unit/Integration Test và sản phẩm bàn giao của Thành viên 1 |
| [NhiemVu_TV2_BanThuoc_DonRx_BaoCaoTongHop.md](01_PhanTich_Va_PhanCong/NhiemVu_TV2_BanThuoc_DonRx_BaoCaoTongHop.md) | TV2 | Bản đặc tả nhiệm vụ, đầu mục code, Unit/Integration Test và sản phẩm bàn giao của Thành viên 2 |
| [Checklist_PhanCong_TV1_TV2.csv](01_PhanTich_Va_PhanCong/Checklist_PhanCong_TV1_TV2.csv) | Chung | Bảng CSV phân công chi tiết từng hạng mục giữa TV1 và TV2 |

---

## 2. [`02_DuLieu_Va_KiemThu/`](02_DuLieu_Va_KiemThu) — Dữ liệu Mẫu, Kiểm thử & Đối chiếu Code

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [SeedData_ExpectedReports.md](02_DuLieu_Va_KiemThu/SeedData_ExpectedReports.md) | Chung | Thuyết minh **178 dòng dữ liệu mẫu** từ [`02_SeedData_120Plus.sql`](../Database/02_SeedData_120Plus.sql) kèm đáp án tính tay cho **5 báo cáo (`BC01–BC05`)** |
| [TestMatrix_Chung.md](02_DuLieu_Va_KiemThu/TestMatrix_Chung.md) | Chung | Ma trận **45 ca kiểm thử tự động** (`UT01–UT24` = 35 Unit Tests + `IT01–IT10` = 10 Integration Tests) — **100% PASS** |
| [MutationCheck_Log.md](02_DuLieu_Va_KiemThu/MutationCheck_Log.md) | TV1 | Biên bản kiểm chứng chất lượng bộ test bằng **3 ca tiêm lỗi có chủ đích** (FEFO, Giá trị nhập, `RoleGuard` xuất hủy) |
| [UML_Code_Audit_TV2.md](02_DuLieu_Va_KiemThu/UML_Code_Audit_TV2.md) | TV2 | Bảng truy xuất ngược **0% Drift** giữa 5 sơ đồ UML/Sequence/State và 21 tệp mã nguồn phân hệ `Sales` & `Infrastructure` |

---

## 3. [`03_BaoCao_Va_BaoVe/`](03_BaoCao_Va_BaoVe) — Hồ sơ Báo cáo, Tự kê khai & Bảo vệ

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md](03_BaoCao_Va_BaoVe/Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md) | Chung | Phiếu tự kê khai tiến độ theo 20 tiêu chí Rubric mức A, 5 Khóa chặn và tỷ lệ đóng góp Git giữa TV1 & TV2 |
| [BaoCao_Va_Slide_TV1.md](03_BaoCao_Va_BaoVe/BaoCao_Va_Slide_TV1.md) | TV1 | Đề cương Báo cáo kỹ thuật & Slide thuyết trình cho phân hệ Kho, Nhập hàng & Xuất hủy (`Pharmacy.Inventory`) |
| [KichBan_Demo_Va_VanDap_TV1.md](03_BaoCao_Va_BaoVe/KichBan_Demo_Va_VanDap_TV1.md) | TV1 | Kịch bản Demo 4 phút và cẩm nang trả lời **6/6 nhóm câu hỏi vấn đáp (Live Probes)** chuẩn bị trước khi bảo vệ |

---

## 4. [`Diagrams/`](Diagrams) — Bộ 15 Sơ đồ Mermaid Chuẩn Hóa (0% Drift)

| Tệp sơ đồ | Loại sơ đồ | Phạm vi mô tả |
| :--- | :--- | :--- |
| [Mindmap_4W1H.mmd](Diagrams/Mindmap_4W1H.mmd) | Mindmap 4W+1H *(Slide 6–7)* | Sơ đồ tư duy tổng hợp `WHO – WHAT – WHERE – WHEN – HOW` toàn hệ thống Nhà thuốc GPP |
| [BFD_TongHop.mmd](Diagrams/BFD_TongHop.mmd) | Business Function Diagram *(Slide 10–11)* | Cây phân cấp **5 chức năng đỉnh – 3 cấp** (3 chung + 2 riêng), ánh xạ 1-1 đủ **13 Form**, bảo toàn **Admin 60% / User 40%** |
| [DFD_Muc0_NguCanh.mmd](Diagrams/DFD_Muc0_NguCanh.mmd) | Data Flow Diagram Mức 0 *(Slide 13)* | Sơ đồ luồng dữ liệu ngữ cảnh giữa 5 tác nhân ngoài và tiến trình trung tâm `0.0` |
| [DFD_Muc1_TongQuat.mmd](Diagrams/DFD_Muc1_TongQuat.mmd) | Data Flow Diagram Mức 1 *(Slide 13)* | Phân rã 5 tiến trình `1.0–5.0` (khớp 5 đỉnh BFD) ↔ 9 kho dữ liệu `D1–D9` ↔ 5 tác nhân ngoài |
| [DFD_Muc2_BanThuoc_NhapKho.mmd](Diagrams/DFD_Muc2_BanThuoc_NhapKho.mmd) | Data Flow Diagram Mức 2 *(Slide 13)* | Phân rã luồng dữ liệu liên phân hệ `TV1 ↔ TV2` cho Nhập/FEFO/Hủy (`3.1–3.3`) và Rx/An toàn LS/POS/Hủy HĐ (`4.1–4.4`) |
| [ERD_KhaiNiem_Conceptual.mmd](Diagrams/ERD_KhaiNiem_Conceptual.mmd) | Conceptual ERD *(Slide 12)* | 5 thực thể cụ thể + 5 thực thể trừu tượng + 4 liên kết `n–n` kèm thuộc tính liên kết |
| [ERD_TongHop.mmd](Diagrams/ERD_TongHop.mmd) | Relational Schema ERD *(Slide 16–17)* | Mô hình dữ liệu quan hệ **14 bảng 3NF, 22 khóa ngoại** khớp 100% từng cột/FK với `01_CreateSchema_3NF.sql` |
| [PackageDiagram_3Layer.mmd](Diagrams/PackageDiagram_3Layer.mmd) | Package / Architecture Diagram | Kiến trúc 3 tầng + Modular Monolith và chiều phụ thuộc giữa 5 projects (`Presentation → BLL → Infrastructure → Shared`) |
| [UML_ClassDiagram_Tong.mmd](Diagrams/UML_ClassDiagram_Tong.mmd) | UML Class Diagram | Toàn bộ Entities, Interfaces, Services & 4 mẫu GoF của cả TV1 và TV2 |
| [Seq_PhieuNhap.mmd](Diagrams/Seq_PhieuNhap.mmd) | Sequence Diagram | Luồng Lập & Duyệt phiếu nhập kho, sinh lô tự động trong `IUnitOfWork` (`BR02`) |
| [Seq_XuatHuy.mmd](Diagrams/Seq_XuatHuy.mmd) | Sequence Diagram | Luồng Lập phiếu xuất hủy & Admin phê duyệt kiểm tra `RoleGuard` (`BR04`) |
| [State_PhieuNhap_LoThuoc.mmd](Diagrams/State_PhieuNhap_LoThuoc.mmd) | State Machine Diagram | Vòng đời trạng thái của `PhieuNhap` và `LoThuoc` (từ Nháp → Đang bán → Cận date → Hết hạn / Đã hủy) |
| [Seq_BanThuoc_XuyenPH.mmd](Diagrams/Seq_BanThuoc_XuyenPH.mmd) | Sequence Diagram | Luồng bán thuốc POS qua `PharmacyCheckoutFacade` gọi xuyên sang `IInventoryService` & FEFO (`BR03`, `BR05`) |
| [Seq_HuyHoaDon_Rollback.mmd](Diagrams/Seq_HuyHoaDon_Rollback.mmd) | Sequence Diagram | Luồng hủy hóa đơn trong 24h & hoàn trả tồn kho đúng lô cũ (`BR06`) |
| [State_HoaDon.mmd](Diagrams/State_HoaDon.mmd) | State Machine Diagram | Vòng đời trạng thái của `HoaDonBan` và `DonThuoc` |
