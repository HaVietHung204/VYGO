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
