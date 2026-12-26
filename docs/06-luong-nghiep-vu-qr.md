# 6. Sơ đồ luồng nghiệp vụ, vòng đời đơn hàng và QR

## 6.1. Cấu trúc đơn

- **Danh sách:** thứ khách cần, chưa gắn quầy. Có thể tới từ AI, gõ tay hoặc kiosk.
- **Đơn tổng:** một lần đi chợ của khách.
- **Đơn quầy:** phần của từng quầy, có trạng thái và tiền riêng. Quầy A chậm không chặn quầy B.
- **Dòng đơn:** luôn có đủ số lượng dự kiến/thực tế và giá dự kiến/thực tế.

**Hai cách gắn quầy**, giải quyết việc một món có nhiều quầy bán:

| | Danh sách mở | Đặt quầy cụ thể |
|---|---|---|
| Cách làm | Khách cầm QR, ghé quầy nào cũng được; quầy quét rồi nhận dòng hàng mình bán | Khách chọn quầy trước, hoặc hệ thống đề xuất |
| Dùng cho | Tự đi lấy (GĐ1) | Đặt trước, nhận tập trung, giao nhà |
| Chống bán trùng | Dòng được khóa cho quầy đầu tiên xác nhận | Quầy đã xác định sẵn |

Khi hệ thống đề xuất quầy, thứ tự ưu tiên là: quầy quen của khách, còn hàng, giá, đánh giá, rồi xoay vòng công bằng. Quy tắc này phải công khai với tiểu thương và **không bán vị trí ưu tiên mà không ghi nhãn quảng cáo**.

## 6.2. Ba trục trạng thái độc lập

```mermaid
stateDiagram-v2
  direction LR
  state "Chuẩn bị" as CB {
    state "Chờ xác nhận" as ChoXacNhan
    state "Đã nhận" as DaNhan
    state "Từ chối" as TuChoi
    state "Hết hạn" as HetHan
    state "Đang chuẩn bị" as DangChuanBi
    state "Chờ khách duyệt" as ChoKhachDuyet
    state "Đã hủy" as DaHuy
    state "Sẵn sàng" as SanSang
    [*] --> ChoXacNhan
    ChoXacNhan --> DaNhan
    ChoXacNhan --> TuChoi
    ChoXacNhan --> HetHan
    DaNhan --> DangChuanBi
    DangChuanBi --> ChoKhachDuyet: thiếu, thay thế, vượt giá
    ChoKhachDuyet --> DangChuanBi
    ChoKhachDuyet --> DaHuy
    DangChuanBi --> SanSang
  }
```

| Trục | Trạng thái |
|---|---|
| Chuẩn bị | Chờ xác nhận, Đã nhận, Đang chuẩn bị, Chờ khách duyệt, Sẵn sàng, Từ chối, Hết hạn, Đã hủy |
| Thanh toán | Chưa trả, Chờ xác nhận tiền, Đã trả, Hoàn một phần, Hoàn toàn bộ |
| Nhận hàng | Chưa nhận, Đã gom, Ở điểm tập kết, Đã giao khách, Quá hạn nhận, Trả lại |

Đơn tổng **hoàn tất** khi mọi đơn quầy ở trạng thái kết thúc. Trạng thái đơn tổng là giá trị tính ra, không ai sửa tay.

## 6.3. Luồng A: Khách tự lấy tại quầy (GĐ1)

```mermaid
sequenceDiagram
  actor M as Người mua
  participant S as Hệ thống
  actor B as Người bán
  M->>S: Chọn món, số người, ngân sách
  S-->>M: Danh sách nguyên liệu và giá dự kiến
  M->>S: Chốt danh sách
  S-->>M: QR và mã 6 số
  M->>B: Đưa QR hoặc phiếu giấy
  B->>S: Quét mã
  S-->>B: Các dòng thuộc ngành hàng của quầy
  B->>B: Cân hàng
  B->>S: Số lượng và giá thực tế
  S-->>M: Số tiền quầy này, hỏi duyệt nếu lệch
  M->>S: Đồng ý
  M->>B: Trả tiền mặt hoặc chuyển khoản tới tài khoản người bán
  B->>S: Xác nhận đã nhận tiền và giao hàng
  S-->>M: Cập nhật còn thiếu món gì, quầy gợi ý tiếp theo
```

## 6.4. Luồng B: Đặt trước và nhận tập trung (GĐ3)

```mermaid
sequenceDiagram
  actor M as Người mua
  participant S as Hệ thống
  actor B as Người bán
  actor N as Nhân viên gom
  actor T as Điểm tập kết
  M->>S: Đặt đơn, chọn khung giờ, thanh toán hoặc đặt cọc
  S->>B: Gửi đơn quầy, hạn xác nhận 10 phút
  B->>S: Nhận, cân, đóng túi, dán mã
  S->>N: Tuyến gom theo dãy
  N->>B: Quét nhận hàng
  N->>T: Quét bàn giao vào ô kệ
  T->>S: Kiểm đủ, cân lại mẫu, tách nhóm nhiệt
  alt Thiếu hàng
    S->>M: Chọn chờ, thay thế hoặc hoàn tiền dòng thiếu
  end
  S-->>M: Đơn sẵn sàng, mã nhận một lần
  M->>T: Đưa mã nhận
  T->>S: Quét, bàn giao, đóng đơn
```

Khung giờ gom gợi ý: 30 phút một lượt. Đơn chỉ hứa giờ nhận sau khi **tất cả** quầy đã xác nhận.

## 6.5. Luồng C: Giao tận nhà (tương lai)

Luồng C là luồng B cộng thêm chặng cuối: điểm tập kết bàn giao cho đơn vị giao hàng. Khuyến nghị dùng đối tác giao hàng, không tự lập đội xe. Điều kiện mở: luồng B đạt tỷ lệ đơn đủ và đúng từ 97% trong 8 tuần; có thùng giữ nhiệt; bán kính ban đầu 3 km; hàng tươi giao trong 90 phút từ lúc đóng gói. Dữ liệu cần có sẵn từ GĐ3: nhóm nhiệt, kích thước kiện, bằng chứng giao.

## 6.6. Xử lý ngoại lệ

| Tình huống | Hệ thống làm gì | Ai quyết | Tiền |
|---|---|---|---|
| Nhiều quầy cùng bán một món | Danh sách mở: quầy đầu xác nhận thì khóa dòng; đặt trước: khách chọn hoặc nhận đề xuất | Khách | – |
| Quầy hết hàng | Quầy bấm "Hết"; tồn chuyển về Hết; đề xuất tối đa 3 quầy khác | Khách | Không thu |
| Sản phẩm thay thế | Quầy đề xuất món, giá, số lượng; không trả lời trong 5 phút thì coi như **không đồng ý** | Khách | Theo món mới |
| Bán thiếu số lượng | Dòng tách thành "đã bán" và "còn thiếu"; phần thiếu mở lại cho quầy khác | Khách | Theo lượng thực |
| Cân lệch | Lệch trong ±10% tự chấp nhận (khách chỉnh được); vượt thì hỏi khách | Khách | Theo lượng thực |
| Giá thực tế cao hơn dự kiến | Trên giá đang niêm yết thì chặn và yêu cầu khách duyệt | Khách | Theo giá được duyệt |
| Người bán xác nhận nhầm | Hoàn tác trong 2 phút, trước khi khách trả tiền; sau đó tạo phiếu điều chỉnh hai bên cùng xác nhận | Hai bên | Bút toán đảo, không sửa bản ghi cũ |
| Khách đổi ý trước khi quầy cắt, cân hàng | Hủy tự do | Khách | Hoàn đủ |
| Khách đổi ý sau khi đã chế biến theo yêu cầu | Quầy có quyền từ chối; có thể giảm trừ | Quầy, rồi bàn hỗ trợ | Theo chính sách công bố |
| Hủy một phần | Hủy từng dòng hoặc từng đơn quầy; đơn khác không đổi | Khách | Hoàn đúng phần hủy |
| QR bị quét nhiều lần | Cùng quầy: mở lại đơn hiện có. Quầy khác: chỉ thấy dòng còn mở. Mã nhận hàng: chỉ thành công một lần | Hệ thống | Khóa chống lặp nên không thu hai lần |
| Người bán mất mạng | Máy lưu tạm, đánh dấu "chờ đồng bộ"; phiếu giấy là căn cứ | – | Tiền mặt hoặc QR ngân hàng tĩnh của quầy |
| Hai máy cùng sửa một đơn | Kiểm tra `phien_ban`; bản đến sau phải xem lại | Người sửa sau | – |
| Đơn tập kết bị thiếu | Dòng thiếu đỏ; gọi quầy; quá 15 phút thì hỏi khách: thay, chờ, hoàn | Khách | Hoàn dòng thiếu trong ngày |
| Khách không đến nhận | Nhắc ở phút 0, 30, 60. Hàng tươi giữ tới hết ngày trong tủ mát; sau đó theo chính sách | Quản lý ca | Đơn trả trước: trừ phí hàng hủy đã công bố |
| Đổi trả hàng tươi | Báo trong 2 giờ kèm ảnh; lỗi rõ thì đổi hoặc hoàn | Quầy, rồi bàn hỗ trợ trong 24 giờ | Hoàn về kênh đã trả |
| Tranh chấp cân | Cân đối chứng đã kiểm định tại ban quản lý | Ban quản lý | Theo cân đối chứng |

## 6.7. Thiết kế QR

### Bốn loại mã

| Loại | Gắn với | Hiệu lực | Số lần dùng |
|---|---|---|---|
| Mã đơn tổng | Đơn của khách | Đến hết ngày chợ | Nhiều lần, mỗi lần theo quyền người quét |
| Mã nhận hàng | Lần nhận ở điểm tập kết | 4 giờ, có thể phát lại | Một lần |
| Mã quầy | Vị trí quầy | Lâu dài, đổi được | Không giới hạn; chỉ mở trang quầy |
| Mã kiện/tote | Kiện hàng | Vòng đời kiện | Chỉ nhân viên quét |

### Nội dung và bảo mật

Nội dung QR: `https://<ten-mien>/q/<loai>.<token>`. Token là 128 bit ngẫu nhiên, mã hóa Base32 (26 ký tự). QR **không chứa** tên, số điện thoại, danh sách hàng hay số tiền.

1. Máy chủ chỉ lưu bản băm SHA-256 của token.
2. Quét chỉ có tác dụng khi người quét **đã đăng nhập đúng vai trò**. Người lạ quét chỉ thấy trang "Đây là mã đơn chợ".
3. Người bán chỉ thấy dòng thuộc ngành hàng của mình, không thấy tổng đơn hay hàng mua ở quầy khác.
4. Mã 6 số dự phòng chỉ dùng trong chợ, trong ngày, khóa sau 5 lần sai theo thiết bị.
5. Mã nhận hàng dùng khóa chống lặp ở cơ sở dữ liệu, bảo đảm chỉ một lần thành công.
6. Khách có thể hủy mã và tạo lại. Mọi lần quét đều được ghi.
7. QR thanh toán là loại riêng, do ngân hàng phát hành. App hiển thị **tên chủ tài khoản đã xác minh của quầy** để tránh mã bị dán đè.

### Khi người bán không có mạng

QR không chứa danh sách hàng, nên máy mất mạng không xem được đơn mới. Giải pháp: phiếu kiosk và màn hình khách **luôn hiện danh sách bằng chữ**; người bán bán như bình thường, app lưu mã vừa quét và ghi nhận lại khi có mạng. Đơn đặt trước đã tải về máy thì vẫn xem và xác nhận được.

## 6.8. Luồng tiền theo giai đoạn

| Giai đoạn | Dòng tiền | Lý do |
|---|---|---|
| 1 | Khách trả **thẳng cho từng người bán** (tiền mặt, QR ngân hàng của quầy). Nền tảng chỉ ghi nhận trạng thái | Không giữ tiền hộ; đơn giản cho tiểu thương. Theo nguồn thứ cấp, nền tảng phải khấu trừ thuế thay người bán khi có **đồng thời** chức năng đặt hàng và thanh toán [L05]; cần luật sư xác nhận trường hợp chỉ có đặt hàng |
| 2 | Tùy chọn trả một lần trong app qua **đối tác thanh toán được cấp phép**, đối tác chia tiền cho các quầy | Cần đối soát, hoàn tiền và khấu trừ thuế |
| 3 | Đơn nhận tập trung phải trả trước hoặc đặt cọc | Giảm rủi ro khách không đến nhận |

**Khuyến nghị: không để tiền hàng đi qua tài khoản của đơn vị vận hành** khi chưa có ý kiến pháp lý về trung gian thanh toán.
