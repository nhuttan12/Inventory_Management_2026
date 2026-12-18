# Quản lý một kho với AI Agent

Ứng dụng hỗ trợ quản lý sản phẩm, nhập/xuất và tra cứu tồn của **một kho duy nhất** qua giao diện và khung chat AI. Cấu trúc nhập hàng dự kiến: **phiếu nhập → nhiều đợt nhập → nhiều lô → nhiều sản phẩm**.

> **Trạng thái:** Frontend có các màn hình và dữ liệu mẫu; chat Gemini thử nghiệm đã kết nối backend .NET. Database và nghiệp vụ kho, tài khoản, Excel, tool calling và xác nhận nhập/xuất chưa triển khai. Không dùng số liệu giao diện cho vận hành thực tế.

## Quy ước nghiệp vụ đang đề xuất

```text
Kho duy nhất
└── Phiếu nhập PN001
    ├── Đợt 1 (đã xác nhận → tăng tồn)
    │   ├── Lô A: SP001 × 20, SP002 × 30
    │   └── Lô B: SP003 × 50
    └── Đợt 2 (bản nháp → chưa tăng tồn)
        └── Lô C: SP001 × 10
```

- **Phiếu nhập** là hồ sơ nhập tổng; có thể mở nhiều đợt nhận hàng vào các ngày khác nhau.
- **Đợt nhập** là một lần nhận hàng thực tế. Có trạng thái `Draft`, `Confirmed` hoặc `Cancelled`. Chỉ khi xác nhận đợt hợp lệ mới ghi biến động và tăng tồn; không ghi tồn khi tạo phiếu hay đợt nháp.
- Mỗi đợt có nhiều **lô**; mỗi lô có thể chứa nhiều SKU, mỗi SKU có số lượng và đơn vị riêng. Một SKU xuất hiện tối đa một lần trong cùng lô; nếu cần nhiều hạn dùng cho cùng SKU thì tách lô.
- Giả định: ngày sản xuất và hạn sử dụng là **không bắt buộc**, được lưu theo sản phẩm trong lô. Cần xác nhận với người dùng trước khi phát triển nghiệp vụ thực tế.
- Tồn theo sản phẩm trong lô = tổng biến động đã ghi; tổng tồn SKU là tổng số dư các lô của SKU trong kho duy nhất. Không tính đợt nháp/hủy.
- Phiếu xuất có nhiều dòng; mỗi dòng chọn một sản phẩm trong lô đã xác nhận và số lượng xuất. Khi xác nhận, kiểm tra tồn và ghi giảm trong transaction. Chính sách chọn lô tự động FIFO/FEFO chưa được quyết định.
- Không sửa trực tiếp biến động đã xác nhận; việc hủy/điều chỉnh cần quy trình đảo nghiệp vụ riêng. Trạng thái đóng phiếu nhập và quy tắc nhận vượt kế hoạch cần thống nhất thêm.

## Cấu trúc cơ sở dữ liệu

Đề xuất SQL Server và EF Core **database-first**. Cấu trúc được quản lý tại [InventorySchema.sql](script/schema/InventorySchema.sql); phần tạo bảng ban đầu chỉ chạy trên database trống. View, function, procedure và trigger bổ sung dùng `CREATE OR ALTER`; thay đổi bảng dùng `ALTER TABLE` phù hợp. Xem [hướng dẫn chạy và scaffold](script/README.md). Chưa có migration chuyển dữ liệu từ thiết kế nhiều kho cũ.

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : has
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
| `ChatSessions`, `ChatMessages` | Phiên và tin nhắn chat; chưa được backend sử dụng. |
| `ImportUploads`, `ImportValidationErrors` | File đã tải và lỗi theo sheet/dòng/cột; một đợt có thể có nhiều lần tải lại. |
| `AuditLogs`, `IdempotencyKeys` | Truy vết và chống thực hiện lặp yêu cầu xác nhận. |

Tên bảng/cột PascalCase theo quy ước EF Core/SQL Server; ID là `uniqueidentifier`, số lượng `decimal(18,3)`, thời điểm `datetimeoffset`. Không có bảng nhiều kho hoặc `WarehouseId`: toàn bộ dữ liệu mặc định thuộc kho duy nhất. Lô trong schema này là lô thuộc một đợt; nếu cùng mã lô nhà cung cấp được giao nhiều đợt, đây là các bản ghi lô khác nhau.

**Quy tắc cần backend thực thi:** chỉ cho thêm lô/sản phẩm vào đợt nháp; đợt phải có ít nhất một lô và một sản phẩm hợp lệ trước khi xác nhận; phiếu nhập phải còn mở. Khi xác nhận đợt, khóa trạng thái, ghi một biến động dương cho từng sản phẩm trong lô, tạo số dư và đổi trạng thái trong cùng transaction. Khi xác nhận phiếu xuất, khóa/kiểm tra số dư từng lô, chống xuất vượt tồn và đồng thời ghi biến động âm, cập nhật số dư và trạng thái. Kiểm tra lại quyền và dùng idempotency key để tránh xác nhận trùng. Các ràng buộc liên bảng này chưa được triển khai chỉ bằng schema SQL.

## Nhập kho qua AI

**Nhắn trực tiếp:** người dùng nêu phiếu, đợt, lô và sản phẩm; agent hỏi lại trường thiếu hoặc sản phẩm trùng tên. Backend chuẩn bị đợt và bản xem trước; người dùng xác nhận trước khi cập nhật tồn.

**Excel:** agent cung cấp file `.xlsx` theo mẫu. Người dùng điền và tải lên; backend kiểm tra theo sheet/dòng/cột, không ghi một phần khi file lỗi. Mẫu dự kiến gồm thông tin phiếu/đợt và các dòng `Mã lô`, `SKU`, `Số lượng`, `Đơn vị`, `Ngày sản xuất`, `Hạn sử dụng` (hai ngày tùy chọn). Sau khi sửa lỗi, người dùng kiểm tra và xác nhận đợt. Cấu trúc file cụ thể chưa triển khai.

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

Vite chuyển `/api` đến `http://localhost:5113`. Đặt `Gemini:ApiKey` và `Gemini:Model` trong `be/appsettings.Local.json` đã được ignore; không commit key. Endpoint hiện có `POST /api/chat/messages`, chưa yêu cầu database. Chat chỉ giữ lịch sử phía trình duyệt, chưa xác thực. Trong Development, OpenAPI ở `http://localhost:5113/openapi/v1.json`.

Kiểm tra frontend bằng `npm run lint` và `npx tsc -b`; backend bằng `dotnet build`. Xem [frontend conventions](fe/SKILL.md) và [backend conventions](be/SKILL.md).

## Lộ trình

1. Xác nhận quy tắc phiếu, đợt, lô, hạn dùng và xuất theo lô; chuẩn bị database test, chạy schema ban đầu và scaffold.
2. Xây dựng xác thực, API sản phẩm, phiếu nhập/đợt/lô, tồn theo lô và phiếu xuất; kiểm thử transaction và đồng thời.
3. Kết nối các màn hình, tra cứu chỉ đọc và AI tool calling với API; lưu phiên và kiểm tra quyền.
4. Thêm nhập qua chat và Excel, xem trước, xác nhận, audit và kiểm thử dữ liệu lỗi.

## Cần thống nhất

- Phiếu nhập có cần lưu danh sách/số lượng dự kiến trước khi hàng về? Có cho phép nhận vượt số dự kiến và đóng phiếu khi chưa nhận đủ không?
- Lô có thực sự chứa nhiều SKU, và hạn dùng có cần bắt buộc theo từng SKU không?
- Chọn lô khi xuất thủ công hay theo FIFO/FEFO? Có cho xuất quá tồn không?
- Quy trình hủy/điều chỉnh đợt đã xác nhận, quyền người dùng và thời gian lưu file/chat như thế nào?
