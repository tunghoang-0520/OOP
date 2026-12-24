# Sơ đồ Trạng thái (State Diagrams — State Guards Thực tế)

> Đồng bộ 1–1 với `CacLietKe.cs`, `ChungTuCoSo.EnsureStatus(...)`, `HoaDon.cs`, và `LoThuoc.cs`.

## STATE-01: Vòng đời Chứng từ Hóa đơn (`TrangThaiChungTu`) [TV1 / Shared]

```mermaid
stateDiagram-v2
    [*] --> Nhap : new HoaDon(...) [TrangThai = Nhap]

    Nhap --> Nhap : AddLineItem() / RemoveLineItem() / ApplyDiscount()
    Nhap --> HoanTat : Complete(earnedPoints) [BR08: TamTinh - SoTienGiam = TongThanhToan]
    Nhap --> DaHuy : Cancel(actorRole, reason) [State Guard]

    HoanTat --> DaHuy : Cancel(QuanTriVien, <= 24h, khong co PhieuDoiTra active) [BR09]
    DaHuy --> [*] : Khoa vinh vien (cam huy lan 2 / cam sua dong)
```

### Quy tắc Guard trên `HoaDon`
- Chỉ cho phép `AddLineItem` / `RemoveLineItem` / `ApplyDiscount` khi `TrangThai == Nhap`.
- Chuyển `HoanTat → DaHuy` bắt buộc thỏa đồng thời: `VaiTro == QuanTriVien`, thời gian hủy `<= 24 giờ` (cấu hình qua `InvoiceCancelWindowHours`), và **không còn phiếu đổi/trả hoạt động**.
- Thao tác sai trạng thái ném `NgoaiLeChuyenTrangThaiKhongHopLe` từ `ChungTuCoSo.EnsureStatus(...)`.

## STATE-02: Vòng đời Lô thuốc (`TrangThaiLoThuoc`) [TV2]

```mermaid
stateDiagram-v2
    [*] --> DangBan : PhieuNhap.Approve() [SoLuongNhapBanDau > 0, HanSuDung > NgaySanXuat]

    DangBan --> DangBan : TruTonKho(qty < SoLuongTon) [BR03]
    DangBan --> HetTon : TruTonKho(qty == SoLuongTon) [Qty = 0]
    HetTon --> DangBan : HoanTonKho(qty > 0) [Huy HD / Doi tra nguyen ven]

    DangBan --> HetHan : IsExpiredAt(saleDate) [HanSuDung <= saleDate]
    DangBan --> DaHuy : PhieuXuatHuy.Approve() [Huy / Thu hoi]
    HetHan --> DaHuy : PhieuXuatHuy.Approve() [Xuat huy lo het han]

    DaHuy --> [*] : Chan vinh vien TruTonKho / Xuat ban
```

### Quy tắc Guard trên `LoThuoc`
- `TruTonKho(qty, saleDate)` chặn đứng lô `HetHan` hoặc `DaHuy`; nếu lô `DangBan` nhưng đã quá hạn tại thời điểm bán sẽ tự chuyển `HetHan` và ném `NgoaiLeQuyTacNghiepVu` (BR03).
- `HoanTonKho(qty)` chỉ hoàn tồn khi không vượt quá `SoLuongNhapBanDau`; nếu lô đang `HetTon` sẽ khôi phục về `DangBan`.
- `CanCancelImport()` chỉ trả về `true` khi `TrangThai == DangBan` và `SoLuongTon == SoLuongNhapBanDau`.
