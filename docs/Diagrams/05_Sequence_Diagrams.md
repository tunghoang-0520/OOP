# Sơ đồ Tuần tự (Sequence Diagrams — 4 Luồng Nghiệp vụ Trọng tâm)

> Khớp chính xác 100% Call Stack thực tế trong C# (phục vụ đặt Breakpoint kiểm chứng tiêu chí **4.2**):
> - `SEQ-01` **[Liên PH TV2 → TV1]**: Bán thuốc POS & Trừ kho FEFO (`PharmacyCheckoutFacade.CompleteSale`)
> - `SEQ-02` **[Liên PH TV2 → TV1]**: Đổi / Trả hàng & Hoàn kho (`ReturnExchangeService.CreateAndCompleteReturn`)
> - `SEQ-03` **[TV1]**: Duyệt Phiếu Nhập kho & Sinh Lô (`ProcurementService.ApproveImport`)
> - `SEQ-04` **[TV1]**: Thanh toán Công nợ Nhà cung cấp (`SupplierDebtPaymentService.PaySupplierDebt`)

## SEQ-01: Bán thuốc POS & Trừ kho FEFO [Liên PH TV2 → TV1]

```mermaid
sequenceDiagram
    autonumber
    participant C as SalesController
    participant F as PharmacyCheckoutFacade
    participant DA as CheckoutDiscountApplier
    participant DR as DiscountStrategyResolver
    participant U as SqlUnitOfWork
    participant IS as IInventoryService (TV1)
    participant FA as FefoAllocator
    participant DB as DrugBatch
    participant INV as Invoice
    participant CUS as Customer
    participant EB as IPharmacyEventBus

    C->>F: CompleteSale(request)
    F->>DA: ResolveAndValidatePromotion(_discountStrategyResolver, code, saleDate)
    DA->>DR: Resolve(code)
    DR-->>DA: IDiscountStrategy
    DA-->>F: (IDiscountStrategy, Promotion?)
    F->>F: ExecuteSaleTransaction(...)
    F->>U: BeginTransaction()
    F->>F: AllocateAndAddInvoiceLines(...)
    loop Với mỗi dòng thuốc đặt mua
        F->>IS: AllocateAndDeductFefo(drugId, qty, saleDate, uow)
        IS->>FA: Allocate(drugId, qty, saleDate, sellableBatches)
        FA->>DB: DeductStock(allocatedQty, saleDate)
        FA-->>IS: IReadOnlyList<BatchAllocationResult>
        IS-->>F: allocations
        F->>INV: AddLineItem(drugId, batchId, qty, unitPrice, costPrice, saleDate)
    end
    F->>DA: ApplyInvoiceDiscount(request, invoice, customer, discountStrategy, ...)
    DA->>INV: ApplyDiscountAmount(discountAmount, strategyCode, saleDate)
    opt Khách hàng thành viên
        F->>CUS: EarnPoints(invoice.TotalAmount, saleDate, ...)
    end
    F->>INV: Complete(pointsEarned, saleDate)
    alt Thành công toàn bộ bước
        F->>U: Commit()
        F->>EB: Publish(InvoiceCompletedEvent)
        F-->>C: CompleteSaleResult
    else Lỗi nghiệp vụ / hết tồn / SQL lỗi
        F->>U: Rollback()
        F-->>C: throw PharmacyDomainException
    end
```

## SEQ-02: Đổi / Trả hàng & Hoàn kho [Liên PH TV2 → TV1]

```mermaid
sequenceDiagram
    autonumber
    participant C as ReturnsController
    participant S as ReturnExchangeService
    participant R as ReturnReceipt
    participant U as SqlUnitOfWork
    participant IS as IInventoryService (TV1)
    participant DB as DrugBatch
    participant EB as IPharmacyEventBus

    C->>S: CreateAndCompleteReturn(request)
    S->>R: new ReturnReceipt(...)
    S->>R: EnsureWithinReturnWindow(originalInvoiceDate)
    S->>R: AddLineItem(drugId, batchId, qty, refundPrice, restock)
    S->>U: BeginTransaction()
    alt RestockToInventory = true (Hàng nguyên vẹn)
        S->>IS: RestoreBatchStock(restoreRequests, uow)
        IS->>DB: RestoreStock(qty, now)
    else RestockToInventory = false (Hàng lỗi)
        S->>IS: RecordDefectiveReturnForDisposal(...)
    end
    S->>R: Complete(returnDate)
    alt Thành công
        S->>U: Commit()
        S->>EB: Publish(ReturnExchangeCompletedEvent)
        S-->>C: ReturnExchangeResult
    else Lỗi bất kỳ
        S->>U: Rollback()
        S-->>C: throw PharmacyDomainException
    end
```

## SEQ-03: Duyệt Phiếu Nhập kho & Sinh Lô [TV1]

```mermaid
sequenceDiagram
    autonumber
    participant C as ImportsController
    participant S as ProcurementService
    participant U as SqlUnitOfWork
    participant IR as ImportReceipt
    participant BR as IDrugBatchRepository
    participant SUP as Supplier
    participant EB as IPharmacyEventBus

    C->>S: ApproveImport(importReceiptId, now)
    S->>U: BeginTransaction()
    S->>IR: Approve(effectiveNow)
    IR-->>S: IReadOnlyList<DrugBatch> createdBatches
    loop Với mỗi lô thuốc mới
        S->>BR: Add(batch, uow)
    end
    opt DebtIncreaseAmount > 0
        S->>SUP: IncreaseDebt(debtDelta, effectiveNow)
    end
    alt Thành công
        S->>U: Commit()
        S->>EB: Publish(StockChangedEvent)
        S-->>C: createdBatches
    else Lỗi nghiệp vụ / SQL
        S->>U: Rollback()
        S-->>C: throw PharmacyDomainException
    end
```

## SEQ-04: Thanh toán Công nợ Nhà cung cấp [TV1]

```mermaid
sequenceDiagram
    autonumber
    participant C as DebtPaymentsController
    participant S as SupplierDebtPaymentService
    participant U as SqlUnitOfWork
    participant SUP as Supplier
    participant PAY as SupplierDebtPayment

    C->>S: PaySupplierDebt(code, supplierId, amount, method)
    S->>PAY: new SupplierDebtPayment(..., Status = Draft)
    S->>U: BeginTransaction()
    S->>SUP: GetById(supplierId, uow)
    alt Số tiền hợp lệ & NCC còn hoạt động
        S->>PAY: Complete(supplier.CurrentDebt, effectiveDate)
        S->>SUP: DecreaseDebt(paymentAmount, effectiveDate)
        S->>U: Commit()
        S-->>C: SupplierDebtPayment (Completed)
    else Vượt công nợ / NCC ngừng hợp tác / SQL lỗi
        S->>U: Rollback()
        S-->>C: throw BusinessRuleException
    end
```

