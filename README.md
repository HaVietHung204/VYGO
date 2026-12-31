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

Mật khẩu `cho_dev_local` chỉ dùng trên máy lập trình. Khi đưa lên mạng: đổi mật khẩu MySQL, đặt chuỗi kết nối bằng biến môi trường `ConnectionStrings__Main`, dùng HTTPS với tên miền thật và đặt `ASPNETCORE_ENVIRONMENT=Production`.

## Bộ cài cho Windows

Đóng gói bằng một lệnh, ra tệp `dist/ChoThongMinh-cai-dat.zip`:

```
dotnet publish src/ChoThongMinh.Setup
```

Chép tệp zip sang máy cần cài, giải nén, bấm đúp `CaiDat.exe` rồi chọn:

1. **Máy chủ:** cần MySQL đã cài sẵn. Bộ cài hỏi mật khẩu `root` để tạo cơ sở dữ liệu, không lưu lại mật khẩu này.
2. **Máy cân:** cắm cân trước khi cài, bộ cài sẽ hiện các cổng COM đang có.
3. **Cả hai** trên một máy.
4. **Gỡ:** dữ liệu được giữ lại.

- Không cần cài .NET. Chương trình chạy nền và tự chạy khi bật máy.
- Muốn cập nhật thì chạy bộ cài mới đè lên, dữ liệu và cài đặt giữ nguyên.
- Chương trình ở `C:\Program Files\ChoThongMinh`. Dữ liệu, ảnh và sao lưu ở `C:\ProgramData\ChoThongMinh`.
- Bộ cài chưa có chữ ký số nên Windows sẽ cảnh báo; bấm **More info**, **Run anyway**.
- Máy đang lập trình mà cài thêm thì chọn cơ sở dữ liệu và cổng web khác, để hai bản không dùng chung.
- Đã phát chương trình đọc cân bản mới qua mạng thì đóng gói kèm số bản, ví dụ `-p:ScaleVersion=1.2.0`, để cân không tải lại bản cũ.

## Dùng từ điện thoại và máy khác trong mạng (HTTPS)

Trình duyệt chỉ cho dùng camera, micro và bán khi mất mạng ở `localhost` hoặc HTTPS. Máy chủ tự lập chứng chỉ cho mạng nội bộ, không cần tên miền.

1. Cài bằng bộ cài và trả lời **co** ở câu cho máy khác dùng. Đang lập trình thì chạy: `dotnet run --project src/ChoThongMinh.Api -- --Listen http://0.0.0.0:5080 --Https:Port 5443`
2. Trên máy chủ, mở http://localhost:5080/ket-noi để xem địa chỉ và mã chứng chỉ.
3. Trên máy khác, mở địa chỉ đó, tải chứng chỉ, đối chiếu mã rồi cài theo hướng dẫn trên trang. Mỗi máy làm một lần.
4. Mở `https://địa-chỉ-máy-chủ:5443`.

- Cài máy cân ở máy khác thì gõ địa chỉ `http` của máy chủ. Bộ cài tự cài chứng chỉ sau khi bạn đối chiếu mã.
- Lần đầu nối cân thật, Chrome có thể hỏi quyền truy cập thiết bị hoặc ứng dụng trên máy này; bấm cho phép.
- Địa chỉ máy chủ đổi thì chứng chỉ tự cấp lại, nhưng phải mở địa chỉ mới. Nên đặt địa chỉ cố định cho máy chủ trong bộ phát Wi-Fi.
- Chứng chỉ gốc nằm ở `https/goc.pfx` trong thư mục dữ liệu. Đừng chép tệp này cho ai. Nó chỉ có giá trị với địa chỉ mạng nội bộ.
- Đặt `Https:Only` là `true` để API từ chối `http` từ máy khác. App điện thoại khi đó phải nối bằng `https`.

## Thử tải

Giả làm nhiều cân cùng bán và nhiều khách cùng tìm hàng, rồi kiểm lại hóa đơn và tồn kho. Dùng cơ sở dữ liệu trống dựng riêng; công cụ tự dừng nếu máy chủ đã có dữ liệu khác.

```
mysql -u root -p -e "create database chothongminh_thutai character set utf8mb4 collate utf8mb4_0900_ai_ci"
dotnet run -c Release --project src/ChoThongMinh.Api -- --Listen http://localhost:5085 --DataDir App_Data/thutai --Backup:Enabled false --RateLimit:AuthPerMinute 1000000 --RateLimit:AllPerMinute 1000000 --ConnectionStrings:Main "Server=localhost;Database=chothongminh_thutai;User=cho;Password=cho_dev_local"
dotnet run -c Release --project tests/ChoThongMinh.Load -- --can 50 --khach 50 --giay 45 --mon 20
```

Chạy lệnh cuối ở cửa sổ khác. Xong thì xóa `chothongminh_thutai`. Công cụ chưa đo trợ lý AI và giọng nói.

## Trình diễn

Tạo một chợ mẫu gồm 6 quầy và 2 tháng bán hàng, nằm ở cơ sở dữ liệu riêng nên không đụng tới dữ liệu thật:

```
dotnet run --project src/ChoThongMinh.Api -- --demo true
```

Mở http://localhost:5090/dang-nhap rồi bấm chọn vai. Đã cài bằng bộ cài thì bấm **Chợ thông minh - Trình diễn** trên màn hình nền. Mỗi lần mở, chương trình tự thêm số liệu tới hôm nay. Dùng `--demo new` để làm lại từ đầu.

- Trang nào cũng có dải vàng ghi đây là số mẫu. Đừng đưa các con số này vào hồ sơ gọi vốn như doanh thu thật.
- Trước buổi trình diễn: bật camera một lần để tải mô hình AI, rồi dạy mỗi món 3 đến 5 lần bằng hàng thật.
- Quầy mẫu chưa có số tài khoản. Muốn cho xem mã QR thì nhập tài khoản của bạn ở **Thông tin quầy**.

## Đo AI nhận món

Chụp ảnh hàng thật, mỗi món một thư mục, tên thư mục là tên món:

```
D:\anh\Cà chua\1.jpg
D:\anh\Cà chua\2.jpg
D:\anh\Khoai tây\1.jpg
dotnet run --project src/ChoThongMinh.Api -- --measure D:\anh
```

Kết quả ghi thành tệp HTML trong chính thư mục ảnh: tỷ lệ tự chọn đúng, chọn sai, hỏi lại, món nào hay nhầm với món nào và tốc độ. Nên có từ 10 ảnh mỗi món, chụp từ trên xuống như camera của cân, vào nhiều lúc khác nhau.

Nhận món trên cân chạy bằng CPU. Đang bật Ollama thì lệnh đo thêm mô hình đọc ảnh, phần này chạy trên card đồ họa.

## Màn hình cân

Vào **Bán hàng**, chọn quầy, bấm **Mở màn hình cân** (địa chỉ `/can/{mã quầy}`). Bấm F11 để xem toàn màn hình.

- Lúc đầu số kg lấy từ cân giả lập. Có cân thật thì xem mục **Nối cân thật**.
- **Chống cân nhầm món:** camera chắc chắn là món khác thì cân hỏi lại. Người bán vẫn giữ món đã chọn thì thẻ **Đã bán** ghi lại. Chỉ cảnh báo với món đã dạy.
- **Đọc to:** bấm nút ở góc trên. Máy phải có giọng đọc tiếng Việt; Windows thêm trong phần cài đặt ngôn ngữ và giọng nói.
- Bấm **Bật camera AI** để dùng webcam. AI học theo từng quầy: mỗi lần người bán chọn món rồi thêm vào hóa đơn là một lần dạy. Nên dạy mỗi món từ 3 lần.
- Lần đầu dùng AI, máy chủ tự tải mô hình DINOv2-small (24 MB) về `App_Data/models`, sau đó chạy ngay trên CPU, không cần mạng.
- **Phân tích ảnh** và ô **Hỏi AI** dùng thêm mô hình đọc được cả chữ lẫn ảnh, xem mục dưới. Không cài thì cân, nhận diện và gợi ý có sẵn vẫn chạy.
- Trình duyệt chỉ cho dùng camera ở `localhost` hoặc HTTPS.
- Nhập ngân hàng và số tài khoản trong **Thông tin quầy** để hiện mã QR. Máy chưa tự biết tiền đã về.

## Nối cân thật

1. Cắm cân vào máy, xem tên cổng trong Device Manager, mục **Ports**.
2. Sửa `src/ChoThongMinh.ScaleAgent/scale.json`: tên cổng, tốc độ và các số khác theo tài liệu của cân.
3. Chạy `dotnet run --project src/ChoThongMinh.ScaleAgent`, mở http://localhost:5081 để xem cân gửi gì.
4. Trên màn hình cân bấm **Dùng cân thật**.

Mất kết nối, cân ngừng gửi số hoặc quá tải thì màn hình báo ngay và không cho thêm món bán theo cân.

Chưa có cân vẫn thử được: tạo một cặp cổng COM ảo (ví dụ bằng com0com), chạy `dotnet run --project src/ChoThongMinh.ScaleAgent -- --fake COM5` để giả làm cân, còn `scale.json` đặt cổng kia.

## Cập nhật nhiều cân

Màn hình bán hàng chạy từ máy chủ, nên chỉ cần cập nhật máy chủ. Trong khoảng một phút, cân nào đang rảnh sẽ tự tải lại trang.

Chương trình đọc cân nằm trên từng máy nên cập nhật theo cách sau.

**Làm một lần trên máy lập trình:**

```
dotnet publish src/ChoThongMinh.ScaleAgent -c Release -r win-x64 --self-contained -o can
can\ChoThongMinh.ScaleAgent.exe --new-key khoa.pem
```

Lệnh thứ hai in ra khóa công khai. Cất `khoa.pem` thật kỹ và sao lưu: mất nó thì các cân đã cài không nhận bản mới nữa, lộ nó thì người khác làm được bản giả.

**Với mỗi cân:** chép thư mục `can` (không kèm `khoa.pem`) vào máy cân, ví dụ `C:\ChoThongMinh\Can`. Đừng đặt trong Program Files vì chương trình cần ghi vào đó. Vào **Quản trị**, thẻ **Cân**, thêm cân để lấy khóa, rồi ghi `Server`, `Key`, `PublicKey` vào `scale.json`. Đặt lối tắt của tệp exe vào thư mục mở bằng lệnh `shell:startup` để tự chạy khi bật máy.

**Mỗi khi có bản mới:**

```
dotnet publish src/ChoThongMinh.ScaleAgent -c Release -r win-x64 --self-contained -o can-moi
can\ChoThongMinh.ScaleAgent.exe --pack can-moi 1.1.0 win-x64 khoa.pem
```

Tải tệp zip vừa tạo lên thẻ **Cân**, phát cho cân thử, thấy ổn thì phát cho tất cả. Số bản phải lớn hơn bản đang chạy. Cân đổi bản khi số cân đứng yên 2 phút, rồi theo dõi bản mới 1 phút. Bản mới tự tắt, không trả lời hoặc không đọc được cân thì cân quay về bản cũ và ghi lý do ở thẻ **Cân**. Muốn sửa bản bị lỗi thì đóng gói với số bản mới.

## App điện thoại Android

App dùng lại toàn bộ giao diện `ChoThongMinh.Ui`, gọi cùng API. Dự án nằm riêng, không có trong `ChoThongMinh.slnx`, để máy không cài bộ công cụ Android vẫn dựng được phần còn lại.

```
dotnet workload install maui-android
dotnet build src/ChoThongMinh.App -t:InstallAndroidDependencies -p:AcceptAndroidSDKLicenses=true
dotnet build src/ChoThongMinh.App -t:Run
```

Muốn có tệp APK để chép vào điện thoại: `dotnet build src/ChoThongMinh.App -c Release -p:RuntimeIdentifier=android-arm64`, tệp nằm ở `src/ChoThongMinh.App/bin/Release/net10.0-android/android-arm64/vn.chothongminh.app-Signed.apk`. Bản này ký bằng khóa thử, chưa đưa lên cửa hàng ứng dụng được.

Lệnh cuối cần điện thoại cắm USB đã bật gỡ lỗi, hoặc máy ảo Android. Lần đầu mở, app hỏi địa chỉ máy chủ:

- Trong nhà: gõ địa chỉ máy tính, ví dụ `192.168.1.10:5080`. Máy chủ phải nghe ở mạng nội bộ (`--Listen http://0.0.0.0:5080`) và tường lửa Windows phải cho qua. Đã cài chứng chỉ vào điện thoại thì nên gõ `https://192.168.1.10:5443`.
- Ngoài mạng nội bộ: bắt buộc HTTPS, app tự từ chối `http`.

Trong app không có màn hình cân và in phiếu, vì hai việc đó làm trên máy cân.

## AI giúp người bán

- **Nói để chọn món:** bấm **Nói món, giá**, nói "cà chua hai lăm nghìn". Máy hiện món và giá nghe được, người bán bấm đúng thì mới dùng. Giá chỉ áp dụng cho lần bán đó. Cần có mạng tới máy chủ.
- **Quầy mới nhận ra món ngay:** quầy đã dạy AI vào **Thông tin quầy**, đánh dấu cho quầy khác dùng chung. Chỉ chia sẻ dãy số đặc trưng, không có ảnh, giá hay doanh thu. Chỉ món lấy từ danh mục chuẩn mới dùng chung được. Quầy tự dạy đủ 3 ảnh thì chỉ dùng ảnh của mình.
- **Giảm giá cuối ngày:** nhập **Giờ dọn hàng** ở **Thông tin quầy**, bật theo dõi tồn và đánh dấu hàng tươi ở từng món. Trước giờ dọn 2 tiếng, cân gợi ý món nên giảm. Dự kiến dư từ 25% thì gợi ý giảm 10%, từ 60% thì 20%, bị dập thì thêm 10%. Hôm sau cân nhắc trả lại giá cũ.

## Bán khi mất mạng

Mở màn hình cân một lần khi có mạng, sau đó mất mạng vẫn bán, vẫn tạo mã QR và tải lại trang được. Hóa đơn nằm trên máy, có mạng thì tự gửi, không bị trùng. Khi mất mạng, AI, đơn đặt và danh sách đã bán tạm nghỉ.

- Tải lại trang khi mất mạng chỉ được ở `localhost` hoặc HTTPS.
- Đừng xóa dữ liệu trình duyệt khi màn hình còn báo hóa đơn chờ gửi.

## In phiếu và tem

Cài máy in vào Windows, đặt làm mặc định, rồi chọn khổ giấy ở thẻ **In** trên màn hình cân. Muốn in thẳng không hỏi thì mở Chrome với `--kiosk-printing`. Phiếu này không phải hóa đơn thuế.

## Sao lưu và khôi phục

Mỗi ngày chương trình tự tạo một tệp zip gồm dữ liệu và ảnh trong `src/ChoThongMinh.Api/App_Data/backups`, giữ 14 bản gần nhất. Xem và sao lưu ngay ở **Quản trị**, thẻ **Sao lưu**. Nên đặt `Backup:Folder` sang ổ khác. Không thấy `mysqldump` thì ghi thư mục `bin` của MySQL vào `Backup:ToolsDir`.

Khôi phục chỉ chạy vào cơ sở dữ liệu trống, để không ghi đè dữ liệu đang dùng:

1. Tạo cơ sở dữ liệu mới: ``create database chothongminh_moi character set utf8mb4 collate utf8mb4_0900_ai_ci;``
2. Sửa `ConnectionStrings:Main` trỏ sang `chothongminh_moi`.
3. Chạy `dotnet run --project src/ChoThongMinh.Api -- --restore "đường-dẫn-tệp.zip"`, rồi chạy lại như bình thường.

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
| `src/ChoThongMinh.ScaleAgent` | Chương trình đọc cân thật qua cổng COM, chạy trên máy gắn cân |
| `src/ChoThongMinh.Setup` | Bộ cài cho Windows |
| `src/ChoThongMinh.Ui` | Giao diện dùng chung (web bây giờ, .NET MAUI sau này) |
| `src/ChoThongMinh.Web` | Vỏ chạy trên trình duyệt |
| `tests/ChoThongMinh.Tests` | Kiểm thử trên MySQL thật, tự tạo và xóa cơ sở dữ liệu tạm |
| `tests/ChoThongMinh.Load` | Công cụ thử tải |
| `docs/ke-hoach-san-pham.md` | Ý tưởng, thứ tự làm và trạng thái |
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
