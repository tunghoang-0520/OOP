# Mục lục Tài liệu Dự án (`docs/`)

> **Trung tâm tra cứu tài liệu cho Đồ án Quản lý Nhà thuốc GPP (`PharmacyManagement`)**  
> Toàn bộ tài liệu trong `docs/` đã được tinh gọn còn **14 tệp cốt lõi** (loại bỏ trùng lặp và tài liệu lỗi thời), đồng bộ theo [`BFD.pdf`](Diagrams/BFD.pdf) và hiện trạng mã nguồn trên nhánh `main`.

---

## Lộ trình Đọc nhanh theo Mục tiêu

| Bạn là ai / Đang cần gì? | Bắt đầu đọc từ đây |
| :--- | :--- |
| **Giảng viên / Hội đồng chấm Rubric** | 1. [Phiếu tự kê khai & Bảng theo dõi nhóm](03_BaoCao_Va_BaoVe/Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md) → 2. [Phân tích đối chiếu BFD.pdf & Phân công TV1/TV2](01_PhanTich_Va_PhanCong/PhanTich_BFD_Va_PhanCong_TV1_TV2.md) → 3. [Khảo sát 5 hệ thống & Mở rộng đặc sắc](01_PhanTich_Va_PhanCong/KhaoSat_5HeThong_Va_MoRong_DacSac.md) → 4. [Ma trận kiểm thử chung (53/53 PASS)](02_DuLieu_Va_KiemThu/TestMatrix_Chung.md) |
| **Thành viên TV1 & TV2 triển khai tính năng theo `BFD.pdf`** | 1. [README gốc](../README.md) → 2. [Sơ đồ BFD chuẩn (PDF)](Diagrams/BFD.pdf) & [Nguồn sơ đồ Draw.io](Diagrams/diagram.drawio) → 3. [Phân tích đối chiếu BFD.pdf & Kế hoạch phân công 50/50](01_PhanTich_Va_PhanCong/PhanTich_BFD_Va_PhanCong_TV1_TV2.md) → 4. [Thiết kế CSDL, Giao diện & Quy ước code](01_PhanTich_Va_PhanCong/ThietKe_CSDL_GiaoDien_Va_QuyUoc.md) |
| **Thành viên chuẩn bị Demo & Bảo vệ 15 phút** | 1. [Hướng dẫn Demo End-to-End & Sổ tay Vấn đáp 6/6 Live Probes](03_BaoCao_Va_BaoVe/HuongDan_Demo_Va_VanDap_Nhom.md) → 2. [Biên bản Mutation Check](02_DuLieu_Va_KiemThu/MutationCheck_Log.md) → 3. [Số liệu kỳ vọng BC01–BC05](02_DuLieu_Va_KiemThu/SeedData_ExpectedReports.md) |

---

## 1. Tài liệu Chuẩn Chấm điểm Gốc (`docs/`)

| Tài liệu | Mô tả |
| :--- | :--- |
| [`huongdanchamdiem.pdf`](huongdanchamdiem.pdf) | Hướng dẫn chấm điểm, Rubric A–F, Cổng kiểm định, 5 Khóa chặn & Ngân hàng Live Probes MI4090 |
| [`phieudanhgia.pdf`](phieudanhgia.pdf) | Phiếu đánh giá bài tập lớn cuối kỳ MI4090 (Nhóm 02 người — 20 tiêu chí / 2 Trục) |

---

## 2. [`01_PhanTich_Va_PhanCong/`](01_PhanTich_Va_PhanCong) — Phân tích Nghiệp vụ & Phân công Nhóm

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`PhanTich_BFD_Va_PhanCong_TV1_TV2.md`](01_PhanTich_Va_PhanCong/PhanTich_BFD_Va_PhanCong_TV1_TV2.md) | Chung | Đối chiếu **18 chức năng lá** của [`BFD.pdf`](Diagrams/BFD.pdf) với mã nguồn (TV1 đã hoàn thành đủ **4/4** hạng mục → `15` chức năng hoàn thiện, còn `3` chức năng TV2 đang thực hiện), thiết kế 15/18 bảng 3NF (`BR13–BR15`) và kế hoạch phân công dọc **50/50** cho TV1 & TV2 |
| [`KhaoSat_5HeThong_Va_MoRong_DacSac.md`](01_PhanTich_Va_PhanCong/KhaoSat_5HeThong_Va_MoRong_DacSac.md) | Chung | Khảo sát `4W+1H`, 4 Output, đối sánh **5 hệ thống nhà thuốc (`P1–P5`)**, tỷ trọng **Admin 60% / User 40%** và 3 tính năng đột phá (`BR07+`, `BR11`, `BR12`, `DaysOfSupply`) |
| [`PhanTich_NghiepVu_Va_BieuMau.md`](01_PhanTich_Va_PhanCong/PhanTich_NghiepVu_Va_BieuMau.md) | TV1 + TV2 | Mô phỏng & ánh xạ **4 biểu mẫu gốc (`BM01–BM04`)**, đặc tả `UC01–UC14`, luồng liên phân hệ `UC07–UC08`, ma trận truy vết `A ↔ B` và 4 câu hỏi `Δ` |
| [`ThietKe_CSDL_GiaoDien_Va_QuyUoc.md`](01_PhanTich_Va_PhanCong/ThietKe_CSDL_GiaoDien_Va_QuyUoc.md) | Chung | Thiết kế CSDL 3NF (`15 → 18` bảng, 4 điểm đánh đổi 3NF), điều hướng & ánh xạ `15 → 17` Forms, chuẩn Naming Convention & tiến độ `T1–T5` |

---

## 3. [`02_DuLieu_Va_KiemThu/`](02_DuLieu_Va_KiemThu) — Dữ liệu Mẫu & Kiểm thử Tự động

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`SeedData_ExpectedReports.md`](02_DuLieu_Va_KiemThu/SeedData_ExpectedReports.md) | Chung | Thuyết minh **182 dòng dữ liệu mẫu** từ [`02_SeedData_120Plus.sql`](../Database/02_SeedData_120Plus.sql) kèm đáp án tính tay cho **5 báo cáo (`BC01–BC05`)** |
| [`TestMatrix_Chung.md`](02_DuLieu_Va_KiemThu/TestMatrix_Chung.md) | Chung | Ma trận **53 ca kiểm thử tự động** hiện có (`UT01–UT28` = 41 Unit + `IT01–IT12` = 12 Integration — **100% PASS**) + lộ trình còn lại của TV2 (`UT29–UT32`, `IT13–IT14`) |
| [`MutationCheck_Log.md`](02_DuLieu_Va_KiemThu/MutationCheck_Log.md) | Chung | Biên bản kiểm chứng chất lượng bộ test bằng **3 ca tiêm lỗi có chủ đích** (FEFO, Rollback nhập kho, `RoleGuard` xuất hủy) |

---

## 4. [`03_BaoCao_Va_BaoVe/`](03_BaoCao_Va_BaoVe) — Hồ sơ Tự kê khai & Bảo vệ

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md`](03_BaoCao_Va_BaoVe/Phieu_TuKeKhai_Va_BangTheoDoi_Nhom.md) | Chung | Phiếu tự kê khai tiến độ theo 20 tiêu chí Rubric mức A, 5 Khóa chặn và tỷ lệ đóng góp Git thực tế giữa TV1 & TV2 |
| [`HuongDan_Demo_Va_VanDap_Nhom.md`](03_BaoCao_Va_BaoVe/HuongDan_Demo_Va_VanDap_Nhom.md) | TV1 + TV2 | Kịch bản Live Demo 4 phút (2 phút TV1 + 2 phút TV2) và cẩm nang **6/6 Live Probes** (kể cả Live OCP `CsvReportExporter` & `HolidayDiscountStrategy` và hỏi chéo) |

---

## 5. [`Diagrams/`](Diagrams) — Sơ đồ Thiết kế

| Tệp | Loại tệp | Mô tả |
| :--- | :---: | :--- |
| [`BFD.pdf`](Diagrams/BFD.pdf) | PDF | Sơ đồ Phân cấp Chức năng chuẩn (**5 nhánh cấp 1 – 18 chức năng lá cấp 2**) |
| [`diagram.drawio`](Diagrams/diagram.drawio) | Draw.io | Tệp nguồn sơ đồ thiết kế hệ thống (BFD và các sơ đồ kiến trúc/UML bổ sung) |
