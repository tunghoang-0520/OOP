# Sơ đồ Tuần tự (Sequence Diagrams — 4 Luồng Nghiệp vụ Trọng tâm)

> Khớp chính xác 100% Call Stack thực tế trong C# (phục vụ đặt Breakpoint kiểm chứng tiêu chí **4.2**):
> - `SEQ-01` **[Liên PH TV1 → TV2]**: Bán thuốc POS & Trừ kho FEFO (`ThanhToanFacade.HoanTatBanHang`)
> - `SEQ-02` **[Liên PH TV1 → TV2]**: Đổi / Trả hàng & Hoàn kho (`DichVuDoiTra.TaoVaHoanTatDoiTra`)
> - `SEQ-03` **[TV2]**: Duyệt Phiếu Nhập kho & Sinh Lô (`DichVuNhapHang.DuyetPhieuNhap`)
> - `SEQ-04` **[TV2]**: Thanh toán Công nợ Nhà cung cấp (`DichVuThanhToanCongNo.ThanhToanCongNoNcc`)

## SEQ-01: Bán thuốc POS & Trừ kho FEFO [Liên PH TV1 → TV2]

```mermaid
sequenceDiagram
    autonumber
    participant C as BanHangController
    participant F as ThanhToanFacade
    participant DA as BoApDungGiamGiaThanhToan
    participant DR as BoChonChienLuocGiamGia
    participant U as DonViCongViecSql
    participant IS as IDichVuKho (TV2)
    participant FA as BoPhanBoFefo
    participant DB as LoThuoc
    participant INV as HoaDon
    participant CUS as KhachHang
    participant EB as ITrucSuKienNhaThuoc

    C->>F: HoanTatBanHang(request)
    F->>DA: ResolveAndValidatePromotion(_discountStrategyResolver, code, saleDate)
    DA->>DR: Resolve(code)
    DR-->>DA: IChienLuocGiamGiaStrategy
    DA-->>F: (IChienLuocGiamGiaStrategy, KhuyenMai?)
    F->>F: ExecuteSaleTransaction(...)
    F->>U: BatDauGiaoDich()
    F->>F: AllocateAndAddInvoiceLines(...)
    loop Với mỗi dòng thuốc đặt mua
        F->>IS: PhanBoVaTruKhoFefo(idThuoc, qty, saleDate, uow)
        IS->>FA: Allocate(idThuoc, qty, saleDate, sellableBatches)
        FA->>DB: TruTonKho(allocatedQty, saleDate)
        FA-->>IS: IReadOnlyList~KetQuaPhanBoLo~
        IS-->>F: allocations
        F->>INV: AddLineItem(idThuoc, idLoThuoc, qty, unitPrice, costPrice, saleDate)
    end
    F->>DA: ApplyInvoiceDiscount(request, invoice, customer, discountStrategy, ...)
    DA->>INV: ApplyDiscountAmount(discountAmount, strategyCode, saleDate)
    opt Khách hàng thành viên
        F->>CUS: EarnPoints(invoice.TotalAmount, saleDate, ...)
    end
    F->>INV: Complete(pointsEarned, saleDate)
    alt Thành công toàn bộ bước
        F->>U: XacNhanGiaoDich()
        F->>EB: Publish(SuKienHoaDonHoanTat)
        F-->>C: KetQuaHoanTatBanHang
    else Lỗi nghiệp vụ / hết tồn / SQL lỗi
        F->>U: HoanTacGiaoDich()
        F-->>C: throw NgoaiLeNghiepVuNhaThuoc
    end
```

## SEQ-02: Đổi / Trả hàng & Hoàn kho [Liên PH TV1 → TV2]

```mermaid
sequenceDiagram
    autonumber
    participant C as DoiTraController
    participant S as DichVuDoiTra
    participant R as PhieuDoiTra
    participant U as DonViCongViecSql
    participant IS as IDichVuKho (TV2)
    participant DB as LoThuoc
    participant EB as ITrucSuKienNhaThuoc

    C->>S: TaoVaHoanTatDoiTra(request)
    S->>R: new PhieuDoiTra(...)
    S->>R: EnsureWithinReturnWindow(originalInvoiceDate)
    S->>R: AddLineItem(idThuoc, idLoThuoc, qty, refundPrice, restock)
    S->>U: BatDauGiaoDich()
    alt HoanTonVeKho = true (Hàng nguyên vẹn)
        S->>IS: HoanTonLoThuoc(restoreRequests, uow)
        IS->>DB: HoanTonKho(qty, now)
    else HoanTonVeKho = false (Hàng lỗi)
        S->>IS: RecordDefectiveReturnForDisposal(...)
    end
    S->>R: Complete(returnDate)
    alt Thành công
        S->>U: XacNhanGiaoDich()
        S->>EB: Publish(SuKienDoiTraHoanTat)
        S-->>C: KetQuaDoiTra
    else Lỗi bất kỳ
        S->>U: HoanTacGiaoDich()
        S-->>C: throw NgoaiLeNghiepVuNhaThuoc
    end
```

## SEQ-03: Duyệt Phiếu Nhập kho & Sinh Lô [TV2]

```mermaid
sequenceDiagram
    autonumber
    participant C as PhieuNhapController
    participant S as DichVuNhapHang
    participant U as DonViCongViecSql
    participant IR as PhieuNhap
    participant BR as IKhoLoThuoc
    participant SUP as NhaCungCap
    participant EB as ITrucSuKienNhaThuoc

    C->>S: DuyetPhieuNhap(idPhieuNhap, now)
    S->>U: BatDauGiaoDich()
    S->>IR: Approve(effectiveNow)
    IR-->>S: IReadOnlyList~LoThuoc~ createdBatches
    loop Với mỗi lô thuốc mới
        S->>BR: Add(batch, uow)
    end
    opt DebtIncreaseAmount > 0
        S->>SUP: IncreaseDebt(debtDelta, effectiveNow)
    end
    alt Thành công
        S->>U: XacNhanGiaoDich()
        S->>EB: Publish(SuKienTonKhoThayDoi)
        S-->>C: createdBatches
    else Lỗi nghiệp vụ / SQL
        S->>U: HoanTacGiaoDich()
        S-->>C: throw NgoaiLeNghiepVuNhaThuoc
    end
```

## SEQ-04: Thanh toán Công nợ Nhà cung cấp [TV2]

```mermaid
sequenceDiagram
    autonumber
    participant C as ThanhToanCongNoController
    participant S as DichVuThanhToanCongNo
    participant U as DonViCongViecSql
    participant SUP as NhaCungCap
    participant PAY as PhieuThanhToanCongNo

    C->>S: ThanhToanCongNoNcc(maPhieuThanhToan, idNhaCungCap, soTien, phuongThuc)
    S->>PAY: new PhieuThanhToanCongNo(..., TrangThai = Nhap)
    S->>U: BatDauGiaoDich()
    S->>SUP: GetById(idNhaCungCap, uow)
    alt Số tiền hợp lệ & NCC còn hoạt động
        S->>PAY: Complete(supplier.CurrentDebt, effectiveDate)
        S->>SUP: DecreaseDebt(paymentAmount, effectiveDate)
        S->>U: XacNhanGiaoDich()
        S-->>C: PhieuThanhToanCongNo (HoanTat)
    else Vượt công nợ / NCC ngừng hợp tác / SQL lỗi
        S->>U: HoanTacGiaoDich()
        S-->>C: throw NgoaiLeQuyTacNghiepVu
    end
```
