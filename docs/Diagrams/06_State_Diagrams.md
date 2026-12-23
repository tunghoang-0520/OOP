# Sơ đồ Trạng thái (State Diagrams — State Guards Thực tế)

> Đồng bộ 1–1 với `Enums.cs`, `BaseDocument.EnsureStatus(...)`, `Invoice.cs`, và `DrugBatch.cs`.

## STATE-01: Vòng đời Chứng từ Hóa đơn (`DocumentStatus`) [TV2 / Shared]

```mermaid
stateDiagram-v2
    [*] --> Draft : new Invoice(...) [Status = Draft]

    Draft --> Draft : AddLineItem() / RemoveLineItem() / ApplyDiscount()
    Draft --> Completed : Complete(earnedPoints) [BR08: Subtotal - Discount = Total]
    Draft --> Cancelled : Cancel(actorRole, reason) [State Guard]

    Completed --> Cancelled : Cancel(Admin, <= 24h, không có ReturnReceipt active) [BR09]
    Cancelled --> [*] : Khóa vĩnh viễn (cấm hủy lần 2 / cấm sửa dòng)
```

### Quy tắc Guard trên `Invoice`
- Chỉ cho phép `AddLineItem` / `RemoveLineItem` / `ApplyDiscount` khi `Status == Draft`.
- Chuyển `Completed → Cancelled` bắt buộc thỏa đồng thời: `Role == Admin`, thời gian hủy `<= 24 giờ` (cấu hình được qua `InvoiceCancelWindowHours`), và **không còn phiếu đổi/trả hoạt động**.
- Thao tác sai trạng thái ném `InvalidStateTransitionException` từ `BaseDocument.EnsureStatus(...)`.

## STATE-02: Vòng đời Lô thuốc (`BatchStatus`) [TV1]

```mermaid
stateDiagram-v2
    [*] --> Active : ImportReceipt.Approve() [InitialQuantity > 0, Expiry > Mfg]

    Active --> Active : DeductStock(qty < QuantityOnHand) [BR03]
    Active --> Depleted : DeductStock(qty == QuantityOnHand) [Qty = 0]
    Depleted --> Active : RestoreStock(qty > 0) [Hủy HD / Đổi trả nguyên vẹn]

    Active --> Expired : IsExpiredAt(saleDate) [ExpiryDate <= saleDate]
    Active --> Disposed : DisposalReceipt.Approve() [Hủy / Thu hồi]
    Expired --> Disposed : DisposalReceipt.Approve() [Xuất hủy lô hết hạn]

    Disposed --> [*] : Chặn vĩnh viễn DeductStock / Xuất bán
```

### Quy tắc Guard trên `DrugBatch`
- `DeductStock(qty, saleDate)` chặn đứng lô `Expired` hoặc `Disposed`; nếu lô `Active` nhưng đã quá hạn tại thời điểm bán sẽ tự chuyển `Expired` và ném `BusinessRuleException` (BR03).
- `RestoreStock(qty)` chỉ hoàn tồn khi không vượt quá `InitialQuantity`; nếu lô đang `Depleted` sẽ khôi phục về `Active`.
- `CanCancelImport()` chỉ trả về `true` khi `Status == Active` và `QuantityOnHand == InitialQuantity`.

