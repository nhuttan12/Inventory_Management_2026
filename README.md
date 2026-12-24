# Quản lý nội bộ quán cà phê với AI Agent

Ứng dụng hướng đến nhân viên và quản lý nội bộ của một quán cà phê. Phần đã xác định là quản lý nhập/xuất và tra cứu tồn **nguyên liệu trong một kho duy nhất** qua giao diện và khung chat AI. Nguyên liệu có thể là hạt cà phê, sữa, đường hoặc ly; cấu trúc nhập hàng giữ nguyên: **phiếu nhập → nhiều đợt nhập → nhiều lô → nhiều nguyên liệu**.

Phạm vi hướng tới là quản lý nội bộ toàn bộ quán: bán hàng, thực đơn và công thức, kho nguyên liệu, nhân viên và báo cáo. Đây là ứng dụng dành cho nhân viên và quản lý, chưa đặt mục tiêu làm ứng dụng đặt hàng cho khách.

## Phạm vi nghiệp vụ quán cà phê

- **Bán hàng:** nhân viên lập đơn, thêm đồ uống, ghi nhận trạng thái và thanh toán; quản lý theo dõi lịch sử đơn. Giá, giảm giá, phương thức thanh toán và quy trình hủy/hoàn cần quy định trước khi triển khai.
- **Thực đơn và công thức:** quản lý đồ uống, giá bán và công thức nguyên liệu cho từng món. Đồ uống là mặt hàng bán, tách biệt với nguyên liệu và vật tư trong kho. Phiên bản công thức, size và topping cần thiết kế theo nhu cầu thực tế.
- **Kho nguyên liệu:** theo dõi một kho, nhà cung cấp, phiếu nhập, nhiều đợt và lô, tồn theo nguyên liệu và hạn sử dụng; hỗ trợ xuất dùng, hao hụt và kiểm kê khi các quy tắc được thống nhất. Đơn vị mua và đơn vị sử dụng có thể khác nhau, cần quy đổi rõ ràng.
- **Nhân viên:** tài khoản nội bộ, vai trò, quyền thao tác và thông tin nhân viên. Phạm vi ca làm, chấm công và lương chưa được xác định.
- **Báo cáo:** dự kiến xem doanh thu, số đơn và tình hình nguyên liệu theo khoảng thời gian; các chỉ số và cách tính cần thống nhất theo dữ liệu bán hàng, thanh toán và kho thực tế.
- **AI agent:** hỗ trợ nhân viên tra cứu, tạo bản nháp và hỏi thông tin còn thiếu; nhập kho qua hội thoại hoặc Excel như đã mô tả bên dưới. Backend kiểm tra quyền và nghiệp vụ, người dùng xác nhận trước khi thực hiện tác vụ ghi.

**Trạng thái triển khai:** có thực đơn, công thức theo size và topping, lưu đơn bán, nhập/xuất kho và nhập Excel tạo đợt nháp. Hoàn thành đơn trừ nguyên liệu theo công thức từ lô còn hạn, ưu tiên lô có hạn gần nhất; nếu thiếu công thức món hoặc tồn, thao tác được hoàn tác. Chưa có thanh toán. Các nhóm API kiểm tra quyền theo vai trò. Đã có thêm, sửa, khóa nhân viên, tạo và sửa vai trò cùng quyền; AI tool calling chưa triển khai.

> **Trạng thái:** API kiểm tra phiên và quyền theo chức năng. Kiểm kê theo lô ghi nhận chênh lệch và lý do. Thanh toán và AI tool calling chưa triển khai; hệ thống cần được kiểm thử trực tiếp đầy đủ trước khi vận hành.

## Quy ước nghiệp vụ đang đề xuất

```text
Kho nguyên liệu của quán
└── Phiếu nhập PN001
    ├── Đợt 1 (đã xác nhận → tăng tồn)
    │   ├── Lô A: hạt cà phê × 20 kg, sữa × 30 hộp
    │   └── Lô B: ly giấy × 50 cái
    └── Đợt 2 (bản nháp → chưa tăng tồn)
        └── Lô C: hạt cà phê × 10 kg
```

Trong schema và API hiện tại, `Products`/`Product` vẫn là tên kỹ thuật của mặt hàng trong kho; khi áp dụng cho quán, các bản ghi này được hiểu là nguyên liệu hoặc vật tư tiêu hao. Đồ uống trong thực đơn và công thức pha chế là các bảng riêng, không đồng nhất với nguyên liệu. Chưa đổi tên bảng, API hoặc dữ liệu đang có.

- **Phiếu nhập** là hồ sơ nhập tổng; có thể mở nhiều đợt nhận hàng vào các ngày khác nhau.
- **Đợt nhập** là một lần nhận hàng thực tế. Có trạng thái `Draft`, `Confirmed` hoặc `Cancelled`. Chỉ khi xác nhận đợt hợp lệ mới ghi biến động và tăng tồn; không ghi tồn khi tạo phiếu hay đợt nháp.
- Mỗi đợt có nhiều **lô**; mỗi lô có thể chứa nhiều SKU, mỗi SKU có số lượng và đơn vị riêng. Một SKU xuất hiện tối đa một lần trong cùng lô; nếu cần nhiều hạn dùng cho cùng SKU thì tách lô.
- Giả định: ngày sản xuất và hạn sử dụng là **không bắt buộc**, được lưu theo sản phẩm trong lô. Cần xác nhận với người dùng trước khi phát triển nghiệp vụ thực tế.
- Tồn theo sản phẩm trong lô = tổng biến động đã ghi; tổng tồn SKU là tổng số dư các lô của SKU trong kho duy nhất. Không tính đợt nháp/hủy.
- Phiếu xuất có nhiều dòng; mỗi dòng chọn một sản phẩm trong lô đã xác nhận và số lượng xuất. Khi xác nhận, kiểm tra tồn và ghi giảm trong transaction. Khi hoàn thành đơn bán, hệ thống ưu tiên lô còn hạn có hạn gần nhất, sau đó đến lô không có hạn.
- Không sửa trực tiếp biến động đã xác nhận; việc hủy/điều chỉnh cần quy trình đảo nghiệp vụ riêng. Trạng thái đóng phiếu nhập và quy tắc nhận vượt kế hoạch cần thống nhất thêm.

## Cấu trúc cơ sở dữ liệu

Đề xuất SQL Server và EF Core **database-first**. Cấu trúc được quản lý tại [InventorySchema.sql](script/schema/InventorySchema.sql); phần tạo bảng ban đầu chỉ chạy trên database trống. View, function, procedure và trigger bổ sung dùng `CREATE OR ALTER`; thay đổi bảng dùng `ALTER TABLE` phù hợp. Xem [hướng dẫn chạy và scaffold](script/README.md). Chưa có migration chuyển dữ liệu từ thiết kế nhiều kho cũ.

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : has
    Roles ||--o{ RolePermissions : grants
    Permissions ||--o{ RolePermissions : includes
    Users ||--o{ Receipts : creates
    Receipts ||--o{ ReceiptBatches : has
    ReceiptBatches ||--o{ ReceiptLots : has
    ReceiptLots ||--o{ LotProducts : contains
    Products ||--o{ LotProducts : identified_by
    LotProducts ||--o| StockBalances : balance
    LotProducts ||--o{ StockMovements : movements
    Users ||--o{ Issues : creates
    Issues ||--o{ IssueLines : has
    LotProducts ||--o{ IssueLines : issued_from
    IssueLines o|--o| StockMovements : generates
    Users ||--o{ ChatSessions : owns
    ChatSessions ||--o{ ChatMessages : contains
    ChatSessions ||--o{ ImportUploads : receives
    ReceiptBatches o|--o{ ImportUploads : source
    ImportUploads ||--o{ ImportValidationErrors : has
    MenuCategories ||--o{ MenuItems : contains
    MenuItems ||--o{ MenuItemSizes : offers
    MenuSizes ||--o{ MenuItemSizes : defines
    MenuItems ||--o{ MenuItemOptionGroups : has
    OptionGroups ||--o{ MenuItemOptionGroups : applies
    OptionGroups ||--o{ MenuOptions : contains
    MenuItemSizes ||--o{ MenuItemRecipes : uses
    MenuOptions ||--o{ MenuOptionRecipes : uses
    Products ||--o{ MenuItemRecipes : ingredient
    Products ||--o{ MenuOptionRecipes : ingredient
```

| Bảng | Mục đích và khóa chính/ngoại |
| --- | --- |
| `Products` | Danh mục SKU; `Id` PK, `Sku` duy nhất, tên, đơn vị và ngưỡng tồn. |
| `Receipts` | Phiếu nhập tổng, mã duy nhất, trạng thái, nhà cung cấp, ngày, người tạo. |
| `ReceiptBatches` | Đợt nhập, FK `ReceiptId`; `(ReceiptId, BatchNo)` duy nhất, có ngày, trạng thái và thời điểm xác nhận. |
| `ReceiptLots` | Lô thuộc đợt, FK `ReceiptBatchId`; mã lô duy nhất trong đợt. |
| `LotProducts` | Sản phẩm trong lô, FK `ReceiptLotId` và `ProductId`; duy nhất theo cặp lô–SKU; số lượng nhập và hạn dùng tùy chọn. |
| `StockBalances` | PK/FK `LotProductId`, số dư không âm và `RowVersion` để kiểm soát đồng thời. |
| `Issues`, `IssueLines` | Phiếu xuất và dòng xuất tham chiếu `LotProductId`, số lượng dương; một lô/SKU tối đa một dòng trong mỗi phiếu xuất. |
| `StockMovements` | Biến động dương khi xác nhận đợt nhập, âm khi xác nhận xuất; liên kết `LotProductId` và dòng xuất khi có. Chỉ một biến động nhập cho mỗi `LotProduct`, một biến động xuất cho mỗi `IssueLine`. |
| `Users`, `Roles`, `UserRoles` | Người dùng, vai trò và bảng liên kết. |
| `Permissions`, `RolePermissions` | Danh mục quyền và quyền gán cho vai trò; mới áp dụng cho một số API. |
| `ChatSessions`, `ChatMessages` | Phiên và tin nhắn chat; chưa được backend sử dụng. |
| `ImportUploads`, `ImportValidationErrors` | File đã tải và lỗi theo sheet/dòng/cột; một đợt có thể có nhiều lần tải lại. |
| `AuditLogs`, `IdempotencyKeys` | Truy vết và chống thực hiện lặp yêu cầu xác nhận. |
| `MenuCategories`, `MenuItems` | Nhóm món và món bán, tách biệt nguyên liệu trong `Products`. |
| `MenuSizes`, `MenuItemSizes` | Danh mục size và giá theo từng món/size. |
| `OptionGroups`, `MenuOptions`, `MenuItemOptionGroups` | Nhóm tùy chọn, topping, số lựa chọn và mối liên hệ với món. |
| `MenuItemRecipes`, `MenuOptionRecipes` | Định lượng nguyên liệu theo món/size hoặc tùy chọn; dùng khi hoàn thành đơn. |

Tên bảng/cột PascalCase theo quy ước EF Core/SQL Server; ID là `uniqueidentifier`, số lượng `decimal(18,3)`, thời điểm `datetimeoffset`. Không có bảng nhiều kho hoặc `WarehouseId`: toàn bộ dữ liệu mặc định thuộc kho duy nhất. Lô trong schema này là lô thuộc một đợt; nếu cùng mã lô nhà cung cấp được giao nhiều đợt, đây là các bản ghi lô khác nhau.

**Quy tắc backend:** đợt nháp phải có ít nhất một lô và sản phẩm hợp lệ, phiếu nhập phải còn mở. Xác nhận đợt ghi biến động, số dư và trạng thái trong một transaction; xác nhận phiếu xuất kiểm tra số dư và ghi biến động trong transaction. Yêu cầu xác nhận lặp bị từ chối theo trạng thái. Các nhóm API kiểm tra quyền từ phiên đăng nhập. Audit toàn diện và idempotency key vẫn cần hoàn thiện.

## Nhập kho qua AI

**Nhắn trực tiếp:** người dùng nêu phiếu, đợt, lô và sản phẩm; agent hỏi lại trường thiếu hoặc sản phẩm trùng tên. Backend chuẩn bị đợt và bản xem trước; người dùng xác nhận trước khi cập nhật tồn.

**Excel:** từ một phiếu nhập, người dùng tải mẫu `.xlsx`, điền mã lô, SKU, số lượng, đơn vị và hạn sử dụng tùy chọn, rồi tải lên để kiểm tra theo dòng. Sau xem trước, hệ thống tạo đợt nháp trong transaction; xác nhận đợt là bước riêng để tăng tồn. Khung chat dẫn đến màn hình phiếu nhập cho thao tác này.

Backend .NET quản lý xác thực, trạng thái hội thoại, validation, file và nghiệp vụ; Gemini chỉ hỗ trợ hiểu ngữ cảnh và đề xuất công cụ. Agent không trực tiếp chạy SQL hoặc tự quyết định quyền. Chat hiện tại **chưa có tool calling hoặc dữ liệu kho**, chỉ là hội thoại thử nghiệm.

## Công nghệ và chạy local

Frontend: React, TypeScript, Vite, Tailwind CSS và TanStack Query. Backend: ASP.NET Core .NET 10, Gemini API; SQL Server/EF Core được chuẩn bị cho database-first.

```powershell
# Terminal 1
cd be
dotnet restore
dotnet run --launch-profile http
```

```powershell
# Terminal 2
cd fe
npm ci
npm run dev
```

Vite chuyển `/api` đến `http://localhost:5113`. Đặt `Gemini:ApiKey`, `Gemini:Model` và `ConnectionStrings:Inventory` trong `be/appsettings.Local.json` đã được ignore; không commit key hay mật khẩu. Gemini nhận diện và gọi model ở backend, key không đưa lên frontend. Chat chỉ giữ lịch sử phía trình duyệt, chưa kết nối dữ liệu kho. Phiên đăng nhập dùng cookie HttpOnly, `SameSite=Strict` và API `/api/auth/me`; tài khoản cần password hash ASP.NET Identity hợp lệ trong bảng `Users`. Màn hình nhân viên hỗ trợ tạo, chỉnh sửa, khóa tài khoản và quản lý vai trò với quyền `staff.manage`. API kho, thực đơn, đơn bán, nhân viên và chat kiểm tra quyền tương ứng; các thao tác ghi yêu cầu header `X-Requested-With`. Trong Development, OpenAPI ở `http://localhost:5113/openapi/v1.json`.

Backend gọi stored procedure qua `IStoredProcedureExecutor`; procedure đọc view và dùng function khi cần tính toán nghiệp vụ. Phần mở rộng `CAFE EXTENSION V1` nằm cuối script schema, phải áp dụng riêng trên database đã chạy baseline; không chạy lại các lệnh tạo bảng baseline trên database có dữ liệu.

Frontend là Nx workspace trong `fe/`, ứng dụng web nằm trong `fe/apps/web/`. Trong `fe/`, chạy `npm run lint` và `npm run typecheck` để kiểm tra frontend. Chạy hồi quy backend bằng `dotnet test be.tests/be.tests.csproj` ở thư mục gốc trước khi chạy ứng dụng. Test SQL thực tế dùng LocalDB riêng và bật bằng `$env:INVENTORY_TEST_LOCALDB='1'`; chi tiết ở [backend conventions](be/SKILL.md). Khi API thay đổi, chạy backend Development rồi `npm run api:generate` trong `fe` để sinh lại kiểu TypeScript từ OpenAPI; `openapi-fetch` dùng các kiểu đó. Xem thêm [frontend conventions](fe/SKILL.md).

## Lộ trình dự kiến

1. Chốt quy trình vận hành quán, phân quyền, thực đơn, đơn vị và quy tắc trừ kho; thiết kế phần mở rộng database bằng script và kiểm thử trước trên database riêng.
2. Hoàn thiện tài khoản, phân quyền và kho nguyên liệu; đảm bảo các thao tác ghi có kiểm tra quyền, audit và kiểm thử transaction.
3. Xây dựng thực đơn, công thức, bán hàng và thanh toán; kết nối với tồn kho theo quy tắc đã được thống nhất.
4. Bổ sung nhân viên, báo cáo và các màn hình nội bộ tương ứng với phạm vi đã chốt.
5. Kết nối AI agent và luồng Excel với các API nghiệp vụ; lưu phiên, xem trước, xác nhận và kiểm thử dữ liệu lỗi.

## Cần thống nhất

- Phiếu nhập có cần lưu danh sách/số lượng dự kiến trước khi hàng về? Có cho phép nhận vượt số dự kiến và đóng phiếu khi chưa nhận đủ không?
- Lô có thực sự chứa nhiều SKU, và hạn dùng có cần bắt buộc theo từng SKU không?
- Chọn lô khi xuất thủ công hay theo FIFO/FEFO? Có cho xuất quá tồn không?
- Quy trình hủy/điều chỉnh đợt đã xác nhận, quyền người dùng và thời gian lưu file/chat như thế nào?
- Việc bán đồ uống có tự trừ nguyên liệu theo công thức không? Trừ khi tạo đơn, khi thanh toán hay khi hoàn thành món? Xử lý hủy đơn và hoàn tiền như thế nào?
- Quản lý nhân viên có bao gồm ca làm, chấm công, tính lương không? Báo cáo cần những chỉ số và khoảng thời gian nào?
- Đơn vị nhập và đơn vị sử dụng có khác nhau không, ví dụ nhập sữa theo hộp nhưng pha chế theo ml? Nếu có, cần quy định hệ số quy đổi và độ chính xác trước khi tự động trừ kho.
