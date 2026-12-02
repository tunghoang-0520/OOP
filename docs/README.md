# Mục lục Tài liệu Dự án (`docs/`)

> **Trung tâm tra cứu tài liệu cho Đồ án Quản lý Nhà thuốc GPP (`PharmacyManagement` — PharmCare Pro)**  
> Toàn bộ tài liệu trong `docs/` được đồng bộ theo [`BFD.pdf`](Diagrams/BFD.pdf), kiến trúc hiện tại (**.NET 8 ASP.NET Core Web API + React 19 TypeScript + SQL Server 3NF**), và kết quả kiểm thử **69/69 PASS**.

---

## Lộ trình Đọc nhanh theo Mục tiêu

| Bạn là ai / Đang cần gì? | Bắt đầu đọc từ đây |
| :--- | :--- |
| **Giảng viên / Hội đồng chấm Rubric MI4090** | 1. [Phiếu tự kê khai & Bảng theo dõi nhóm](03_Reports_And_Defense/Self_Declaration_And_Tracking.md) → 2. [Phân tích đối chiếu BFD.pdf & Phân công TV1/TV2 (18/18 DONE)](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) → 3. [Khảo sát 5 hệ thống & Mở rộng đặc sắc](01_Analysis_And_Allocation/System_Survey_And_Extensions.md) → 4. [Ma trận kiểm thử chung (69/69 PASS)](02_Data_And_Testing/Test_Matrix.md) |
| **Thành viên TV1 & TV2 triển khai tính năng theo `BFD.pdf`** | 1. [README gốc](../README.md) → 2. [Sơ đồ BFD chuẩn (PDF)](Diagrams/BFD.pdf), [Nguồn sơ đồ Draw.io](Diagrams/diagram.drawio) & [Biểu đồ lớp UML](Diagrams/Class_Diagrams.md) → 3. [Phân tích đối chiếu BFD.pdf & Kế hoạch phân công 50/50](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) → 4. [Thiết kế CSDL, Giao diện & Quy ước code](01_Analysis_And_Allocation/Database_UI_Design_And_Conventions.md) |
| **Thành viên chuẩn bị Demo & Bảo vệ 15 phút** | 1. [Hướng dẫn Demo End-to-End & Sổ tay Vấn đáp 6/6 Live Probes](03_Reports_And_Defense/Demo_And_Defense_Guide.md) → 2. [Slide bảo vệ (`slide/main.pdf`)](slide/main.pdf) → 3. [Biên bản Mutation Check](02_Data_And_Testing/Mutation_Check_Log.md) → 4. [Số liệu kỳ vọng BC01–BC05](02_Data_And_Testing/Seed_Data_Expected_Reports.md) |

> *Ghi chú: Các tài liệu đối chiếu Rubric mức A & Phiếu đánh giá cuối kỳ MI4090 (Nhóm 02 người — 20 tiêu chí / 2 Trục) được lưu trữ theo bộ hồ sơ môn học ngoài repository.*

---

## 1. [`01_Analysis_And_Allocation/`](01_Analysis_And_Allocation) — Phân tích Nghiệp vụ & Phân công Nhóm

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`BFD_Analysis_And_Task_Allocation.md`](01_Analysis_And_Allocation/BFD_Analysis_And_Task_Allocation.md) | Chung | Đối chiếu **18/18 chức năng lá DONE** của [`BFD.pdf`](Diagrams/BFD.pdf) với mã nguồn (`18` bảng nền tảng 3NF + `3` bảng mở rộng từ migration `03–10`, `22` màn hình React Clinical Clarity + `17` Controllers, `15` quy tắc `BR01–BR15`) và phân công dọc **50/50** cho TV1 & TV2 |
| [`System_Survey_And_Extensions.md`](01_Analysis_And_Allocation/System_Survey_And_Extensions.md) | Chung | Khảo sát `4W+1H`, 4 Output, đối sánh **5 hệ thống nhà thuốc (`P1–P5`)**, tỷ trọng **Admin 60% / User 40%** và 3 tính năng đột phá (`BR07+`, `BR11`, `BR12`, `DaysOfSupply`) |
| [`Business_Analysis_And_Forms.md`](01_Analysis_And_Allocation/Business_Analysis_And_Forms.md) | TV1 + TV2 | Mô phỏng & ánh xạ **4 biểu mẫu gốc (`BM01–BM04`)** cùng `BM05–BM06`, đặc tả `UC01–UC14`, luồng liên phân hệ `UC07–UC08`, ma trận truy vết `A ↔ B` và 4 câu hỏi `Δ` |
| [`Database_UI_Design_And_Conventions.md`](01_Analysis_And_Allocation/Database_UI_Design_And_Conventions.md) | Chung | Thiết kế CSDL 3NF (`18` bảng nền tảng + migration `03–10` thành `21` bảng, 4 điểm đánh đổi 3NF), điều hướng & ánh xạ màn hình React, chuẩn Naming Convention & tiến độ `T1–T5` |

---

## 2. [`02_Data_And_Testing/`](02_Data_And_Testing) — Dữ liệu Mẫu & Kiểm thử Tự động

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`Seed_Data_Expected_Reports.md`](02_Data_And_Testing/Seed_Data_Expected_Reports.md) | Chung | Thuyết minh **190 dòng dữ liệu mẫu / 18 bảng** từ [`02_SeedData_120Plus.sql`](../Database/02_SeedData_120Plus.sql) kèm đáp án tính tay cho **5 báo cáo (`BC01–BC05`, đồng bộ trừ đổi trả)** |
| [`Test_Matrix.md`](02_Data_And_Testing/Test_Matrix.md) | Chung | Ma trận **69 ca kiểm thử tự động** (`49` Unit `UT01–UT36` + `15` Integration `IT01–IT15` + `5` WebApi Integration Tests `WT01–WT05` — **100% PASS**) |
| [`Mutation_Check_Log.md`](02_Data_And_Testing/Mutation_Check_Log.md) | Chung | Biên bản kiểm chứng chất lượng bộ test bằng **3 ca tiêm lỗi có chủ đích** (FEFO, Rollback nhập kho, `RoleGuard` xuất hủy) |

---

## 3. [`03_Reports_And_Defense/`](03_Reports_And_Defense) — Hồ sơ Tự kê khai & Bảo vệ

| Tài liệu | Phạm vi | Nội dung chính |
| :--- | :---: | :--- |
| [`Self_Declaration_And_Tracking.md`](03_Reports_And_Defense/Self_Declaration_And_Tracking.md) | Chung | Phiếu tự kê khai tiến độ theo 20 tiêu chí Rubric mức A, 5 Khóa chặn và tỷ lệ đóng góp Git thực tế giữa TV1 (Lâm Quý Đô) & TV2 (Hoàng Vũ Tùng) |
| [`Demo_And_Defense_Guide.md`](03_Reports_And_Defense/Demo_And_Defense_Guide.md) | TV1 + TV2 | Kịch bản Live Demo 4 phút (2 phút TV1 + 2 phút TV2) trên Web React + API và cẩm nang **6/6 Live Probes** (kể cả Live OCP `CsvReportExporter` & `HolidayDiscountStrategy` và hỏi chéo) |

---

## 4. [`Diagrams/`](Diagrams) & [`slide/`](slide) — Sơ đồ Thiết kế & Slide Bảo vệ

| Tệp | Loại tệp | Mô tả |
| :--- | :---: | :--- |
| [`BFD.pdf`](Diagrams/BFD.pdf) | PDF | Sơ đồ Phân cấp Chức năng chuẩn (**5 nhánh cấp 1 – 18 chức năng lá cấp 2**) |
| [`diagram.drawio`](Diagrams/diagram.drawio) | Draw.io | Tệp nguồn sơ đồ thiết kế hệ thống (BFD và các sơ đồ kiến trúc/UML bổ sung) |
| [`Class_Diagrams.md`](Diagrams/Class_Diagrams.md) | Markdown (Mermaid) | Biểu đồ lớp OOP Domain (`21` lớp, `2` cây LSP) & 4 mẫu GoF + Cross-Module Services |
| [`slide/main.pdf`](slide/main.pdf) | PDF (LaTeX) | Slide trình bày bảo vệ đồ án MI4090 (nguồn tại [`slide/main.tex`](slide/main.tex)) |
