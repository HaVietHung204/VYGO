# 14. Lộ trình 6 giai đoạn

| Giai đoạn | Thời gian | Cổng hoặc điều kiện | Đầu tư TK / TC / MR (triệu đồng) |
|---|---|---|---|
| GĐ1. Nền tảng, thử nghiệm | 6 tháng | Cổng 1: 40 quầy, 30% khách quay lại | 994 / 2.251 / 4.478 |
| GĐ2. Hoàn thiện trải nghiệm | 5 tháng | Cổng 2: 60 đơn/ngày, đối soát khớp 100% | 1.056 / 2.294 / 4.631 |
| GĐ3. Điểm tập kết, IoT | 5 tháng | Cổng 3: 150 đơn/ngày, 97% đủ và đúng | 946 / 2.073 / 4.298 |
| GĐ4. Tự động hóa | 8 tháng | Chỉ khi từ 650 đơn/ngày | 341 / 1.574 / 3.381 |
| GĐ5. Robot | 8 tháng | Chỉ khi lối đi đạt và thuê thử thành công | 737 / 1.683 / 4.794 |
| GĐ6. Mạng lưới | 12 tháng | Có thể bắt đầu ngay sau GĐ3 | 2.390 / 9.222 / 36.249 |

GĐ4 và GĐ5 **không phải điều kiện** của GĐ6. Sau GĐ3, chủ đầu tư chọn hướng theo số liệu.

## 14.1. Giai đoạn 0: Khảo sát và pháp lý (6–8 tuần, trước khi lập trình)

| Việc | Kết quả |
|---|---|
| Đo mặt bằng: chiều rộng từng lối, nền, dốc, điện, nước, sóng 4G | Bản vẽ và bảng lối đi |
| Phỏng vấn 30 người mua, 30 tiểu thương, ban quản lý | Danh sách vấn đề xếp hạng |
| Đếm khách theo giờ trong 7 ngày | Nhu cầu nền |
| Kiểm kê điện thoại, cân, tài khoản ngân hàng, giấy tờ của tiểu thương | Tỷ lệ tham gia được ngay |
| Thử bằng giấy và Zalo với 10 quầy, 20 khách trong 2 tuần | Bằng chứng nhu cầu trước khi viết phần mềm |
| Thỏa thuận với ban quản lý, tư vấn luật, chuẩn bị hồ sơ đăng ký nền tảng | Đủ điều kiện vận hành |

**Biểu mẫu đo thực địa** (điền cho từng chợ ứng viên):

| Mục | Giả định trong tài liệu | Số đo thật | Nếu lệch thì ảnh hưởng |
|---|---|---|---|
| Số điểm kinh doanh đang hoạt động | 250 | | Doanh thu tiềm năng, số nhân viên triển khai |
| Diện tích sàn | 4.000–5.000 m² | | Số điểm phát Wi-Fi |
| Lối đi hẹp nhất, lối chính | 1,2 m / 2 m | | Robot, xe đẩy, tuyến gom |
| Chênh mặt sàn, độ dốc, chỗ đọng nước | Chưa biết | | Xe đẩy, robot |
| Khách mỗi giờ, giờ cao điểm | Chưa biết | | Kiosk, ca nhân viên |
| Công suất điện còn trống, có 3 pha không | Chưa biết | | Tủ lạnh, GĐ4 |
| Sóng 4G ba nhà mạng trong nhà lồng | Chưa biết | | Khả năng dùng app |
| Chỗ trống có mái, gần cổng và nước | 25–60 m² | | GĐ3 |
| Tỷ lệ quầy có smartphone | Chưa biết | | Số máy hỗ trợ |
| Tỷ lệ quầy có cân còn kiểm định | Chưa biết | | Chi phí cân |

**Cổng 0:** từ 40 quầy ký tham gia; từ 50% khách thử nói sẽ dùng lại; ban quản lý ký thỏa thuận; luật sư xác nhận mô hình. Chi phí giai đoạn này nằm trong ngân sách GĐ1 (phân tích và pháp lý).

## 14.2. Giai đoạn 1: Nền tảng cơ bản và thử nghiệm một chợ

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Chứng minh khách và tiểu thương thật sự dùng luồng AI → danh sách → QR → quầy trong ít nhất 8 tuần. |
| 2. Danh sách chức năng | M01–M05, M06 cơ bản, M07 sơ đồ tĩnh, M08–M13, M14 ghi nhận tiền trả trực tiếp, M15, M16 phản ánh, M17–M18 cơ bản, M21 kiosk. |
| 3. Kiến trúc phần mềm | Khối đơn, PostgreSQL, web người mua, app người bán, kiosk, quản trị. Một máy chủ ứng dụng, một máy cơ sở dữ liệu. |
| 4. Danh sách phần cứng | Kiosk, máy in, UPS, Wi-Fi, router, điện thoại hỗ trợ, vài cân RS232 để thử. Phần mềm thuê: cloud, tin nhắn, API AI, tên miền, tài khoản kho ứng dụng. |
| 5. Số lượng (Tiêu chuẩn) | 2 kiosk, 8 điện thoại hỗ trợ, 8 điểm Wi-Fi, 3 cân thử. Phương án Tiết kiệm không mua kiosk, chỉ dùng điện thoại và bàn hỗ trợ. Đầy đủ ở Mục 8.8. |
| 6. Cấu hình | Kiosk: màn 32", mini PC N100/8 GB, in 80 mm, đọc 2D. Máy chủ 4 vCPU/8 GB. Chi tiết Mục 7.3, 8.2, 8.4. |
| 7. Nhân sự (Tiêu chuẩn) | 2 triển khai, 1 hỗ trợ, quản lý sản phẩm; đội lập trình khoảng 5–6 người tương đương. Xem Mục 16.1. |
| 8. Thời gian | 6 tháng, gồm chạy thử |
| 9. Ngân sách | 994 / 2.251 / 4.478 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 62 / 143 / 280 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | Cổng 0 đạt; nền tảng được Bộ Công Thương xác nhận đăng ký trước khi mở cho công chúng [L01]; quy trình xác thực người bán sẵn sàng [L02]. |
| 12. Điều kiện nghiệm thu | 40 quầy hoạt động hằng tuần; 300 khách dùng; từ 85% đơn hoàn tất; từ 30% khách quay lại sau 4 tuần; người bán xử lý một đơn dưới 60 giây; 0 lỗi nghiêm trọng về tiền. |
| 13. Rủi ro | Tiểu thương không cập nhật giá; khách chỉ dùng thử; đăng ký pháp lý kéo dài. |
| 14. Mở rộng sang giai đoạn sau | Giữ các hợp đồng tích hợp ở Mục 4.4; ghi đủ sự kiện để GĐ2–3 dùng lại. |
| Phần mềm mua hoặc thuê | Cloud, API AI, tin nhắn Zalo và SMS, bản đồ đường đi, giám sát lỗi, tài khoản kho ứng dụng (Apple 99 USD/năm, Google 25 USD một lần), chữ ký số. |
| Phần mềm phải tự phát triển | Đơn nhiều quầy, danh sách mở, QR, app người bán chế độ nhanh, danh mục chuẩn, bộ món và định lượng, web quản trị, giao diện kiosk. |
| Thiết bị phải mua | Kiosk (0–1 chiếc đầu tiên), UPS, router, Wi-Fi khu thí điểm, điện thoại cho mượn, bảng mã QR. |
| Thiết bị tận dụng | Điện thoại và cân của tiểu thương, máy tính và Internet của ban quản lý, điện thoại của khách. |

## 14.3. Giai đoạn 2: Hoàn thiện trải nghiệm

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Tăng tần suất dùng và cho phép đặt trước, trả trong ứng dụng. |
| 2. Danh sách chức năng | Bản đồ có thứ tự ghé quầy, tìm kiếm nâng cao, giọng nói, đặt trước, thanh toán qua đối tác, thống kê, đánh giá, khuyến mãi, thông báo đa kênh, thực đơn nhiều ngày, kết nối thử đơn vị giao nhận. |
| 3. Kiến trúc phần mềm | Thêm module thanh toán và đối soát, bản app Android/iOS cho người mua, tìm kiếm vector, bản sao cơ sở dữ liệu. |
| 4. Danh sách phần cứng | Thêm kiosk ở cổng thứ hai, cân RS232 cho quầy bán nhiều, điện thoại hỗ trợ. |
| 5. Số lượng (Tiêu chuẩn) | 1 kiosk, 5 điện thoại, 4 điểm Wi-Fi, 5 cân. Đầy đủ ở Mục 8.8. |
| 6. Cấu hình | Như GĐ1; thêm bản sao cơ sở dữ liệu 4 vCPU/8 GB (Mục 7.3). |
| 7. Nhân sự (Tiêu chuẩn) | 2 triển khai, 1 hỗ trợ; đội lập trình khoảng 5–6 người. Xem Mục 16.1. |
| 8. Thời gian | 5 tháng, gồm chạy thử |
| 9. Ngân sách | 1.056 / 2.294 / 4.631 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 115 / 228 / 398 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | GĐ1 nghiệm thu đạt; có ý kiến luật sư về dòng tiền, khấu trừ thuế và hóa đơn. |
| 12. Điều kiện nghiệm thu | 60 đơn/ngày trong 4 tuần liền; từ 25% là đơn đặt trước; đối soát tiền khớp 100%; hoàn tiền dưới 24 giờ; điểm hài lòng từ 4,2/5. |
| 13. Rủi ro | Khấu trừ thuế làm tiểu thương ngại; khuyến mãi tạo nhu cầu ảo. |
| 14. Mở rộng sang giai đoạn sau | Đo tỷ lệ khách hỏi "có gom sẵn giúp không" và thử gom tay 10 đơn/ngày trước khi xây GĐ3. |

## 14.4. Giai đoạn 3: Điểm tập kết và IoT

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Khách nhận một lần cho mọi quầy, hàng đủ, đúng và còn tươi. |
| 2. Danh sách chức năng | M19, M20 đầy đủ, M21 IoT, quản lý ca, khung giờ, tote, kiểm hàng, đóng gói, giám sát nhiệt, tối ưu tuyến gom, đơn định kỳ. |
| 3. Kiến trúc phần mềm | Thêm gateway biên, MQTT, app nhân viên, màn hình gọi số, hai máy chủ ứng dụng. |
| 4. Danh sách phần cứng | Kệ, bàn inox, cân, máy in tem, đầu quét, tủ mát, tủ đông, bộ ghi nhiệt, camera, tote, xe đẩy, UPS, cải tạo mặt bằng. |
| 5. Số lượng (Tiêu chuẩn) | 8 kệ, 4 bàn, 3 cân, 2 máy in tem, 150 tote, 5 xe đẩy, 1 tủ mát 1.400 lít, 1 tủ đông, 8 camera. Đầy đủ ở Mục 8.8. |
| 6. Cấu hình | Cân 30 kg RS232; tem 203 dpi; tủ mát 0–4 °C; gateway 4 cổng RS232; camera 4 MP, lưu 15–30 ngày (Mục 8.2, 11). |
| 7. Nhân sự (Tiêu chuẩn) | 5 tập kết, 1 quản lý ca, 1 triển khai, 2 hỗ trợ, 0,5 bảo trì; thêm kỹ sư IoT bán thời gian. Xem Mục 16.1. |
| 8. Thời gian | 5 tháng, gồm chạy thử |
| 9. Ngân sách | 946 / 2.073 / 4.298 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 170 / 362 / 656 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | GĐ2 đạt; có mặt bằng từ 45 m² (20 m² nếu Tiết kiệm); quy trình an toàn thực phẩm được duyệt; gom tay thử đạt 30 đơn/ngày. |
| 12. Điều kiện nghiệm thu | 150 đơn/ngày trong 4 tuần; từ 97% đơn đủ và đúng; từ 95% sẵn sàng đúng khung; nhiệt độ đạt 99% thời gian; chi phí trực tiếp mỗi đơn giảm ba tháng liên tiếp. |
| 13. Rủi ro | Sản lượng thấp nên lỗ vận hành; hàng tươi giảm chất lượng; thiếu người giờ sớm. |
| 14. Mở rộng sang giai đoạn sau | Mã tote, ô kệ và "nhiệm vụ di chuyển" dùng nguyên cho băng chuyền và robot; bộ tài liệu này là mẫu cho chợ mới. |

## 14.5. Giai đoạn 4: Tự động hóa

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Tăng năng suất phân loại khi con người đã là điểm nghẽn. |
| 2. Danh sách chức năng | Phân loại theo nhánh, cân kiểm tự động, đọc mã cố định, bảng điều khiển, bảo trì theo giờ chạy. |
| 3. Kiến trúc phần mềm | Gateway biên nối PLC; tách dịch vụ thiết bị khỏi khối chính. |
| 4. Danh sách phần cứng | Con lăn, băng tải, chia nhánh, đầu đọc mã, cân động, PLC, biến tần, tủ điện, thiết bị an toàn. Phương án Tiết kiệm chỉ có con lăn và bàn quét. |
| 5. Số lượng (Tiêu chuẩn) | 15 m băng tải, 10 m con lăn, 3 nhánh, 1 đầu đọc, 1 cân động, 1 PLC. Đầy đủ ở Mục 8.8. |
| 6. Cấu hình | Khổ băng 500 mm, 0,3–0,5 m/s, tote 600 × 400 mm tối đa 20 kg, PLC có Modbus TCP hoặc OPC UA (Mục 12.4–12.5). |
| 7. Nhân sự (Tiêu chuẩn) | Như GĐ3, bảo trì 1 người; nhà tích hợp tự động hóa. Xem Mục 16.1. |
| 8. Thời gian | 8 tháng, gồm chạy thử |
| 9. Ngân sách | 341 / 1.574 / 3.381 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 213 / 399 / 745 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | Từ 650 đơn/ngày trong 8 tuần (200 cho phương án Tiết kiệm); đã đo giờ công từng bước; mặt bằng ổn định ít nhất 5 năm; điện 3 pha. |
| 12. Điều kiện nghiệm thu | Chạy thử tại xưởng và tại chỗ; từ 300 tote/giờ trong 4 giờ; phân loại đúng từ 99,5%; dừng khẩn đạt mọi điểm; năng suất mỗi người tăng từ 30%. |
| 13. Rủi ro | Đầu tư sớm khi thiếu sản lượng; ẩm và nước làm hỏng thiết bị; phụ thuộc nhà tích hợp. |
| 14. Mở rộng sang giai đoạn sau | Điểm đầu và cuối băng tải là trạm có mã, robot có thể ghé. |

## 14.6. Giai đoạn 5: Robot

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Giảm quãng đường mang vác trên tuyến lặp lại, an toàn với người. |
| 2. Danh sách chức năng | Phân việc người/robot, giám sát đội, bản đồ, vùng cấm, trạm sạc, chuyển lái tay, nhật ký sự cố. |
| 3. Kiến trúc phần mềm | Lớp tích hợp với phần mềm đội robot của hãng; bộ phân việc. |
| 4. Danh sách phần cứng | Robot chở hàng, trạm sạc, Wi-Fi bổ sung, gờ dốc, vạch và biển báo. |
| 5. Số lượng (Tiêu chuẩn) | 2 robot 150 kg, 1 khu sạc, 5 điểm Wi-Fi thêm. Đầy đủ ở Mục 8.8. |
| 6. Cấu hình | Tải 150 kg, 0,5–0,6 m/s khi có khách, pin từ 6 giờ có tải, có API nhiệm vụ (Mục 13.5). |
| 7. Nhân sự (Tiêu chuẩn) | Như GĐ4, bảo trì 1,5 người; kỹ sư của hãng robot. Xem Mục 16.1. |
| 8. Thời gian | 8 tháng, gồm chạy thử |
| 9. Ngân sách | 737 / 1.683 / 4.794 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 232 / 431 / 839 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | Lối đi, sàn đạt Mục 13.4; có tuyến lặp từ 60 chuyến/ngày; đánh giá an toàn và bảo hiểm xong; thuê thử 8 tuần đạt chỉ số. |
| 12. Điều kiện nghiệm thu | Từ 95% nhiệm vụ hoàn thành đúng hạn; dưới 1 can thiệp trên 50 chuyến; 0 va chạm gây thương tích; phản ánh dưới 1 trên 1.000 chuyến. |
| 13. Rủi ro | Khoản đầu tư khó hoàn vốn ở một chợ; khung pháp lý cho robot nơi công cộng chưa rõ. |
| 14. Mở rộng sang giai đoạn sau | Dùng chung lớp tích hợp và đội kỹ thuật cho nhiều chợ. |

## 14.7. Giai đoạn 6: Mạng lưới nhiều chợ

| Nội dung | Chi tiết |
|---|---|
| 1. Mục tiêu | Nhân rộng mô hình đã có hiệu quả với chi phí mở mỗi chợ giảm dần. |
| 2. Danh sách chức năng | Quản trị nhiều chợ, cấu hình theo chợ, danh mục chung, người dùng dùng một tài khoản ở mọi chợ, cổng đối tác, đối soát tập trung, kho dữ liệu, so sánh giữa chợ. |
| 3. Kiến trúc phần mềm | Tự co giãn, bản sao đọc, cổng API đối tác, đăng nhập một lần, phân vùng dữ liệu theo `cho_id` khi cần, dự phòng khác vùng. |
| 4. Danh sách phần cứng | Bộ thiết bị chuẩn hóa thành ba gói: Nhỏ (hạng 3, chỉ điện thoại và 1 kiosk), Vừa (thêm điểm tập kết 50 m²), Lớn (thêm con lăn). |
| 5. Số lượng (Tiêu chuẩn) | 5 / 10 / 20 chợ theo phương án. Mỗi chợ 6–8 tuần: khảo sát 1, đăng ký quầy 2, lắp đặt 1, chạy kèm 2–4. |
| 6. Cấu hình | Theo GĐ1 và GĐ3; máy chủ 6 máy tự co giãn, cơ sở dữ liệu có 2 bản sao đọc (Mục 7.3). |
| 7. Nhân sự (Tiêu chuẩn) | 45 tập kết, 10 quản lý ca, 8 triển khai, 8 hỗ trợ, 5 bảo trì, đội phần mềm nội bộ khoảng 8 người (mức 10 chợ). Xem Mục 16.1. |
| 8. Thời gian | 12 tháng, gồm chạy thử |
| 9. Ngân sách | 2.390 / 9.222 / 36.249 triệu đồng (Tiết kiệm / Tiêu chuẩn / Mở rộng) |
| 10. Chi phí vận hành | 925 / 2.388 / 7.055 triệu đồng/tháng |
| 11. Điều kiện bắt đầu | Chợ đầu tiên không lỗ vận hành trong 3 tháng hoặc có người tài trợ rõ; tài liệu vận hành đủ để đội khác tự mở chợ; hợp đồng mẫu với ban quản lý. |
| 12. Điều kiện nghiệm thu | Chợ mới đạt 40 quầy trong 8 tuần; chi phí mở chợ thứ 5 thấp hơn chợ thứ 2 ít nhất 25%; không lộ dữ liệu giữa các chợ khi kiểm thử xâm nhập; sẵn sàng 99,9%. |
| 13. Rủi ro | Mở quá nhanh làm loãng đội vận hành; mỗi địa phương có mô hình quản lý khác nhau; đối thủ lớn. |
| 14. Mở rộng sang giai đoạn sau | Mở theo cụm địa lý, mỗi cụm 3–5 chợ chung một đội kỹ thuật và một điểm tập kết lớn. Sau đó mới tính toàn quốc. |
