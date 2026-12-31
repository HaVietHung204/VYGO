# Kế hoạch sản phẩm: ý tưởng và thứ tự làm

Phần mềm chạy trên cân, cho người bán và khách ở chợ truyền thống. Mỗi đợt kết thúc bằng bản chạy được, có kiểm thử.
Trạng thái: **Xong**, **Đang làm**, **Chưa làm**, **Chờ** (cần thứ bên ngoài phần mềm).

## Đã có

- Quản lý chợ, quầy, sản phẩm, giá, tồn kho. API cho app sau này.
- Màn hình cân: số cân, chọn món, hóa đơn, QR chuyển khoản, bán, hủy.
- AI nhận ra món bằng camera, học theo từng quầy. AI đọc ảnh và câu nói để gợi ý bữa ăn.
- Nói thay cho gõ. Đơn gộp nhiều quầy.

## Đợt 1: Cân thật và chống nhầm

| Việc | Xong khi | Trạng thái |
|---|---|---|
| Chống cân nhầm món | Camera chắc chắn là món khác thì cân hỏi lại; người bán vẫn giữ món thì hóa đơn ghi lại | Xong |
| Cân đọc to | Đọc tên món, số cân, tiền bằng tiếng Việt; bật tắt được | Xong; chưa nghe thử giọng trên Windows |
| Chương trình đọc cân thật | Đọc cổng COM, mất kết nối thì chặn bán, có cân giả qua cổng COM để thử | Xong với cân giả |
| Thử với cân thật | Khớp số trên mặt cân ở nhiều mức, rút dây thì báo ngay | Chờ: cân có RS232/USB và tài liệu giao thức |

## Đợt 2: Dùng được cả ngày ở chợ

| Việc | Xong khi | Trạng thái |
|---|---|---|
| Bán khi mất mạng | Hóa đơn lưu tại cân, có mạng thì tự gửi, không trùng, không mất | Xong |
| Báo cáo chủ quầy | Doanh thu, lãi gộp, món bán chạy, hao hụt theo ngày, tuần, tháng | Xong |
| In phiếu và tem | In từ màn hình cân: tên món, số cân, giá, mã QR | Xong phần mềm; chưa thử với máy in thật |
| Sao lưu | Tự sao lưu hằng ngày, có lệnh khôi phục đã thử | Xong; chưa thử trên Windows |

## Đợt 3: AI giúp người bán

| Việc | Xong khi | Trạng thái |
|---|---|---|
| Ra lệnh bằng giọng | "Cà chua, hai lăm nghìn" thì chọn món và đặt giá, người bán xác nhận | Xong; mới đo bằng giọng máy đọc, cần thử giọng thật ở chợ |
| Quầy mới nhận ra món ngay | Dùng chung ảnh đã học theo danh mục chuẩn, quầy đồng ý mới chia sẻ | Xong; cần đo lại bằng ảnh chợ thật |
| Nhắc giảm giá cuối ngày | Gợi ý theo tồn kho và ghi nhận dập héo, người bán quyết định | Xong; mức giảm là quy tắc đặt trước |
| Dự báo nên nhập bao nhiêu | Sai số đo được, tốt hơn lấy trung bình cùng thứ trong tuần | Chờ: vài tuần dữ liệu bán thật |

## Đợt 4: Triển khai nhiều quầy

| Việc | Xong khi | Trạng thái |
|---|---|---|
| Tự biết tiền đã về | Giao dịch khớp đúng hóa đơn thì tự xác nhận | Chờ: chọn dịch vụ báo có và mở tài khoản |
| Tự cập nhật nhiều cân | Cân tự nhận bản mới, lỗi thì quay về bản cũ | Xong; chưa thử trên Windows |
| App điện thoại | Dùng lại thư viện giao diện `ChoThongMinh.Ui` | Đã viết cho Android, dựng được APK. Máy ảo đã mở đúng màn hình nối máy chủ. Phần sau đó (đăng nhập, bán hàng, micro, camera) chưa thử trong app, cần điện thoại thật |

## Đợt 5: Đem đi trình diễn

| Việc | Xong khi | Trạng thái |
|---|---|---|
| Chế độ trình diễn | Một lần bấm là có chợ mẫu, số liệu tới hôm nay, không lẫn dữ liệu thật | Xong |
| Bộ cài cho Windows | Bấm đúp là cài được máy chủ hoặc máy cân, cài đè và gỡ không mất dữ liệu | Xong; mới thử bằng Wine, chưa thử trên Windows thật |
| Bộ đo AI | Từ thư mục ảnh ra tỷ lệ đúng, sai và tốc độ | Xong; cần ảnh hàng thật ở chợ |

## Đợt 6: An toàn trước khi cho nhiều quầy dùng

| Việc | Xong khi | Trạng thái |
|---|---|---|
| HTTPS trong mạng chợ | Máy khác dùng được camera, micro, bán khi mất mạng; mật khẩu được mã hóa | Xong với Chromium trên Linux; chưa thử máy chủ Windows, Android, iPhone |
| Rà soát bảo mật | Mọi địa chỉ API từ chối người lạ, có bài kiểm thử giữ điều đó | Tự rà xong; trước khi bán rộng nên thuê bên ngoài kiểm tra |
| Thử tải | Nhiều cân cùng bán không chậm, không sai sổ | 100 cân, 100 khách trên máy 4 nhân CPU: sổ khớp, 95% lượt lưu hóa đơn dưới 0,4 giây, nhận món dưới 1 giây. Chưa thử nhiều cân cùng hỏi trợ lý AI và nói |

Còn để lại, cần quyết định sau:

- App điện thoại vẫn nối được bằng `http` trong mạng nội bộ, khi đó mật khẩu không được mã hóa. Bật `Https:Only` để cấm, sau khi đã thử app với chứng chỉ trên điện thoại thật.
- Ai biết số điện thoại của người bán có thể cố nhập sai để khóa đăng nhập 15 phút. Máy đang đăng nhập không bị ảnh hưởng.
- Đăng ký chưa xác minh số điện thoại, vì chưa có dịch vụ tin nhắn.

## Cần hỏi trước khi bán cho chợ thật

- **Đo lường:** cân dùng để mua bán có thể phải kiểm định. Nên mua cân đã kiểm định rồi nối vào, không tự chế phần đo. Hỏi cơ quan đo lường địa phương.
- **Hóa đơn điện tử:** hỏi cơ quan thuế xem hộ kinh doanh ở chợ có phải xuất hóa đơn từ máy tính tiền không.
- **Hình ảnh và giọng nói:** hiện chỉ xử lý trên máy, không lưu ảnh chụp trên cân và tiếng nói. Nếu sau này lưu thì phải xin phép người dùng.

## Hỏi người bán cân trước khi mua

1. Cân có cổng RS232 hoặc USB và tự gửi số cân ra máy tính không?
2. Có tài liệu giao thức không: tốc độ, kiểu khung dữ liệu, dấu hiệu "số đã đứng"?
3. Có giấy kiểm định không, và nối máy tính có ảnh hưởng tem kiểm định không?
