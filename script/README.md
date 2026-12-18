# Database-first SQL Server

Tất cả SQL của project được quản lý tại đây:

```text
script/
├── schema/
│   └── InventorySchema.sql  # Bảng, index, view, function, procedure, trigger
└── seed/                # Dữ liệu seed cho từng môi trường
```

Tập trung định nghĩa cấu trúc trong `schema/InventorySchema.sql`; thêm các thay đổi mới theo thứ tự phụ thuộc và ghi chú rõ phiên bản, điều kiện áp dụng. Dùng `CREATE OR ALTER` cho view, stored procedure, function và trigger, đặt mỗi định nghĩa trong batch riêng bằng `GO`. SQL Server **không hỗ trợ `CREATE OR ALTER TABLE`**: bảng mới dùng `CREATE TABLE`; thay đổi bảng đã tồn tại cần `ALTER TABLE` có điều kiện và được kiểm thử với dữ liệu thực tế. Seed đặt riêng trong `seed/`, ghi rõ môi trường, có thể chạy lặp an toàn và không chứa thông tin bí mật.

Phần baseline `CREATE TABLE` đầu file chỉ chạy **một lần trên database trống**. Không chạy lại toàn bộ file trên database đã có bảng; `CREATE OR ALTER` cho procedure/function không làm phần tạo bảng trở nên chạy lặp an toàn. Chưa có migration cho database từng áp dụng thiết kế nhiều kho; cần thiết kế, sao lưu và kiểm thử chuyển đổi riêng. Script không tự tạo database hay tự chạy khi khởi động ứng dụng. Ví dụ Windows Authentication:

```powershell
sqlcmd -S "<server>" -d "<database-trong>" -E -b -i .\script\schema\InventorySchema.sql
```

Đặt `ConnectionStrings:Inventory` trong `be/appsettings.Local.json` (chỉ môi trường Development), hoặc biến môi trường `ConnectionStrings__Inventory`; không commit mật khẩu. Cài `dotnet-ef` cùng major version 10 nếu chưa có và chạy từ `be/`:

```powershell
dotnet ef dbcontext scaffold "Name=ConnectionStrings:Inventory" Microsoft.EntityFrameworkCore.SqlServer --context InventoryDbContext --output-dir Infrastructure/Persistence/Generated/Models --context-dir Infrastructure/Persistence/Generated --no-onconfiguring
```

Lệnh sẽ không ghi đè file có sẵn. Nếu scaffold lại, so sánh và sao lưu các thay đổi cần thiết trước khi chủ động dùng `--force`. Cấu hình đăng ký DbContext vào DI sau khi đã sinh context; hiện ứng dụng chưa phụ thuộc vào model chưa được scaffold. Model được sinh không chứa connection string. Xem [tài liệu EF Core](https://learn.microsoft.com/ef/core/managing-schemas/scaffolding) để biết thêm.
