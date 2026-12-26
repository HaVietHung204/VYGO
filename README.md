# VYGO
# Chợ thông minh

Web app và API cho chợ truyền thống. Viết bằng C# / .NET 10, Blazor WebAssembly, MySQL.

## Chạy trên Windows

1. Cài [.NET 10 SDK](https://dotnet.microsoft.com/download) và MySQL 8.4 (hoặc 8.0).
2. Mở MySQL Workbench, chạy một lần:

   ```sql
   create database chothongminh character set utf8mb4 collate utf8mb4_0900_ai_ci;
   create user 'cho'@'localhost' identified by 'cho_dev_local';
   grant all on `chothongminh%`.* to 'cho'@'localhost';
   ```

3. Trong thư mục dự án:

   ```
   dotnet run --project src/ChoThongMinh.Api
   ```

   Hoặc mở `ChoThongMinh.slnx` bằng Visual Studio, đặt `ChoThongMinh.Api` làm dự án khởi động, bấm F5.
4. Mở http://localhost:5080. Lần đầu trang sẽ yêu cầu tạo tài khoản quản trị; đánh dấu "Tạo chợ mẫu" để có dữ liệu thử.

Bảng dữ liệu được tạo và nâng cấp tự động khi khởi động.

Mật khẩu `cho_dev_local` chỉ dùng trên máy lập trình. Khi đưa lên mạng: đổi mật khẩu MySQL, đặt chuỗi kết nối bằng biến môi trường `ConnectionStrings__Main`, dùng HTTPS và đặt `ASPNETCORE_ENVIRONMENT=Production`.

## Màn hình cân

Vào **Bán hàng**, chọn quầy, bấm **Mở màn hình cân** (địa chỉ `/can/{mã quầy}`). Bấm F11 để xem toàn màn hình.

- Số kg hiện lấy từ cân giả lập. Có cân thật thì viết một lớp theo giao diện `IScale` (`src/ChoThongMinh.Ui/Services/Scale.cs`) và đăng ký thay `SimulatedScale` trong `src/ChoThongMinh.Web/Program.cs`.
- Bấm **Bật camera AI** để dùng webcam. AI học theo từng quầy: mỗi lần người bán chọn món rồi thêm vào hóa đơn là một lần dạy. Nên dạy mỗi món từ 3 lần.
- Lần đầu dùng AI, máy chủ tự tải mô hình DINOv2-small (24 MB) về `App_Data/models`, sau đó chạy ngay trên CPU, không cần mạng.
- **Phân tích ảnh** và ô **Hỏi AI** dùng thêm mô hình đọc được cả chữ lẫn ảnh, xem mục dưới. Không cài thì cân, nhận diện và gợi ý có sẵn vẫn chạy.
- Trình duyệt chỉ cho dùng camera ở `localhost` hoặc HTTPS.
- Nhập ngân hàng và số tài khoản trong **Thông tin quầy** để hiện mã QR. Máy chưa tự biết tiền đã về.

## Trợ lý AI (hiểu câu nói và ảnh)

Chạy ngay trên máy, câu nói và ảnh không gửi ra ngoài.

1. Cài [Ollama](https://ollama.com/download) cho Windows.
2. Chạy một lần: `ollama pull gemma4:12b` (khoảng 8 GB, vừa card đồ họa 12 GB).
3. Mở màn hình cân, thẻ **Gợi ý nấu**.

Đổi mô hình hoặc địa chỉ máy chạy AI ở mục `Ai` trong `src/ChoThongMinh.Api/appsettings.json`.

**Nói thay cho gõ:** bấm **Bấm để nói** trong thẻ **Gợi ý nấu**. Lần đầu máy chủ tự tải mô hình Whisper large-v3-turbo (574 MB) về `App_Data/models`, vài phút sau là dùng được và không cần mạng nữa. Mô hình chạy bằng CPU. Trình duyệt chỉ cho dùng micro ở `localhost` hoặc HTTPS.

AI chỉ đề xuất món. Giá, tổng tiền, giới hạn số tiền và danh sách phải tránh do máy chủ kiểm lại.

## Đơn nhiều quầy

1. Khách bấm **Thêm vào giỏ** ở nhiều quầy rồi đặt một lần. Tại cân, bấm **Đặt … món ở quầy khác** dưới gợi ý của AI để đặt hộ khách.
2. Mỗi quầy thấy phần của mình ở thẻ **Đơn đặt** trên màn hình cân, cân xong thì khách thấy tiền thật.
3. Khách trả tiền riêng cho từng quầy bằng mã QR hoặc tiền mặt. Hệ thống không giữ tiền. Người bán xác nhận đã nhận tiền thì đơn mới xong.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `src/ChoThongMinh.Contracts` | Dữ liệu gửi nhận, dùng chung cho máy chủ, web và app sau này |
| `src/ChoThongMinh.Core` | Bảng dữ liệu, nghiệp vụ, phân quyền |
| `src/ChoThongMinh.Api` | API `/api/v1` |
| `src/ChoThongMinh.Ui` | Giao diện dùng chung (web bây giờ, .NET MAUI sau này) |
| `src/ChoThongMinh.Web` | Vỏ chạy trên trình duyệt |
| `tests/ChoThongMinh.Tests` | Kiểm thử trên MySQL thật, tự tạo và xóa cơ sở dữ liệu tạm |
| `docs` | Tài liệu phân tích tổng thể. Phần công nghệ trong đó đề xuất NestJS/PostgreSQL; mã nguồn này dùng C#/MySQL |

## API cho app

- Danh sách và thử API: http://localhost:5080/api-docs. Tệp mô tả: `/openapi/v1.json`.
- App gọi `POST /api/v1/auth/login`, giữ `accessToken` (15 phút) và `refreshToken` (30 ngày, dùng một lần), gửi `Authorization: Bearer …`.
- Web gửi thêm `X-Client: web`; khi đó `refreshToken` nằm trong cookie HttpOnly.
- Lỗi luôn có `code` cố định để app xử lý và `detail` tiếng Việt để hiện cho người dùng.

## Lệnh thường dùng

```
dotnet test
dotnet tool restore
dotnet ef migrations add TenThayDoi --project src/ChoThongMinh.Core --startup-project src/ChoThongMinh.Api --output-dir Data/Migrations
```

Kiểm thử dùng MySQL ở `localhost`. Máy khác thì đặt biến `CTM_TEST_MYSQL`, ví dụ `Server=...;User=...;Password=...`.
