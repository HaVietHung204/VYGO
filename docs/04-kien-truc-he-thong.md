# 4. Sơ đồ kiến trúc hệ thống

## 4.1. Quyết định kiến trúc

**Chọn: khối đơn chia module (modular monolith), một cơ sở dữ liệu PostgreSQL, nhiều ứng dụng đầu cuối.** Vi dịch vụ (microservices) không phù hợp ở GĐ1–3: đội 3–5 lập trình viên, dưới 1.000 đơn mỗi ngày, trong khi chi phí vận hành tăng nhiều lần.

Tính tải để kiểm tra: 1.000 đơn/ngày, mỗi đơn khoảng 60 yêu cầu API, 60% dồn vào 3 giờ sáng. Đỉnh trung bình là 1.000 × 60 × 0,6 ÷ 10.800 ≈ 3,3 yêu cầu/giây; nhân 10 cho đột biến vẫn chỉ khoảng 33 yêu cầu/giây. Một máy chủ 4 vCPU/8 GB xử lý được mức này.

| Khi nào tách dịch vụ | Dấu hiệu đo được |
|---|---|
| Tách cổng thiết bị (IoT) | Trên 200 thiết bị gửi dữ liệu liên tục, hoặc bắt đầu GĐ4 |
| Tách AI | Độ trễ AI ảnh hưởng luồng đặt hàng, hoặc cần thư viện Python/GPU riêng |
| Tách điều phối đơn, robot | Bắt đầu GĐ5 |
| Tách báo cáo | Truy vấn báo cáo chiếm trên 30% tải cơ sở dữ liệu |

## 4.2. Sơ đồ tổng thể

```mermaid
flowchart TB
  subgraph FE["Kênh sử dụng"]
    A1["App/web người mua"]
    A2["App người bán"]
    A3["Kiosk"]
    A4["App nhân viên vận hành"]
    A5["Web quản trị chợ"]
    A6["Website giới thiệu"]
  end
  GW["Cổng vào: TLS, giới hạn tần suất, WAF"]
  subgraph CORE["Khối ứng dụng chính, chia module"]
    B1["Tài khoản và phân quyền"]
    B2["Chợ, quầy, bản đồ"]
    B3["Sản phẩm, giá, tồn kho"]
    B4["Danh sách, đơn hàng, QR"]
    B5["Thanh toán, đối soát"]
    B6["Tập kết, giao nhận"]
    B7["Thiết bị"]
    B8["Thông báo, phản ánh, báo cáo"]
    B9["Cổng AI"]
  end
  subgraph DATA["Dữ liệu"]
    C1[("PostgreSQL + PostGIS + pgvector")]
    C2[("Redis")]
    C3[("Kho ảnh S3")]
  end
  subgraph EXT["Dịch vụ ngoài"]
    D1["Ngân hàng / cổng thanh toán"]
    D2["Zalo, SMS, push"]
    D3["API mô hình AI"]
    D4["Hóa đơn điện tử, định danh"]
    D5["Đơn vị giao hàng"]
  end
  subgraph EDGE["Tại chợ, từ GĐ3"]
    E1["Gateway biên"]
    E2["Cân, cảm biến, máy in"]
    E3["PLC băng chuyền, GĐ4"]
    E4["Phần mềm đội robot, GĐ5"]
  end
  FE --> GW --> CORE
  CORE --> DATA
  B5 --> D1
  B8 --> D2
  B9 --> D3
  B1 --> D4
  B6 --> D5
  B7 <--> E1
  E1 --- E2
  E1 --- E3
  E1 --- E4
```

## 4.3. Sơ đồ kết nối phần mềm và phần cứng

```mermaid
flowchart LR
  subgraph Q["Quầy hàng"]
    q1["Điện thoại người bán"]
    q2["Cân thường: nhập tay"]
    q3["Cân RS232 hoặc BLE, tùy chọn"]
  end
  subgraph K["Kiosk"]
    k1["Mini PC, trình duyệt khóa"]
    k2["Máy in nhiệt USB"]
    k3["Đầu quét 2D USB"]
  end
  subgraph H["Điểm tập kết"]
    h1["Gateway biên"]
    h2["Cân RS232"]
    h3["Máy in tem LAN"]
    h4["Cảm biến nhiệt"]
    h5["PDA / điện thoại"]
    h6["Camera và đầu ghi, mạng riêng"]
  end
  subgraph AU["Tự động hóa"]
    p1["PLC"]
    p2["Băng tải, chia nhánh"]
    r1["Phần mềm đội robot"]
    r2["Robot chở hàng"]
  end
  CL["Nền tảng trên cloud"]
  q2 -.-> q1
  q3 -->|"BLE hoặc gateway"| q1
  q1 -->|"HTTPS 4G/Wi-Fi"| CL
  k2 --- k1
  k3 --- k1
  k1 -->|HTTPS| CL
  h2 -->|RS232| h1
  h4 -->|"Wi-Fi/MQTT"| h1
  h1 <-->|"MQTT qua TLS: dữ liệu lên, lệnh in xuống"| CL
  h1 --> h3
  h5 -->|HTTPS| CL
  h1 <-->|"Modbus TCP / OPC UA"| p1 --- p2
  h1 <-->|"API nhiệm vụ"| r1 --- r2
```

Phần mềm chính **không bao giờ điều khiển trực tiếp động cơ**. Nó chỉ gửi ý định ("tote T-0142 ra nhánh 3"). PLC và robot tự lo an toàn, nên mất mạng không gây nguy hiểm.

## 4.4. Hợp đồng tích hợp cần khóa ngay từ GĐ1

Đây là phần quyết định các giai đoạn sau có gắn được vào hệ thống hay không.

| Hợp đồng | Quy ước ở GĐ1 | Giai đoạn dùng lại |
|---|---|---|
| Mã định danh | UUID cho mọi bản ghi; mã ngắn in được cho quầy, tote, vị trí | 3, 4, 5 |
| `cho_id` | Có trong mọi bảng nghiệp vụ và mọi khóa truy vấn | 6 |
| Sự kiện nghiệp vụ | Bảng `su_kien` ghi cùng giao dịch (outbox): `don.tao`, `don_quay.xac_nhan`, `tote.di_chuyen` | 3, 4, 5, dữ liệu AI |
| Vị trí vật lý | Mọi nơi có mã: khu, dãy, quầy, ô kệ, cửa băng tải, trạm robot | 2, 3, 4, 5 |
| Nhiệm vụ di chuyển | Khái niệm chung "chuyển kiện X từ A tới B"; người, băng tải hay robot đều là bên thực hiện | 3, 4, 5 |
| Số đo | Luôn lưu: giá trị, đơn vị, nguồn (`nhap_tay`, `can_ket_noi`, `can_dong`), thiết bị | 3, 4 |
| API | REST có phiên bản `/v1`, tài liệu OpenAPI, khóa chống lặp | 6, đối tác |

## 4.5. Các nhóm API chính

| Nhóm | Ví dụ | Bên gọi |
|---|---|---|
| Danh mục | `GET /v1/cho/{id}/san-pham?q=` | Người mua, kiosk |
| Danh sách, đơn | `POST /v1/danh-sach`, `POST /v1/don` | Người mua, kiosk |
| Bán nhanh | `POST /v1/qr/giai-ma`, `POST /v1/don-quay/{id}/xac-nhan` | Người bán |
| Tập kết | `POST /v1/kien/{id}/ban-giao` | Nhân viên |
| Thiết bị | MQTT `cho/{cho}/tb/{id}/so-do`, `/trang-thai`, `/lenh` | Gateway |
| Nhiệm vụ | `POST /v1/nhiem-vu`, webhook trạng thái | Robot, PLC |
| Đối tác | OAuth 2.0 client credentials, webhook có chữ ký | Giao hàng, thanh toán |

## 4.6. Yêu cầu phi chức năng

| Tiêu chí | GĐ1–2 | GĐ3–5 | GĐ6 |
|---|---|---|---|
| Sẵn sàng trong giờ chợ (4h–19h) | 99,5% | 99,8% | 99,9% |
| Thời gian phản hồi API, phân vị 95 | Dưới 500 ms | Dưới 400 ms | Dưới 400 ms |
| Mất dữ liệu tối đa (RPO) | 15 phút | 5 phút | 5 phút |
| Khôi phục dịch vụ (RTO) | 4 giờ | 1 giờ | 30 phút |
| Người dùng đồng thời | 300 | 1.500 | 20.000 |

## 4.7. Sơ đồ nâng cấp giữa các giai đoạn

```mermaid
flowchart LR
  G1["GĐ1<br/>Đơn, QR, kiosk<br/>khối đơn"] --> G2["GĐ2<br/>Đặt trước, thanh toán<br/>bản đồ"]
  G2 --> G3["GĐ3<br/>Tote, kiện, ô kệ<br/>thêm gateway biên"]
  G3 -->|"đủ sản lượng"| G4["GĐ4<br/>PLC, băng tải<br/>dùng lại mã tote"]
  G3 -->|"đủ điều kiện lối đi"| G5["GĐ5<br/>Robot<br/>dùng lại nhiệm vụ di chuyển"]
  G3 --> G6["GĐ6<br/>Nhiều chợ<br/>dùng lại cho_id"]
  G4 -.-> G6
  G5 -.-> G6
```

GĐ6 rẽ thẳng từ GĐ3. **Không cần làm băng chuyền hay robot mới được mở thêm chợ.**
