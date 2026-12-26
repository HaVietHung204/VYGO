# 9. Kiến trúc AI

## 9.1. Nguyên tắc

1. **Số học dùng công thức, ngôn ngữ dùng mô hình.** Khối lượng, tiền, tồn kho không bao giờ do mô hình ngôn ngữ tự tính.
2. **AI chỉ nói về hàng có trong dữ liệu.** Mọi món và giá trả về phải mang mã sản phẩm; mã không tồn tại thì loại.
3. **Có đường lùi không dùng AI** cho mọi chức năng.
4. **Chỉ đi qua một cổng AI nội bộ**, để đổi nhà cung cấp, giới hạn chi phí và ẩn danh dữ liệu.
5. **Không gửi tên, số điện thoại, địa chỉ** cho nhà cung cấp mô hình.
6. **Người dùng luôn biết mình đang dùng AI.** Luật Trí tuệ nhân tạo yêu cầu điều này với hệ thống tương tác trực tiếp [L08].

```mermaid
flowchart TB
  U["Yêu cầu của người dùng"] --> R{"Cần hiểu ngôn ngữ?"}
  R -- "Không, bấm nút" --> F["Bộ lọc quy tắc"]
  R -- Có --> P["Ẩn danh, kiểm tra đầu vào"]
  P --> L["Mô hình ngôn ngữ qua cổng AI"]
  F --> T["Dữ liệu: món, định lượng, giá, tồn"]
  L -->|"gọi công cụ"| T
  T --> C["Tính toán bằng công thức"]
  C --> V["Kiểm tra: mã có thật, trong ngân sách, dị ứng"]
  V -- Đạt --> O["Hiển thị để khách duyệt"]
  V -- "Không đạt" --> X["Đường lùi: gợi ý theo quy tắc"]
  X --> O
  O --> G["Ghi phản hồi ẩn danh"]
```

## 9.2. Phân loại theo mức sẵn sàng

| Nhóm | Hệ thống | Điều kiện |
|---|---|---|
| **Làm ngay bằng mô hình có sẵn** (GĐ1–2) | 1, 2, 3, 4, 5, 7 | Cần danh mục chuẩn và bộ món đã duyệt |
| **Cần 6–12 tháng dữ liệu thật** (GĐ3) | 6, 8, 9, 10, 11, 12, 13 | Chưa có dữ liệu thì dùng quy tắc |
| **Phụ thuộc phần cứng hoặc hãng** (GĐ4–5) | 14, 15 | Mua năng lực của hãng, không tự nghiên cứu |

## 9.3. Phân tích từng hệ thống

### 1. AI tư vấn món ăn

Giai đoạn áp dụng: **GĐ1**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Mô hình ngôn ngữ cỡ nhỏ, gọi công cụ tra món và hàng còn. |
| Cần dữ liệu gì | 200–300 món đã duyệt, tồn, giá, điều kiện của khách. |
| Nguồn dữ liệu | Đội nội dung soạn; hệ thống bán hàng. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Có, là lựa chọn mặc định. |
| Chi phí vận hành | Khoảng 30–600 đ mỗi lượt (Mục 9.4). |
| Độ chính xác kỳ vọng | Mục tiêu: trên 95% gợi ý dùng hàng đang có; 0 món chứa chất dị ứng đã khai. |
| Giới hạn | Khẩu vị rất riêng; không thay tư vấn dinh dưỡng. |
| Kiểm tra kết quả | Bộ 200 tình huống chạy trước mỗi lần đổi prompt hoặc mô hình. |
| Xử lý khi AI sai | Lùi về bộ lọc quy tắc; nút "Không hợp" thay ngay món khác. |

### 2. AI lập thực đơn

Giai đoạn áp dụng: **GĐ1 một ngày, GĐ2 nhiều ngày**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Thuật toán chọn có ràng buộc, mô hình ngôn ngữ nhận yêu cầu bằng lời. |
| Cần dữ liệu gì | Như hệ 1, thêm nhóm dinh dưỡng, thời gian nấu, khả năng dùng lại nguyên liệu. |
| Nguồn dữ liệu | Đội nội dung; bảng thành phần thực phẩm chính thống. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Có, cho phần hiểu lời nói. |
| Chi phí vận hành | Khoảng 50–1.200 đ mỗi thực đơn. |
| Độ chính xác kỳ vọng | Tổng tiền thực tế lệch dưới 15% so với dự toán. |
| Giới hạn | Ngân sách quá thấp thì không có lời giải. |
| Kiểm tra kết quả | Kiểm tra tự động ràng buộc: tiền, lặp món, dị ứng. |
| Xử lý khi AI sai | Báo rõ ràng buộc nào không đạt; cho khách sửa. |

### 3. AI tính định lượng nguyên liệu

Giai đoạn áp dụng: **GĐ1**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Công thức; mô hình chỉ đọc yêu cầu như "2 người lớn, 1 bé". |
| Cần dữ liệu gì | Định lượng theo khẩu phần, tỷ lệ hao hụt, quy đổi đơn vị. |
| Nguồn dữ liệu | Đầu bếp hoặc chuyên gia dinh dưỡng duyệt; phản hồi thừa/thiếu. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Chỉ cho phần đọc hiểu. |
| Chi phí vận hành | Gần như bằng 0. |
| Độ chính xác kỳ vọng | Từ 90% phản hồi "vừa đủ" sau 3 tháng. |
| Giới hạn | Khác nhau theo vùng, độ tuổi, sức ăn. |
| Kiểm tra kết quả | Kiểm thử giới hạn gam/người cho từng nhóm thực phẩm. |
| Xử lý khi AI sai | Khách chỉnh tay; món bị sửa trên 30% số lần thì đưa duyệt lại. |

### 4. AI đề xuất sản phẩm thay thế

Giai đoạn áp dụng: **GĐ1**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Bảng thay thế do người soạn, bổ sung bằng tương đồng vector. |
| Cần dữ liệu gì | Cặp thay thế theo vai trò trong món, tồn, giá. |
| Nguồn dữ liệu | Đội bếp; lịch sử khách đồng ý hay từ chối. |
| Huấn luyện riêng? | Không ở giai đoạn đầu. |
| Dùng API ngoài? | Có, để gợi ý cặp mới cho người duyệt. |
| Chi phí vận hành | Không đáng kể. |
| Độ chính xác kỳ vọng | Từ 60% đề xuất được chấp nhận. |
| Giới hạn | Thay đúng nguyên liệu nhưng sai món. |
| Kiểm tra kết quả | Chỉ dùng cặp đã duyệt cho món có rủi ro dị ứng. |
| Xử lý khi AI sai | Khách luôn phải đồng ý; im lặng là không đồng ý. |

### 5. Tìm kiếm bằng ngôn ngữ tự nhiên

Giai đoạn áp dụng: **GĐ2**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Từ đồng nghĩa + so khớp gần đúng + vector đa ngữ; mô hình nhỏ cho câu dài. |
| Cần dữ liệu gì | Danh mục, tên khác, nhật ký tìm kiếm. |
| Nguồn dữ liệu | Hệ thống; bổ sung hằng tuần. |
| Huấn luyện riêng? | Không; có thể tinh chỉnh vector sau. |
| Dùng API ngoài? | Có, hoặc mô hình vector mã nguồn mở tự chạy trên CPU. |
| Chi phí vận hành | Vài đồng mỗi lượt. |
| Độ chính xác kỳ vọng | Món đúng nằm trong 3 kết quả đầu từ 90%. |
| Giới hạn | Tiếng địa phương, tiếng ồn khi nói tại chợ. |
| Kiểm tra kết quả | Bộ 500 câu hỏi thật có đáp án. |
| Xử lý khi AI sai | Hiện "Có phải bạn tìm…" và danh mục ngành hàng. |

### 6. Nhận diện hình ảnh thực phẩm

Giai đoạn áp dụng: **Thử GĐ2; vận hành từ GĐ3**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Thử bằng mô hình ngôn ngữ có thị giác; khi ổn định dùng mô hình nhỏ (họ YOLO hoặc ViT) chạy tại biên. |
| Cần dữ liệu gì | 300–1.000 ảnh mỗi loại, chụp trong ánh sáng chợ thật. |
| Nguồn dữ liệu | Ảnh người bán đăng (có đồng ý), ảnh ở bàn kiểm hàng. |
| Huấn luyện riêng? | Có, nếu dùng tại băng chuyền hoặc bàn cân. |
| Dùng API ngoài? | Có, cho bước thử và gán nhãn sơ bộ. |
| Chi phí vận hành | API theo ảnh; tự chạy cần một máy có GPU nhỏ. |
| Độ chính xác kỳ vọng | 90–95% với 50 loại phổ biến, ảnh rõ, một món mỗi ảnh. |
| Giới hạn | Không xác định được độ an toàn, dư lượng hóa chất hay độ tươi bên trong. |
| Kiểm tra kết quả | Bộ ảnh kiểm tra tách theo quầy và thời tiết. |
| Xử lý khi AI sai | Đưa ra 3 lựa chọn cho người bấm; không tự quyết. |

### 7. Hỗ trợ người bán tạo danh mục

Giai đoạn áp dụng: **GĐ2**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Mô hình có thị giác và nhận dạng tiếng nói. |
| Cần dữ liệu gì | Ảnh sạp hàng, lời đọc "cà chua hai lăm, rau muống mười". |
| Nguồn dữ liệu | Người bán. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Có. |
| Chi phí vận hành | Khoảng 100–1.000 đ mỗi lần tạo. |
| Độ chính xác kỳ vọng | Từ 85% dòng đúng không cần sửa. |
| Giới hạn | Giọng địa phương; ảnh sạp lộn xộn. |
| Kiểm tra kết quả | Người bán duyệt từng dòng trước khi đăng. |
| Xử lý khi AI sai | Chọn tay từ danh mục ảnh. |

### 8. Dự báo nhu cầu

Giai đoạn áp dụng: **Sau 6–12 tháng dữ liệu**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Bắt đầu bằng trung bình trượt theo thứ và ngày âm lịch; sau đó LightGBM. |
| Cần dữ liệu gì | Bán theo ngày, thời tiết, lễ Tết, rằm/mùng một, giá. |
| Nguồn dữ liệu | Hệ thống; lịch; dịch vụ thời tiết. |
| Huấn luyện riêng? | Có, mô hình nhỏ, chạy CPU. |
| Dùng API ngoài? | Không cần. |
| Chi phí vận hành | Dưới 1 triệu đồng/tháng. |
| Độ chính xác kỳ vọng | Sai số tuyệt đối trung bình 20–30% ở mức món × chợ × ngày. |
| Giới hạn | Chỉ thấy phần bán qua hệ thống; mức quầy rất nhiễu. |
| Kiểm tra kết quả | So với "bằng cùng thứ tuần trước"; không tốt hơn thì không dùng. |
| Xử lý khi AI sai | Hiện khoảng, không hiện một con số. |

### 9. Phân tích hàng tồn

Giai đoạn áp dụng: **GĐ3**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Quy tắc và thống kê. |
| Cần dữ liệu gì | Nhập, bán, hủy của quầy tự nguyện ghi. |
| Nguồn dữ liệu | Người bán. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Không cần. |
| Chi phí vận hành | Không đáng kể. |
| Độ chính xác kỳ vọng | Cảnh báo đúng từ 70%. |
| Giới hạn | Phụ thuộc kỷ luật nhập liệu. |
| Kiểm tra kết quả | Người bán bấm "Đúng/Sai" với từng cảnh báo. |
| Xử lý khi AI sai | Tắt cảnh báo cho quầy không nhập đủ dữ liệu. |

### 10. Gợi ý nhập hàng

Giai đoạn áp dụng: **Sau hệ 8 và 9**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Công thức tồn an toàn dựa trên dự báo. |
| Cần dữ liệu gì | Dự báo, tồn, thời hạn bán, giá nhập nếu người bán tự khai. |
| Nguồn dữ liệu | Hệ thống và người bán. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Không cần. |
| Chi phí vận hành | Không đáng kể. |
| Độ chính xác kỳ vọng | Giảm hàng hủy từ 10% so với trước ở nhóm dùng thử. |
| Giới hạn | Không biết nguồn hàng và quan hệ mối. |
| Kiểm tra kết quả | Thử có nhóm đối chứng. |
| Xử lý khi AI sai | Chỉ là gợi ý; người bán quyết định và chịu trách nhiệm. |

### 11. Phân tích xu hướng mua sắm

Giai đoạn áp dụng: **GĐ3**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Truy vấn thống kê, phân cụm đơn giản. |
| Cần dữ liệu gì | Đơn và tìm kiếm đã ẩn danh. |
| Nguồn dữ liệu | Hệ thống. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Tùy chọn, để viết tóm tắt. |
| Chi phí vận hành | Không đáng kể. |
| Độ chính xác kỳ vọng | Số liệu khớp 100% với truy vấn gốc. |
| Giới hạn | Người dùng số không đại diện cho toàn chợ. |
| Kiểm tra kết quả | Tóm tắt phải kèm bảng số gốc. |
| Xử lý khi AI sai | Ẩn phần chữ, chỉ hiện số liệu. |

### 12. Hỗ trợ ban quản lý chợ

Giai đoạn áp dụng: **GĐ3**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Mô hình ngôn ngữ hỏi đáp trên bộ truy vấn định sẵn, đúng quyền. |
| Cần dữ liệu gì | Phản ánh, sự cố, số liệu tổng hợp. |
| Nguồn dữ liệu | Hệ thống. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Có. |
| Chi phí vận hành | Dưới 500.000 đ/tháng mỗi chợ. |
| Độ chính xác kỳ vọng | Phân loại phản ánh đúng từ 90%. |
| Giới hạn | Không được suy ra doanh thu từng quầy. |
| Kiểm tra kết quả | Đối chiếu mẫu hằng tuần; giới hạn quyền ở tầng dữ liệu. |
| Xử lý khi AI sai | Chuyển người phụ trách phân loại tay. |

### 13. Tối ưu gom đơn

Giai đoạn áp dụng: **GĐ3**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Quy tắc chia khung giờ và dãy; sau đó thuật toán tuyến (OR-Tools). |
| Cần dữ liệu gì | Vị trí quầy, thời gian chuẩn bị, giờ hẹn. |
| Nguồn dữ liệu | Bản đồ và sự kiện quét. |
| Huấn luyện riêng? | Không. |
| Dùng API ngoài? | Không; OR-Tools miễn phí. |
| Chi phí vận hành | Chạy trên máy chủ sẵn có. |
| Độ chính xác kỳ vọng | Giảm 15–25% quãng đường so với không gom tuyến (cần đo). |
| Giới hạn | Lối đi tắc giờ cao điểm. |
| Kiểm tra kết quả | Mô phỏng trên dữ liệu cũ trước khi áp dụng. |
| Xử lý khi AI sai | Nhân viên được đổi thứ tự; hệ thống ghi lý do. |

### 14. Điều phối vận chuyển

Giai đoạn áp dụng: **GĐ3 quy tắc; GĐ5 người + robot**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | Quy tắc phân việc và ước lượng thời gian đến. |
| Cần dữ liệu gì | Nhiệm vụ, người rảnh, pin, mật độ khách. |
| Nguồn dữ liệu | App vận hành, phần mềm robot. |
| Huấn luyện riêng? | Không ở giai đoạn đầu. |
| Dùng API ngoài? | Không. |
| Chi phí vận hành | Không đáng kể. |
| Độ chính xác kỳ vọng | Từ 95% nhiệm vụ tới đúng khung. |
| Giới hạn | Biến động đột ngột ở chợ. |
| Kiểm tra kết quả | So với phân việc tay trong 2 tuần. |
| Xử lý khi AI sai | Quản lý ca giành quyền điều phối bằng một nút. |

### 15. Hỗ trợ robot

Giai đoạn áp dụng: **GĐ5**

| Mục | Nội dung |
|---|---|
| Mô hình phù hợp | SLAM, phát hiện người và vật cản của hãng robot. |
| Cần dữ liệu gì | Dữ liệu cảm biến trên robot, bản đồ chợ. |
| Nguồn dữ liệu | Robot; khảo sát. |
| Huấn luyện riêng? | Không tự huấn luyện; hãng chịu trách nhiệm. |
| Dùng API ngoài? | Không; xử lý phải nằm trên robot. |
| Chi phí vận hành | Trong giá robot và phí phần mềm. |
| Độ chính xác kỳ vọng | Dưới 1 lần can thiệp trên 50 chuyến sau hiệu chỉnh. |
| Giới hạn | Sàn ướt, hàng treo thấp, trẻ em, vật trong suốt. |
| Kiểm tra kết quả | Bài thử an toàn tại chợ (Mục 13.7). |
| Xử lý khi AI sai | Dừng tại chỗ, gọi người, chuyển lái tay. |

## 9.4. Chi phí mô hình ngôn ngữ

Giả định mỗi lượt tư vấn: 3.000 token vào, 1.500 token ra; 26.000 đ/USD.

| Hạng mô hình | Giá vào/ra mỗi triệu token | Một lượt | 10.000 lượt/tháng |
|---|---|---|---|
| Cỡ nhỏ (bảng giá Anthropic, 12/2026) | 0,10 / 0,50 USD [G05] | ≈ 27 đ | ≈ 0,3 triệu đ |
| Cỡ trung (bảng giá Anthropic, 12/2026) | 2 / 10 USD [G05] | ≈ 550 đ | ≈ 5,5 triệu đ |

Giá của các nhà cung cấp khác chưa được tra trong đợt này. **Chọn mô hình bằng bộ đánh giá tiếng Việt của dự án**, thử ít nhất 3 nhà cung cấp, rồi lấy mô hình rẻ nhất đạt ngưỡng. Kết quả gợi ý phổ biến nên được lưu đệm theo ngày.

**Không cần GPU riêng ở GĐ1–3.** Tự chạy mô hình ngôn ngữ chỉ đáng xét khi luật hoặc hợp đồng buộc dữ liệu không ra ngoài.

## 9.5. Sở hữu dữ liệu AI

Tài sản cần tự sở hữu là **danh mục chuẩn, bộ món và định lượng, bảng thay thế, bộ câu hỏi đánh giá và phản hồi người dùng**. Mô hình thì thuê được và đổi được. Hợp đồng với nhà cung cấp AI phải ghi rõ dữ liệu không dùng để huấn luyện.
