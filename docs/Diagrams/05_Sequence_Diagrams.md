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
    participant HR as IKhoHoaDon
    participant CUS as KhachHang
    participant EB as ITrucSuKienNhaThuoc

    C->>F: HoanTatBanHang(yeuCau)
    F->>DA: ChonVaKiemTraKhuyenMai(_boChonChienLuoc, yeuCau.MaChienLuocGiamGia, ngayBan)
    DA->>DR: ChonChienLuoc(maChienLuocGiamGia)
    DR-->>DA: IChienLuocGiamGiaStrategy
    DA-->>F: (IChienLuocGiamGiaStrategy, KhuyenMai?)
    F->>F: ThucThiGiaoDichBanHang(...)
    F->>U: BatDauGiaoDich()
    F->>F: PhanBoVaThemDongHoaDon(...)
    loop Với mỗi dòng thuốc đặt mua
        F->>IS: PhanBoVaTruKhoFefo(idThuoc, tongSoLuong, ngayBan, _donViCongViec)
        IS->>FA: PhanBo(idThuoc, soLuong, ngayBan, loDuocPhepBan, ngayBan, chienLuocXuatKho, soNgayKhoaCanHan)
        FA->>DB: TruTonKho(soLuongLay, ngayBan, thoiDiemHieuLuc)
        FA-->>IS: IReadOnlyList~KetQuaPhanBoLo~
        IS-->>F: phanBoLo
        F->>INV: ThemDongChiTiet(lo.IdThuoc, lo.IdLoThuoc, lo.SoLuongPhanBo, donGiaCoSoHieuLuc, lo.GiaVonLichSu, ngayBan)
    end
    F->>DA: ApDungGiamGiaHoaDon(yeuCau, hoaDon, khachHang, chienLuocGiamGia, banDoThuoc, _nguoiDungHienTai, _cungCapCauHinh, ngayBan)
    DA->>INV: ApDungSoTienGiam(soTienGiam, maChienLuoc, ngayBan)
    opt Khách hàng thành viên
        F->>CUS: TichDiem(hoaDon.TongThanhToan, ngayBan, soTienTrenMotDiemTichLuy)
    end
    F->>INV: HoanTat(diemTichLuyNhanDuoc, ngayBan)
    F->>HR: ThemMoi(hoaDon, _donViCongViec)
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
    participant RR as IKhoPhieuDoiTra
    participant U as DonViCongViecSql
    participant IS as IDichVuKho (TV2)
    participant DB as LoThuoc
    participant KR as IKhoKhachHang
    participant CUS as KhachHang
    participant EB as ITrucSuKienNhaThuoc

    C->>S: TaoVaHoanTatDoiTra(yeuCau)
    S->>R: new PhieuDoiTra(...)
    S->>R: DamBaoTrongThoiHanDoiTra(hoaDonGoc.NgayLap, soNgayChoPhepDoiTra)
    S->>R: ThemDongChiTiet(idThuoc, idLoThuoc, soLuongTra, donGiaHoan, hoanTonVeKho, ngayDoiTra)
    S->>U: BatDauGiaoDich()
    S->>R: HoanTat(ngayDoiTra)
    S->>RR: ThemMoi(phieuDoiTra, _donViCongViec)
    opt danhSachHoanTon.Count > 0 (HoanTonVeKho = true — Hàng nguyên vẹn)
        S->>IS: HoanTonLoThuoc(danhSachHoanTon, _donViCongViec)
        IS->>DB: HoanTonKho(tongSoLuong, thoiDiemHienTai)
    end
    opt danhSachHangLoi.Count > 0 (HoanTonVeKho = false — Hàng lỗi)
        S->>IS: GhiNhanHangLoiChoXuatHuy(phieuDoiTra.MaPhieuDoiTra, danhSachHangLoi, idNguoiThucHien, ngayDoiTra, _donViCongViec)
    end
    opt Khách hàng thành viên & TongTienHoan > 0
        S->>KR: LayTheoId(hoaDonGoc.IdKhachHang, _donViCongViec)
        S->>CUS: TruDiem(soDiemCanTru, ngayDoiTra)
        S->>KR: CapNhatDiemVaHang(khachHang.Id, khachHang.DiemTichLuy, khachHang.HangKhachHang, ngayDoiTra, _donViCongViec)
    end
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
    participant PR as IKhoPhieuNhap
    participant IR as PhieuNhap
    participant BR as IKhoLoThuoc
    participant SR as IKhoNhaCungCap
    participant SUP as NhaCungCap
    participant EB as ITrucSuKienNhaThuoc

    C->>S: DuyetPhieuNhap(idPhieuNhap, thoiDiemHienTai)
    S->>U: BatDauGiaoDich()
    S->>PR: LayTheoId(idPhieuNhap, _donViCongViec)
    PR-->>S: phieuNhap
    S->>SR: LayTheoId(phieuNhap.IdNhaCungCap, _donViCongViec)
    SR-->>S: nhaCungCap
    S->>IR: DuyetPhieu(thoiDiemHieuLuc)
    IR-->>S: IReadOnlyList~LoThuoc~ cacLoMoiTao
    S->>PR: CapNhat(phieuNhap, _donViCongViec)
    loop Với mỗi lô thuốc mới
        S->>BR: Them(lo, _donViCongViec)
    end
    opt phieuNhap.SoTienTangCongNo > 0
        S->>SUP: TangCongNo(tienTangCongNo, thoiDiemHieuLuc)
        S->>SR: CapNhat(nhaCungCap, _donViCongViec)
    end
    alt Thành công
        S->>U: XacNhanGiaoDich()
        S->>EB: PhatSuKien(SuKienTonKhoThayDoi)
        S-->>C: cacLoMoiTao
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
    participant SR as IKhoNhaCungCap
    participant SUP as NhaCungCap
    participant PAY as PhieuThanhToanCongNo
    participant PR as IKhoPhieuThanhToanCongNo

    C->>S: ThanhToanCongNoNcc(maPhieuThanhToan, idNhaCungCap, soTienThanhToan, phuongThucThanhToan)
    S->>PAY: new PhieuThanhToanCongNo(..., trangThai: Nhap)
    S->>U: BatDauGiaoDich()
    S->>SR: LayTheoId(idNhaCungCap, _donViCongViec)
    SR-->>S: nhaCungCap
    alt Số tiền hợp lệ & NCC còn hoạt động
        S->>PAY: HoanTat(nhaCungCap.CongNoHienTai, ngayHieuLuc)
        S->>PR: Them(phieu, _donViCongViec)
        S->>SUP: GiamCongNo(soTienThanhToan, ngayHieuLuc)
        S->>SR: CapNhat(nhaCungCap, _donViCongViec)
        S->>U: XacNhanGiaoDich()
        S-->>C: phieu (HoanTat)
    else Vượt công nợ / NCC ngừng hợp tác / SQL lỗi
        S->>U: HoanTacGiaoDich()
        S-->>C: throw NgoaiLeQuyTacNghiepVu / NgoaiLeDuLieuKhongHopLe
    end
```
