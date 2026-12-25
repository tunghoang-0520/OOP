# Sơ đồ Kiến trúc Gói & Phân tầng (Package Diagram)

> Đồng bộ 100% với các tệp `.csproj` trong `src/` và `tests/`. Chứng minh:
> - Kiến trúc phân tầng sạch **≥ 3 tầng** (Presentation → Application/Domain → Infrastructure/DB).
> - **0 Circular Dependency** giữa các tầng và giữa 2 phân hệ `TV2 (NhaThuoc.KhoThuoc)` ↔ `TV1 (NhaThuoc.BanHang)`.
> - **0 tham chiếu SQL / ASP.NET Core** bên trong `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang`.

```mermaid
flowchart TB
    subgraph UI["Tầng Trình diễn (Presentation Layer)"]
        WEB["pharmacy-web (React + TypeScript + Vite)"]
        API["NhaThuoc.WebApi (Controllers, BoLocMaTranPhanQuyenFilter, CauHinhPhuThuoc)"]
    end

    subgraph CORE["Tầng Nghiệp vụ & Miền (Domain / BLL Layer)"]
        INV["NhaThuoc.KhoThuoc (TV2: Kho, FEFO, Nhập/Hủy, Công nợ)"]
        SAL["NhaThuoc.BanHang (TV1: POS, Hóa đơn, Đổi/Trả, KM, Strategy)"]
        SHD["NhaThuoc.DungChung (ThucTheCoSo, ChungTuCoSo, HopDong, SuKien, NgoaiLe)"]
    end

    subgraph INFRA["Tầng Hạ tầng & Dữ liệu (Infrastructure / DAL Layer)"]
        INF["NhaThuoc.HaTang (DonViCongViecSql, 14 SQL Repos, BoBamMatKhauPbkdf2, XuatBaoCao)"]
        SQL[("SQL Server (17 Bảng 3NF)")]
    end

    subgraph TEST["Tầng Kiểm thử Tự động (Verification Layer)"]
        UT["NhaThuoc.KiemThuDonVi (68 Unit Tests — Mock/Stub chéo)"]
        IT["NhaThuoc.KiemThuTichHop (17 Integration Tests — ACID/RBAC/Reports)"]
    end

    WEB -->|"HTTPS / JSON / SSE"| API
    API --> INV
    API --> SAL
    API --> SHD
    API --> INF

    INV --> SHD
    SAL --> SHD
    INF --> INV
    INF --> SAL
    INF --> SHD
    INF -->|"ADO.NET Parameterized SQL"| SQL

    UT -.-> INV
    UT -.-> SAL
    UT -.-> SHD
    IT -.-> INF
    IT -.-> INV
    IT -.-> SAL
```

## Ma trận phụ thuộc Project Reference (Kiểm chứng từ `.csproj`)

| Project | Tham chiếu tới | Ghi chú |
| :--- | :--- | :--- |
| `NhaThuoc.DungChung` | *(không có)* | Shared Kernel thuần C# |
| `NhaThuoc.KhoThuoc` (TV2) | `NhaThuoc.DungChung` | 0 phụ thuộc `BanHang`, `HaTang`, `WebApi` |
| `NhaThuoc.BanHang` (TV1) | `NhaThuoc.DungChung` | 0 phụ thuộc `KhoThuoc`, `HaTang`, `WebApi` |
| `NhaThuoc.HaTang` | `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang` | Cài đặt `IDonViCongViec`, 14 `Kho*Sql`, `BoXuatExcel`, `BoXuatPdf`, `BoBamMatKhauPbkdf2` |
| `NhaThuoc.WebApi` | `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang`, `NhaThuoc.HaTang` | Composition Root (`CauHinhPhuThuoc.cs`), `BoLocMaTranPhanQuyenFilter` + `ChucNangPhanQuyenAttribute` |
| `NhaThuoc.KiemThuDonVi` | `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang` | 68 Unit Tests (`56 [Fact]`, `6 [Theory]` / `12 [InlineData]`) |
| `NhaThuoc.KiemThuTichHop` | `NhaThuoc.DungChung`, `NhaThuoc.KhoThuoc`, `NhaThuoc.BanHang`, `NhaThuoc.HaTang` | 17 Integration Tests (`17 [Fact]`) |
