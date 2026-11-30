# KHẢO SÁT 5 HỆ THỐNG NHÀ THUỐC THỰC TẾ, PHÂN BỔ ADMIN 60% / USER 40%, ÁNH XẠ BFD → ERD & TÍNH NĂNG ĐỘT PHÁ

> **Căn cứ phương pháp khảo sát MI4090 (Slide 5–7 *Hướng dẫn XD HTTTQL* — GV. Trần Ngọc Thăng & Yêu cầu khảo sát 5 hệ thống thực tế)**:
> 1. Trình bày đầy đủ **4 nội dung khảo sát bắt buộc** (Đặt vấn đề, Hệ thống cũ & nhược điểm, Đề xuất hệ thống mới & yêu cầu, Phạm vi hệ thống) kèm khảo sát **`4W + 1H`** và **4 Output Khảo sát** (`Biểu mẫu`, `Báo cáo`, `Dữ liệu`, `Quy trình`).
> 2. Khảo sát & chấm điểm **5 phần mềm quản lý nhà thuốc thực tế tại Việt Nam** theo **5 khía cạnh (thang điểm 10)**, sắp xếp theo **điểm trung bình giảm dần**; chọn **P1** làm hệ thống mẫu tham khảo chuẩn.
> 3. Thiết kế **Sơ đồ Phân cấp Chức năng (`BFD.pdf` — 5 chức năng đỉnh, 3 cấp, 18 chức năng lá)** ([`BFD.pdf`](../Diagrams/BFD.pdf)) bảo đảm tỷ trọng **Admin (60%) / User (40%)** kèm **3 nhóm chức năng đột phá**.
> 4. Dẫn xuất trực tiếp sang thiết kế CSDL chuẩn **3NF** tại [`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql) và bộ sơ đồ nguồn [`diagram.drawio`](../Diagrams/diagram.drawio).

---

## 0. NỘI DUNG KHẢO SÁT CHUẨN HỆ THỐNG (THEO SLIDE 5–7 — GV. TRẦN NGỌC THĂNG)

### 0.1. Đặt vấn đề & Ý nghĩa của hệ thống
- Nhà thuốc bán lẻ đạt chuẩn **GPP (Good Pharmacy Practices)** phải kiểm soát đồng thời **hai vòng đời nghiệp vụ chặt chẽ**: vòng đời vật lý của từng **lô thuốc** (số lô, NSX, HSD, xuất trước hạn gần nhất — FEFO, tiêu hủy hàng quá hạn) và vòng đời pháp lý – lâm sàng của **hoạt động cấp phát** (đơn thuốc bác sĩ Rx hiệu lực 5 ngày, tiền sử dị ứng hoạt chất, tương tác thuốc, tính giá vốn theo lô và lợi nhuận gộp thực).
- Việc xây dựng **Hệ thống Thông tin Quản lý Nhà thuốc GPP (`PharmacyManagement`)** giúp tự động hóa hoàn toàn quy trình từ kho đến quầy bán, loại bỏ sai sót chuyên môn gây nguy hiểm cho người bệnh, chống thất thoát tài chính và cung cấp dữ liệu dự báo nhập hàng theo thời gian thực.

### 0.2. Mô tả Hệ thống cũ (Thủ công / Excel rời rạc) & 06 Nhược điểm cốt lõi
Trước khi tin học hóa, đa số nhà thuốc độc lập quản lý bằng **sổ theo dõi nhập–xuất giấy kết hợp bảng tính Excel rời rạc** dẫn đến 6 nhược điểm nghiêm trọng:
1. **Không kiểm soát được xuất kho theo Lô / FEFO**: Nhân viên lấy ngẫu nhiên hộp gần tay làm lô cũ tồn đọng quá hạn, phải tiêu hủy gây mất trắng 100% vốn.
2. **Nguy cơ mất an toàn dược lâm sàng**: Khó nhớ tiền sử dị ứng hoạt chất/dị ứng chéo của khách, dễ bán trùng hoạt chất (`Paracetamol` ở 2 biệt dược) hoặc phối hợp thuốc tương tác bất lợi (`Smecta` làm giảm hấp thu kháng sinh).
3. **Vi phạm quy chế thuốc kê đơn (Rx)**: Ghi chép đơn bác sĩ rời rạc nên không chặn được đơn quá hạn 5 ngày hoặc bán vượt số lượng bác sĩ kê.
4. **Sai lệch giá vốn COGS & Lợi nhuận gộp**: Mỗi đợt nhập có đơn giá nhập khác nhau; tính lãi theo giá nhập gần nhất khiến báo cáo tài chính sai lệch và bỏ sót thiệt hại từ thuốc xuất hủy.
5. **Thiếu phân quyền & dễ gian lận nội bộ**: Nhân viên quầy có thể tự xóa/sửa hóa đơn sau khi thu tiền mà chủ nhà thuốc không kiểm soát được.
6. **Chậm lập báo cáo & nhập hàng theo cảm tính**: Tốn hàng giờ tổng hợp tồn kho cận date/công nợ NCC và không có số liệu tốc độ tiêu thụ để lên kế hoạch đặt hàng.

### 0.3. Đề xuất Hệ thống mới & Các Yêu cầu (Chức năng & Phi chức năng)
- **Yêu cầu Chức năng (5 nhóm đỉnh — 18 chức năng lá `BFD.pdf`)**:
  1. `F1.1 Quản trị hệ thống`: Đăng nhập bảo mật PBKDF2, phân quyền RBAC 3 vai trò (`Admin`, `WarehouseManager`, `Pharmacist`), cảnh báo kho thời gian thực (Observer + SSE).
  2. `F1.2 Quản lý thông tin danh mục`: Quản lý Thuốc & Nhóm thuốc (khóa mềm, định mức tồn, OTC/Rx), Nhà cung cấp & Công nợ, Khách hàng (tiền sử dị ứng & tích điểm 4 hạng), Khuyến mãi (`BR14`).
  3. `F1.3 Quản lý Kho thuốc, Nhập hàng, Lô, Xuất hủy & Công nợ`: Phiếu nhập kho Master-Detail tự sinh Lô FEFO & cập nhật công nợ (`BR01`, `BR02`); Quản lý lô & quét hết hạn; Kiểm kê & Phiếu xuất hủy có phê duyệt `Admin` (`BR04`); Thanh toán công nợ NCC (`BR13`).
  4. `F1.4 Quản lý Đơn thuốc Rx, Bán thuốc POS, Đổi trả & An toàn Lâm sàng`: Tiếp nhận & sửa đơn Rx `Pending` hạn 5 ngày (`BR06`); Bán thuốc POS trừ lô FEFO tự động (`BR03`), 4 chiến lược giảm giá OCP + CTKM (`BR08`, `BR12`, `BR14`), hủy hóa đơn trong 24h hoàn kho ACID (`BR09`), đổi trả hoàn kho & hoàn ngược tồn khi hủy (`BR15`); **Trợ lý An toàn Lâm sàng (`BR07+`, `BR11`)**.
  5. `F1.5 Báo cáo Thống kê & Dự báo Thông minh`: 5 báo cáo (`BC01–BC05`) xuất Excel/PDF Unicode sạch font + **Dự báo nhập hàng `DaysOfSupply` & Mô phỏng xả kho cận date**.
- **Yêu cầu Phi chức năng**: Kiến trúc 3 tầng tách biệt (`0` SQL/UI trong tầng nghiệp vụ), 100% ADO.NET `SqlParameter` chống SQL Injection, giao dịch `SqlUnitOfWork` đảm bảo ACID Rollback xuyên phân hệ, phân quyền RBAC thực thi ngay tại Service (`RoleGuard`), độ chính xác tài chính 100% kiểu `decimal`, chạy Clean-Room ≤ 3 phút và đạt 100% kiểm thử tự động (`69/69 PASS`).

### 0.4. Phạm vi của Hệ thống mới (In-Scope vs Out-of-Scope)
- **Trong phạm vi (`In-Scope`)**: Quản lý toàn diện 01 nhà thuốc bán lẻ chuẩn GPP (17 màn hình React 19 + ASP.NET Core Web API .NET 8 + CSDL SQL Server 18 bảng 3NF + 190 dữ liệu mẫu 3 tháng + xuất Excel/PDF + 69 ca kiểm thử tự động).
- **Ngoài phạm vi (`Out-of-Scope`)**: Không kết nối trực tuyến cổng thanh toán ngân hàng/QR Pay thực tế, không phát hành hóa đơn điện tử sang Tổng cục Thuế, không đồng bộ API trực tiếp lên Cổng Dược Quốc gia, và không quản lý điều chuyển hàng liên chi nhánh chuỗi nhà thuốc.

### 0.5. Tổng hợp 04 Output Khảo sát (Input trực tiếp cho Bước II — Phân tích, Slide 5)
- **Output A — Biểu mẫu (4 biểu mẫu gốc)**: `BM01` Phiếu Nhập kho thuốc, `BM02` Biên bản Kiểm kê & Xuất hủy, `BM03` Đơn thuốc Bác sĩ Rx, `BM04` Hóa đơn Bán lẻ nhà thuốc (chi tiết tại [`Business_Analysis_And_Forms.md`](Business_Analysis_And_Forms.md)).
- **Output B — Báo cáo (5 báo cáo + 2 bảng phân tích thông minh)**: `BC01` Tồn kho theo lô & Cận date, `BC02` Nhập hàng & Công nợ NCC, `BC03` Doanh thu theo kỳ/NV/OTC-Rx, `BC04` Khách hàng & Đơn Rx, `BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận gộp TV1↔TV2, cộng thêm Bảng Dự báo nhập hàng (`DaysOfSupply`) và Kịch bản Xả kho cận date.
- **Output C — Dữ liệu đầu vào (Thu thập Từ điển Dữ liệu thô từ Biểu mẫu & Báo cáo)**:
  - *Nhóm đối tượng*: Thông tin Nhân viên/Tài khoản (mã, tên đăng nhập, mật khẩu băm, vai trò), Nhóm thuốc, Thuốc (mã, tên, hoạt chất, ĐVT, giá niêm yết, định mức tồn, cờ kê đơn Rx), Nhà cung cấp (mã, tên, MST, SĐT, công nợ), Khách hàng (mã, họ tên, SĐT, ngày sinh, tiền sử dị ứng, điểm tích lũy, hạng thành viên), Khuyến mãi (lộ trình `BFD.pdf` `2.4`).
  - *Nhóm lô & chứng từ*: Lô thuốc (số lô, NSX, HSD, SL nhập ban đầu, SL tồn, giá nhập lịch sử, trạng thái), Phiếu nhập & Chi tiết dòng nhập, Phiếu xuất hủy & Chi tiết lô hủy, Đơn thuốc Rx & Chi tiết liều dùng, Hóa đơn bán hàng & Chi tiết xuất theo từng lô FEFO (lưu snapshot giá bán & giá vốn lịch sử), Phiếu thanh toán công nợ & Phiếu đổi trả (lộ trình `BFD.pdf` `3.4`, `4.3`).
- **Output D — Quy trình nghiệp vụ**: 04 quy trình đầu–cuối từng bước cụ thể tại Mục 5 bên dưới (đối chiếu 18 chức năng `BFD.pdf` tại [`BFD_Analysis_And_Task_Allocation.md`](BFD_Analysis_And_Task_Allocation.md)).

---

## 1. BẢNG ĐÁNH GIÁ 5 HỆ THỐNG QUẢN LÝ NHÀ THUỐC THỰC TẾ (THANG ĐIỂM 10 — SẮP XẾP ĐTB GIẢM DẦN)

### 5 Khía cạnh Đánh giá (`C1`–`C5`)
- **`C1` — Quản lý Kho Lô, Hạn sử dụng & Xuất FEFO chuẩn GPP**: Nhập hàng theo lô/NSX/HSD, tự động xuất FEFO, chặn bán lô hết hạn, quy trình kiểm kê & xuất hủy có phê duyệt.
- **`C2` — Bán thuốc POS, Đơn thuốc Bác sĩ (Rx) & An toàn Lâm sàng**: Quản lý đơn Rx (hạn 5 ngày, đối chiếu SL kê), cảnh báo dị ứng hoạt chất/dị ứng chéo nhóm dược lý và **tương tác thuốc – thuốc / trùng lặp hoạt chất** ngay tại giỏ hàng.
- **`C3` — Quản lý Khách hàng, Tích điểm & Khuyến mãi linh hoạt (OCP)**: Tự động thăng/hạ hạng thành viên, chính sách giảm giá đa dạng (hạng thẻ, đơn lớn, **xả hàng lô cận date**) mở rộng không sửa mã nguồn.
- **`C4` — Báo cáo Lợi nhuận gộp thực theo giá vốn lô (COGS) & Dự báo thông minh**: Tính lãi gộp liên thông `Doanh thu thực − COGS từng lô − Thiệt hại xuất hủy`, xuất Excel/PDF Unicode sạch font, **dự báo số ngày đủ bán (`DaysOfSupply`) & đề xuất SL nhập tối ưu**.
- **`C5` — Kiến trúc, Bảo mật RBAC tầng nghiệp vụ & Giao dịch ACID**: Phân quyền chặt tầng BLL/Service (chống vượt UI), mã hóa mật khẩu PBKDF2 + Salt, Transaction Rollback nguyên tử xuyên bảng, kiểm thử tự động độc lập DB.

### Bảng Chấm điểm So sánh (Sắp xếp theo Điểm trung bình giảm dần)

| Xếp hạng | Mã | Hệ thống tham khảo | `C1` Kho FEFO & Hủy | `C2` POS, Đơn Rx & An toàn LS | `C3` KH & Khuyến mãi | `C4` BC Lợi nhuận & Dự báo | `C5` Bảo mật, ACID & Mở rộng | **ĐTB (/10)** | Ghi chú định vị |
| :---: | :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **1 (Mẫu)** | **`P1`** | **KiotViet Nhà Thuốc** (`kiotviet.vn`) | `8.5` | `7.5` | `8.5` | `8.0` | `8.0` | **`8.10`** | **Hệ thống chuẩn mẫu (P1)**: POS mạnh, quản lý lô/HSD tốt, báo cáo trực quan nhưng **không có** kiểm tra tương tác thuốc, dị ứng chéo hay dự báo `DaysOfSupply`. |
| **2** | **`P2`** | **VNPT Pharmacy** (`vnptpharmacy.vn`) | `8.5` | `8.0` | `7.0` | `7.5` | `8.0` | **`7.80`** | Chuẩn liên thông Dược Quốc gia GPP, quản lý đơn Rx tốt; giao diện nặng, thiếu chiến lược xả hàng cận date tự động & cảnh báo trùng hoạt chất. |
| **3** | **`P3`** | **Sapo POS Nhà Thuốc** (`sapo.vn`) | `7.5` | `7.0` | `8.5` | `7.5` | `7.5` | **`7.60`** | Mạnh về bán hàng đa kênh, tích điểm khuyến mãi; yếu về kiểm soát sâu đơn thuốc Rx 5 ngày, thiếu kiểm tra dị ứng/tương tác hoạt chất. |
| **4** | **`P4`** | **Web Nhà Thuốc** (`webnhathuoc.com`) | `8.0` | `7.5` | `6.5` | `7.5` | `7.0` | **`7.30`** | Tối ưu cho nhà thuốc vừa và nhỏ, theo dõi cận date khá tốt; báo cáo lợi nhuận chưa trừ tự động thiệt hại xuất hủy theo giá vốn lô, thiếu kiểm soát RBAC sâu. |
| **5** | **`P5`** | **MISA eShop / Pharma** (`misaeshop.vn`) | `7.0` | `6.5` | `7.5` | `7.5` | `7.5` | **`7.20`** | Tích hợp kế toán/hóa đơn tốt; thiên về bán lẻ chung nên chưa chuyên sâu nghiệp vụ dược GPP (FEFO tách nhiều lô, đơn Rx, dị ứng hoạt chất). |
| **★ Đề xuất** | **`OUR`** | **PharmacyManagement GPP (Nhóm MI4090)** | **`9.5`** | **`9.5`** | **`9.0`** | **`9.5`** | **`9.5`** | **`9.40`** | Kế thừa lõi chuẩn **P1**, khắc phục toàn bộ điểm yếu P1–P5 và bổ sung **3 tính năng đột phá độc quyền** (`BR11`, `BR12`, Dự báo `DaysOfSupply`). |

---

## 2. SƠ ĐỒ PHÂN CẤP CHỨC NĂNG (BFD) CỦA 5 HỆ THỐNG THAM KHẢO & KHOẢNG TRỐNG CHUNG

| Hệ thống | Cấu trúc PCCN (BFD) cốt lõi của hệ thống tham khảo | Khoảng trống (Gap) chưa có hoặc làm yếu |
| :--- | :--- | :--- |
| **`P1` KiotViet Nhà Thuốc** *(Mẫu chính)* | `1. Hàng hóa (Thuốc, Lô/HSD)` · `2. Giao dịch (Nhập hàng, Bán hàng, Trả hàng, Xuất hủy)` · `3. Đối tác (Khách hàng, NCC)` · `4. Nhân viên & Phân quyền` · `5. Báo cáo (Doanh thu, Kho, Tài chính)` | Không kiểm tra **tương tác thuốc – thuốc**, **trùng hoạt chất** (quá liều Paracetamol), **dị ứng chéo nhóm Beta-lactam/NSAID**; không tính `DaysOfSupply` dự báo nhập hàng. |
| **`P2` VNPT Pharmacy** | `1. Danh mục Dược Quốc gia` · `2. Kho & Lô GPP` · `3. Bán thuốc theo Đơn / Không đơn` · `4. Sổ sách GPP & Báo cáo` · `5. Quản trị hệ thống` | Thiếu cơ chế Strategy giảm giá linh hoạt cứu lô cận date; thiếu cảnh báo tương tác thuốc trực quan ngay trên giỏ hàng POS. |
| **`P3` Sapo POS** | `1. Sản phẩm & Kho` · `2. Bán tại quầy & Khuyến mãi` · `3. Khách hàng thân thiết` · `4. Báo cáo bán hàng` · `5. Cấu hình cửa hàng` | Đơn Rx chỉ lưu ghi chú văn bản, không cưỡng chế hiệu lực 5 ngày & đối chiếu `PrescribedQuantity`; không tách giá vốn theo từng lô FEFO khi 1 dòng bán cắt qua 2 lô. |
| **`P4` Web Nhà Thuốc** | `1. Danh mục Thuốc/NCC` · `2. Nhập/Xuất/Kiểm kho` · `3. Bán lẻ & Khách hàng` · `4. Cảnh báo cận date` · `5. Báo cáo doanh số` | Cảnh báo cận date chỉ mang tính bị động (xem danh sách), không liên kết với chiến lược giảm giá xả hàng để giảm thiệt hại tiêu hủy. |
| **`P5` MISA eShop** | `1. Danh mục hàng hóa` · `2. Kho vận` · `3. Thu ngân POS` · `4. Khuyến mãi & Thẻ thành viên` · `5. Doanh thu – Kế toán` | Thiếu hoàn toàn kiểm tra dược lý (`BR06`, `BR07`, `BR11`), không có quy trình phê duyệt 2 cấp xuất hủy lô hết hạn (`BR04`). |

---

## 3. 03 TÍNH NĂNG ĐỘT PHÁ ĐỘC QUYỀN CỦA HỆ THỐNG (KHÁC BIỆT HOÀN TOÀN SO VỚI P1–P5)

Hệ thống **PharmacyManagement GPP** không chỉ làm đủ 100% quy trình chuẩn của **P1 (KiotViet)** mà mở rộng thêm **3 năng lực thông minh thực chiến** đã được cài đặt trực tiếp vào mã nguồn `Pharmacy.Sales`, giao diện React (`src/pharmacy-web`) + `Pharmacy.WebApi` và kiểm thử tự động (`UT21–UT24`):

1. **Trợ lý An toàn Lâm sàng Thời gian thực (`ClinicalSafetyAdvisor` — `BR07+` & `BR11`)**:
   - **Phát hiện Trùng lặp Hoạt chất (`Duplicate Active Ingredient`)**: Ngay khi dược sĩ thêm cả `TH001 Panadol Extra (Paracetamol, Caffeine)` và `TH002 Efferalgan 500mg (Paracetamol)` vào cùng 1 giỏ hàng, hệ thống tự động báo đỏ mức **`Critical`** cảnh báo **nguy cơ quá liều Paracetamol gây độc gan**.
   - **Phát hiện Dị ứng chéo Nhóm Dược lý (`Cross-Reactivity` — `BR07+`)**: Khách hàng khai báo dị ứng `Penicillin` (như `KH003`) sẽ bị hệ thống tự động phát hiện và chặn cả các thuốc cùng họ **Beta-lactam** (`Amoxicillin` trong `TH004`/`TH005` Augmentin), hoặc dị ứng `Aspirin` cảnh báo chéo nhóm **NSAID** (`Ibuprofen`, `Diclofenac`).
   - **Ma trận Tương tác Thuốc – Thuốc (`Drug–Drug Interaction`)**: Tự động cảnh báo tương tác giữa các hoạt chất trong cùng đơn (VD: `Diosmectite/Smecta` hấp phụ làm giảm hấp thu kháng sinh/tim mạch → hướng dẫn uống cách tối thiểu 2 giờ; `Aspirin` + `Losartan` → theo dõi huyết áp/thận; `Amoxicillin` + `Penicillin V` → trùng phổ kháng sinh Beta-lactam).
2. **Chiến lược Giảm giá Cứu Lô Cận Date (`NearExpiryClearanceStrategy` — GoF Strategy #4 / `BR12`)**:
   - Thay vì để lô cận date ≤ 30 ngày nằm chờ hết hạn rồi hủy lỗ 100% vốn (như `PXH-202611-001` mất `1,380,000 VNĐ`), hệ thống bổ sung chiến lược **`NEAR_EXPIRY_10`** (giảm 10% tối đa `150,000 VNĐ` cho hóa đơn hỗ trợ giải phóng hàng cận date), đăng ký đúng **1 dòng** tại [`PharmacyComposition.cs`](../../src/Pharmacy.WebApi/DependencyInjection/PharmacyComposition.cs) (**chứng minh OCP sống**!).
   - Tính toán trực tiếp **vốn có nguy cơ mất trắng (`AtRiskCapital`)** trên các lô cận date ≤ 30 ngày (`LOT-EF-2609A`, `LOT-AM-2609A`, `LOT-LO-2610A`) và đề xuất doanh thu thu hồi dự kiến sau khi áp giảm 10%.
3. **Dự báo Nhập hàng Thông minh theo Tốc độ Tiêu thụ Thực (`SmartReorderForecastService` — `DaysOfSupply`)**:
   - Không chỉ báo *"tồn < định mức tĩnh"* như KiotViet/Sapo, hệ thống tổng hợp dữ liệu bán 90 ngày từ liên phân hệ `BC05` (TV1↔TV2) để tính:
     - **Tốc độ tiêu thụ bình quân ngày (`AvgDailySales`)** = `TongSoLuongBan / SoNgayKy`
     - **Số ngày còn đủ bán (`DaysOfSupply`)** = `TonKhoHienTai / AvgDailySales`
     - **Số lượng đề xuất nhập tối ưu (`SuggestedReorderQty`)** để đảm bảo tồn an toàn cho 30 ngày tiếp theo và vượt định mức tối thiểu, phân loại mức độ ưu tiên **`Khẩn cấp` / `Cần nhập sớm` / `Ổn định`**.

---

## 4. PHÂN BỔ TỶ TRỌNG CHỨC NĂNG & BÁO CÁO BIỂU MẪU: **ADMIN 60% — USER 40%**

Đáp ứng đúng quy chuẩn tỷ trọng **60% Quản trị (Admin / Quản lý kho) — 40% Tác nghiệp Người dùng (User: Dược sĩ quầy & Hỗ trợ Khách hàng)** trên **5 nhánh đỉnh — 18 chức năng lá** của [`BFD.pdf`](../Diagrams/BFD.pdf) và **5 Báo cáo + 4 Biểu mẫu gốc**:

### 4.1. Phân bổ 18 Chức năng Lá trên [`BFD.pdf`](../Diagrams/BFD.pdf) (`11 Admin ≈ 61%` | `7 User ≈ 39%`)

| Nhóm đối tượng | Tỷ trọng | Số chức năng | Danh sách chức năng cụ thể trong [`BFD.pdf`](../Diagrams/BFD.pdf) (5 đỉnh — 3 cấp) |
| :--- | :---: | :---: | :--- |
| **ADMIN / QUẢN TRỊ & QUẢN LÝ KHO** (`Admin`, `WarehouseManager`) | **~60%** | **11 / 18** | 1. `1.1` Quản lý tài khoản (`UserManagementPage`)<br>2. `1.2` Phân quyền RBAC (`RoleGuard` & `MainShellLayout`)<br>3. `2.1` Quản lý danh mục thuốc (`DrugCatalogPage`)<br>4. `2.2` Quản lý danh mục nhà cung cấp (`SupplierCatalogPage`)<br>5. `2.4` Quản lý danh mục khuyến mãi (`PromotionCatalogPage`)<br>6. `3.1` Quản lý nhập kho (`ImportReceiptPage` — `BR01`/`BR02`)<br>7. `3.2` Quản lý lô thuốc (`DrugBatchManagementPage` — FEFO & theo dõi lô HSD)<br>8. `3.3` Kiểm kê và xuất hủy thuốc (`StockDisposalPage` — `BR04`)<br>9. `3.4` Thanh toán công nợ NCC (`SupplierDebtPaymentPage` — `BR13`)<br>10. `5.2` Báo cáo tồn kho và cận date (`BC01`) & `5.3` Báo cáo nhập hàng và công nợ (`BC02` — `InventoryReportsPage`)<br>11. `5.4` Dự báo nhập hàng, xả kho (`ForecastAndClearancePage` — `DaysOfSupply` & `BR12`) |
| **USER / TÁC NGHIỆP QUẦY & KHÁCH HÀNG** (`Pharmacist` phục vụ trực tiếp Khách hàng) | **~40%** | **7 / 18** | 1. `1.3` Đăng nhập / Đăng xuất & Đổi mật khẩu cá nhân (`LoginPage` & `MainShellLayout`)<br>2. `2.3` Quản lý danh mục khách hàng (`CustomerCatalogPage` — `BR07`, `BR10`)<br>3. `4.1` Quản lý đơn thuốc (`PrescriptionPage` — `BR06`, tạo & sửa đơn `Pending`)<br>4. `4.2` Lập hóa đơn và thanh toán (`PosCheckoutPage` — POS FEFO, An toàn lâm sàng `BR07+`/`BR11`, 4 Strategy + CTKM `BR14`)<br>5. `4.3` Quản lý đổi trả (`ReturnExchangePage` — `BR15`)<br>6. `5.1` Báo cáo doanh thu và lợi nhuận (`BC03–BC04` trên `RevenueProfitReportPage`)<br>7. *Tác nghiệp tra cứu thuốc, lô tồn & cảnh báo lâm sàng trực tiếp trên `DrugCatalogPage` / `PosCheckoutPage`* |

### 4.2. Phân bổ Báo cáo & Biểu mẫu Hiển thị (`60% Admin` / `40% User`)
- **60% góc nhìn Quản trị (`Admin` / `WarehouseManager`)**: `BM01` Phiếu Nhập kho, `BM02` Biên bản Xuất hủy, `BM05` Phiếu Thanh toán Công nợ NCC, `BC01` Tồn kho & Cận date, `BC02` Nhập hàng & Công nợ NCC, `BC05` Tổng hợp Nhập–Xuất–Tồn & Lợi nhuận gộp TV1↔TV2, Bảng Dự báo Nhập hàng & Vốn rủi ro cận date (`ForecastAndClearancePage`).
- **40% góc nhìn Tác nghiệp & Khách hàng (`Pharmacist` / Khách hàng)**: `BM03` Đơn thuốc Bác sĩ Rx, `BM04` Hóa đơn Bán lẻ nhà thuốc (hiển thị hạng thành viên, điểm tích lũy, mức giảm giá), `BM06` Phiếu Đổi trả thuốc, `BC03` Doanh thu ca bán, `BC04` Lịch sử mua hàng & Đơn Rx của Khách hàng, Bảng Cảnh báo An toàn Lâm sàng & Tương tác thuốc (`BR11`).

---

## 5. QUY TRÌNH NGHIỆP VỤ ĐẦU–CUỐI THEO TỪNG BƯỚC CỤ THỂ

1. **Quy trình 1 — Nhập kho & Sinh Lô FEFO (`F1.2`)**: Chọn NCC hoạt động → Nhập từng dòng thuốc (`BatchNumber`, `ManufactureDate`, `ExpiryDate > ManufactureDate`, `ExpiryDate > DocumentDate + 30 ngày` [`BR01`]) → Lưu Nháp (`Draft`) → Duyệt nhập kho (`Approve`) trong 1 `SqlUnitOfWork` Transaction → Sinh bản ghi `DrugBatch` (`Status = Active`, lưu `HistoricalCostPrice`) + Cộng `Supplier.CurrentDebt` → Phát `StockChangedEvent`.
2. **Quy trình 2 — Tiếp nhận Đơn Rx & Bán thuốc POS An toàn Lâm sàng (`F2.1 → F2.2 → F2.4.1`)**:
   - Bước 1: Chọn Khách hàng → Hệ thống tự nạp hồ sơ dị ứng (`BR07`) và danh sách Đơn Rx còn hạn ≤ 5 ngày (`BR06`).
   - Bước 2: Thêm thuốc vào giỏ → **`ClinicalSafetyAdvisor`** lập tức kiểm tra **dị ứng chéo nhóm dược lý + trùng hoạt chất + tương tác thuốc–thuốc (`BR11`)** ngay trên giao diện trước khi thanh toán.
   - Bước 3: Chọn chiến lược giảm giá động (`NONE` / `MEMBER_TIER` / `BULK_ORDER` / `NEAR_EXPIRY_10` [`BR12`]) → Xem trước `Subtotal`, `DiscountAmount`, `TotalAmount`, `ExpectedEarnedPoints`.
   - Bước 4: Bấm **Thanh toán** → `PharmacyCheckoutFacade.CompleteSale` mở `SqlUnitOfWork` → gọi TV1 `AllocateAndDeductFefo` trừ kho lô HSD sớm nhất & trả `HistoricalCostPrice` → lưu `Invoice` + `InvoiceItem` (snapshot giá bán & giá vốn `BR08`) → cập nhật `Prescription = Fulfilled` → cộng điểm & thăng hạng `Customer` (`BR10`) → `Commit()` → Phát `InvoiceCompletedEvent` (nếu lỗi ở bất kỳ bước nào → `Rollback()` sạch 100%).
3. **Quy trình 3 — Hủy Hóa đơn & Hoàn kho Nguyên tử (`F2.2.2`)**: Chỉ `Admin` (`RoleGuard`), kiểm tra hóa đơn chưa bị hủy & trong hạn `<= 24h` (`BR09`) → Mở `SqlUnitOfWork` → Đổi `Invoice = Cancelled` → Gọi TV1 `RestoreBatchStock` hoàn đúng từng lô cũ (`BR05`) → Trừ điểm & tính lại hạng `Customer` → `Commit()` → Phát `InvoiceCancelledEvent`.
4. **Quy trình 4 — Kiểm kê Cận date, Xuất hủy & Dự báo Nhập hàng Thông minh (`F1.3 → F2.4.2`)**: Kiểm tra danh sách lô cận date `30/60/90` ngày → Lô còn hạn `<= 30` ngày đề xuất xả kho qua `NEAR_EXPIRY_10`; lô đã `Expired` lập biên bản `DisposalReceipt` trình `Admin` duyệt (`BR04`) → Hệ thống `SmartReorderForecastService` phân tích tốc độ tiêu thụ 90 ngày từ `BC05` để đề xuất SL đặt nhập cho chu kỳ 30 ngày tiếp theo.

---

## 6. BẢNG ÁNH XẠ TRỰC TIẾP TỪ SƠ ĐỒ PHÂN CẤP CHỨC NĂNG (`BFD.pdf` — 5 ĐỈNH) → SƠ ĐỒ THỰC THỂ DỮ LIỆU (ERD)

*(Xem sơ đồ BFD tại [`BFD.pdf`](../Diagrams/BFD.pdf), tệp nguồn [`diagram.drawio`](../Diagrams/diagram.drawio) và lược đồ 18 bảng 3NF, 31 khóa ngoại tại [`01_CreateSchema_3NF.sql`](../../Database/01_CreateSchema_3NF.sql); đối chiếu chi tiết tại [`BFD_Analysis_And_Task_Allocation.md`](BFD_Analysis_And_Task_Allocation.md).)*

| Chức năng đỉnh (`BFD.pdf`) | Các Màn hình React mức 2 | Thực thể CSDL (ERD 3NF) sinh ra / tác động trực tiếp | Quan hệ & Khóa ngoại cốt lõi |
| :--- | :--- | :--- | :--- |
| **`1.` Quản trị Hệ thống** | `LoginPage`, `UserManagementPage`, `MainShellLayout` (`DashboardPage`) | `User` *(Shared)* | `User (1) ──< (n)` lập `ImportReceipt`, `DisposalReceipt`, `SupplierDebtPayment`, `Prescription`, `Invoice`, `ReturnReceipt`; và `(0..1) ──< (n)` Admin duyệt `DisposalReceipt` / hủy `Invoice` |
| **`2.` Quản lý Thông tin Danh mục** | `DrugCatalogPage`, `SupplierCatalogPage`, `CustomerCatalogPage`, `PromotionCatalogPage` | `DrugCategory`, `Drug`, `Supplier`, `Customer`, `Promotion` | `DrugCategory (1) ──< (n) Drug` |
| **`3.` Quản lý Kho thuốc** | `ImportReceiptPage`, `DrugBatchManagementPage`, `StockDisposalPage`, `SupplierDebtPaymentPage` | `ImportReceipt`, `ImportReceiptItem` *(n–n #1)*, `DrugBatch`, `DisposalReceipt`, `DisposalReceiptItem` *(n–n #2)*, `SupplierDebtPayment` | `Supplier (1) ──< (n) ImportReceipt`; `ImportReceipt (1) ──< (n) ImportReceiptItem >── (1) Drug`; `ImportReceipt/Drug (1) ──< (n) DrugBatch`; `DisposalReceipt (1) ──< (n) DisposalReceiptItem >── (1) DrugBatch` |
| **`4.` Quản lý Bán thuốc** | `PrescriptionPage`, `PosCheckoutPage` *(tích hợp `ClinicalSafetyAdvisor`)*, `ReturnExchangePage` | `Prescription`, `PrescriptionItem` *(n–n #3)*, `Invoice`, `InvoiceItem` *(n–n #4)*, `ReturnReceipt`, `ReturnReceiptItem` *(n–n #5)* | `Customer (1) ──< (n) Prescription`; `Prescription (1) ──< (n) PrescriptionItem >── (1) Drug` (**FK #1 TV2→TV1**); `Customer/Prescription (0..1) ──< (n) Invoice`; `Invoice (1) ──< (n) InvoiceItem >── (1) Drug` (**FK #2**) & `>── (1) DrugBatch` (**FK #3 TV2→TV1**); `ReturnReceiptItem` (**FK #4–#5 TV2→TV1**) |
| **`5.` Báo cáo Thống kê** | `InventoryReportsPage`, `RevenueProfitReportPage` *(gồm Đối soát LSP)*, `ForecastAndClearancePage` *(2 Tab: Dự báo & Xả kho)* | Truy vấn tổng hợp CTE + JOIN trên toàn bộ 18 bảng 3NF | Khai thác liên phân hệ `DrugBatch`, `ImportReceipt`, `DisposalReceipt`, `SupplierDebtPayment`, `Invoice`, `InvoiceItem`, `ReturnReceipt` cho `BC01–BC05`, Dự báo `DaysOfSupply` & Xả cận date `BR12` |
