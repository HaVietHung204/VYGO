# 5. Sơ đồ dữ liệu

## 5.1. Phân cấp đa chợ

`to_chuc` (đơn vị vận hành) → `cho` → `khu_vuc` → `gian_hang` → `san_pham_quay`. Một người có thể có nhiều vai trò ở nhiều chợ. PostgreSQL bật bảo mật mức dòng (RLS) theo `cho_id` làm lớp chặn thứ hai, phòng khi mã nguồn quên lọc.

## 5.2. Sơ đồ thực thể: danh mục, người, quầy

```mermaid
erDiagram
  TO_CHUC ||--o{ CHO : van_hanh
  CHO ||--o{ KHU_VUC : gom
  KHU_VUC ||--o{ GIAN_HANG : gom
  CHO ||--o{ VI_TRI : dinh_nghia
  VI_TRI ||--o| GIAN_HANG : dat_tai
  NGUOI_DUNG ||--o{ VAI_TRO_CHO : duoc_gan
  CHO ||--o{ VAI_TRO_CHO : trong
  NGUOI_DUNG ||--o| HO_SO_NGUOI_BAN : co
  HO_SO_NGUOI_BAN ||--o{ GIAN_HANG : so_huu
  GIAN_HANG ||--o{ NHAN_VIEN_QUAY : co
  DANH_MUC ||--o{ SAN_PHAM_CHUAN : phan_loai
  SAN_PHAM_CHUAN ||--o{ SAN_PHAM_QUAY : duoc_ban_o
  GIAN_HANG ||--o{ SAN_PHAM_QUAY : ban
  SAN_PHAM_QUAY ||--o{ LICH_SU_GIA : ghi
  SAN_PHAM_QUAY ||--o{ BIEN_DONG_TON : ghi
  MON_AN ||--o{ DINH_LUONG : can
  SAN_PHAM_CHUAN ||--o{ DINH_LUONG : la
```

`SAN_PHAM_CHUAN` (cà chua, thịt ba chỉ…) là chìa khóa: AI, tìm kiếm và so sánh giữa các quầy đều dựa trên danh mục chuẩn, còn mỗi quầy chỉ khai giá và tình trạng của mình.

## 5.3. Sơ đồ thực thể: đơn hàng, tập kết, thiết bị

```mermaid
erDiagram
  DANH_SACH ||--o{ DONG_DANH_SACH : gom
  DANH_SACH ||--o| DON_TONG : tao_ra
  DON_TONG ||--o{ DON_QUAY : chia_thanh
  GIAN_HANG ||--o{ DON_QUAY : nhan
  DON_QUAY ||--o{ DONG_DON : gom
  DONG_DANH_SACH ||--o{ DONG_DON : dap_ung
  DON_QUAY ||--o{ THANH_TOAN : duoc_tra
  THANH_TOAN ||--o{ HOAN_TIEN : co
  DON_TONG ||--o{ MA_QR : phat_hanh
  MA_QR ||--o{ LAN_QUET : ghi
  DON_TONG ||--o{ KIEN : dong_thanh
  KIEN ||--o{ BAN_GIAO : qua
  VI_TRI ||--o{ BAN_GIAO : tai
  KIEN ||--o{ NHIEM_VU : di_chuyen_boi
  THIET_BI ||--o{ NHIEM_VU : thuc_hien
  THIET_BI ||--o{ SO_DO : gui
  THIET_BI ||--o{ SU_CO : phat_sinh
  DON_QUAY ||--o{ DANH_GIA : nhan
```

## 5.4. Bảng chính và trường quan trọng

| Nhóm | Bảng | Trường quan trọng |
|---|---|---|
| Người dùng | `nguoi_dung` | id, so_dien_thoai (mã hóa), ten_goi, trang_thai |
| | `dong_y_du_lieu` | nguoi_dung_id, muc_dich, phien_ban, luc_dong_y, luc_rut |
| Quyền | `vai_tro_cho` | nguoi_dung_id, cho_id, khu_vuc_id, vai_tro |
| Người bán | `ho_so_nguoi_ban` | loai (hộ/cá nhân/DN), ma_so_thue, trang_thai_xac_thuc, tham_chieu_xac_thuc |
| Quầy | `gian_hang` | cho_id, khu_vuc_id, vi_tri_id, ma_quay, nganh_hang, gio_mo, trang_thai |
| Sản phẩm | `san_pham_chuan` | ten, ten_khac[], don_vi_goc, he_so_quy_doi, nhom_bao_quan, vector |
| | `san_pham_quay` | gian_hang_id, san_pham_chuan_id, gia, don_vi, gia_het_han_luc, muc_ton |
| Đơn tổng | `don_tong` | cho_id, nguoi_mua_id (có thể trống), hinh_thuc_nhan, tong_du_kien, tong_thuc_te, trang_thai |
| Đơn quầy | `don_quay` | don_tong_id, gian_hang_id, tt_chuan_bi, tt_thanh_toan, tt_nhan, phien_ban |
| Dòng đơn | `dong_don` | sl_du_kien, sl_thuc_te, gia_du_kien, gia_thuc_te, thanh_tien, thay_the_cho_id, ly_do |
| Thanh toán | `thanh_toan` | phuong_thuc, so_tien, ma_tham_chieu, trang_thai, nguon_xac_nhan |
| QR | `ma_qr` | loai, bam_token, het_han, so_lan_toi_da, thu_hoi_luc |
| Tập kết | `kien`, `ban_giao` | nhom_nhiet, vi_tri_id, tu_nguoi, den_nguoi, luc |
| Giao nhận | `chuyen_giao` | doi_tac, phi, bang_chung |
| Thiết bị, robot | `thiet_bi` | loai, model, so_seri, vi_tri_id, phien_ban_pm, lan_cuoi_thay |
| | `nhiem_vu` | kien_id, tu_vi_tri, den_vi_tri, ben_thuc_hien, trang_thai |
| Nhật ký | `nhat_ky` | ai, lam_gi, doi_tuong, truoc, sau, luc, ip |
| Dữ liệu AI | `phien_ai` | loai, phien_ban_prompt, dau_vao_an_danh, dau_ra, chi_phi, danh_gia |

**Quy ước:** tiền là số nguyên đồng; khối lượng là số nguyên gam; thời gian lưu UTC; không xóa cứng dữ liệu giao dịch; giá trên `dong_don` là bản chụp, không tham chiếu giá hiện hành.

## 5.5. Dữ liệu thời gian thực và lịch sử

| Dữ liệu | Đồng bộ | Lưu lịch sử | Thời hạn đề xuất* |
|---|---|---|---|
| Trạng thái đơn quầy, dòng đơn | Thời gian thực (dưới 2 giây) | Có, đủ các bước | 5 năm |
| Còn/hết hàng, giá | Dưới 10 giây | Giá: có; mức tồn: có | 2 năm, sau đó gộp theo ngày |
| Thanh toán | Thời gian thực | Có, không sửa | Theo luật kế toán |
| Vị trí kiện, nhiệm vụ | Thời gian thực | Có | 1 năm |
| Vị trí robot | 1–5 lần/giây, chỉ trong hệ robot | Chỉ sự kiện | 90 ngày |
| Nhiệt độ | 1–5 phút | Có | 1 năm |
| Trạng thái thiết bị | 60 giây | Chỉ khi thay đổi | 1 năm |
| Sản phẩm chuẩn, món ăn, bản đồ | Khi có thay đổi | Theo phiên bản | Vô hạn |
| Nhật ký truy cập | Không | Có | 1–2 năm |
| Hội thoại AI | Không | Bản ẩn danh | 90 ngày |

\* Thời hạn lưu là đề xuất kỹ thuật. Thời hạn tối thiểu theo Luật Thương mại điện tử, kế toán và thuế **cần luật sư xác nhận**.

## 5.6. Khối lượng dữ liệu ước tính

1.000 đơn/ngày × 8 dòng × khoảng 1 KB kèm sự kiện ≈ 8 MB/ngày, tức khoảng 3 GB/năm. Ảnh sản phẩm 5.000 ảnh × 200 KB = 1 GB. Một chợ không cần giải pháp dữ liệu lớn.
