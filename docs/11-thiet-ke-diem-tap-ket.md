# 11. Thiết kế điểm tập kết

## 11.1. Công suất thiết kế

| Thông số | Tiết kiệm | Tiêu chuẩn | Mở rộng |
|---|---|---|---|
| Đơn/ngày | 50 | 150 | 400 |
| Đơn giờ cao điểm (25% cả ngày) | 13 | 38 | 100 |
| Quầy trung bình mỗi đơn | 4 | 4 | 4 |
| Lượt tote giờ cao điểm (gom ghép 2 đơn quầy/tote) | 26 | 76 | 200 |
| Thời gian lưu trung bình | 60 phút | 60 phút | 60 phút |
| Ô kệ cần (đơn cao điểm × 1,5) | 20 | 57 | 150 |
| Diện tích gợi ý | 20–25 m² | 45–60 m² | 110–150 m² |

Diện tích là ước tính bố trí, cần đo tại chỗ. Vị trí tốt: gần cổng xe, có điện và nước, không chắn lối thoát nạn, cách xa khu giết mổ gia cầm và nơi chứa rác.

## 11.2. Bố trí một chiều

```mermaid
flowchart LR
  I["Cửa nhận<br/>quét tote"] --> K["Bàn kiểm<br/>cân, chụp ảnh"]
  K --> D["Kệ đồ khô, rau củ<br/>nhiệt độ phòng"]
  K --> M["Tủ mát<br/>thịt, cá, 0–4 °C"]
  K --> F["Tủ đông<br/>−18 °C"]
  K -->|"không đạt"| R["Khu hàng trả lại"]
  D --> P["Bàn đóng gói<br/>in tem"]
  M --> P
  F --> P
  P --> O["Quầy trả khách<br/>màn hình gọi số"]
  O --> W["Khu rửa tote"]
  W --> I
```

Hàng sống và hàng ăn liền không đi chung bàn. Cá và hải sản để ngăn thấp nhất, có khay hứng nước.

## 11.3. Yêu cầu theo nhóm hàng

| Nhóm | Bảo quản | Đóng gói | Thời gian tối đa ngoài lạnh | Kiểm khi nhận |
|---|---|---|---|---|
| Rau lá | Phòng mát, phun ẩm nhẹ; tránh dập | Túi có lỗ, xếp trên cùng | 2 giờ | Dập, úa, đủ bó |
| Củ quả | Phòng | Túi lưới hoặc giấy | Không hạn chế trong ngày | Thối, nứt |
| Thịt tươi | 0–4 °C | Túi kín, khay riêng | 30 phút | Màu, mùi, dấu kiểm dịch |
| Cá, hải sản | 0–2 °C, đá vảy | Túi hai lớp, khay chống rò | 20 phút | Mùi, mắt, nước rò |
| Đồ khô, gia vị | Khô ráo | Giữ bao gốc | Không hạn chế | Hạn dùng, bao rách |
| Đông lạnh | −18 °C | Thùng giữ nhiệt | 15 phút | Dấu hiệu rã đông |
| Ăn liền, chín | Tách riêng, 0–4 °C hoặc trên 60 °C | Hộp kín | 1 giờ | Niêm phong, giờ chế biến |

Các mốc nhiệt độ và thời gian là đề xuất vận hành thận trọng, cần cán bộ an toàn thực phẩm phê duyệt trước khi áp dụng.

## 11.4. Quy trình chuẩn

1. Đầu khung giờ, in phiếu soạn dự phòng và kiểm tra nhiệt độ tủ.
2. Nhân viên gom đi theo tuyến; ghé quầy đồ khô, rau củ trước, thịt cá sau cùng.
3. Quét tote tại cửa nhận. Hệ thống chỉ ô kệ theo nhóm nhiệt.
4. Cân lại 100% thịt cá và 20% mẫu các nhóm còn lại. Khi quầy đạt 98% đúng trong 4 tuần thì giảm mẫu.
5. Đủ hàng thì đóng gói sát giờ hẹn, in tem có mã đơn, số kiện và nhóm nhiệt. **Tem không in tên đầy đủ hay số điện thoại.**
6. Khách đưa mã, nhân viên quét, đối chiếu số kiện rồi trao.
7. Cuối ngày: rửa tote, khử khuẩn, ghi hàng hủy, đối soát.

## 11.5. Kinh tế của điểm tập kết

Giả định: một nhân viên xử lý 45 đơn/ngày (gồm gom, kiểm, đóng gói, trả hàng); chi phí một nhân viên 11,9 triệu đồng/tháng đã gồm 25% cho bảo hiểm và phụ cấp; một quản lý ca; 50 triệu đồng/tháng cho mặt bằng, điện, bảo trì, vật tư.

| Đơn/ngày | Nhân viên | Chi phí trực tiếp (triệu/tháng) | Chi phí mỗi đơn (đồng) |
|---|---:|---:|---:|
| 50 | 2 | 101 | 67.500 |
| 100 | 3 | 113 | 37.708 |
| 150 | 4 | 125 | 27.778 |
| 250 | 6 | 149 | 19.833 |
| 400 | 9 | 184 | 15.365 |
| 600 | 14 | 244 | 13.542 |

Giả định: 45 đơn/người/ngày, tối thiểu 2 người, 30 ngày/tháng; nhân viên 11,9 triệu, quản lý ca 27,5 triệu (đã gồm 25% bảo hiểm, phụ cấp); chi phí cố định 50 triệu/tháng gồm mặt bằng, điện, vật tư, bảo trì.

**Kết luận:** nếu tổng thu trên mỗi đơn (phí dịch vụ của khách + phí của người bán) khoảng 20.000 đồng thì điểm tập kết hòa vốn vận hành ở **khoảng 250 đơn/ngày**. Dưới mức đó cần xem là đầu tư mở thị trường và giới hạn mức lỗ trước. Bảng chưa gồm lập trình, hỗ trợ người dùng và khấu hao.

Cách bắt đầu rẻ hơn: thuê theo ca, chỉ mở hai khung giờ, dùng kệ và một tủ mát. Đây là phương án Tiết kiệm của GĐ3.
