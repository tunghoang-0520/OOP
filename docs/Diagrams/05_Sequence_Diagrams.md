# Sơ đồ Tuần tự (Sequence Diagrams — 4 Luồng Nghiệp vụ Trọng tâm)

> Khớp chính xác 100% Call Stack thực tế trong C# (phục vụ đặt Breakpoint kiểm chứng tiêu chí **4.2**):
> - `SEQ-01` **[Liên PH TV1 → TV2]**: Bán thuốc POS & Trừ kho FEFO (`ThanhToanFacade.HoanTatBanHang`)
> - `SEQ-02` **[Liên PH TV1 → TV2]**: Đổi / Trả hàng & Hoàn kho (`DichVuDoiTra.TaoVaHoanTatDoiTra`)
> - `SEQ-03` **[TV2]**: Duyệt Phiếu Nhập kho & Sinh Lô (`DichVuNhapKho.DuyetPhieuNhap`)
> - `SEQ-04` **[TV2]**: Thanh toán Công nợ Nhà cung cấp (`DichVuCongNoNcc.ThanhToanCongNoNcc`)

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

    C->>F: HoanTatBanHang(yeuCau)
    F->>DA: ChonVaKiemTraKhuyenMai(_boChonChienLuoc, maChienLuoc, ngayBan)
    DA->>DR: ChonChienLuoc(maChienLuoc)
    DR-->>DA: IChienLuocGiamGiaStrategy
    DA-->>F: (IChienLuocGiamGiaStrategy, KhuyenMai?)
    F->>F: ThucThiGiaoDichBanHang(...)
    F->>U: BatDauGiaoDich()
    F->>F: PhanBoVaThemDongHoaDon(...)
    loop Với mỗi dòng thuốc đặt mua
        F->>IS: PhanBoVaTruKhoFefo(idThuoc, soLuong, ngayBan, donViCongViec)
        IS->>FA: PhanBo(idThuoc, soLuong, ngayBan, loDuocPhepBan)
        FA->>DB: TruTonKho(soLuongPhanBo, ngayBan)
        FA-->>IS: IReadOnlyList~KetQuaPhanBoLo~
        IS-->>F: danhSachPhanBoLo
        F->>INV: ThemDongChiTiet(idThuoc, idLoThuoc, soLuong, donGiaBanLichSu, giaVonLichSu, ngayBan)
    end
    F->>DA: ApDungGiamGiaHoaDon(yeuCau, hoaDon, khachHang, chienLuocGiamGia, ...)
    DA->>INV: ApDungGiamGia(soTienGiam, maChienLuoc, ngayBan)
    opt Khách hàng thành viên
        F->>CUS: TichDiem(hoaDon.TongThanhToan, ngayBan, ...)
    end
    F->>INV: HoanTat(diemTichLuyNhanDuoc, ngayBan)
    alt Thành công toàn bộ bước
        F->>U: XacNhanGiaoDich()
        F->>EB: PhatSuKien(SuKienHoaDonHoanTat)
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

    C->>S: TaoVaHoanTatDoiTra(yeuCau)
    S->>R: new PhieuDoiTra(...)
    S->>R: DamBaoTrongThoiHanDoiTra(ngayLapHoaDonGoc)
    S->>R: ThemDongChiTiet(idThuoc, idLoThuoc, soLuongTra, donGiaHoanLichSu, hoanTonVeKho)
    S->>U: BatDauGiaoDich()
    alt HoanTonVeKho = true (Hàng nguyên vẹn)
        S->>IS: HoanTonLoThuoc(danhSachLo, donViCongViec)
        IS->>DB: HoanTonKho(soLuong, thoiDiemHienTai)
    else HoanTonVeKho = false (Hàng lỗi)
        S->>IS: GhiNhanHangLoiChoXuatHuy(...)
    end
    S->>R: HoanTat(ngayDoiTra)
    alt Thành công
        S->>U: XacNhanGiaoDich()
        S->>EB: PhatSuKien(SuKienPhieuDoiTraHoanTat)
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
    participant S as DichVuNhapKho
    participant U as DonViCongViecSql
    participant IR as PhieuNhap
    participant BR as IKhoLoThuoc
    participant SUP as NhaCungCap
    participant EB as ITrucSuKienNhaThuoc

    C->>S: DuyetPhieuNhap(idPhieuNhap, thoiDiemHienTai)
    S->>U: BatDauGiaoDich()
    S->>IR: DuyetPhieu(thoiDiemHienTai)
    IR-->>S: IReadOnlyList~LoThuoc~ danhSachLoMoi
    loop Với mỗi lô thuốc mới
        S->>BR: Them(loThuoc, donViCongViec)
    end
    opt SoTienTangCongNo > 0
        S->>SUP: TangCongNo(soTienTang, thoiDiemHienTai)
    end
    alt Thành công
        S->>U: XacNhanGiaoDich()
        S->>EB: PhatSuKien(SuKienTonKhoThayDoi)
        S-->>C: danhSachLoMoi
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
    participant S as DichVuCongNoNcc
    participant U as DonViCongViecSql
    participant SUP as NhaCungCap
    participant PAY as PhieuThanhToanCongNo

    C->>S: ThanhToanCongNoNcc(maPhieuThanhToan, idNhaCungCap, soTien, phuongThuc)
    S->>PAY: new PhieuThanhToanCongNo(..., TrangThai = Nhap)
    S->>U: BatDauGiaoDich()
    S->>SUP: LayTheoId(idNhaCungCap, donViCongViec)
    alt Số tiền hợp lệ & NCC còn hoạt động
        S->>PAY: HoanTat(nhaCungCap.CongNoHienTai, ngayThanhToan)
        S->>SUP: GiamCongNo(soTienThanhToan, ngayThanhToan)
        S->>U: XacNhanGiaoDich()
        S-->>C: PhieuThanhToanCongNo (HoanTat)
    else Vượt công nợ / NCC ngừng hợp tác / SQL lỗi
        S->>U: HoanTacGiaoDich()
        S-->>C: throw NgoaiLeQuyTacNghiepVu
    end
```
