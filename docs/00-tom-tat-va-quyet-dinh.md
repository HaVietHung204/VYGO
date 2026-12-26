# Dự án Hệ sinh thái Chợ thông minh: Bộ tài liệu phân tích và thiết kế

Phiên bản 1.0, lập ngày 26/12/2026. Tên thương hiệu: chưa đặt. Dự án độc lập, không gắn với nền tảng hay thương hiệu nào khác.

## Kết luận chính

1. **Giá trị nằm ở phần mềm và quy trình, không ở máy móc.** Khoảng 86% chợ cả nước là chợ hạng 3 dưới 200 điểm kinh doanh [T01]. Phần lớn sẽ dùng GĐ1–3 và không bao giờ cần băng chuyền hay robot.
2. **Đầu tư GĐ1–3 cho một chợ khoảng 3,0 / 6,6 / 13,4 tỷ đồng** (Tiết kiệm / Tiêu chuẩn / Mở rộng), chưa gồm vận hành. GĐ1 riêng khoảng 1,0 / 2,3 / 4,5 tỷ. Tính cả vận hành trong lúc triển khai, hết GĐ3 cần khoảng 4,8 / 10,4 / 20,4 tỷ (Mục 15.4). Sai số ±30% vì chưa có báo giá chính thức.
3. **Điểm tập kết hòa vốn vận hành ở khoảng 250 đơn/ngày** nếu thu khoảng 20.000 đ mỗi đơn. Dưới mức đó là khoản đầu tư mở thị trường.
4. **Băng chuyền chỉ đáng làm từ khoảng 650 đơn/ngày. Robot khó hoàn vốn ở một chợ đơn lẻ**; chỉ hợp lý khi nhiều chợ dùng chung hoặc thiếu nhân lực.
5. **Pháp lý quyết định ngày khai trương.** Nền tảng trung gian phải được xác nhận đăng ký trước khi vận hành, và xác thực điện tử người bán áp dụng từ 01/01/2027 [L01][L02].
6. **GĐ1 không giữ tiền hộ.** Khách trả thẳng cho từng người bán để giảm rủi ro thuế và giấy phép.

## Khuyến nghị

Dành 6–8 tuần khảo sát và thử bằng giấy với 10 quầy. Đạt cổng 0 thì mới lập trình GĐ1 cho 40–60 quầy với một kiosk. Sau GĐ3, mở chợ thứ hai trước khi nghĩ tới tự động hóa. Lý do đầy đủ ở Mục 20.

## Những quyết định chủ đầu tư phải xác nhận

| # | Câu hỏi | Khuyến nghị | Nếu chọn khác | Cần trước |
|---|---|---|---|---|
| Q1 | Chợ thí điểm nào? | Chợ hạng 2 đô thị, ban quản lý ủng hộ, từ 200 quầy, có chỗ trống 25–60 m² | Chợ quá nhỏ thiếu đơn; quá lớn khó kiểm soát | GĐ0 |
| Q2 | Pháp nhân nào vận hành? | Doanh nghiệp riêng cho dự án | Ảnh hưởng đăng ký, thuế, hợp đồng dữ liệu | GĐ0 |
| Q3 | Người mua dùng web hay app cài đặt ở GĐ1? | Web cài được; app Android/iOS ở GĐ2 | Thêm 25–35 người-ngày và thời gian duyệt kho ứng dụng | Lập trình GĐ1 |
| Q4 | Ngân sách và mức lỗ tối đa mỗi giai đoạn? | Duyệt từng cổng, không duyệt cả gói | Dễ mua thiết bị sớm | GĐ0 |
| Q5 | Dòng tiền GĐ1? | Trả thẳng người bán | Trả qua nền tảng kéo theo khấu trừ thuế, đối soát, câu hỏi giấy phép | Lập trình GĐ1 |
| Q6 | Thuê ngoài hay tự làm? | Kết hợp | Xem Mục 16.2 | GĐ0 |
| Q7 | Mua mấy kiosk? | 1, thêm khi trên 30 lượt/ngày | 0 vẫn chạy được với bàn hỗ trợ | GĐ1 |
| Q8 | Thu phí ai, bao nhiêu? | Miễn phí GĐ1; phí gom từ GĐ3 | Thu sớm làm khó tuyển quầy | GĐ2 |
| Q9 | Ban quản lý được xem dữ liệu gì? | Chỉ số tổng hợp theo nhóm từ 5 quầy | Xem từng quầy sẽ làm mất lòng tin | Trước khi mời tiểu thương |
| Q10 | Dữ liệu đặt ở đâu, dùng AI nước ngoài không? | Dữ liệu chính ở Việt Nam; AI nước ngoài chỉ nhận dữ liệu ẩn danh | Phải làm hồ sơ chuyển dữ liệu | Lập trình GĐ1 |
| Q11 | Ai chịu trách nhiệm chất lượng khi gom hàng? | Người bán tới lúc quét giao; điểm tập kết sau đó | Tranh chấp không có chủ | GĐ3 |
| Q12 | Có theo đuổi GĐ4, GĐ5 không? | Chỉ khi đạt điều kiện ở Mục 12.2 và 13.2 | Chấp nhận là chi phí nghiên cứu, hình ảnh | Sau GĐ3 |
| Q13 | Có làm giao tận nhà không, khi nào? | Sau GĐ3, qua đối tác | Tự lập đội giao tốn kém | Sau GĐ3 |
| Q14 | Tên thương hiệu | Đặt trước khi đăng ký tên miền, nhãn hiệu, hồ sơ nền tảng | Phải sửa hồ sơ | Nộp hồ sơ |

## Mục lục

- [1. Tổng quan và tầm nhìn dự án](01-tong-quan-tam-nhin.md)
- [2. Phân tích nhu cầu từng nhóm người dùng](02-phan-tich-nguoi-dung.md)
- [3. Danh mục toàn bộ chức năng](03-danh-muc-chuc-nang.md)
- [4. Sơ đồ kiến trúc hệ thống](04-kien-truc-he-thong.md)
- [5. Sơ đồ dữ liệu](05-so-do-du-lieu.md)
- [6. Sơ đồ luồng nghiệp vụ, vòng đời đơn hàng và QR](06-luong-nghiep-vu-qr.md)
- [7. Danh sách ứng dụng, phần mềm và so sánh công nghệ](07-ung-dung-phan-mem.md)
- [8. Danh mục phần cứng theo từng giai đoạn](08-danh-muc-phan-cung.md)
- [9. Kiến trúc AI](09-kien-truc-ai.md)
- [10. Kiến trúc IoT](10-kien-truc-iot.md)
- [11. Thiết kế điểm tập kết](11-thiet-ke-diem-tap-ket.md)
- [12. Thiết kế băng chuyền và tự động hóa](12-thiet-ke-bang-chuyen.md)
- [13. Thiết kế robot và vận chuyển tự động](13-thiet-ke-robot.md)
- [14. Lộ trình 6 giai đoạn](14-lo-trinh.md)
- [15. Bảng ngân sách](15-ngan-sach.md)
- [16. Bảng nhân sự và đơn vị triển khai](16-nhan-su.md)
- [17. Phân tích rủi ro](17-phan-tich-rui-ro.md)
- [18. Phương án vận hành](18-phuong-an-van-hanh.md)
- [19. Tiêu chí nghiệm thu](19-tieu-chi-nghiem-thu.md)
- [20. Đề xuất phương án triển khai tốt nhất](20-de-xuat-trien-khai.md)
- [Phụ lục A. Bảo mật, pháp lý và an toàn](phu-luc-a-phap-ly-bao-mat.md)
- [Phụ lục B. Nguồn tham khảo](phu-luc-b-nguon.md)

## Giới hạn của tài liệu

- **Chưa khảo sát chợ nào.** Mọi công suất dựa trên chợ giả định ở Mục 1.5.
- **Chưa có báo giá nào bằng văn bản.** Giá thiết bị đọc qua công cụ tìm kiếm; nhiều mục còn là ước tính (nhãn ƯT).
- **Chưa đọc trực tiếp văn bản luật**; cần luật sư rà Phụ lục A.
- Các chỉ số mục tiêu, năng suất và hành vi là giả định thiết kế, phải đo lại ở GĐ0–1.
