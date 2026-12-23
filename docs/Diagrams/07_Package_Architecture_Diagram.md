# Sơ đồ Kiến trúc Gói & Phân tầng (Package Diagram)

> Đồng bộ 100% với các tệp `.csproj` trong `src/` và `tests/`. Chứng minh:
> - Kiến trúc phân tầng sạch **≥ 3 tầng** (Presentation → Application/Domain → Infrastructure/DB).
> - **0 Circular Dependency** giữa các tầng và giữa 2 phân hệ `TV1 (Inventory)` ↔ `TV2 (Sales)`.
> - **0 tham chiếu SQL / ASP.NET Core** bên trong `Pharmacy.Shared`, `Pharmacy.Inventory`, `Pharmacy.Sales`.

```mermaid
flowchart TB
    subgraph UI["Tầng Trình diễn (Presentation Layer)"]
        WEB["pharmacy-web (React + TypeScript + Vite)"]
        API["Pharmacy.WebApi (Controllers, RBAC Filter, Composition Root)"]
    end

    subgraph CORE["Tầng Nghiệp vụ & Miền (Domain / BLL Layer)"]
        INV["Pharmacy.Inventory (TV1: Kho, FEFO, Nhập/Hủy, Công nợ)"]
        SAL["Pharmacy.Sales (TV2: POS, Hóa đơn, Đổi/Trả, KM, Strategy)"]
        SHD["Pharmacy.Shared (BaseEntity, BaseDocument, Contracts, Events, Exceptions)"]
    end

    subgraph INFRA["Tầng Hạ tầng & Dữ liệu (Infrastructure / DAL Layer)"]
        INF["Pharmacy.Infrastructure (SqlUnitOfWork, SQL Repositories, PBKDF2, Exporters)"]
        SQL[("SQL Server (17 Bảng 3NF)")]
    end

    subgraph TEST["Tầng Kiểm thử Tự động (Verification Layer)"]
        UT["Pharmacy.UnitTests (68 Unit Tests — Mock/Stub chéo)"]
        IT["Pharmacy.IntegrationTests (17 Integration Tests — ACID/RBAC/Reports)"]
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
| `Pharmacy.Shared` | *(không có)* | Shared Kernel thuần C# |
| `Pharmacy.Inventory` (TV1) | `Pharmacy.Shared` | 0 phụ thuộc `Sales`, `Infrastructure`, `WebApi` |
| `Pharmacy.Sales` (TV2) | `Pharmacy.Shared` | 0 phụ thuộc `Inventory`, `Infrastructure`, `WebApi` |
| `Pharmacy.Infrastructure` | `Shared`, `Inventory`, `Sales` | Cài đặt `IUnitOfWork`, Repositories, Exporters |
| `Pharmacy.WebApi` | `Shared`, `Inventory`, `Sales`, `Infrastructure` | Composition Root (`PharmacyComposition.cs`) |

