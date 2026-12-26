# 16. Bảng nhân sự và đơn vị triển khai

## 16.1. Vị trí theo giai đoạn (phương án Tiêu chuẩn)

Đơn vị: số người tương đương toàn thời gian. TN = thuê ngoài.

| Vị trí | GĐ1 | GĐ2 | GĐ3 | GĐ4 | GĐ5 | GĐ6 | Cần ngay? | Nguồn |
|---|---|---|---|---|---|---|---|---|
| Quản lý sản phẩm (kiêm chủ dự án) | 1 | 1 | 1 | 1 | 1 | 2 | **Ngay** | Nội bộ, không thuê ngoài |
| Phân tích nghiệp vụ | 0,5 | 0,5 | 0,5 | 0,5 | 0,5 | 1 | **Ngay** | Nội bộ hoặc TN |
| Kiến trúc sư phần mềm | 0,3 | 0,2 | 0,3 | 0,3 | 0,3 | 1 | **Ngay**, bán thời gian | Cố vấn độc lập với công ty phần mềm |
| Lập trình máy chủ | 1,5 | 1,5 | 1,5 | 0,5 | 1 | 2 | **Ngay** | TN → chuyển nội bộ |
| Lập trình web | 1 | 1 | 0,5 | 0,3 | 0,3 | 1 | **Ngay** | TN → nội bộ |
| Lập trình di động | 1 | 1 | 1 | 0,2 | 0,3 | 1 | **Ngay** | TN → nội bộ |
| Kỹ sư AI | 0,3 | 0,3 | 0,3 | 0,3 | 0,2 | 1 | Bán thời gian | TN; nội bộ ở GĐ6 |
| Thiết kế UI/UX | 0,5 | 0,5 | 0,2 | 0,1 | 0,1 | 0,5 | **Ngay** | TN |
| DevOps | 0,2 | 0,2 | 0,3 | 0,3 | 0,3 | 1 | Bán thời gian | TN |
| Kiểm thử | 0,7 | 0,7 | 0,7 | 0,3 | 0,5 | 1 | **Ngay** | TN → nội bộ |
| Kỹ sư IoT | 0 | 0 | 0,5 | 0,5 | 0,3 | 1 | Từ GĐ3 | TN |
| Kỹ sư tự động hóa | 0 | 0 | 0 | 1 | 0,2 | 0,5 | Từ GĐ4 | Nhà tích hợp |
| Kỹ sư robot | 0 | 0 | 0 | 0 | 0,5 | 0,5 | Từ GĐ5 | Hãng, nhà phân phối |
| Triển khai tại chợ | 2 | 2 | 1 | 1 | 1 | 8 | **Ngay** | Nội bộ |
| Hỗ trợ tiểu thương, khách | 1 | 1 | 2 | 2 | 2 | 8 | **Ngay** | Nội bộ, ưu tiên người trong chợ |
| Nhân viên tập kết | 0 | 0 | 5 | 5 | 5 | 45 | Từ GĐ3 | Nội bộ, có ca |
| Quản lý ca | 0 | 0 | 1 | 1 | 1 | 10 | Từ GĐ3 | Nội bộ |
| Kỹ thuật bảo trì | 0 | 0 | 0,5 | 1 | 1,5 | 5 | Từ GĐ3 | Nội bộ + hợp đồng bảo trì |
| Pháp lý, kế toán | 0,2 | 0,2 | 0,2 | 0,2 | 0,2 | 1 | **Ngay** | TN |

**Vị trí quan trọng nhất ở GĐ1 không phải lập trình viên mà là hai nhân viên triển khai tại chợ.** Họ quyết định tiểu thương có dùng hay không.

## 16.2. So sánh cách triển khai

| | A. Thuê trọn gói | B. Tự xây đội từ đầu | C. Kết hợp (**khuyến nghị**) |
|---|---|---|---|
| Cách làm | Một công ty làm hết | Tuyển 6–8 người | Nội bộ giữ sản phẩm, vận hành, một kỹ sư chính; công ty phần mềm làm GĐ1 theo mốc 2 tuần |
| Thời gian bắt đầu | 3–6 tuần | 2–4 tháng | 4–6 tuần |
| Chi phí GĐ1 | Trung bình | Cao, có quỹ lương cố định | Trung bình |
| Rủi ro chính | Lệ thuộc, khó đổi hướng | Tuyển sai, chậm | Phải quản lý bàn giao |
| Sở hữu tri thức | Thấp | Cao | Cao nếu hợp đồng đúng |
| Hợp khi | Phạm vi rất rõ | Đã có vốn dài hạn | Phạm vi còn phải học từ thực tế |

## 16.3. Điều khoản bắt buộc với công ty phần mềm

1. Mã nguồn nằm trong kho của chủ đầu tư từ ngày đầu; chủ đầu tư sở hữu toàn bộ.
2. Tài khoản cloud, tên miền, kho ứng dụng, Zalo đứng tên chủ đầu tư.
3. Thanh toán theo mốc chạy được, có giữ lại 10% tới 60 ngày sau nghiệm thu.
4. Bản demo hai tuần một lần, dùng dữ liệu thật của chợ.
5. Có kiểm thử tự động cho tiền, trạng thái đơn và phân quyền.
6. Bàn giao: tài liệu API, sơ đồ dữ liệu, hướng dẫn triển khai, hai tuần chuyển giao. Đội khác phải dựng lại được hệ thống từ tài liệu.
7. Thỏa thuận xử lý dữ liệu cá nhân và bảo mật thông tin.

**Câu hỏi chọn nhà thầu:** cho xem sản phẩm có nhiều người bán đang chạy; ai là người trực tiếp viết mã; cách họ chống thu tiền hai lần; cách app chạy khi mất mạng.
