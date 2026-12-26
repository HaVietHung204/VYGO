# 7. Danh sách ứng dụng, phần mềm và so sánh công nghệ

## 7.1. Các nền tảng cần xây dựng

| Nền tảng | Người dùng | Hình thức | Tự làm hay thuê | Giai đoạn |
|---|---|---|---|---|
| Website giới thiệu, cổng dịch vụ | Công chúng, đối tác | Web tĩnh | Tự làm, 1–2 tuần | 1 |
| Ứng dụng người mua | Người mua | Web cài được (PWA) ở GĐ1; bản Android/iOS ở GĐ2 | Tự sở hữu | 1–2 |
| Ứng dụng người bán | Tiểu thương | Android và iOS chung một mã nguồn | Tự sở hữu | 1 |
| Ứng dụng nhân viên | Vận hành | Chung mã nguồn với app người bán | Tự sở hữu | 1 (bảo trì), 3 |
| Phần mềm kiosk | Người mua | Web khóa toàn màn hình | Tự sở hữu | 1 |
| Website quản trị | Ban quản lý, vận hành | Web | Tự sở hữu | 1 |
| Máy chủ, API, cơ sở dữ liệu | – | Khối đơn chia module | Tự sở hữu | 1 |
| Quản lý đơn, sản phẩm | – | Module | Tự sở hữu | 1 |
| Cổng AI | – | Module gọi API ngoài | Tự sở hữu lớp trung gian; thuê mô hình | 1 |
| Thanh toán | – | Module nối đối tác | Thuê đối tác được cấp phép | 2 |
| Quản lý kho, tập kết | Vận hành | Module | Tự sở hữu | 3 |
| Nền tảng IoT | – | EMQX hoặc Mosquitto + gateway | Mã nguồn mở + tự viết trình điều khiển | 3 |
| Quản lý robot | Vận hành | Lớp tích hợp | Dùng phần mềm hãng | 5 |
| Dashboard phân tích | Nội bộ | Metabase | Mã nguồn mở | 1–2 |

**Vì sao người mua dùng web trước?** Khách quét mã ở cổng chợ là dùng được ngay, không phải cài. Thông báo đẩy trên iPhone chỉ hoạt động khi khách thêm web vào màn hình chính, nên GĐ1 dùng Zalo để bù. Nếu chủ đầu tư muốn có app trên kho ứng dụng ngay từ GĐ1, thêm khoảng 25–35 người-ngày (quyết định Q3).

**Zalo Mini App** là kênh bổ sung đáng xét ở GĐ2. Nguồn thứ cấp cho biết Zalo không thu phí nền tảng, nhưng Mini App có hiển thị giá và thanh toán phải dùng Checkout SDK [G04]. Không nên dùng làm kênh duy nhất vì phụ thuộc chính sách bên thứ ba.

## 7.2. So sánh công nghệ

Cột "Tuyển tại VN" và "Độ khó" là đánh giá chuyên môn của tài liệu, không phải số liệu khảo sát.

| Lớp | Lựa chọn | Ưu | Nhược | Chi phí | Độ khó | Tuyển tại VN | Kết luận |
|---|---|---|---|---|---|---|---|
| Web | **React + Next.js** | Dùng chung kiến thức với app | Đổi phiên bản nhanh | 0 | TB | Dễ | **Chọn** |
| | Vue + Nuxt | Dễ học | Không chung mã với app | 0 | Thấp | Khá dễ | Thay thế tốt |
| | Angular | Chặt chẽ | Nặng cho đội nhỏ | 0 | Cao | TB | Không |
| Di động | **React Native (Expo)** | Chung TypeScript, cập nhật nhanh | Cần mã gốc cho BLE đặc thù | 0 | TB | Dễ | **Chọn** |
| | Flutter | Giao diện mượt, đồng nhất | Thêm ngôn ngữ Dart | 0 | TB | Dễ | Ngang ngửa nếu đội đã biết |
| | Native hai nền | Tối ưu nhất | Gần gấp đôi công | 0 | Cao | TB | Không |
| Máy chủ | **NestJS (TypeScript)** | Một ngôn ngữ toàn dự án, chia module rõ | Tính toán nặng kém | 0 | TB | Dễ | **Chọn** |
| | Java Spring Boot | Bền, chuẩn doanh nghiệp | Nhiều mã hơn | 0 | Cao | Dễ | Chọn nếu đội mạnh Java |
| | .NET | Hiệu năng tốt | Ít chung với web | 0 | TB | Dễ | Thay thế |
| | Laravel | Nhanh, rẻ | Thời gian thực, hàng đợi cần ghép thêm | 0 | Thấp | Rất dễ | Phương án tiết kiệm |
| CSDL | **PostgreSQL** | Giao dịch, bản đồ, vector, RLS trong một | Cần người biết tối ưu | 0 hoặc thuê | TB | Dễ | **Chọn** |
| | MySQL | Phổ biến | Yếu hơn về bản đồ, vector | 0 | Thấp | Rất dễ | Thay thế |
| | MongoDB | Linh hoạt | Đơn hàng nhiều quan hệ, không hợp | 0 | TB | Dễ | Không |
| Bộ đệm | **Redis/Valkey** | Nhanh, phổ biến | Thêm một dịch vụ | Thấp | Thấp | Dễ | **Chọn**, có thể hoãn |
| Hàng đợi | **pg-boss trên PostgreSQL** | Không thêm hạ tầng, cùng giao dịch | Giới hạn vài trăm việc/giây | 0 | Thấp | Dễ | **GĐ1–3** |
| | RabbitMQ | Chín, dễ vận hành | Thêm máy chủ | Thấp | TB | TB | Khi tách dịch vụ |
| | Kafka | Lưu lượng rất lớn | Quá mức cần thiết | Cao | Cao | Khó | Chỉ GĐ6 nếu đo thấy cần |
| Cloud | **Nhà cung cấp trong nước** | Độ trễ thấp, dữ liệu ở Việt Nam, hóa đơn VND | Ít dịch vụ quản lý sẵn | TB | TB | Dễ | **Chọn** |
| | AWS, Google Cloud | Nhiều dịch vụ | Chuyển dữ liệu ra nước ngoài | TB–cao | Cao | TB | Dùng cho AI, sao lưu đã mã hóa |
| Cổng API | **Nginx/Caddy + giới hạn tần suất trong ứng dụng** | Đủ dùng, rẻ | Ít tính năng cho đối tác | 0 | Thấp | Dễ | **GĐ1–5** |
| | Kong, APISIX | Quản lý đối tác | Thêm vận hành | 0–cao | TB | TB | GĐ6 |
| Xác thực | **Better Auth/Passport trong ứng dụng** | Đơn giản, chủ động dữ liệu | Tự chịu trách nhiệm bảo mật | 0 | TB | Dễ | **Chọn** |
| | Keycloak | Đủ chuẩn SSO | Nặng | 0 | Cao | TB | GĐ6 |
| | Firebase Auth | Nhanh | SMS đắt, dữ liệu ở nước ngoài | Theo lượt | Thấp | Dễ | Không |
| Thông báo | **FCM/APNs + Zalo + SMS** | Phủ rộng, tối ưu chi phí | Ba nơi tích hợp | Theo tin | TB | Dễ | **Chọn** |
| Nhật ký | **Loki** hoặc dịch vụ cloud | Nhẹ | Tìm kiếm kém hơn ELK | Thấp | Thấp | TB | **Chọn** |
| Giám sát | **Grafana + Prometheus + Sentry** | Chuẩn, có gói miễn phí | Cần thiết lập ban đầu | Thấp | TB | Dễ | **Chọn** |
| Triển khai | **Docker Compose** trên 2 máy chủ | Dễ hiểu | Mở rộng tay | 0 | Thấp | Dễ | **GĐ1–3** |
| | Kubernetes | Tự co giãn | Quá phức tạp cho một chợ | Cao | Cao | TB | GĐ6 |
| CI/CD | **GitHub Actions** hoặc GitLab CI | Có sẵn | – | Thấp | Thấp | Dễ | **Chọn** |
| Mô hình AI | **API ngoài qua cổng nội bộ** | Không cần GPU, chất lượng cao | Phụ thuộc nhà cung cấp | Theo lượt | Thấp | Dễ | **Chọn** |
| | Tự chạy mô hình mở | Dữ liệu ở trong nước | GPU, nhân sự | Cao | Cao | Khó | Chỉ khi bắt buộc |
| Thị giác máy | **API trước, ONNX tại biên sau** | Đi từng bước | Phải gán nhãn | Thấp→TB | TB | TB | **Chọn** |

## 7.3. Hạ tầng cloud khởi đầu

| Thành phần | GĐ1–2 | GĐ3–5 | GĐ6 |
|---|---|---|---|
| Ứng dụng | 1 máy 4 vCPU/8 GB + 1 máy thử nghiệm nhỏ | 2 máy 4 vCPU/8 GB sau cân bằng tải | Cụm từ 6 máy, tự co giãn |
| Cơ sở dữ liệu | Máy riêng 4 vCPU/8 GB, sao lưu liên tục | Bản chính + bản dự phòng | Bản chính + 2 bản sao đọc |
| Lưu ảnh | 100 GB | 500 GB | Vài TB + CDN |
| Sao lưu | Hằng ngày + nhật ký 15 phút, một bản khác nhà cung cấp | Như GĐ1, thử khôi phục hằng quý | Khác vùng địa lý |

Giá máy 4 vCPU/8 GB: khoảng tham khảo 0,5–1,2 triệu đồng/tháng từ một bài viết của nhà bán [G01]. **Chưa có bảng giá xác thực** của Viettel, VNG, FPT hay BizFly trong đợt tra cứu này; cần xin báo giá ba nơi.

## 7.4. Phần mềm mua, thuê và tự phát triển

| Tự sở hữu (lợi thế cạnh tranh) | Thuê hoặc dùng sẵn |
|---|---|
| Đơn nhiều quầy, danh sách mở, quy trình QR | Thanh toán, hóa đơn điện tử, chữ ký số |
| Danh mục chuẩn, bộ món, định lượng | Mô hình ngôn ngữ, nhận dạng tiếng nói |
| App người bán chế độ nhanh | Tin nhắn, email, push |
| Quy trình điểm tập kết | Điều hướng robot, lập trình PLC (thuê, nhưng nhận bàn giao mã nguồn) |
| Dữ liệu giao dịch, bản đồ chợ | Giám sát, quản lý thiết bị, chăm sóc khách hàng |
