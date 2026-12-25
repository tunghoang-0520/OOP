# Sơ đồ Trạng thái (State Diagrams — State Guards Thực tế)

> Đồng bộ 1–1 với `CacLietKe.cs`, `ChungTuCoSo.DamBaoTrangThai(...)`, `HoaDon.cs`, và `LoThuoc.cs`.

## STATE-01: Vòng đời Chứng từ Hóa đơn (`TrangThaiChungTu`) [TV1 / Shared]

```mermaid
stateDiagram-v2
    [*] --> Nhap : new HoaDon(...) [TrangThai = Nhap]

    Nhap --> Nhap : ThemDongChiTiet() / XoaDongChiTiet() / ApDungGiamGia() / ApDungSoTienGiam()
    Nhap --> HoanTat : HoanTat(diemThuong, thoiDiemHienTai) [BR08: TamTinh - SoTienGiam = TongThanhToan]
    Nhap --> DaHuy : Huy(vaiTroThucHien, idNguoiThucHien, thoiDiemHuy, lyDo) [QuanTriVien / DuocSi]

    HoanTat --> DaHuy : Huy(QuanTriVien, <= 24h, khong co PhieuDoiTra hieu luc) [BR09]
    DaHuy --> [*] : Khoa vinh vien (cam huy lan 2 / cam sua dong)
```

### Quy tắc Guard trên `HoaDon`
- Chỉ cho phép `ThemDongChiTiet` / `XoaDongChiTiet` / `ApDungGiamGia` / `ApDungSoTienGiam` khi `TrangThai == Nhap`.
- Chuyển `HoanTat → DaHuy` bắt buộc thỏa đồng thời: `VaiTro == QuanTriVien`, thời gian hủy `<= 24 giờ` (cấu hình qua `SoGioChoPhepHuyHoaDon`), và **không còn phiếu đổi/trả hoạt động**.
- Thao tác sai trạng thái ném `NgoaiLeChuyenTrangThaiKhongHopLe` từ `ChungTuCoSo.DamBaoTrangThai(...)`.

## STATE-02: Vòng đời Lô thuốc (`TrangThaiLoThuoc`) [TV2]

```mermaid
stateDiagram-v2
    [*] --> DangBan : PhieuNhap.DuyetPhieu() [SoLuongNhapBanDau > 0, HanSuDung > NgaySanXuat]

    DangBan --> DangBan : TruTonKho(soLuong < SoLuongTon, ngayBan) [BR03]
    DangBan --> HetTon : TruTonKho(soLuong == SoLuongTon, ngayBan) [SoLuongTon = 0]
    HetTon --> DangBan : HoanTonKho(soLuong > 0) [Huy HD / Doi tra nguyen ven]

    DangBan --> HetHan : TruTonKho() / DanhDauHetHan() [HanSuDung <= ngayBan]
    DangBan --> DaHuy : XuatHuyTonKho() / DanhDauHuyDoPhieuNhap() [SoLuongTon = 0]
    HetHan --> DaHuy : XuatHuyTonKho() [PhieuXuatHuy.DuyetPhieu(), SoLuongTon = 0]

    DaHuy --> [*] : Chan vinh vien TruTonKho / HoanTonKho
```

### Quy tắc Guard trên `LoThuoc`
- `TruTonKho(soLuong, ngayBan)` chặn đứng lô `HetHan` hoặc `DaHuy` (ném `NgoaiLeChuyenTrangThaiKhongHopLe`); nếu lô `DangBan` nhưng đã quá hạn tại thời điểm bán sẽ tự chuyển `HetHan` và ném `NgoaiLeQuyTacNghiepVu` (BR03).
- `HoanTonKho(soLuong)` chặn lô `DaHuy` (`NgoaiLeChuyenTrangThaiKhongHopLe`) và chỉ hoàn tồn khi không vượt quá `SoLuongNhapBanDau` (`NgoaiLeQuyTacNghiepVu`, BR05); nếu lô đang `HetTon` sẽ khôi phục về `DangBan`.
- `CoTheHuyPhieuNhap()` chỉ trả về `true` khi `TrangThai == DangBan` và `SoLuongTon == SoLuongNhapBanDau`.
