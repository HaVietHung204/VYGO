# 13. Thiết kế robot và vận chuyển tự động

## 13.1. Hai loại robot khác hẳn nhau

| | Robot **vận chuyển** hàng đã chuẩn bị | Robot **gắp, chọn, đóng gói** thực phẩm |
|---|---|---|
| Việc làm | Chở tote từ A tới B; người đặt lên và lấy xuống | Nhận biết, chọn, cầm từng món |
| Mức sẵn sàng | Đã thương mại hóa, có bán ở Việt Nam | Còn là nghiên cứu với rau, cá, thịt không đồng đều |
| Trong dự án | GĐ5 | **Không đưa vào kế hoạch**; xem lại sau 5 năm |
| Ai chọn hàng tươi | Người bán | Người bán |

## 13.2. Kết luận kinh tế

| Khoản, cho một robot 150 kg | Triệu đồng/tháng |
|---|---:|
| Khấu hao 208 triệu trong 48 tháng | 4,3 |
| Bảo trì 10% giá mỗi năm (giả định) | 1,7 |
| Điện (giả định) | 0,2 |
| **Tổng chi phí robot** | **6,3** |
| Thay được tối đa 0,6 nhân viên 11,9 triệu (giả định, vì vẫn cần người xếp dỡ) | 7,1 |
| **Phần dư mỗi robot** | **0,9** |

Phần chi phí còn lại của GĐ5 Tiêu chuẩn (phần mềm, tích hợp, sàn, đánh giá an toàn, dự phòng) là 1.267 triệu đồng, chia 60 tháng ≈ 21 triệu/tháng. Cần khoảng **25 robot** mới bù được, ví dụ 9–10 chợ, mỗi chợ 3 robot, dùng chung phần tích hợp. Phần dư mỗi robot rất nhỏ nên con số này nhạy với giả định: nếu chỉ thay được 0,5 người thì robot **không bao giờ** hoàn vốn bằng tiền công.

Vì vậy GĐ5 nên bắt đầu bằng **thuê hoặc mượn thử 1–2 robot trong 8 tuần**, không mua. Lý do hợp lý để làm sớm hơn là thiếu nhân lực, giảm mang vác nặng hoặc có nhiều chợ cùng dùng chung phần tích hợp. "Trông hiện đại" không phải lý do.

## 13.3. So sánh các phương án

| Phương án | Tải | Lối đi tối thiểu | Ưu | Nhược | Đánh giá |
|---|---|---|---|---|---|
| Xe đẩy tay | 300 kg | Khoảng 0,8 m | Rẻ, linh hoạt | Tốn sức | **Mặc định GĐ3** |
| Xe đẩy trợ lực điện | 200–500 kg | 0,9–1 m | Giảm sức, người điều khiển | Vẫn cần người | Bước đệm tốt trước robot |
| AMR có kệ (OrionStar CarryBot) | 100–150 kg (nguồn không thống nhất) [S23] | Hãng: 65 cm | Tự tránh vật cản, không cần dán đường | Sàn phải phẳng | **Ứng viên thử nghiệm chính** |
| AMR tải lớn (Pudu T300) | 300 kg | Hãng: 60 cm [S24] | Tải cao, có bản kéo xe | Nặng, nguy hiểm hơn khi va | Khu tập kết, bến hàng, sau giờ bán |
| AGV theo vạch từ | 100–1.000 kg | 1,2 m trở lên | Đơn giản, ổn định | Gặp vật cản thì dừng; vạch nhanh hỏng | Không hợp chợ đông |
| Robot nhà hàng (Keenon, PuduBot 2) | Khoảng 40 kg | Khoảng 75 cm với Keenon T3 | Rẻ, thân thiện | Khay nhỏ, bánh nhỏ, không hợp sàn ướt | Chỉ để trình diễn |
| Xe tự hành ngoài trời | 50–300 kg | Đường nội bộ | Đi giữa các tòa | Pháp lý chưa rõ | Chưa xét |

## 13.4. Điều kiện mặt bằng

Thông số hãng là lối đi **trống**. Chợ có người đi hai chiều nên cần rộng hơn:

| Tình huống | Chiều rộng thông thủy đề xuất |
|---|---|
| Robot chạy một chiều, không có khách | Từ 1,2 m |
| Robot và khách đi chung, một chiều | Từ 1,8 m |
| Robot và khách, hai chiều | Từ 2,4 m |

Cách tính: thân robot khoảng 0,6 m + khoảng thoát 0,5 m mỗi bên ≈ 1,6 m, cộng dự phòng hàng lấn. Mốc 0,5 m lấy theo diễn giải thứ cấp về ISO 3691-4 [R01]; tiêu chuẩn này dành cho môi trường công nghiệp, **không phải nơi công cộng**.

Ngoài ra: sàn cứng, chênh mặt dưới 1 cm, dốc dưới 5%, không đọng nước, Wi-Fi phủ kín, hàng treo không thấp hơn 1,5 m trên tuyến.

| Loại chợ | Robot trong giờ bán | Robot ngoài giờ, tuyến hậu cần |
|---|---|---|
| Chợ hạng 3, chợ tạm | Không | Không |
| Chợ hạng 2 cũ, lối 1,2–1,5 m | Không | Có thể, nếu sàn đạt |
| Chợ hạng 1 xây mới, lối từ 2,4 m | Có thể, giờ thấp điểm | Có |
| Chợ đầu mối | Chỉ ở làn riêng | Có, phù hợp nhất |

## 13.5. Kiến trúc điều phối

```mermaid
flowchart TB
  O["Nền tảng: kiện sẵn sàng"] --> T["Bộ phân việc: người hay robot"]
  T -->|người| H["App nhân viên"]
  T -->|robot| F["Phần mềm đội robot của hãng"]
  F --> R1["Robot 1"]
  F --> R2["Robot 2"]
  R1 --- N["Trên robot: LiDAR, camera chiều sâu,<br/>SLAM, tránh vật cản, dừng an toàn"]
  F --> C["Trạm sạc, luật giao thông, vùng cấm"]
  F -->|"quá 3 phút không tới"| T
  E["Nút dừng toàn đội"] --> F
```

| Hạng mục | Yêu cầu tối thiểu khi chọn mua |
|---|---|
| Cảm biến | LiDAR an toàn, camera chiều sâu nhìn được vật thấp, cảm biến va chạm |
| Tốc độ | 0,5–0,6 m/s khi có khách; 1,0 m/s ở làn riêng |
| Phanh | Dừng trước vật cản ở quãng cách kiểm chứng được, kể cả sàn ẩm |
| Pin | Đủ một ca 6 giờ có tải; sạc xen kẽ |
| Bản đồ | Tạo lại được trong một buổi khi chợ đổi bố trí |
| Phần mềm | API nhiệm vụ và trạng thái có tài liệu; chạy được khi mất Internet |
| Chống nước | Từ IP54 cho khu hàng ướt, hoặc cấm vào khu cá |
| Thủ công | Đẩy tay được khi tắt nguồn; có lái bằng điều khiển |

## 13.6. Vận hành giữa người mua và tiểu thương

Robot **không** đi vào quầy và **không** tự giao cho khách trong lối đi đông. Tuyến đề xuất: trạm gom đầu dãy ↔ điểm tập kết. Người bán hoặc nhân viên gom đặt tote đã niêm vào khoang và quét; robot tới điểm tập kết, nhân viên quét rồi lấy ra.

## 13.7. Thử an toàn trước khi chạy cùng khách

1. Người giả bằng xốp cao 0,9 m và 1,7 m, đi ngang ở 3 góc: dừng 30/30 lần.
2. Vật thấp 10 cm, chân bàn, dây treo, túi nilon trong, vũng nước.
3. Mất Wi-Fi, mất định vị, pin yếu: dừng tại chỗ an toàn.
4. Nút dừng trên thân và nút dừng toàn đội: dưới 1 giây nhận lệnh.
5. Chạy 2 tuần ngoài giờ, 2 tuần giờ thấp điểm có người đi kèm, sau đó mới cân nhắc mở rộng.

## 13.8. Khi robot không hoạt động được

| Tình huống | Xử lý |
|---|---|
| Lối bị chặn | Chờ 30 giây, thử đường khác, quá 3 phút thì gọi người |
| Mưa, sàn ướt | Quản lý ca đóng tuyến bằng một nút |
| Phiên chợ Tết, đông bất thường | Tắt robot, dùng xe đẩy |
| Hỏng giữa đường | Người đẩy vào khu dừng; hàng chuyển sang xe đẩy, quét bàn giao lại |
| Va chạm người | Dừng toàn đội, sơ cứu, giữ nhật ký, báo cáo; chỉ chạy lại khi có người phụ trách an toàn duyệt |
