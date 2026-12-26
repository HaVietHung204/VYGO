# 10. Kiến trúc IoT

## 10.1. Khi nào cần

GĐ1–2 chỉ có kiosk, chưa cần hệ IoT riêng. IoT bắt đầu ở GĐ3 khi điểm tập kết có cân, máy in tem và tủ lạnh.

## 10.2. Kiến trúc ba lớp

```mermaid
flowchart TB
  subgraph L1["Lớp thiết bị"]
    s1["Cân RS232"]
    s2["Cảm biến nhiệt tủ mát, tủ đông"]
    s3["Máy in tem LAN"]
    s4["Đầu quét"]
    s5["PLC, robot"]
  end
  subgraph L2["Lớp biên tại chợ"]
    g1["Gateway: trình điều khiển từng loại"]
    g2["MQTT cục bộ"]
    g3["Bộ đệm 72 giờ"]
    g4["Luật an toàn cục bộ"]
  end
  subgraph L3["Lớp cloud"]
    c1["Nhận dữ liệu"]
    c2["Sổ thiết bị"]
    c3["Cảnh báo, phiếu việc"]
    c4["Nghiệp vụ đơn hàng"]
  end
  L1 --> g1 --> g2 --> g3 -->|"MQTT/TLS, chứng thư riêng"| c1
  g2 --> g4
  c1 --> c2 --> c3
  c1 --> c4
```

## 10.3. Danh mục tín hiệu

| Thiết bị | Giao tiếp | Dữ liệu | Tần suất | Cảnh báo |
|---|---|---|---|---|
| Cân bàn | RS232 → gateway | Gam, cờ ổn định, mã cân | Khi ổn định | Lệch cân chuẩn quá sai số cho phép |
| Cân BLE của quầy (tùy chọn) | BLE → app người bán | Gam | Khi ổn định | Mất kết nối |
| Tủ mát | Wi-Fi | °C, cửa mở | 1–5 phút | Trên 5 °C quá 15 phút |
| Tủ đông | Wi-Fi | °C | 5 phút | Trên −15 °C quá 30 phút |
| Kiosk | HTTPS | Nhịp, giấy, máy in | 60 giây | Mất nhịp 3 phút, sắp hết giấy |
| UPS | USB/SNMP | Pin, đang dùng pin | 30 giây | Mất điện lưới |
| Nguồn điện khu tập kết | Đồng hồ Modbus | kWh, điện áp | 5 phút | Mất pha, quá tải |
| PLC (GĐ4) | Modbus TCP/OPC UA | Trạng thái, đếm, lỗi | 1 giây | Kẹt, dừng khẩn |

Ngưỡng nhiệt là đề xuất thiết kế, cần cán bộ an toàn thực phẩm duyệt.

## 10.4. Quy tắc chọn cân

1. **Mặc định:** cân đang có, nhập số bằng tay. Đủ cho GĐ1–2.
2. **Nâng cấp nhẹ:** cân tính giá có cổng RS232, giá khoảng 1,7–2,2 triệu đồng. Dùng ở điểm tập kết và quầy bán nhiều.
3. **Cân BLE hoặc Wi-Fi:** chỉ mua khi hãng cung cấp tài liệu giao thức. Chưa tìm thấy model 30 kg có Bluetooth kèm giấy phê duyệt mẫu rõ ràng trong đợt tra cứu này.
4. Cân dùng để tính tiền phải có phê duyệt mẫu và tem kiểm định còn hạn. **Lắp thêm mạch vào cân có thể làm mất giá trị kiểm định**, nên chỉ lấy tín hiệu qua cổng sẵn có.

## 10.5. Bảo mật thiết bị

Mỗi thiết bị một chứng thư riêng, thu hồi được. Mạng thiết bị, mạng camera, mạng nhân viên và Wi-Fi khách nằm ở VLAN riêng. Không mở cổng từ Internet vào chợ; gateway chủ động kết nối ra. Bản cập nhật có chữ ký và triển khai theo từng nhóm.
