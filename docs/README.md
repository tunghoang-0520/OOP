# Mục lục Tài liệu Dự án (`docs/`)

> **Trung tâm tra cứu tài liệu cho Đồ án Quản lý Nhà thuốc GPP (`PharmacyManagement`)**  
> Toàn bộ tài liệu trong `docs/` đã được tinh gọn còn **14 tệp cốt lõi** (loại bỏ trùng lặp và tài liệu lỗi thời), đồng bộ theo [`BFD.pdf`](Diagrams/BFD.pdf) và hiện trạng mã nguồn trên nhánh `main`.

---

## Lộ trình Đọc nhanh theo Mục tiêu

| Bạn là ai / Đang cần gì? | Bắt đầu đọc từ đây |
| :--- | :--- |
| **Giảng viên / Hội đồng chấm Rubric** | 1. [Phiếu tự kê khai & Bảng theo dõi nhóm](03_Reports_And_Defense/Self_Declaration_And_Tracking.md) → 2. [Phân tích đối chiếu BFD.pdf & Phân công TV1/TV2 (18/18 DONE)](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) → 3. [Khảo sát 5 hệ thống & Mở rộng đặc sắc](01_Analysis_And_Allocation/System_Survey_And_Extensions.md) → 4. [Ma trận kiểm thử chung (73/73 PASS)](02_Data_And_Testing/Test_Matrix.md) |
| **Thành viên TV1 & TV2 triển khai tính năng theo `BFD.pdf`** | 1. [README gốc](../README.md) → 2. [Sơ đồ BFD chuẩn (PDF)](Diagrams/BFD.pdf) & [Nguồn sơ đồ Draw.io](Diagrams/diagram.drawio) → 3. [Phân tích đối chiếu BFD.pdf & Kế hoạch phân công 50/50](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) → 4. [Thiết kế CSDL, Giao diện & Quy ước code](01_Analysis_And_Allocation/Database_UI_Design_And_Conventions.md) |
| **Thành viên chuẩn bị Demo & Bảo vệ 15 phút** | 1. [Hướng dẫn Demo End-to-End & Sổ tay Vấn đáp 6/6 Live Probes](03_Reports_And_Defense/Demo_And_Defense_Guide.md) → 2. [Biên bản Mutation Check](02_Data_And_Testing/Mutation_Check_Log.md) → 3. [Số liệu kỳ vọng BC01–BC05](02_Data_And_Testing/Seed_Data_Expected_Reports.md) |

---

## 1. Tài liệu Chuẩn Chấm điểm Gốc (`docs/`)

| Tài liệu | Mô tả |
| :--- | :--- |
| [`Grading_Guide.pdf`](Grading_Guide.pdf) | Hướng dẫn chấm điểm, Rubric A–F, Cổng kiểm định, 5 Khóa chặn & Ngân hàng Live Probes MI4090 |
| [`Evaluation_Form.pdf`](Evaluation_Form.pdf) | Phiếu đánh giá bài tập lớn cuối kỳ MI4090 (Nhóm 02 người — 20 tiêu chí / 2 Trục) |

---

## 2. [`01_Analysis_And_Allocation/`](01_Analysis_And_Allocation) — Phân tích Nghiệp vụ & Phân công Nhóm

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`BFD_Analysis_And_Task_Allocation.md`](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) | Chung | Đối chiếu **18/18 chức năng lá DONE** của [`BFD.pdf`](Diagrams/BFD.pdf) với mã nguồn (`18` bảng 3NF, `17` màn hình React + `15` WebApi Controllers, `15` quy tắc `BR01–BR15`) và phân công dọc **50/50** cho TV1 & TV2 |
| [`System_Survey_And_Extensions.md`](01_Analysis_And_Allocation/System_Survey_And_Extensions.md) | Chung | Khảo sát `4W+1H`, 4 Output, đối sánh **5 hệ thống nhà thuốc (`P1–P5`)**, tỷ trọng **Admin 60% / User 40%** và 3 tính năng đột phá (`BR07+`, `BR11`, `BR12`, `DaysOfSupply`) |
| [`Business_Analysis_And_Forms.md`](01_Analysis_And_Allocation/Business_Analysis_And_Forms.md) | TV1 + TV2 | Mô phỏng & ánh xạ **4 biểu mẫu gốc (`BM01–BM04`)**, đặc tả `UC01–UC15`, luồng liên phân hệ `UC07–UC08`, ma trận truy vết `A ↔ B` và 4 câu hỏi `Δ` |
| [`Database_UI_Design_And_Conventions.md`](01_Analysis_And_Allocation/Database_UI_Design_And_Conventions.md) | Chung | Thiết kế CSDL 3NF (`18` bảng, 4 điểm đánh đổi 3NF), điều hướng & ánh xạ `17` màn hình (`5` M-D), chuẩn Naming Convention & tiến độ `T1–T5` |

---

## 3. [`02_Data_And_Testing/`](02_Data_And_Testing) — Dữ liệu Mẫu & Kiểm thử Tự động

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`Seed_Data_Expected_Reports.md`](02_Data_And_Testing/Seed_Data_Expected_Reports.md) | Chung | Thuyết minh **190 dòng dữ liệu mẫu / 18 bảng** từ [`02_SeedData_120Plus.sql`](../Database/02_SeedData_120Plus.sql) kèm đáp án tính tay cho **5 báo cáo (`BC01–BC05`, đồng bộ trừ đổi trả)** |
| [`Test_Matrix.md`](02_Data_And_Testing/Test_Matrix.md) | Chung | Ma trận **73 ca kiểm thử tự động** (`UT01–UT36` = 49 Unit + `IT01–IT15` = 15 Integration + `WT01–WT09` = 9 WebApi E2E — **100% PASS**) |
| [`Mutation_Check_Log.md`](02_Data_And_Testing/Mutation_Check_Log.md) | Chung | Biên bản kiểm chứng chất lượng bộ test bằng **7 ca tiêm lỗi có chủ đích** (`3/3` TV1 + `4/4` TV2: FEFO, Rollback, `RoleGuard`, `BR06` hạn 5 ngày, `BR15` hoàn ngược kho) |

---

## 4. [`03_Reports_And_Defense/`](03_Reports_And_Defense) — Hồ sơ Tự kê khai & Bảo vệ

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`Self_Declaration_And_Tracking.md`](03_Reports_And_Defense/Self_Declaration_And_Tracking.md) | Chung | Phiếu tự kê khai tiến độ theo 20 tiêu chí Rubric mức A, 5 Khóa chặn và tỷ lệ đóng góp Git thực tế giữa TV1 & TV2 |
| [`Demo_And_Defense_Guide.md`](03_Reports_And_Defense/Demo_And_Defense_Guide.md) | TV1 + TV2 | Kịch bản Live Demo 4 phút (2 phút TV1 + 2 phút TV2) và cẩm nang **6/6 Live Probes** (kể cả Live OCP `CsvReportExporter` & `HolidayDiscountStrategy` và hỏi chéo) |

---

## 5. [`Diagrams/`](Diagrams) — Sơ đồ Thiết kế

| Tệp | Loại tệp | Mô tả |
| :--- | :---: | :--- |
| [`BFD.pdf`](Diagrams/BFD.pdf) | PDF | Sơ đồ Phân cấp Chức năng chuẩn (**5 nhánh cấp 1 – 18 chức năng lá cấp 2**) |
| [`diagram.drawio`](Diagrams/diagram.drawio) | Draw.io | Tệp nguồn sơ đồ thiết kế hệ thống (BFD và các sơ đồ kiến trúc/UML bổ sung) |
