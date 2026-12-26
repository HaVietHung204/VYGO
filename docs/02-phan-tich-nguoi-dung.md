# 2. Phân tích nhu cầu từng nhóm người dùng

Các nhận định về hành vi trong phần này là **giả thuyết thiết kế** cần kiểm chứng bằng phỏng vấn ít nhất 30 người mua, 30 tiểu thương và toàn bộ ban quản lý trước khi lập trình.

## 2.1. Người mua

| Nhóm nhỏ | Nhu cầu | Vấn đề | Kênh phù hợp | Lợi ích đo được |
|---|---|---|---|---|
| Người nội trợ bận rộn, 25–45 tuổi | Quyết định nhanh bữa ăn, đi chợ một vòng | Không biết ăn gì, quên đồ, thiếu thời gian | App/web trên điện thoại | Giảm thời gian đi chợ; không mua thiếu |
| Người đi chợ thường xuyên, 45–60 tuổi | Giá đúng, hàng tươi, mối quen | Ngại app phức tạp | App chữ lớn; kiosk | Biết giá trước; giữ được mối quen |
| Người cao tuổi hoặc ít dùng smartphone | Có người giúp, thao tác ít | Chữ nhỏ, sợ bấm nhầm, không nhớ mật khẩu | Kiosk, phiếu giấy, nhân viên hỗ trợ | Hoàn thành mua mà không cần tài khoản |
| Người trẻ, người ở trọ | Khẩu phần nhỏ, ngân sách rõ | Ngại mặc cả, không biết chọn hàng | App | Có giá, có hướng dẫn chọn |
| Khách mua sỉ nhỏ (quán ăn) | Đặt trước, số lượng lớn, đều đặn | Gọi điện nhiều mối, hay sai | App, đơn lặp lại | Đơn định kỳ; đối chiếu rõ |

### Chức năng người mua theo kênh và mức ưu tiên

| Chức năng | Điện thoại | Kiosk | Mức | Giai đoạn |
|---|---|---|---|---|
| Đăng ký, đăng nhập bằng số điện thoại | Có | Không cần đăng nhập | Bắt buộc | 1 |
| Tìm hàng, tìm quầy, xem giá, tình trạng hàng | Có | Có | Bắt buộc | 1 |
| Xem thông tin người bán | Có | Rút gọn | Bắt buộc | 1 |
| Bản đồ chợ | Sơ đồ có số quầy | Sơ đồ, in chỉ dẫn | Bắt buộc | 1; chỉ đường ở 2 |
| AI hôm nay ăn gì, lập thực đơn, tính nguyên liệu, dự toán | Có | Có, dạng chọn nút | Bắt buộc | 1; nhiều ngày ở 2 |
| Gợi ý nguyên liệu thay thế | Có | Có | Bắt buộc | 1 |
| Danh sách mua hàng, tạo đơn, QR | Có | Có, in phiếu | Bắt buộc | 1 |
| Theo dõi trạng thái | Có | Quét phiếu để xem | Bắt buộc | 1 |
| Nhận tại quầy | Có | Có | Bắt buộc | 1 |
| Thanh toán trực tiếp cho người bán | Có | Có | Bắt buộc | 1 |
| Đặt trước | Có | Không | Bắt buộc | 2 |
| Thanh toán trong ứng dụng | Có | Có | Tùy chọn | 2 |
| Đánh giá, phản ánh | Có | Phản ánh nhanh | Bắt buộc | Phản ánh 1; đánh giá 2 |
| Lịch sử mua, mua lại | Có | Không | Bắt buộc | 1 |
| Nhận tập trung | Có | Có | Bắt buộc | 3 |
| Giao tận nhà | Có | Không | Tương lai | Sau 3 |

### Người cao tuổi và người không quen smartphone

Có **bốn đường vào**, mỗi đường đều đi tới cùng một đơn hàng:

1. **Kiosk không đăng nhập.** Chọn bằng ảnh, tối đa 4 lựa chọn mỗi màn hình, chữ từ 24 pt, có nút "Đọc to" và nút "Gọi người giúp". Kết thúc là phiếu giấy có QR, mã 6 số và danh sách chữ lớn.
2. **Bàn hỗ trợ.** Nhân viên nhập hộ trong chưa tới 3 phút rồi in phiếu.
3. **Người thân đặt hộ.** Con cháu đặt trên điện thoại, người đi chợ chỉ cần mã 6 số.
4. **Nói thay vì gõ** (GĐ2). Kiosk và app nhận giọng nói tiếng Việt, luôn hiển thị lại để xác nhận.

Kiosk tự xóa phiên sau 60 giây không thao tác, không hiện số điện thoại đầy đủ, không giữ dữ liệu cá nhân trên máy.

**Quyền của người mua:** xem và xóa dữ liệu của mình; hủy trong điều kiện ở Mục 6.6; không thấy số điện thoại cá nhân của người bán trừ khi người bán cho phép.

## 2.2. Người bán và tiểu thương

| Vấn đề thực tế | Thiết kế đáp ứng |
|---|---|
| Tay ướt, bận, chỉ có một tay | Nút tối thiểu 56 px, luồng bán nhanh tối đa 3 chạm, có đọc to nội dung đơn |
| Máy cũ, dung lượng ít, mạng yếu | App dưới 40 MB, hỗ trợ Android 9 trở lên, lưu tạm khi mất mạng |
| Giá đổi trong ngày | Đổi giá một chạm trên danh sách "hàng hôm nay"; giá có thời hạn tới cuối buổi |
| Ngại nhập kho chi tiết | Tồn kho ba mức: Còn / Sắp hết / Hết; nhập số lượng là tùy chọn |
| Sợ lộ doanh thu | Trang "Ai thấy gì" bằng tiếng Việt đơn giản; ban quản lý chỉ thấy số tổng hợp |
| Người nhà trông quầy hộ | Tài khoản phụ chỉ bán hàng, không thấy báo cáo |

### Chế độ A: Bán hàng nhanh (mặc định)

Màn hình chính chỉ có ba nút: **Quét mã**, **Đơn đang chờ (số)**, **Hàng hôm nay**.

Sau khi quét, người bán thấy các dòng hàng thuộc ngành của mình. Mỗi dòng có ô số lượng thực tế, giá, và ba nút: **Bán**, **Hết hàng**, **Đổi món khác**. Bấm **Xác nhận** thì người mua thấy ngay tổng tiền thực tế và cách trả.

### Chế độ B: Quản lý đầy đủ

| Chức năng | Mức | Giai đoạn |
|---|---|---|
| Đăng ký gian hàng, sản phẩm, giá, còn/hết | Bắt buộc | 1 |
| Quản lý đơn, thông báo, doanh thu ngày | Bắt buộc | 1 |
| Nhân viên và quyền | Bắt buộc | 1 (tối đa 2 người); đầy đủ ở 2 |
| Tồn kho theo số lượng, hàng nhập, hàng tồn | Tùy chọn | 2 |
| Đơn đặt trước, hàng bán chạy, khuyến mãi | Bắt buộc | 2 |
| AI: tạo danh mục từ ảnh hoặc giọng nói | Tùy chọn | 2 |
| AI: gợi ý nhập hàng | Tương lai | Sau khi có ít nhất 6 tháng dữ liệu |

**Thiết bị bắt buộc:** một điện thoại thông minh đang dùng. Quầy không có điện thoại phù hợp dùng **thẻ quầy bằng giấy**: người mua quét mã quầy, tự nhập số lượng, người bán xác nhận bằng mã PIN trên máy người mua.

## 2.3. Ban quản lý chợ

| Nhóm chức năng | Nội dung | Giai đoạn |
|---|---|---|
| Danh bạ | Gian hàng, tiểu thương, ngành hàng, nhân viên, sơ đồ | 1 |
| Giám sát | Kiosk, thiết bị, quầy đang mở, sự cố | 1 |
| Phản ánh | Nhận, phân loại, hạn xử lý, trả lời | 1 |
| Phân quyền | Vai trò theo chợ và khu vực | 1 |
| Báo cáo | Lượng khách số, đơn, ngành hàng, giờ cao điểm | Cơ bản 1; đầy đủ 2 |
| Tập kết và vận chuyển | Ca làm, sản lượng, đơn trễ | 3 |

### Ranh giới dữ liệu

| Dữ liệu | Người bán | Ban quản lý | Đơn vị vận hành nền tảng | Người mua |
|---|---|---|---|---|
| Tên quầy, vị trí, ngành hàng, giờ mở | Sửa | Xem, duyệt | Xem | Xem |
| Giấy tờ pháp lý, chứng nhận an toàn thực phẩm | Sửa | Xem | Xem để xác minh | Chỉ thấy trạng thái |
| Giá niêm yết | Sửa | Xem như người mua | Xem | Xem |
| Doanh thu, số đơn của **từng quầy** | Xem | **Không** | Chỉ khi có lý do hỗ trợ, có ghi vết | Không |
| Doanh thu tổng theo ngành hàng | Xem mức chung | Xem khi nhóm có **từ 5 quầy** và không quầy nào chiếm quá 50% | Xem | Không |
| Giá nhập, nhà cung cấp, tồn kho | Xem | **Không** | **Không** dùng cho mục đích khác | Không |
| Danh tính khách của quầy | Tên gọi, mã đơn | Không | Có, hạn chế | Của chính mình |
| Phản ánh liên quan quầy | Xem, trả lời | Xem | Xem | Của chính mình |

Cơ quan nhà nước yêu cầu dữ liệu theo luật là ngoại lệ; mỗi lần cung cấp phải ghi vết và do người phụ trách pháp lý duyệt.

## 2.4. Nhân viên vận hành

Một ứng dụng duy nhất, màn hình thay đổi theo vai trò. Tất cả đều quét mã để ghi nhận bàn giao, nên luôn biết hàng đang ở tay ai.

| Vai trò | Màn hình chính | Thao tác | Dữ liệu ghi | Giai đoạn |
|---|---|---|---|---|
| Nhân viên điểm tập kết | Đơn chờ gom theo giờ hẹn | Quét tote, xếp ô kệ, báo thiếu | Giờ đến, ô kệ, người nhận | 3 |
| Kiểm hàng | Danh sách dòng hàng, ảnh mẫu | Cân lại, chấm đạt/không đạt, chụp ảnh | Cân thực, lý do loại | 3 |
| Đóng gói | Đơn đã đủ | Tách sống/chín/lạnh, in tem | Số kiện, nhiệt độ | 3 |
| Vận chuyển nội bộ | Tuyến gom theo dãy quầy | Quét nhận ở quầy, quét giao ở điểm tập kết | Thời gian, tote | 3 |
| Giao hàng | Tuyến giao, bản đồ | Nhận, giao, thu mã xác nhận | Vị trí khi giao, bằng chứng | Sau 3 |
| Bảo trì kiosk, thiết bị | Phiếu sự cố, tình trạng thiết bị | Nhận việc, làm theo danh mục, đóng phiếu | Linh kiện, thời gian dừng | 1 (đơn giản) |
| Quản lý robot | Bản đồ đội, pin, cảnh báo | Gọi, tạm dừng, chuyển lái tay | Nhật ký can thiệp | 5 |
