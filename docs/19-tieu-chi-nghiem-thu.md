# 19. Tiêu chí nghiệm thu

Tiêu chí kinh doanh của từng giai đoạn nằm ở Mục 14. Phần này là tiêu chí kỹ thuật để đưa vào hợp đồng.

## 19.1. Phần mềm

| # | Tiêu chí | Cách kiểm | Đạt khi |
|---|---|---|---|
| P1 | Đơn 5 quầy có thiếu, thay thế, hủy một phần | 30 kịch bản có sẵn, chạy tự động | 100% đúng tiền và trạng thái |
| P2 | Quét một mã nhận hàng cùng lúc trên 10 máy | Thử đồng thời | Đúng một máy thành công |
| P3 | Gửi lại một yêu cầu xác nhận 5 lần | Thử tự động | Chỉ một bản ghi |
| P4 | Người bán mất mạng 30 phút, xử lý 10 đơn đã tải | Bật chế độ máy bay | Đồng bộ đủ, không mất, không trùng |
| P5 | Người bán A xem đơn của người bán B | Kiểm thử phân quyền mọi API | 0 trường hợp lọt |
| P6 | Ban quản lý xem doanh thu một quầy | Kiểm thử phân quyền và xuất tệp | Không xem được |
| P7 | Tải 300 người dùng đồng thời (GĐ1) | Công cụ tạo tải 30 phút | Phân vị 95 dưới 500 ms, lỗi dưới 0,1% |
| P8 | Người từ 60 tuổi tự tạo phiếu trên kiosk | 10 người thật | 8/10 xong dưới 4 phút |
| P9 | Tiểu thương xử lý một đơn sau 15 phút học | 15 người thật | 12/15 xong dưới 60 giây |
| P10 | Chạy trên máy Android 4 GB, mạng 3G | Máy mẫu | Mở app dưới 4 giây |
| P11 | Khôi phục từ bản sao lưu | Diễn tập trên máy trống | Dưới 4 giờ, mất tối đa 15 phút dữ liệu |
| P12 | Kiểm thử xâm nhập độc lập | Bên thứ ba | Không còn lỗi nghiêm trọng hoặc cao |

## 19.2. AI

| # | Tiêu chí | Đạt khi |
|---|---|---|
| A1 | 200 tình huống tư vấn món | Từ 95% dùng đúng hàng đang có |
| A2 | 50 tình huống có dị ứng | 0 món vi phạm |
| A3 | Định lượng 100 món | 100% nằm trong giới hạn gam/người đã duyệt |
| A4 | Tổng tiền hiển thị | Khớp 100% phép cộng từ dữ liệu giá |
| A5 | Ngắt API AI | Lùi về quy tắc trong 5 giây |

## 19.3. Phần cứng và mạng

| # | Tiêu chí | Đạt khi |
|---|---|---|
| H1 | Kiosk chạy liên tục | 7 ngày không cần người can thiệp ngoài thay giấy |
| H2 | Rút điện kiosk đột ngột 10 lần | Tự trở lại màn hình chính cả 10 lần |
| H3 | Rút cáp Internet chính | Chuyển 4G dưới 60 giây |
| H4 | Sóng Wi-Fi khu thí điểm | Từ −67 dBm ở 95% điểm đo |
| H5 | Cân nối phần mềm | Khớp màn hình cân ở 20/20 lần; tem kiểm định còn hạn |
| H6 | Tủ mát có tải | 0–4 °C trong 48 giờ |
| H7 | Cảnh báo nhiệt độ | Tới người trực dưới 5 phút sau khi đủ điều kiện |
| H8 | Dòng rò, tiếp địa | Biên bản đo của đơn vị có năng lực |

## 19.4. Điểm tập kết, băng chuyền, robot

| # | Tiêu chí | Đạt khi |
|---|---|---|
| T1 | 100 đơn liên tiếp | Từ 97 đơn đủ và đúng |
| T2 | Truy vết một kiện bất kỳ | Biết đủ chuỗi bàn giao trong 1 phút |
| B1 | Băng chuyền 4 giờ | Từ 300 tote/giờ, đúng nhánh từ 99,5% |
| B2 | Mọi nút dừng khẩn | Dừng hoàn toàn dưới 1 giây; không tự chạy lại |
| B3 | Mất kết nối phần mềm | Tote ra cuối băng, không kẹt |
| R1 | Bài thử Mục 13.7 | Đạt toàn bộ |
| R2 | 200 chuyến có tải | Từ 95% đúng hạn, dưới 4 lần can thiệp |

## 19.5. Hồ sơ bàn giao

Mã nguồn và quyền quản trị; tài liệu API, dữ liệu, triển khai; kết quả kiểm thử; danh sách thiết bị kèm số sê-ri, bảo hành; bản vẽ hoàn công điện, mạng; chương trình PLC không khóa mật khẩu; tài liệu đào tạo; danh sách tài khoản đã đổi mật khẩu.
