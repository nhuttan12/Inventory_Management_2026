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

Phần `CAFE EXTENSION V1` ở cuối `InventorySchema.sql` bổ sung bảng menu và định nghĩa view/function/procedure; trên database đã có baseline, chỉ áp dụng phần từ marker này trở xuống sau khi sao lưu và kiểm thử. Không chạy lại phần baseline. Phần mở rộng có kiểm tra bảng đã tồn tại và dùng `CREATE OR ALTER` cho đối tượng có hỗ trợ; vẫn cần đánh giá các thay đổi cấu trúc trong tương lai.

## Tài khoản demo nội bộ

Sau khi áp dụng schema (gồm `Permissions` và `RolePermissions`), chạy [DevelopmentUsers.sql](seed/DevelopmentUsers.sql) cho LocalDB `InventoryManagementDev`. Script tự chặn database khác, ngoại trừ database kiểm thử `InventorySeedTest_*`; chạy lặp không tạo thêm bản ghi và không đặt lại mật khẩu user đã có. Các tài khoản chỉ để thử nghiệm:

| Tên đăng nhập | Vai trò | Quyền dữ liệu seed |
| --- | --- | --- |
| `demo.admin` | Quản trị | Tất cả quyền đã định nghĩa |
| `demo.manager` | Quản lý | Kho, thực đơn, bán hàng, pha chế, báo cáo |
| `demo.cashier` | Thu ngân | Xem thực đơn, xem và tạo đơn bán |
| `demo.barista` | Pha chế | Xem thực đơn, xem đơn và xử lý pha chế |
| `demo.warehouse` | Kho | Xem thực đơn, xem và nhập/xuất kho |

Mật khẩu khởi tạo cho các tài khoản mới là `123123`, được mã hóa bằng ASP.NET Identity `PasswordHasher<TUser>`. Mật khẩu này yếu và công khai, chỉ dùng trên LocalDB. Các API kiểm tra quyền tương ứng với vai trò được gán. Tài khoản demo chỉ dùng cho phát triển và kiểm thử.

## Dữ liệu thực đơn tham khảo

[product.sql](seed/product.sql) chứa 18 món cà phê, trà sữa và matcha tham khảo các trang sản phẩm công khai, kèm URL theo từng dòng trong script. Script nạp món bán vào `MenuItems`, không nạp nguyên liệu vào `Products`; giá theo VND tại thời điểm truy cập. Size `BASE` ghi giá niêm yết khi nguồn không nói rõ size; không suy đoán giá cho các size khác. Script có thể chạy lại, không cập nhật giá đã có và dừng nếu mã định danh seed trùng với dữ liệu khác. Chỉ chạy sau khi đã áp dụng schema thực đơn.

Các view phân loại thực đơn và `usp_MenuMetadata_List` nằm trong schema chung. API metadata đọc cả nhóm món, size và nhóm tùy chọn chưa được gắn vào món; khi cập nhật database đã tồn tại, áp dụng các đối tượng `CREATE OR ALTER` tương ứng trước khi dùng API này.

Khi cập nhật database đã có dữ liệu cho chức năng chỉnh sửa danh mục, áp dụng riêng các định nghĩa `usp_Product_UpdateDetails`, `usp_MenuCategory_Update`, `usp_MenuSize_Update`, `usp_MenuOptionGroup_Update`, `usp_MenuOption_Update` và `usp_MenuItemSize_UpdatePrice` từ file schema; không chạy lại toàn bộ baseline. Giá trên đơn đã lưu được chụp tại thời điểm tạo đơn, không đổi theo giá thực đơn mới.

Tìm kiếm và thông báo nằm trong phần `Search and per-user notifications` ở cuối schema. Với database đã có dữ liệu, áp dụng riêng phần này; bảng `UserNotifications` tạo có điều kiện, các view và procedure dùng `CREATE OR ALTER`. Thông báo hiện được tạo khi xác nhận đợt nhập hoặc phiếu xuất và lưu riêng cho người dùng có quyền đọc kho tại thời điểm xác nhận.

```powershell
sqlcmd -S "<server>" -d "<database-trong>" -E -b -i .\script\schema\InventorySchema.sql
```

Đặt `ConnectionStrings:Inventory` trong `be/appsettings.Local.json` (chỉ môi trường Development), hoặc biến môi trường `ConnectionStrings__Inventory`; không commit mật khẩu. Cài `dotnet-ef` cùng major version 10 nếu chưa có và chạy từ `be/`:

```powershell
dotnet ef dbcontext scaffold "Name=ConnectionStrings:Inventory" Microsoft.EntityFrameworkCore.SqlServer --context InventoryDbContext --output-dir Infrastructure/Persistence/Generated/Models --context-dir Infrastructure/Persistence/Generated --no-onconfiguring
```

Lệnh sẽ không ghi đè file có sẵn. Nếu scaffold lại, so sánh và sao lưu các thay đổi cần thiết trước khi chủ động dùng `--force`. Cấu hình đăng ký DbContext vào DI sau khi đã sinh context; hiện ứng dụng chưa phụ thuộc vào model chưa được scaffold. Model được sinh không chứa connection string. Xem [tài liệu EF Core](https://learn.microsoft.com/ef/core/managing-schemas/scaffolding) để biết thêm.
