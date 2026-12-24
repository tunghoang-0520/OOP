# Sơ đồ Luồng dữ liệu Mức 0 (DFD Level 0 — PharmCare Pro)

> Đồng bộ 1–1 với [01_BFD_Diagram.md](./01_BFD_Diagram.md) (6 tiến trình cấp 2), [03_ERD_Diagram.md](./03_ERD_Diagram.md) (5 kho dữ liệu tương ứng 17 bảng 3NF) và [DFD_Level0.pdf](./DFD_Level0.pdf).

```mermaid
flowchart LR
    %% ===== TÁC NHÂN NGOÀI (EXTERNAL ENTITIES) =====
    E_ADM["Tác nhân: Admin (Quản trị viên)"]
    E_KHO["Tác nhân: WarehouseManager (Thủ kho)"]
    E_DS["Tác nhân: Pharmacist (Dược sĩ)"]
    E_NCC["Tác nhân: Nhà cung cấp"]
    E_KH["Tác nhân: Khách hàng"]

    %% ===== 6 TIẾN TRÌNH CHÍNH (PROCESSES) =====
    P1(["1.0 Quản trị Hệ thống & RBAC"])
    P2(["2.0 Quản lý Danh mục"])
    P3(["3.0 Quản lý Kho thuốc (TV1)"])
    P4(["4.0 Quản lý Bán thuốc & Đổi/Trả (TV2)"])
    P5(["5.0 Báo cáo Kho BC01–BC02 (TV1)"])
    P6(["6.0 Báo cáo Doanh thu & Tổng hợp BC03–BC05 (TV2)"])

    %% ===== 5 KHO DỮ LIỆU (DATA STORES - 17 BẢNG 3NF) =====
    D1[("D1: User & RbacPermissionMatrix")]
    D2[("D2: Drug, DrugUnitConversion, Supplier, Customer, Promotion")]
    D3[("D3: ImportReceipt, ImportReceiptItem, DrugBatch")]
    D4[("D4: DisposalReceipt, DisposalReceiptItem, SupplierDebtPayment")]
    D5[("D5: Invoice, InvoiceItem, ReturnReceipt, ReturnReceiptItem")]

    %% ===== LUỒNG DỮ LIỆU =====
    E_ADM -->|"Tài khoản, ma trận RBAC"| P1
    P1 <-->|"Đọc/ghi người dùng, phân quyền"| D1
    P1 -->|"Phiên đăng nhập & Role"| E_KHO
    P1 -->|"Phiên đăng nhập & Role"| E_DS

    E_ADM -->|"Cập nhật danh mục chung"| P2
    E_KHO -->|"Thuốc, ĐVT, Nhà cung cấp"| P2
    E_DS -->|"Khách hàng, Khuyến mãi"| P2
    P2 <-->|"CRUD danh mục"| D2

    E_NCC -->|"Hàng nhập, hóa đơn NCC"| P3
    E_KHO -->|"Phiếu nhập, kiểm kê, xuất hủy, chi nợ"| P3
    P3 <-->|"Ghi phiếu nhập, sinh lô FEFO"| D3
    P3 <-->|"Ghi xuất hủy, trả nợ NCC"| D4
    P3 <-->|"Đọc thuốc, cập nhật dư nợ NCC"| D2
    P3 -->|"Phiếu chi / xác nhận thanh toán"| E_NCC

    E_KH -->|"Đơn mua / yêu cầu đổi trả"| P4
    E_DS -->|"Lập HĐ POS, VietQR, phiếu đổi trả"| P4
    E_ADM -->|"Lệnh hủy HĐ (<= 24h)"| P4
    P4 <-->|"Kiểm tra thuốc, KH, KM, tích điểm"| D2
    P4 <-->|"Trừ kho FEFO / Hoàn tồn lô"| D3
    P4 <-->|"Ghi HĐ, chi tiết snapshot, đổi trả"| D5
    P4 -->|"Hóa đơn, tiền thừa, hàng"| E_KH

    D2 -->|"Thông tin thuốc, NCC"| P5
    D3 -->|"Lô tồn kho, hạn dùng, phiếu nhập"| P5
    D4 -->|"Xuất hủy, thanh toán công nợ"| P5
    P5 -->|"BC01, BC02 (Excel/PDF)"| E_KHO
    P5 -->|"BC01, BC02 (Excel/PDF)"| E_ADM

    D2 -->|"Giá niêm yết, KH, phân loại Rx/OTC"| P6
    D3 -->|"Giá vốn lô lịch sử (COGS)"| P6
    D5 -->|"HĐ Completed, đổi trả"| P6
    P6 -->|"BC03, BC04 (Excel/PDF)"| E_DS
    P6 -->|"BC03, BC04, BC05 & Dashboard"| E_ADM
```

## Chú thích liên kết DFD ↔ BFD ↔ ERD

| Tiến trình DFD | Nhánh BFD tương ứng | Kho dữ liệu chính | Phân hệ |
| :---: | :--- | :--- | :---: |
| `1.0` | `F1` Quản trị Hệ thống | `D1` (2 bảng) | Shared / TV2 |
| `2.0` | `F2` Quản lý Danh mục | `D2` (5 bảng) | TV1 & TV2 |
| `3.0` | `F3` Quản lý Kho thuốc | `D3` (3 bảng), `D4` (3 bảng), `D2` | TV1 |
| `4.0` | `F4` Quản lý Bán thuốc | `D5` (4 bảng), `D3` (FEFO), `D2` | TV2 ↔ TV1 |
| `5.0` | `F5` Báo cáo Kho (`BC01–BC02`) | `D2`, `D3`, `D4` | TV1 |
| `6.0` | `F6` Báo cáo Doanh thu & Tổng hợp (`BC03–BC05`) | `D2`, `D3`, `D5` | TV2 ↔ TV1 |
