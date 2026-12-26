# 3. Danh mục toàn bộ chức năng

22 module dưới đây được trình bày theo cùng 14 mục. **Chi phí** là phần phần mềm của module theo phương án Tiêu chuẩn: người-ngày lập trình × 3,2 triệu đồng, cộng 50% cho phân tích, thiết kế và kiểm thử. Đây là số ước tính của tài liệu, chưa phải báo giá. Phần cứng được tính riêng ở Mục 15.

| Module | GĐ1 | GĐ2 | GĐ3 | GĐ4 | GĐ5 | GĐ6 | Chi phí (triệu đồng) |
|---|---:|---:|---:|---:|---:|---:|---:|
| M00 Nền tảng chung, DevOps, giám sát | 30 | 20 | 20 | 15 | 15 | 45 | 696 |
| M01 Quản lý tài khoản | 25 | 8 | – | – | – | 10 | 206 |
| M02 Quản lý gian hàng | 18 | 8 | – | – | – | 12 | 182 |
| M03 Quản lý sản phẩm | 25 | 10 | – | – | – | 12 | 226 |
| M04 Quản lý giá | 10 | 10 | – | – | – | 4 | 115 |
| M05 Quản lý tồn kho | 8 | 15 | 15 | – | – | – | 182 |
| M06 Tìm kiếm sản phẩm | 10 | 25 | – | – | – | 8 | 206 |
| M07 Bản đồ chợ | 8 | 25 | – | – | 10 | 6 | 235 |
| M08 AI tư vấn món ăn | 15 | 10 | – | – | – | – | 120 |
| M09 AI lập thực đơn | 10 | 15 | – | – | – | – | 120 |
| M10 AI tính nguyên liệu | 20 | 10 | – | – | – | – | 144 |
| M11 Danh sách mua hàng | 18 | 8 | – | – | – | – | 125 |
| M12 Quản lý đơn hàng | 40 | 30 | 25 | 10 | 8 | 10 | 590 |
| M13 QR | 15 | 5 | 10 | 5 | 5 | – | 192 |
| M14 Thanh toán | 8 | 40 | 10 | – | – | 15 | 350 |
| M15 Thông báo | 8 | 15 | 5 | – | 5 | 5 | 182 |
| M16 Đánh giá và phản ánh | 6 | 15 | – | – | – | – | 101 |
| M17 Quản trị chợ | 25 | 20 | 10 | – | – | 35 | 432 |
| M18 Báo cáo | 10 | 25 | 10 | 8 | 5 | 25 | 398 |
| M19 Điểm tập kết | – | – | 70 | 20 | 10 | 10 | 528 |
| M20 Giao nhận | – | 20 | 45 | – | 10 | 15 | 432 |
| M21 Thiết bị và kiosk | 23 | 18 | 35 | 30 | 10 | 15 | 629 |
| M22 Robot | – | – | – | – | 60 | 10 | 336 |

Cột GĐ là số người-ngày lập trình. M00 là nền tảng chung cho mọi module, không tính trong 22 module.

## M01. Quản lý tài khoản

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Xác định ai đang dùng hệ thống và được làm gì. |
| 2. Người sử dụng | Tất cả các nhóm. |
| 3. Vấn đề cần giải quyết | Người lớn tuổi quên mật khẩu; tiểu thương dùng chung máy; cần xác thực danh tính người bán theo luật. |
| 4. Giao diện | Đăng nhập bằng số điện thoại và mã một lần; trang quyền riêng tư; màn hình chuyển vai trò; màn hình duyệt người bán. |
| 5. Quy trình thao tác | Nhập số → nhận mã qua Zalo hoặc SMS → chọn vai trò. Người bán bổ sung giấy tờ → ban quản lý đối chiếu → mở quầy. |
| 6. Dữ liệu vào | Số điện thoại, tên gọi; với người bán: loại hình kinh doanh, mã số thuế, kết quả xác thực. |
| 7. Dữ liệu ra | Phiên đăng nhập, vai trò theo chợ, hồ sơ xác thực, nhật ký. |
| 8. Xử lý phía sau | Phân quyền theo vai trò và phạm vi (chợ, khu, quầy); token ngắn hạn; khóa khi sai nhiều lần; chỉ lưu tham chiếu xác thực, hạn chế lưu ảnh giấy tờ. |
| 9. Phần mềm và dịch vụ | Thư viện xác thực mã nguồn mở, dịch vụ gửi mã, dịch vụ định danh điện tử (chọn ở bước pháp lý). |
| 10. Phần cứng | Không cần phần cứng riêng. |
| 11. Chức năng liên kết | Tất cả module; đặc biệt M02, M17. |
| 12. Chi phí | GĐ1: 25 người-ngày ≈ 120 triệu đồng; GĐ2: 8 người-ngày ≈ 38 triệu đồng; GĐ6: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 206 triệu đồng. |
| 13. Khả năng mở rộng | Thêm vai trò và chợ mới không đổi cấu trúc; GĐ6 thêm đăng nhập một lần cho nhiều chợ. |
| 14. Rủi ro và dự phòng | SMS chậm: đổi kênh Zalo/SMS, bàn hỗ trợ cấp mã tại chỗ. Mất máy: đăng xuất từ xa. Yêu cầu xác thực điện tử người bán áp dụng từ 01/01/2027 [L02]. |

## M02. Quản lý gian hàng

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Số hóa quầy thành đơn vị kinh doanh có vị trí, giờ mở và người phụ trách. |
| 2. Người sử dụng | Người bán, ban quản lý. |
| 3. Vấn đề cần giải quyết | Khách không biết quầy ở đâu, có mở không; ban quản lý giữ danh sách bằng giấy. |
| 4. Giao diện | Hồ sơ quầy, nút Mở/Nghỉ hôm nay, trang quầy công khai, trang duyệt. |
| 5. Quy trình thao tác | Nhân viên triển khai tới quầy, chụp ảnh, nhập 5 phút, dán mã quầy; người bán xác nhận. |
| 6. Dữ liệu vào | Mã quầy, vị trí, ngành hàng, ảnh, giờ mở, tài khoản nhận tiền. |
| 7. Dữ liệu ra | Trang quầy, mã QR quầy, trạng thái mở/nghỉ. |
| 8. Xử lý phía sau | Kiểm tra trùng vị trí; đối chiếu tên chủ tài khoản ngân hàng; tự chuyển "chưa rõ" nếu 3 ngày không hoạt động. |
| 9. Phần mềm và dịch vụ | Phần mềm quản trị, dịch vụ tra tên tài khoản của đối tác thanh toán (GĐ2). |
| 10. Phần cứng | Bảng mã QR ép nhựa, chịu nước. |
| 11. Chức năng liên kết | M01, M03, M07, M17. |
| 12. Chi phí | GĐ1: 18 người-ngày ≈ 86 triệu đồng; GĐ2: 8 người-ngày ≈ 38 triệu đồng; GĐ6: 12 người-ngày ≈ 58 triệu đồng. Cộng ≈ 182 triệu đồng. |
| 13. Khả năng mở rộng | Một chủ nhiều quầy, nhiều chợ; quầy lưu động có vị trí theo ngày. |
| 14. Rủi ro và dự phòng | Dữ liệu cũ: nhân viên rà hằng tuần. Mã QR bị dán đè: tem chống bóc và kiểm tra ngẫu nhiên. |

## M03. Quản lý sản phẩm

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Tạo danh mục chung để mọi quầy, tìm kiếm và AI hiểu cùng một món. |
| 2. Người sử dụng | Người bán, quản trị danh mục. |
| 3. Vấn đề cần giải quyết | Một món nhiều tên vùng miền; đơn vị bán lẫn lộn (bó, mớ, con, lạng). |
| 4. Giao diện | Danh sách ảnh theo ngành; nút "Tôi bán món này"; màn hình ghép trùng cho quản trị. |
| 5. Quy trình thao tác | Chọn ngành → tích các món có sẵn → nhập giá → xong. Món lạ thì chụp ảnh và gõ tên, quản trị duyệt trong ngày. |
| 6. Dữ liệu vào | Tên, ảnh, đơn vị, quy đổi gam, nhóm bảo quản. |
| 7. Dữ liệu ra | Sản phẩm của quầy gắn với sản phẩm chuẩn. |
| 8. Xử lý phía sau | Danh mục chuẩn 400–600 món được chuẩn bị trước; gợi ý ghép bằng tên khác và so khớp ngữ nghĩa. |
| 9. Phần mềm và dịch vụ | PostgreSQL, kho ảnh, dịch vụ nén ảnh. |
| 10. Phần cứng | Điện thoại có camera. |
| 11. Chức năng liên kết | M04, M05, M06, M08–M10. |
| 12. Chi phí | GĐ1: 25 người-ngày ≈ 120 triệu đồng; GĐ2: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 12 người-ngày ≈ 58 triệu đồng. Cộng ≈ 226 triệu đồng. |
| 13. Khả năng mở rộng | Danh mục chuẩn dùng chung toàn mạng lưới, mỗi chợ thêm món địa phương. |
| 14. Rủi ro và dự phòng | Ghép sai món làm AI sai: hai lớp duyệt cho 100 món bán nhiều nhất. Ảnh vi phạm: kiểm duyệt trước khi hiển thị. |

## M04. Quản lý giá

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Giữ giá niêm yết đủ tin cậy để khách lập ngân sách. |
| 2. Người sử dụng | Người bán; người mua xem. |
| 3. Vấn đề cần giải quyết | Giá chợ đổi trong ngày; giá cũ làm mất niềm tin. |
| 4. Giao diện | Danh sách "Hàng hôm nay" với nút tăng, giảm, giữ nguyên; nhãn "cập nhật lúc…". |
| 5. Quy trình thao tác | Đầu buổi app hỏi 10–20 món chính: giữ hay đổi; bấm một lần là xong. |
| 6. Dữ liệu vào | Giá theo đơn vị, thời điểm, hạn hiệu lực. |
| 7. Dữ liệu ra | Giá hiện hành, khoảng giá trong chợ, lịch sử. |
| 8. Xử lý phía sau | Giá quá hạn tự chuyển thành "giá tham khảo"; cảnh báo khi lệch trên 50% trung vị để tránh gõ nhầm số 0. |
| 9. Phần mềm và dịch vụ | Phần lõi ứng dụng. |
| 10. Phần cứng | Không bắt buộc; cân tính giá là tùy chọn. |
| 11. Chức năng liên kết | M03, M06, M10, M12, M18. |
| 12. Chi phí | GĐ1: 10 người-ngày ≈ 48 triệu đồng; GĐ2: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 4 người-ngày ≈ 19 triệu đồng. Cộng ≈ 115 triệu đồng. |
| 13. Khả năng mở rộng | Giá theo khung giờ, giá sỉ, khuyến mãi (GĐ2). |
| 14. Rủi ro và dự phòng | Người bán quên cập nhật: hiển thị khoảng giá thay vì một con số. Không công khai xếp hạng "quầy đắt nhất" để tránh xung đột. |

## M05. Quản lý tồn kho

Mức ưu tiên: **Bắt buộc (3 mức); số lượng là tùy chọn**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Báo đúng còn hay hết với công nhập liệu gần bằng không. |
| 2. Người sử dụng | Người bán. |
| 3. Vấn đề cần giải quyết | Tiểu thương không có thói quen nhập kho. |
| 4. Giao diện | Công tắc Còn / Sắp hết / Hết; trang nhập hàng cho quầy muốn dùng. |
| 5. Quy trình thao tác | GĐ1 đổi mức bằng một chạm. GĐ2 nhập lượng đầu ngày, hệ thống trừ theo đơn. |
| 6. Dữ liệu vào | Mức tồn, lượng nhập, hàng hủy. |
| 7. Dữ liệu ra | Tình trạng hiển thị; hàng tồn cuối ngày. |
| 8. Xử lý phía sau | Đặt lại đầu ngày về "chưa xác nhận"; hai lần báo hết liên tiếp thì ẩn món đến khi xác nhận lại. |
| 9. Phần mềm và dịch vụ | Phần lõi ứng dụng. |
| 10. Phần cứng | Cân RS232/BLE giúp ghi lượng bán, không bắt buộc. |
| 11. Chức năng liên kết | M03, M12, M18, AI dự báo. |
| 12. Chi phí | GĐ1: 8 người-ngày ≈ 38 triệu đồng; GĐ2: 15 người-ngày ≈ 72 triệu đồng; GĐ3: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 182 triệu đồng. |
| 13. Khả năng mở rộng | Kho chung ở điểm tập kết (GĐ3), dự báo nhập (sau 6 tháng dữ liệu). |
| 14. Rủi ro và dự phòng | Số lượng luôn lệch do bán khách vãng lai: chỉ dùng để gợi ý, không dùng để cam kết giao. |

## M06. Tìm kiếm sản phẩm

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Tìm đúng món dù gõ sai, thiếu dấu hoặc dùng tên địa phương. |
| 2. Người sử dụng | Người mua, kiosk, nhân viên hỗ trợ. |
| 3. Vấn đề cần giải quyết | "Trái thơm/khóm/dứa", "thịt ba rọi/ba chỉ". |
| 4. Giao diện | Ô tìm kiếm, gợi ý khi gõ, lọc theo ngành, giá, quầy; micro (GĐ2). |
| 5. Quy trình thao tác | Gõ hoặc nói → danh sách món → quầy đang có. |
| 6. Dữ liệu vào | Từ khóa, chợ, quầy quen. |
| 7. Dữ liệu ra | Danh sách món và quầy, xếp theo độ khớp và tình trạng hàng. |
| 8. Xử lý phía sau | Bỏ dấu, từ đồng nghĩa, so khớp gần đúng (pg_trgm); GĐ2 thêm tìm theo ý nghĩa bằng vector. |
| 9. Phần mềm và dịch vụ | PostgreSQL là đủ; chưa cần máy chủ tìm kiếm riêng. |
| 10. Phần cứng | Micro kiosk (GĐ2). |
| 11. Chức năng liên kết | M03, M04, M05, M07. |
| 12. Chi phí | GĐ1: 10 người-ngày ≈ 48 triệu đồng; GĐ2: 25 người-ngày ≈ 120 triệu đồng; GĐ6: 8 người-ngày ≈ 38 triệu đồng. Cộng ≈ 206 triệu đồng. |
| 13. Khả năng mở rộng | Chuyển sang OpenSearch khi trên 200.000 sản phẩm hoặc nhiều chợ. |
| 14. Rủi ro và dự phòng | Không có kết quả: ghi lại để bổ sung từ đồng nghĩa hằng tuần. Đây là dữ liệu nhu cầu có giá trị. |

## M07. Bản đồ chợ

Mức ưu tiên: **Bắt buộc (sơ đồ); chỉ đường ở GĐ2**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Giúp khách tới đúng quầy và làm nền cho tuyến gom, robot. |
| 2. Người sử dụng | Người mua, nhân viên, ban quản lý. |
| 3. Vấn đề cần giải quyết | Quầy san sát, biển số thiếu; GPS không dùng được trong nhà lồng. |
| 4. Giao diện | Sơ đồ tô màu theo ngành, số quầy, tuyến ghé quầy; trang vẽ sơ đồ cho quản trị. |
| 5. Quy trình thao tác | Chọn món → thấy quầy → "Từ cổng 2, dãy B, quầy thứ 5". |
| 6. Dữ liệu vào | Bản vẽ mặt bằng, mã vị trí, cổng, lối đi, chiều rộng. |
| 7. Dữ liệu ra | Sơ đồ, thứ tự ghé quầy, chỉ dẫn chữ, bản in ở kiosk. |
| 8. Xử lý phía sau | Đồ thị lối đi; thứ tự ghé tối ưu, ưu tiên đồ khô trước và hàng lạnh sau cùng. |
| 9. Phần mềm và dịch vụ | PostGIS, bản đồ SVG tự vẽ; không cần dịch vụ bản đồ trả phí. |
| 10. Phần cứng | Biển số quầy, mã QR ở các ngã rẽ để xác định vị trí. |
| 11. Chức năng liên kết | M02, M11, M19, M22. |
| 12. Chi phí | GĐ1: 8 người-ngày ≈ 38 triệu đồng; GĐ2: 25 người-ngày ≈ 120 triệu đồng; GĐ5: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 6 người-ngày ≈ 29 triệu đồng. Cộng ≈ 235 triệu đồng. |
| 13. Khả năng mở rộng | Cùng dữ liệu này thêm chiều rộng, độ dốc để đánh giá robot; nhiều tầng. |
| 14. Rủi ro và dự phòng | Sơ đồ lạc hậu khi quầy đổi chỗ: ban quản lý duyệt đổi vị trí ngay trên sơ đồ. Không đầu tư định vị trong nhà bằng beacon khi chưa có nhu cầu đo được. |

## M08. AI tư vấn món ăn

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Trả lời "hôm nay ăn gì" dựa trên hàng đang có ở chợ. |
| 2. Người sử dụng | Người mua, kiosk. |
| 3. Vấn đề cần giải quyết | Mệt mỏi khi chọn món; mua rồi không biết nấu. |
| 4. Giao diện | Các nút chọn: số người, ngân sách, thời gian, kiêng gì; 3 thẻ món gợi ý; ô nhập tự do. |
| 5. Quy trình thao tác | Chọn điều kiện → 3 gợi ý → đổi món → "Lấy nguyên liệu". |
| 6. Dữ liệu vào | Điều kiện của khách, món có thể nấu, hàng còn và giá trong chợ. |
| 7. Dữ liệu ra | Món kèm lý do, giá dự kiến, thời gian nấu. |
| 8. Xử lý phía sau | Hệ thống lọc trước từ bộ món đã kiểm duyệt; mô hình ngôn ngữ chỉ chọn, xếp và diễn đạt. |
| 9. Phần mềm và dịch vụ | API mô hình ngôn ngữ, bộ 200–300 món đã duyệt. |
| 10. Phần cứng | Không cần GPU. |
| 11. Chức năng liên kết | M03–M05, M09–M11. |
| 12. Chi phí | GĐ1: 15 người-ngày ≈ 72 triệu đồng; GĐ2: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 120 triệu đồng. |
| 13. Khả năng mở rộng | Cá nhân hóa theo lịch sử nếu khách đồng ý; món theo vùng. |
| 14. Rủi ro và dự phòng | API lỗi: dùng bộ lọc quy tắc và danh sách món theo mùa. Dị ứng: lọc cứng bằng dữ liệu, không giao cho AI; luôn có cảnh báo. |

## M09. AI lập thực đơn

Mức ưu tiên: **Bắt buộc (một ngày); nhiều ngày ở GĐ2**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Lập thực đơn cân đối, tận dụng nguyên liệu qua nhiều bữa. |
| 2. Người sử dụng | Người mua. |
| 3. Vấn đề cần giải quyết | Mua thừa, lặp món, vượt ngân sách. |
| 4. Giao diện | Lưới ngày × bữa; kéo đổi món; thanh ngân sách. |
| 5. Quy trình thao tác | Chọn số ngày, số người → nhận thực đơn → khóa món thích → tạo lại phần còn lại. |
| 6. Dữ liệu vào | Số ngày, bữa, số người, ngân sách, món tránh. |
| 7. Dữ liệu ra | Thực đơn, tổng tiền dự kiến, danh sách gộp. |
| 8. Xử lý phía sau | Bài toán chọn có ràng buộc: thuật toán chọn món, mô hình ngôn ngữ giải thích và điều chỉnh theo lời nói. |
| 9. Phần mềm và dịch vụ | Như M08, thêm bộ giải tối ưu nhẹ. |
| 10. Phần cứng | Không. |
| 11. Chức năng liên kết | M08, M10, M11, M12 (đơn định kỳ). |
| 12. Chi phí | GĐ1: 10 người-ngày ≈ 48 triệu đồng; GĐ2: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 120 triệu đồng. |
| 13. Khả năng mở rộng | Thực đơn cho bếp ăn, quán nhỏ; chia sẻ trong gia đình. |
| 14. Rủi ro và dự phòng | Không đưa lời khuyên điều trị bệnh; chế độ ăn bệnh lý phải hỏi bác sĩ. Ngân sách không khả thi thì nói rõ, không ép ra kết quả. |

## M10. AI tính nguyên liệu

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Đổi món và số người thành khối lượng cần mua. |
| 2. Người sử dụng | Người mua, kiosk. |
| 3. Vấn đề cần giải quyết | Không biết mua bao nhiêu gam; đơn vị chợ khác công thức. |
| 4. Giao diện | Bảng nguyên liệu với nút tăng giảm, công tắc "nhà đã có". |
| 5. Quy trình thao tác | Chọn món → chỉnh số người lớn/trẻ em → bỏ thứ đã có → xem tiền. |
| 6. Dữ liệu vào | Định lượng chuẩn cho mỗi món, số khẩu phần, hệ số hao hụt. |
| 7. Dữ liệu ra | Lượng cần mua đã làm tròn theo đơn vị bán (gam, bó, quả), dự toán. |
| 8. Xử lý phía sau | **Tính bằng công thức, không bằng mô hình ngôn ngữ**: lượng = định lượng × khẩu phần ÷ (1 − hao hụt), làm tròn theo đơn vị bán. |
| 9. Phần mềm và dịch vụ | Cơ sở dữ liệu định lượng do người có chuyên môn bếp kiểm duyệt. |
| 10. Phần cứng | Không. |
| 11. Chức năng liên kết | M03, M04, M08, M09, M11. |
| 12. Chi phí | GĐ1: 20 người-ngày ≈ 96 triệu đồng; GĐ2: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 144 triệu đồng. |
| 13. Khả năng mở rộng | Học hệ số theo phản hồi "thừa/thiếu" của từng gia đình. |
| 14. Rủi ro và dự phòng | Định lượng sai lan ra mọi đơn: kiểm thử tự động giới hạn trên/dưới cho mỗi món và người duyệt thứ hai. |

## M11. Danh sách mua hàng

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Cầu nối giữa AI và đơn hàng; dùng được cả khi không đặt đơn. |
| 2. Người sử dụng | Người mua, người thân, bàn hỗ trợ. |
| 3. Vấn đề cần giải quyết | Quên đồ, đi vòng nhiều lần. |
| 4. Giao diện | Danh sách theo ngành hàng, ô tích, ghi chú, chia sẻ, bản in. |
| 5. Quy trình thao tác | Tạo từ AI, gõ, nói hoặc đơn cũ → sắp theo đường đi → tích dần khi mua. |
| 6. Dữ liệu vào | Món, lượng, ghi chú độ chín, loại cắt. |
| 7. Dữ liệu ra | Danh sách có giá dự kiến và quầy gợi ý. |
| 8. Xử lý phía sau | Gộp trùng, quy đổi đơn vị, cập nhật khi quầy bán xong; lưu cục bộ để xem khi mất mạng. |
| 9. Phần mềm và dịch vụ | Phần lõi ứng dụng. |
| 10. Phần cứng | Máy in kiosk. |
| 11. Chức năng liên kết | M06, M07, M10, M12, M13. |
| 12. Chi phí | GĐ1: 18 người-ngày ≈ 86 triệu đồng; GĐ2: 8 người-ngày ≈ 38 triệu đồng. Cộng ≈ 125 triệu đồng. |
| 13. Khả năng mở rộng | Danh sách chung gia đình, danh sách lặp hằng tuần. |
| 14. Rủi ro và dự phòng | Khách không muốn tạo đơn: vẫn dùng danh sách như giấy ghi chú; đây là cửa vào để làm quen. |

## M12. Quản lý đơn hàng

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Quản lý một đơn của khách gồm nhiều quầy, với số thực tế khác dự kiến. |
| 2. Người sử dụng | Người mua, người bán, tập kết, hỗ trợ. |
| 3. Vấn đề cần giải quyết | Hàng tươi không bao giờ đúng tuyệt đối số đã đặt; mỗi quầy một nhịp. |
| 4. Giao diện | Trang đơn chia theo quầy; hàng đợi của người bán; tra cứu cho hỗ trợ. |
| 5. Quy trình thao tác | Như các luồng ở Mục 6. |
| 6. Dữ liệu vào | Danh sách, quầy, lượng và giá thực tế, quyết định của khách. |
| 7. Dữ liệu ra | Đơn tổng, đơn quầy, chứng từ, sự kiện. |
| 8. Xử lý phía sau | Máy trạng thái ba trục; khóa chống lặp; kiểm tra phiên bản; hẹn giờ hết hạn; sự kiện ghi cùng giao dịch. |
| 9. Phần mềm và dịch vụ | Hàng đợi công việc chạy trên PostgreSQL. |
| 10. Phần cứng | Không bắt buộc. |
| 11. Chức năng liên kết | Hầu hết các module. |
| 12. Chi phí | GĐ1: 40 người-ngày ≈ 192 triệu đồng; GĐ2: 30 người-ngày ≈ 144 triệu đồng; GĐ3: 25 người-ngày ≈ 120 triệu đồng; GĐ4: 10 người-ngày ≈ 48 triệu đồng; GĐ5: 8 người-ngày ≈ 38 triệu đồng; GĐ6: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 590 triệu đồng. |
| 13. Khả năng mở rộng | Đơn định kỳ, đơn sỉ, giao nhà; tách dịch vụ khi trên 20.000 đơn/ngày. |
| 14. Rủi ro và dự phòng | Kẹt trạng thái: bảng theo dõi đơn quá hạn và công cụ xử lý có ghi vết cho hỗ trợ. |

## M13. QR

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Nhận diện đơn, quầy, kiện mà không phải đọc hay gõ. |
| 2. Người sử dụng | Người mua, người bán, nhân viên. |
| 3. Vấn đề cần giải quyết | Gõ mã chậm, dễ nhầm; ảnh QR bị chuyển tiếp. |
| 4. Giao diện | Màn hình QR sáng tối đa kèm mã 6 số; khung quét toàn màn hình có đèn. |
| 5. Quy trình thao tác | Mở đơn → đưa QR → bên kia quét → thấy đúng phần việc của mình. |
| 6. Dữ liệu vào | Token và danh tính người quét. |
| 7. Dữ liệu ra | Quyền truy cập có giới hạn, nhật ký quét. |
| 8. Xử lý phía sau | Xem Mục 6.7. |
| 9. Phần mềm và dịch vụ | Thư viện quét mã nguồn mở trong app. |
| 10. Phần cứng | Camera điện thoại; đầu quét 2D ở kiosk và điểm tập kết. |
| 11. Chức năng liên kết | M12, M14, M19, M21. |
| 12. Chi phí | GĐ1: 15 người-ngày ≈ 72 triệu đồng; GĐ2: 5 người-ngày ≈ 24 triệu đồng; GĐ3: 10 người-ngày ≈ 48 triệu đồng; GĐ4: 5 người-ngày ≈ 24 triệu đồng; GĐ5: 5 người-ngày ≈ 24 triệu đồng. Cộng ≈ 192 triệu đồng. |
| 13. Khả năng mở rộng | Cùng định dạng cho tote, ô kệ, băng chuyền, trạm robot. |
| 14. Rủi ro và dự phòng | Màn hình vỡ, chói: dùng mã 6 số. Mã bị lộ: người lạ không có quyền nên vô hại; khách hủy được. |

## M14. Thanh toán

Mức ưu tiên: **GĐ1 ghi nhận; GĐ2 tích hợp**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Ghi đúng ai trả ai bao nhiêu, theo cách đã trả. |
| 2. Người sử dụng | Người mua, người bán, kế toán. |
| 3. Vấn đề cần giải quyết | Một đơn nhiều người nhận tiền; hoàn tiền từng phần. |
| 4. Giao diện | Màn hình cách trả của từng quầy; trang đối soát; phiếu hoàn. |
| 5. Quy trình thao tác | GĐ1: xem số tiền → quét QR ngân hàng của quầy hoặc trả tiền mặt → người bán bấm "Đã nhận". GĐ2: trả một lần, đối tác chia tiền. |
| 6. Dữ liệu vào | Số tiền thực tế, tài khoản quầy, thông báo từ đối tác. |
| 7. Dữ liệu ra | Trạng thái, đối soát ngày, số khấu trừ thuế (nếu áp dụng). |
| 8. Xử lý phía sau | Xác nhận từ máy chủ đối tác, không tin màn hình khách; sổ ghi hai vế; đối soát tự động mỗi đêm. |
| 9. Phần mềm và dịch vụ | QR ngân hàng tĩnh/động; cổng thanh toán (payOS, SePay hoặc cổng ngân hàng): phí tham khảo 200–500 đ hoặc 0,3% mỗi giao dịch [G02]. |
| 10. Phần cứng | Loa báo tiền là tùy chọn. |
| 11. Chức năng liên kết | M12, M02, M18. |
| 12. Chi phí | GĐ1: 8 người-ngày ≈ 38 triệu đồng; GĐ2: 40 người-ngày ≈ 192 triệu đồng; GĐ3: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 350 triệu đồng. |
| 13. Khả năng mở rộng | Thêm ví, thẻ; đơn sỉ trả sau (cần đánh giá pháp lý). |
| 14. Rủi ro và dự phòng | Đối tác lỗi: quay về trả trực tiếp. Ảnh chuyển khoản giả: chỉ tin thông báo từ ngân hàng của người bán. Không tự giữ tiền hàng. |

## M15. Thông báo

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Đưa đúng việc cần làm tới đúng người, đúng lúc. |
| 2. Người sử dụng | Tất cả. |
| 3. Vấn đề cần giải quyết | Người bán không mở app liên tục; tin nhắn tốn tiền. |
| 4. Giao diện | Trung tâm thông báo, cài đặt kênh, âm báo to có đọc nội dung cho người bán. |
| 5. Quy trình thao tác | Sự kiện → chọn kênh → gửi → theo dõi đã xem → chuyển kênh nếu chưa xem. |
| 6. Dữ liệu vào | Sự kiện, mức khẩn, tùy chọn của người nhận. |
| 7. Dữ liệu ra | Tin đã gửi, trạng thái, chi phí. |
| 8. Xử lý phía sau | Push trước (miễn phí), Zalo sau 2 phút nếu việc khẩn chưa xem, SMS chỉ cho mã đăng nhập dự phòng. |
| 9. Phần mềm và dịch vụ | FCM/APNs; tin mẫu Zalo khoảng 200–300 đ; SMS khoảng 650–900 đ [G03]. |
| 10. Phần cứng | Loa ngoài điện thoại. |
| 11. Chức năng liên kết | M12, M13, M19, M21. |
| 12. Chi phí | GĐ1: 8 người-ngày ≈ 38 triệu đồng; GĐ2: 15 người-ngày ≈ 72 triệu đồng; GĐ3: 5 người-ngày ≈ 24 triệu đồng; GĐ5: 5 người-ngày ≈ 24 triệu đồng; GĐ6: 5 người-ngày ≈ 24 triệu đồng. Cộng ≈ 182 triệu đồng. |
| 13. Khả năng mở rộng | Mẫu tin theo chợ, theo ngôn ngữ dân tộc nếu cần. |
| 14. Rủi ro và dự phòng | Android tắt app nền: hướng dẫn cài đặt theo từng hãng máy; quá 5 phút chưa phản hồi thì nhân viên gọi. Tin quảng cáo cần đồng ý riêng. |

## M16. Đánh giá và phản ánh

Mức ưu tiên: **Phản ánh bắt buộc GĐ1; đánh giá GĐ2**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Tạo niềm tin và phát hiện vấn đề sớm. |
| 2. Người sử dụng | Người mua, người bán, ban quản lý. |
| 3. Vấn đề cần giải quyết | Đánh giá ảo, trả đũa giữa các quầy; phản ánh miệng bị quên. |
| 4. Giao diện | Ba câu hỏi nhanh (tươi, đủ cân, thái độ); phiếu phản ánh kèm ảnh; bảng theo dõi hạn xử lý. |
| 5. Quy trình thao tác | Sau đơn 2 giờ hệ thống hỏi → chấm → người bán trả lời. |
| 6. Dữ liệu vào | Điểm, ảnh, mã đơn. |
| 7. Dữ liệu ra | Điểm quầy (chỉ hiện khi từ 20 lượt), phiếu xử lý. |
| 8. Xử lý phía sau | Chỉ khách có đơn thật mới đánh giá; phát hiện bất thường; phân tuyến phản ánh. |
| 9. Phần mềm và dịch vụ | Phần lõi ứng dụng. |
| 10. Phần cứng | Nút phản ánh trên kiosk. |
| 11. Chức năng liên kết | M12, M02, M17. |
| 12. Chi phí | GĐ1: 6 người-ngày ≈ 29 triệu đồng; GĐ2: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 101 triệu đồng. |
| 13. Khả năng mở rộng | Tổng hợp chủ đề phản ánh bằng AI. |
| 14. Rủi ro và dự phòng | Đánh giá ác ý: có quyền khiếu nại, duyệt trong 48 giờ. Vấn đề an toàn thực phẩm: chuyển ngay ban quản lý, không chờ điểm trung bình. |

## M17. Quản trị chợ

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Cho ban quản lý một nơi điều hành thay sổ giấy. |
| 2. Người sử dụng | Ban quản lý, đơn vị vận hành. |
| 3. Vấn đề cần giải quyết | Thông tin rời rạc; không biết quầy nào đang mở, thiết bị nào hỏng. |
| 4. Giao diện | Bảng tổng quan, danh bạ quầy, sơ đồ, phản ánh, sự cố, phân quyền. |
| 5. Quy trình thao tác | Đăng nhập → xem việc cần xử lý trong ngày → mở chi tiết → giao người → đóng. |
| 6. Dữ liệu vào | Danh bạ quầy, nhân viên, thiết bị, phản ánh. |
| 7. Dữ liệu ra | Quyết định duyệt, phiếu việc, báo cáo. |
| 8. Xử lý phía sau | Lọc theo quyền và phạm vi; ẩn dữ liệu quầy đơn lẻ theo quy tắc nhóm từ 5 quầy. |
| 9. Phần mềm và dịch vụ | Ứng dụng web. |
| 10. Phần cứng | Một máy tính văn phòng có sẵn. |
| 11. Chức năng liên kết | M01, M02, M07, M16, M18, M21. |
| 12. Chi phí | GĐ1: 25 người-ngày ≈ 120 triệu đồng; GĐ2: 20 người-ngày ≈ 96 triệu đồng; GĐ3: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 35 người-ngày ≈ 168 triệu đồng. Cộng ≈ 432 triệu đồng. |
| 13. Khả năng mở rộng | Nhiều chợ, so sánh giữa chợ; quản lý hợp đồng thuê điểm (nếu chủ đầu tư yêu cầu). |
| 14. Rủi ro và dự phòng | Ban quản lý ít thời gian: báo cáo tự gửi mỗi sáng thứ Hai. Lạm quyền xem dữ liệu: chặn từ thiết kế và ghi vết. |

## M18. Báo cáo

Mức ưu tiên: **Cơ bản GĐ1; đầy đủ GĐ2**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Biến dữ liệu thành quyết định của từng vai trò. |
| 2. Người sử dụng | Người bán, ban quản lý, đơn vị vận hành. |
| 3. Vấn đề cần giải quyết | Người bán chỉ nhớ áng chừng; ban quản lý không có số liệu. |
| 4. Giao diện | Người bán: một trang "Hôm nay"; ban quản lý: xu hướng; vận hành: phễu và chất lượng. |
| 5. Quy trình thao tác | Mở app → thấy ngay doanh thu, món bán chạy, hàng còn. |
| 6. Dữ liệu vào | Sự kiện đơn, giá, tồn. |
| 7. Dữ liệu ra | Biểu đồ, tệp xuất. |
| 8. Xử lý phía sau | Bảng tổng hợp cập nhật 15 phút; bản sao chỉ đọc khi tải lớn. |
| 9. Phần mềm và dịch vụ | Metabase cho nội bộ; biểu đồ tự làm trong app. |
| 10. Phần cứng | Không. |
| 11. Chức năng liên kết | M04, M05, M12, M17, AI. |
| 12. Chi phí | GĐ1: 10 người-ngày ≈ 48 triệu đồng; GĐ2: 25 người-ngày ≈ 120 triệu đồng; GĐ3: 10 người-ngày ≈ 48 triệu đồng; GĐ4: 8 người-ngày ≈ 38 triệu đồng; GĐ5: 5 người-ngày ≈ 24 triệu đồng; GĐ6: 25 người-ngày ≈ 120 triệu đồng. Cộng ≈ 398 triệu đồng. |
| 13. Khả năng mở rộng | Kho dữ liệu riêng ở GĐ6. |
| 14. Rủi ro và dự phòng | Số liệu chỉ gồm đơn qua hệ thống, phải ghi rõ "không gồm khách vãng lai" để tránh hiểu nhầm, kể cả khi dùng cho kê khai thuế. |

## M19. Quản lý điểm tập kết

Mức ưu tiên: **Bắt buộc ở GĐ3**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Gom hàng nhiều quầy thành một đơn đủ, đúng, còn tươi. |
| 2. Người sử dụng | Nhân viên tập kết, quản lý ca, người mua. |
| 3. Vấn đề cần giải quyết | Thiếu món, lẫn đơn, hàng lạnh bị ấm. |
| 4. Giao diện | Bảng đơn theo khung giờ, màn hình kiểm, sơ đồ ô kệ, màn hình gọi số. |
| 5. Quy trình thao tác | Nhận tote → quét → cân → xếp theo nhóm nhiệt → đủ thì đóng gói → giao khách. |
| 6. Dữ liệu vào | Đơn quầy sẵn sàng, mã tote, số cân, nhiệt độ. |
| 7. Dữ liệu ra | Đơn đóng gói, tem, bằng chứng bàn giao. |
| 8. Xử lý phía sau | Phân ô kệ, cảnh báo thiếu, ưu tiên theo giờ hẹn và độ nhạy nhiệt. |
| 9. Phần mềm và dịch vụ | App vận hành, dịch vụ in tem qua gateway. |
| 10. Phần cứng | Xem Mục 11. |
| 11. Chức năng liên kết | M12, M13, M20, M21. |
| 12. Chi phí | GĐ3: 70 người-ngày ≈ 336 triệu đồng; GĐ4: 20 người-ngày ≈ 96 triệu đồng; GĐ5: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 528 triệu đồng. |
| 13. Khả năng mở rộng | Thêm băng tải, robot như bên thực hiện nhiệm vụ; nhiều điểm trong một chợ. |
| 14. Rủi ro và dự phòng | Mất điện, mất mạng: phiếu soạn hàng in trước mỗi đầu khung giờ, thùng đá dự phòng. Quá tải: khóa khung giờ khi đủ công suất. |

## M20. Quản lý giao nhận

Mức ưu tiên: **GĐ2 kết nối; GĐ3 đầy đủ**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Theo dõi hàng qua mọi chặng: quầy → tập kết → khách. |
| 2. Người sử dụng | Nhân viên gom, người giao, khách. |
| 3. Vấn đề cần giải quyết | Không biết hàng đang ở đâu, ai chịu trách nhiệm. |
| 4. Giao diện | Danh sách tuyến, nút nhận/giao, bằng chứng giao, trang theo dõi. |
| 5. Quy trình thao tác | Nhận tuyến → quét từng quầy → quét bàn giao; giao nhà thì thêm mã khách. |
| 6. Dữ liệu vào | Đơn sẵn sàng, vị trí, khung giờ. |
| 7. Dữ liệu ra | Tuyến, thời gian từng chặng, chi phí. |
| 8. Xử lý phía sau | Gom theo dãy quầy và khung giờ; quy tắc đơn giản trước, thuật toán tuyến sau. |
| 9. Phần mềm và dịch vụ | API đối tác giao hàng khi mở giao nhà. |
| 10. Phần cứng | Xe đẩy, tote, túi giữ nhiệt. |
| 11. Chức năng liên kết | M07, M12, M19, M22. |
| 12. Chi phí | GĐ2: 20 người-ngày ≈ 96 triệu đồng; GĐ3: 45 người-ngày ≈ 216 triệu đồng; GĐ5: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 432 triệu đồng. |
| 13. Khả năng mở rộng | Nhiều đối tác, so giá tự động. |
| 14. Rủi ro và dự phòng | Đối tác không nhận: chuyển nhận tại chợ hoặc hẹn giờ khác. Hàng hỏng trên đường: quy trách nhiệm theo lần quét bàn giao cuối. |

## M21. Quản lý thiết bị và kiosk

Mức ưu tiên: **Bắt buộc**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Biết thiết bị nào sống, hỏng, cần bảo trì; vận hành kiosk an toàn. |
| 2. Người sử dụng | Bảo trì, ban quản lý, người mua (kiosk). |
| 3. Vấn đề cần giải quyết | Kiosk hết giấy hoặc treo mà không ai biết. |
| 4. Giao diện | Danh sách thiết bị, cảnh báo, phiếu bảo trì; giao diện kiosk chữ lớn. |
| 5. Quy trình thao tác | Thiết bị báo trạng thái mỗi phút → cảnh báo → phiếu việc → xử lý → đóng. |
| 6. Dữ liệu vào | Mã thiết bị, nhịp báo, lỗi, nhật ký bảo trì. |
| 7. Dữ liệu ra | Tình trạng, tỷ lệ hoạt động, lịch kiểm định cân. |
| 8. Xử lý phía sau | Kiosk chạy trình duyệt khóa, tự khởi động lại, xóa phiên; cập nhật từ xa theo nhóm. |
| 9. Phần mềm và dịch vụ | Phần mềm quản lý từ xa, MQTT từ GĐ3. |
| 10. Phần cứng | Kiosk, máy in, gateway. |
| 11. Chức năng liên kết | M13, M15, M17, M19, M22. |
| 12. Chi phí | GĐ1: 23 người-ngày ≈ 110 triệu đồng; GĐ2: 18 người-ngày ≈ 86 triệu đồng; GĐ3: 35 người-ngày ≈ 168 triệu đồng; GĐ4: 30 người-ngày ≈ 144 triệu đồng; GĐ5: 10 người-ngày ≈ 48 triệu đồng; GĐ6: 15 người-ngày ≈ 72 triệu đồng. Cộng ≈ 629 triệu đồng. |
| 13. Khả năng mở rộng | Mọi thiết bị mới dùng chung sổ thiết bị và giao thức. |
| 14. Rủi ro và dự phòng | Kiosk hỏng: điện thoại và bàn hỗ trợ thay thế ngay. Kiosk là thiết bị công cộng nên cần khóa cổng USB và tách mạng. |

## M22. Quản lý robot

Mức ưu tiên: **Tương lai (GĐ5)**

| Mục | Nội dung |
|---|---|
| 1. Mục đích | Giao nhiệm vụ di chuyển cho robot và giám sát an toàn. |
| 2. Người sử dụng | Quản lý robot, nhân viên gom, tập kết. |
| 3. Vấn đề cần giải quyết | Đi lại lặp lại nhiều; robot kẹt cần người xử lý. |
| 4. Giao diện | Bản đồ đội, hàng đợi nhiệm vụ, nút dừng toàn đội, nhật ký can thiệp. |
| 5. Quy trình thao tác | Kiện sẵn sàng → tạo nhiệm vụ → robot tới → người đặt hàng, quét → robot đi → người nhận quét. |
| 6. Dữ liệu vào | Nhiệm vụ, vị trí, pin, lỗi. |
| 7. Dữ liệu ra | Trạng thái, thời gian, số lần can thiệp. |
| 8. Xử lý phía sau | Nền tảng chọn việc; phần mềm của hãng lo đường đi và tránh vật cản; quá 3 phút không tới thì giao lại cho người. |
| 9. Phần mềm và dịch vụ | API hoặc SDK của hãng robot; cân nhắc chuẩn VDA 5050 nếu dùng nhiều hãng. |
| 10. Phần cứng | Robot, trạm sạc, Wi-Fi phủ kín. |
| 11. Chức năng liên kết | M07, M12, M19, M20, M21. |
| 12. Chi phí | GĐ5: 60 người-ngày ≈ 288 triệu đồng; GĐ6: 10 người-ngày ≈ 48 triệu đồng. Cộng ≈ 336 triệu đồng. |
| 13. Khả năng mở rộng | Thêm robot, thêm hãng, dùng chung giữa các chợ. |
| 14. Rủi ro và dự phòng | Mọi nhiệm vụ đều có người làm thay. Hãng ngừng hỗ trợ: lớp tích hợp tách riêng, không để nghiệp vụ phụ thuộc hãng. |
