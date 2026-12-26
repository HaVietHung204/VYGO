# 1. Tổng quan và tầm nhìn dự án

## 1.1. Bài toán

Chợ truyền thống mạnh ở hàng tươi, giá linh hoạt và quan hệ quen biết. Chợ yếu ở bốn điểm mà phần mềm giải quyết được: người mua không biết trước chợ có gì và giá bao nhiêu; phải đi nhiều quầy để đủ một bữa ăn; tiểu thương không có công cụ nhận đơn trước; ban quản lý điều hành bằng sổ sách.

Các mô hình "chợ 4.0" đã làm ở nhiều địa phương chủ yếu dừng ở thanh toán QR. Số liệu công bố thường là số điểm chấp nhận QR, chưa thấy số liệu về doanh thu hay thu nhập của tiểu thương [T03]. Khoảng trống của dự án này là phần **trước** thanh toán: ăn gì, mua gì, mua ở quầy nào, và gom hàng từ nhiều quầy vào một đơn.

## 1.2. Bối cảnh quy mô

| Dữ kiện | Giá trị | Ý nghĩa với thiết kế |
|---|---|---|
| Số chợ cả nước | Hơn 8.000 [T01] | Dư địa nhân rộng lớn, nhưng rất phân mảnh |
| Chợ hạng 3 (dưới 200 điểm kinh doanh) | Khoảng 86% [T01] | Phiên bản mạng lưới phải chạy được ở chợ nhỏ, không băng chuyền, không robot |
| Chợ hạng 1 (trên 400 điểm) và đầu mối | Dưới 1% [T01] | Đây là nhóm duy nhất có khả năng cần GĐ4–5 |
| Người cao tuổi dùng smartphone | 92–96% trong hai khảo sát đô thị nhỏ, nhưng kỹ năng số thấp [T04] | Có máy không đồng nghĩa dùng được app; vẫn cần kiosk và người hỗ trợ |

Hệ quả: **giá trị lõi của hệ sinh thái nằm ở phần mềm và quy trình GĐ1–3.** GĐ4–5 là lựa chọn cho số ít chợ lớn, không phải đích đến bắt buộc của mọi chợ.

## 1.3. Tầm nhìn theo ba chặng

| Chặng | Thời gian | Kết quả cần đạt | Thước đo chính |
|---|---|---|---|
| Ngắn hạn (GĐ1–2) | 0–12 tháng | Một chợ dùng thật; tiểu thương quen xác nhận đơn bằng điện thoại | Tỷ lệ đơn hoàn tất; số quầy hoạt động hằng tuần; tỷ lệ khách quay lại sau 4 tuần |
| Trung hạn (GĐ3, mở đầu GĐ6) | 12–30 tháng | Điểm tập kết đạt hòa vốn vận hành; bộ triển khai chuẩn cho chợ thứ 2–5 | Chi phí xử lý mỗi đơn; đơn đủ và đúng; số ngày để mở một chợ mới |
| Dài hạn (GĐ4–6) | Từ tháng 24 | Mạng lưới nhiều chợ; tự động hóa ở nơi đủ sản lượng; dữ liệu nhu cầu giúp giảm hàng bỏ | Số chợ có lãi vận hành; giờ công mỗi đơn; tỷ lệ hàng hủy |

## 1.4. Nguyên tắc thiết kế

1. **Quy trình trước, máy móc sau.** Không tự động hóa một quy trình chưa chạy ổn bằng tay.
2. **Điện thoại sẵn có của tiểu thương là thiết bị chính.** Cân thông minh, máy in, PDA đều là tùy chọn.
3. **Chạy được khi mất mạng.** Việc bán hàng tại quầy không bao giờ phải dừng vì hệ thống.
4. **AI đề xuất, con người quyết định.** AI không tự đặt đơn, đổi giá hay cam kết thay người bán.
5. **Dữ liệu kinh doanh của tiểu thương thuộc về tiểu thương.** Ban quản lý chỉ thấy số liệu tổng hợp.
6. **Đa chợ từ ngày đầu trong dữ liệu, một chợ trong vận hành.** Mọi bảng nghiệp vụ gắn với chợ, nhưng chưa dựng hạ tầng nhiều chợ khi chưa cần.
7. **Mỗi giai đoạn có cổng quyết định.** Không đạt chỉ số thì dừng hoặc sửa, không mua thiết bị của giai đoạn sau.

## 1.5. Giả định nền của tài liệu

Chưa có chợ cụ thể nào được khảo sát. Mọi thiết kế dưới đây dùng **chợ giả định**: chợ hạng 2, khoảng 250 điểm kinh doanh, 4.000–5.000 m², đô thị, có điện 3 pha tới ban quản lý, lối đi 1,2–2 m, 40–60 quầy tham gia thí điểm. Các con số này phải được thay bằng kết quả khảo sát (biểu mẫu ở Mục 14.1).

## 1.6. Phạm vi

| Trong phạm vi | Ngoài phạm vi hiện tại |
|---|---|
| Nền tảng, app, website, dữ liệu, AI và phần cứng riêng của dự án | Tích hợp vào thương hiệu hoặc website có sẵn |
| Hàng thực phẩm và tiêu dùng thiết yếu tại chợ | Thuốc, rượu bia, động vật hoang dã và hàng cấm |
| Đặt hàng, gom đơn, nhận tại quầy hoặc tập trung | Giao tận nhà (thiết kế sẵn dữ liệu, chỉ mở sau GĐ3) |
| Thanh toán trực tiếp cho người bán ở GĐ1 | Ví điện tử riêng, cho vay, giữ hộ tiền |
