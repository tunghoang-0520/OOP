# Sơ đồ Use Case Tổng thể

> 3 Actors RBAC (`QuanTriVien`, `ThuKho`, `DuocSi`) và 12 Use Cases cốt lõi, làm nổi bật 4 luồng liên phân hệ `TV1 ↔ TV2` (`UC07`, `UC08`, `UC09`, `UC11`).

```mermaid
flowchart LR
    QuanTriVien["Actor: QuanTriVien (Quản trị viên)"]
    Kho["Actor: ThuKho (Thủ kho)"]
    DS["Actor: DuocSi (Dược sĩ / Bán hàng)"]

    subgraph SYS["HỆ THỐNG QUẢN LÝ NHÀ THUỐC GPP"]
        UC01(["UC01: Đăng nhập & Đổi mật khẩu"])
        UC02(["UC02: Quản lý Tài khoản & Ma trận RBAC"])
        UC03(["UC03: Quản lý Danh mục Thuốc & ĐVT (TV2)"])
        UC04(["UC04: Quản lý Nhập kho & Duyệt sinh Lô (TV2)"])
        UC05(["UC05: Kiểm kê & Xuất hủy Lô (TV2)"])
        UC06(["UC06: Thanh toán Công nợ NCC (TV2)"])

        UC07(["UC07: Bán thuốc POS & Thanh toán (Liên PH TV1 -> TV2)"])
        UC07a(["Phân bổ & Trừ kho FEFO"])
        UC07b(["Áp dụng Khuyến mãi / Strategy"])
        UC07c(["Tạo mã thanh toán VietQR"])

        UC08(["UC08: Hủy Hóa đơn & Hoàn kho (Liên PH TV1 -> TV2)"])
        UC09(["UC09: Đổi / Trả hàng & Hoàn kho (Liên PH TV1 -> TV2)"])
        UC10(["UC10: Quản lý Khách hàng & Khuyến mãi (TV1)"])
        UC11(["UC11: Báo cáo Tổng hợp BC01–BC05 & Kiểm toán (Liên PH)"])
        UC11a(["Xuất báo cáo Excel / PDF"])
        UC12(["UC12: Theo dõi Cảnh báo Cận hạn & Tồn thấp"])
    end

    QuanTriVien --> UC01
    QuanTriVien --> UC02
    QuanTriVien --> UC03
    QuanTriVien --> UC04
    QuanTriVien --> UC05
    QuanTriVien --> UC06
    QuanTriVien --> UC07
    QuanTriVien --> UC08
    QuanTriVien --> UC09
    QuanTriVien --> UC10
    QuanTriVien --> UC11
    QuanTriVien --> UC12

    Kho --> UC01
    Kho --> UC03
    Kho --> UC04
    Kho --> UC05
    Kho --> UC06
    Kho --> UC10
    Kho --> UC11
    Kho --> UC12

    DS --> UC01
    DS --> UC03
    DS --> UC07
    DS --> UC09
    DS --> UC10
    DS --> UC11
    DS --> UC12

    UC07 -.->|"<<include>>"| UC07a
    UC07b -.->|"<<extend>>"| UC07
    UC07c -.->|"<<extend>>"| UC07
    UC11a -.->|"<<extend>>"| UC11
```

## Phân định sở hữu & Ranh giới RBAC

| Mã UC | Tên Use Case | Phân hệ | Quyền cho phép (Mặc định) | Giao dịch liên PH |
| :---: | :--- | :---: | :--- | :---: |
| UC01 | Đăng nhập, đăng xuất & đổi mật khẩu | Shared/TV1 | QuanTriVien, ThuKho, DuocSi | Không |
| UC02 | Quản lý tài khoản & ma trận RBAC | TV1 | QuanTriVien | Không |
| UC03 | Quản lý thuốc, ĐVT & NCC | TV2 | QuanTriVien, ThuKho (DuocSi chỉ đọc) | Không |
| UC04 | Lập & duyệt phiếu nhập kho (sinh lô + tăng nợ NCC) | TV2 | QuanTriVien, ThuKho | Không |
| UC05 | Kiểm kê & xuất hủy lô thuốc *(duyệt xuất hủy BR04 chỉ dành cho `QuanTriVien`)* | TV2 | QuanTriVien, ThuKho (lập phiếu); QuanTriVien (duyệt) | Không |
| UC06 | Lập & hủy phiếu thanh toán công nợ NCC | TV2 | QuanTriVien, ThuKho | Không |
| **UC07** | **Bán thuốc POS (FEFO, khuyến mãi, tích điểm, VietQR)** | **TV1 ↔ TV2** | QuanTriVien, DuocSi | **Có (`IDichVuKho`)** |
| **UC08** | **Hủy hóa đơn & hoàn tồn kho (≤24h)** | **TV1 ↔ TV2** | QuanTriVien (DuocSi xem) | **Có (`HoanTonLoThuoc`)** |
| **UC09** | **Đổi / trả thuốc & hoàn kho / hủy lô lỗi** | **TV1 ↔ TV2** | QuanTriVien, DuocSi | **Có (`IDichVuKho`)** |
| UC10 | Quản lý khách hàng & khuyến mãi | TV1 | QuanTriVien, DuocSi (ThuKho xem) | Không |
| **UC11** | **Báo cáo BC01–BC05 & Kiểm toán `ChungTuCoSo`** | **TV1 ↔ TV2** | Theo ma trận RBAC (BC05 chỉ QuanTriVien) | **Có (JOIN TV1+TV2)** |
| UC12 | Cảnh báo tồn thấp / cận hạn (SSE Observer) | Liên PH | QuanTriVien, ThuKho, DuocSi | Có (`ITrucSuKienNhaThuoc`) |
