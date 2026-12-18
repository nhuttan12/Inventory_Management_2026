---
name: inventory-backend-conventions
description: Quy ước backend ASP.NET Core theo feature và quy trình SQL Server database-first cho hệ thống quản lý kho và AI agent.
---

# Quy ước backend

Áp dụng khi phát triển trong `be/`. Project dùng ASP.NET Core .NET 10, EF Core SQL Server database-first và Gemini qua HTTP. Ưu tiên yêu cầu trực tiếp của người dùng và quy ước bắt buộc khác của repository nếu có.

## Cấu trúc theo feature

```text
be/
├── Features/
│   ├── Products/
│   │   ├── ListProducts/        # Endpoint, request, response, xử lý
│   │   ├── GetProduct/
│   │   └── CreateProduct/
│   ├── Warehouses/
│   ├── StockDocuments/
│   │   ├── PrepareReceipt/
│   │   ├── ConfirmReceipt/
│   │   └── ImportReceiptExcel/
│   └── AiChat/
├── Infrastructure/
│   ├── Persistence/
│   │   ├── Generated/           # DbContext, entity được scaffold từ DB
│   │   └── Configurations/      # Cấu hình bổ sung không sửa code sinh ra
│   ├── Ai/                      # Adapter tới nhà cung cấp model
│   └── Files/                   # Lưu trữ và xử lý file
├── Shared/                      # Thành phần kỹ thuật dùng chung thực sự
├── Program.cs
└── be.csproj
```

Toàn bộ script SQL nằm tại `../script/`: cấu trúc, stored procedure, function và trigger tập trung trong `../script/schema/InventorySchema.sql`; seed đặt riêng. Xem `script/README.md` để biết cách áp dụng và lệnh scaffold.

Đây là cấu trúc đề xuất; không tạo thư mục rỗng hay framework trừu tượng khi chưa cần. Mỗi feature gom endpoint, hợp đồng và xử lý của từng use case; phân tách file theo độ phức tạp. Không bắt buộc repository/service/handler cho mọi endpoint. `Program.cs` chỉ cấu hình host, DI và đăng ký endpoint; nhóm đăng ký theo feature khi cần.

## Ranh giới và đặt tên

- Thư mục, namespace, class, method và property dùng `PascalCase`; biến và tham số dùng `camelCase`; interface dùng tiền tố `I`; phương thức bất đồng bộ có hậu tố `Async`.
- Namespace theo cấu trúc thư mục và root namespace cấu hình của project. Một kiểu public chính mỗi file, tên file trùng tên kiểu; DTO đặt theo use case như `CreateProductRequest`, `ProductResponse`.
- Feature sở hữu quy tắc nghiệp vụ và hợp đồng API của mình. Không truy cập implementation nội bộ của feature khác; dùng service/hợp đồng công khai hoặc điều phối tại lớp phù hợp. `Shared` và `Infrastructure` không phụ thuộc implementation feature.
- Không trả entity EF trực tiếp ra API; map sang response DTO. Xác thực, phân quyền, kiểm tra dữ liệu, mã lỗi HTTP và `CancellationToken` phải được xử lý nhất quán.
- Không thêm MediatR, CQRS framework hay thư viện khác chỉ để tuân theo cấu trúc; chọn khi có nhu cầu thực tế.

## Database-first với SQL Server

Database/schema SQL Server là nguồn chuẩn cho cấu trúc dữ liệu. Không dùng EF Core migrations hoặc `EnsureCreated` để thay đổi schema. README mô tả mô hình dự kiến; script schema và phiên bản đã triển khai mới là nguồn chuẩn kỹ thuật.

1. Thiết kế thay đổi schema, ràng buộc, index và tác động dữ liệu; thêm định nghĩa vào `../script/schema/InventorySchema.sql` theo thứ tự phụ thuộc. View, stored procedure, function và trigger dùng `CREATE OR ALTER` trong batch riêng; bảng dùng `CREATE TABLE` hoặc `ALTER TABLE` vì SQL Server không hỗ trợ `CREATE OR ALTER TABLE`. Ghi rõ điều kiện áp dụng cho database đã tồn tại và kiểm thử dữ liệu cũ; seed đặt riêng.
2. Review script và áp dụng trước lên database phát triển/test được phép; kiểm tra dữ liệu cũ, tính tương thích, transaction và phương án rollback hoặc khôi phục. Không tự động áp dụng lên production.
3. Scaffold lại EF Core `DbContext` và entity từ database đã cập nhật vào `Infrastructure/Persistence/Generated/`. Ghi lại lệnh, phiên bản công cụ và phạm vi bảng trong tài liệu khi thực sự thiết lập; đảm bảo phiên bản EF Core provider và `dotnet-ef` tương thích với project.
4. Không sửa trực tiếp file scaffold; tách hành vi bổ sung vào partial class hoặc cấu hình ở ngoài `Generated/`. Khi scaffold lại, kiểm tra diff để tránh mất thay đổi, rà soát quan hệ, nullability, kiểu decimal, chỉ mục và concurrency token.
5. Cập nhật DTO, feature và test liên quan; kiểm tra build và luồng nghiệp vụ với database test. Không commit connection string chứa mật khẩu; dùng user secrets, biến môi trường hoặc secret store.

Tên bảng/cột theo README: `dbo`, PascalCase, bảng số nhiều, `Id`, khóa ngoại như `ProductId`, kiểu `decimal` cho số lượng và `rowversion` cho concurrency. Hệ thống có một kho logic: `Receipts` → `ReceiptBatches` → `ReceiptLots` → `LotProducts`; tồn theo `LotProductId`. Phần tạo bảng ban đầu trong `../script/schema/InventorySchema.sql` chỉ chạy trên database trống. Database constraints vẫn là lớp bảo vệ cuối; validation trong ứng dụng cần đưa lỗi dễ hiểu.

## Nghiệp vụ kho và AI

- Xác nhận từng đợt nhập, không phải tạo phiếu tổng, mới làm tăng tồn. Xác nhận đợt nhập hoặc phiếu xuất phải kiểm tra quyền, dữ liệu và trạng thái hiện tại; ghi biến động, số dư theo sản phẩm trong lô và trạng thái trong một transaction. Kiểm soát đồng thời, chống xác nhận trùng và không cho xuất vượt tồn nếu chính sách không cho phép.
- AI chỉ gọi công cụ được cho phép với danh tính và quyền của người dùng; không cấp model quyền chạy SQL tùy ý. Tách adapter model khỏi dịch vụ nghiệp vụ và không đưa secret vào log.
- `Infrastructure/Ai/GeminiOptions.cs` quản lý cấu hình; `GeminiRegistration.cs` đăng ký HTTP client; `GeminiClient.cs` gọi API. API key chỉ đặt trong `appsettings.Local.json` được ignore. Endpoint chat hiện chỉ là thử nghiệm, chưa có tool calling, xác thực, lưu phiên hay truy cập dữ liệu kho.
- Nhập kho qua chat: hỏi lại trường thiếu; qua Excel: phát mẫu, kiểm tra file và báo lỗi theo sheet/dòng/cột. Cả hai phải tạo bản xem trước và chờ xác nhận trước khi ghi kho; file lỗi không ghi nhận một phần.
- Giới hạn loại/kích thước file và số dòng; không thực thi macro hoặc công thức trong file tải lên. Kiểm tra đầu vào, phân quyền và audit tại backend, không dựa vào frontend hay model.

## Kiểm tra trước khi hoàn tất

Chạy `dotnet build be.csproj`; chạy test liên quan nếu đã có. Thay đổi SQL cần được kiểm tra trên database test phù hợp, bao gồm ràng buộc, cập nhật đồng thời và dữ liệu cũ khi liên quan. Báo rõ các bước không thể thực hiện; không mặc định project đã có test hay database.
