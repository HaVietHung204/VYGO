# 12. Thiết kế băng chuyền và tự động hóa

## 12.1. Kết luận trước

Băng chuyền **chỉ đặt trong điểm tập kết**, không chạy qua lối đi giữa các quầy. Lý do: lối đi chợ hẹp, là đường thoát nạn, sàn ướt, và mỗi quầy có nhịp khác nhau. Chỉ đầu tư khi điểm tập kết đạt **khoảng 650 đơn/ngày**.

## 12.2. Vì sao là 650 đơn/ngày

| Bước | Tính toán |
|---|---|
| Đầu tư GĐ4 Tiêu chuẩn | 1.574 triệu đồng, chia 60 tháng ≈ 26 triệu/tháng |
| Bảo trì và điện tăng thêm | ≈ 17 triệu/tháng |
| Tổng chi phí tháng | ≈ 43 triệu |
| Tương đương nhân viên (11,9 triệu/người) | ≈ 3,6 người |
| Phần việc phân loại, di chuyển trong nhà | 35% giờ công (giả định, cần đo) |
| Băng chuyền giảm được | 70% phần đó (giả định) |
| Số nhân viên tập kết tối thiểu để hòa vốn | 3,6 ÷ (0,35 × 0,7) ≈ 15 người |
| Quy ra đơn | × 45 đơn/người ≈ 675, làm tròn **khoảng 650 đơn/ngày** |

Một chợ hạng 2 khó đạt mức này. GĐ4 phù hợp với chợ hạng 1, chợ đầu mối, hoặc điểm tập kết phục vụ nhiều chợ.

## 12.3. Ba cấp tự động hóa

| Cấp | Cấu hình | Khi nào | Phù hợp |
|---|---|---|---|
| 1. Bán thủ công | Con lăn tự do 12 m, bàn quét, đèn chỉ ô kệ | Từ 200 đơn/ngày | Hầu hết điểm tập kết |
| 2. Băng tải có chia nhánh | 15 m truyền động, 10 m con lăn, 3 nhánh, 1 đầu đọc mã, 1 cân động, 1 PLC | Từ 650 đơn/ngày | Chợ hạng 1 |
| 3. Phân loại nhiều nhánh | 30 m truyền động, 20 m con lăn, 7 nhánh, 3 đầu đọc, 2 cân, camera kiểm | Từ 1.500 đơn/ngày | Đầu mối, trung tâm nhiều chợ |

## 12.4. Bố trí cấp 2

```mermaid
flowchart LR
  A["Bàn nạp tote"] --> B["Cảm biến có hàng"]
  B --> C["Cân động"]
  C --> D["Đầu đọc mã"]
  D --> E1["Nhánh 1: khô, rau"]
  D --> E2["Nhánh 2: mát"]
  D --> E3["Nhánh 3: đông"]
  D --> E4["Cuối băng: ngoại lệ"]
  PLC["PLC + biến tần + HMI"] -.-> B
  PLC -.-> C
  PLC -.-> D
  PLC <-->|"hỏi đích, báo kết quả"| GW["Gateway biên"]
```

**Thông số khởi điểm:** khổ băng 500 mm, cao 750 mm; tote 600 × 400 mm, tối đa 20 kg; tốc độ 0,3–0,5 m/s; khoảng cách tote 1 m. Công suất lý thuyết ở 0,4 m/s là 1.440 tote/giờ; thực tế bị giới hạn bởi người nạp, khoảng 300–500 tote/giờ. Hàng luôn nằm trong tote, không đặt trực tiếp lên băng.

## 12.5. Thành phần và vai trò

| Thành phần | Yêu cầu | Ghi chú |
|---|---|---|
| Băng tải | Khung inox hoặc nhôm, dễ rửa, mô-đun 2–3 m | Lắp mô-đun để tháo dời khi đổi mặt bằng |
| Motor, biến tần | 0,37–0,75 kW mỗi đoạn, IP55 trở lên | Khởi động mềm, đổi tốc độ |
| Cảm biến quang | IP67 | Phát hiện kẹt, đếm |
| Đầu đọc mã | Đọc 2D, tỷ lệ đọc từ 99% | Không đọc được thì ra cuối băng |
| Cân động | Sai số ±10–20 g | Chỉ để **kiểm tra lệch**, không dùng tính tiền |
| Camera nhận diện | Tùy chọn | Chỉ thêm khi đầu đọc mã không đủ |
| PLC | Đủ cổng I/O + 20% dự phòng, có Modbus TCP hoặc OPC UA | Chọn dòng nhà tích hợp tại địa phương bảo trì được |
| Chia nhánh | Đẩy ngang nhẹ hoặc con lăn xoay | Tránh va mạnh làm dập rau quả |

Khi mất kết nối với phần mềm quá 2 giây, PLC cho tote chạy thẳng ra cuối băng. Không dừng, không đoán.

## 12.6. An toàn máy

Nút dừng khẩn cấp cách nhau tối đa 10 m, dây kéo dọc băng, mạch an toàn độc lập với PLC thường. Che chắn mọi điểm cuốn kẹp. Đèn và còi báo trước khi chạy 3 giây. Khóa nguồn, treo thẻ khi bảo trì. Khách không vào khu băng chuyền. Dòng rò và tiếp địa kiểm tra định kỳ vì môi trường ẩm. Đánh giá rủi ro theo ISO 12100 trước khi chạy.

## 12.7. Bảo trì

Hằng ngày: vệ sinh, thử dừng khẩn. Hằng tuần: độ căng, lệch băng. Hằng quý: ổ trục, siết điện. Dự phòng tại chỗ: một motor, một biến tần, cảm biến, dây băng. Hợp đồng bảo trì yêu cầu có mặt trong 4 giờ.
