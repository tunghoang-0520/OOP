# Bộ Sơ đồ — Hệ thống Quản lý Nhà thuốc GPP (MI4090)

## 1. Sơ đồ Mermaid mới (đồng bộ 1–1 với mã nguồn nhánh `main`)

Không chứa các thành phần đã lược bỏ (như `WorkShift` hay catalog cũ).

| STT | Tệp sơ đồ | Loại Mermaid | Đáp ứng tiêu chí Checklist |
| :---: | :--- | :--- | :---: |
| 01 | [01_BFD_Diagram.md](file:///b:/OOP/docs/Diagrams/01_BFD_Diagram.md) | `flowchart TD` | `1.1`, `3.1` |
| 02 | [02_UseCase_Diagram.md](file:///b:/OOP/docs/Diagrams/02_UseCase_Diagram.md) | `flowchart LR` | `1.1`, `3.1` |
| 03 | [03_ERD_Diagram.md](file:///b:/OOP/docs/Diagrams/03_ERD_Diagram.md) | `erDiagram` | `3.2`, `4.1` |
| 04 | [04_UML_Class_Diagram.md](file:///b:/OOP/docs/Diagrams/04_UML_Class_Diagram.md) | `classDiagram` | `4.1`, `4.4`, `4.5`, `4.6` |
| 05 | [05_Sequence_Diagrams.md](file:///b:/OOP/docs/Diagrams/05_Sequence_Diagrams.md) | `sequenceDiagram` | `4.2` |
| 06 | [06_State_Diagrams.md](file:///b:/OOP/docs/Diagrams/06_State_Diagrams.md) | `stateDiagram-v2` | `4.2` |
| 07 | [07_Package_Architecture_Diagram.md](file:///b:/OOP/docs/Diagrams/07_Package_Architecture_Diagram.md) | `flowchart TB` | `4.3` |

## 2. Tệp gốc đã khôi phục từ lịch sử Git (`b1041ce` / `bab083d`)

- [diagram.drawio](file:///b:/OOP/docs/Diagrams/diagram.drawio) (từ `bab083d`)
- [BFD.pdf](file:///b:/OOP/docs/Diagrams/BFD.pdf), [Domain_Core.pdf](file:///b:/OOP/docs/Diagrams/Domain_Core.pdf), [Domain_Sale.pdf](file:///b:/OOP/docs/Diagrams/Domain_Sale.pdf), [Factory.pdf](file:///b:/OOP/docs/Diagrams/Factory.pdf), [Fecade.pdf](file:///b:/OOP/docs/Diagrams/Fecade.pdf), [Infrastructure.pdf](file:///b:/OOP/docs/Diagrams/Infrastructure.pdf), [Observer.pdf](file:///b:/OOP/docs/Diagrams/Observer.pdf), [Strategy.pdf](file:///b:/OOP/docs/Diagrams/Strategy.pdf) (từ `b1041ce`)

> **Lưu ý:** Các tệp `.pdf` và `.drawio` cũ được khôi phục từ các commit trước (`b1041ce` / `bab083d`). Khi chèn vào báo cáo hoặc slide nộp cuối kỳ, nên **xuất lại từ các tệp Mermaid `01`–`07`** để tránh lệch sơ đồ–code (*Diagram–Code Drift*).

## Cách xem & xuất ảnh chất lượng cao
- Mở trực tiếp trong VS Code (cài extension **Markdown Preview Mermaid Support**) hoặc xem trên GitHub (GitHub tự render sẵn Mermaid).
- Để chèn vào báo cáo LaTeX / Slide: dán mã Mermaid vào [mermaid.live](https://mermaid.live/) để xuất `.svg` / `.png` / `.pdf` sắc nét.
