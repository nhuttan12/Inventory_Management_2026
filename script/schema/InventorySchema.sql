-- Cấu trúc database tập trung trong file này. Baseline bên dưới chạy một lần trên DATABASE TRỐNG.
-- SQL Server không hỗ trợ CREATE OR ALTER TABLE: dùng CREATE TABLE cho bảng mới,
-- ALTER TABLE có điều kiện và ghi rõ thứ tự khi thay đổi database đã có dữ liệu.
-- Đối với VIEW, PROCEDURE, FUNCTION và TRIGGER, dùng CREATE OR ALTER trong batch riêng (GO).
-- Đừng chạy lại toàn bộ baseline trên database đã có bảng; xem script/README.md.
-- Một kho logic duy nhất; số lượng trong lô là số dư theo LotProduct.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

CREATE TABLE dbo.Users (Id uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY DEFAULT NEWID(), UserName nvarchar(100) NOT NULL UNIQUE, DisplayName nvarchar(200) NOT NULL, PasswordHash nvarchar(512) NULL, IsActive bit NOT NULL DEFAULT 1, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE TABLE dbo.Roles (Id uniqueidentifier NOT NULL CONSTRAINT PK_Roles PRIMARY KEY DEFAULT NEWID(), Code nvarchar(50) NOT NULL UNIQUE, Name nvarchar(100) NOT NULL);
CREATE TABLE dbo.UserRoles (UserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), RoleId uniqueidentifier NOT NULL REFERENCES dbo.Roles(Id), CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId));
CREATE TABLE dbo.Products (Id uniqueidentifier NOT NULL CONSTRAINT PK_Products PRIMARY KEY DEFAULT NEWID(), Sku nvarchar(100) NOT NULL UNIQUE, Name nvarchar(200) NOT NULL, Unit nvarchar(50) NOT NULL, MinStock decimal(18,3) NOT NULL DEFAULT 0 CHECK (MinStock >= 0), IsActive bit NOT NULL DEFAULT 1, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());

-- Phiếu nhập là yêu cầu tổng, có thể nhận hàng nhiều đợt; chưa làm tăng tồn.
CREATE TABLE dbo.Receipts (Id uniqueidentifier NOT NULL CONSTRAINT PK_Receipts PRIMARY KEY DEFAULT NEWID(), ReceiptNo nvarchar(50) NOT NULL UNIQUE, Status nvarchar(20) NOT NULL CHECK (Status IN ('Draft','Open','Closed','Cancelled')), SupplierName nvarchar(200) NULL, ReceiptDate date NOT NULL, Note nvarchar(1000) NULL, CreatedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE TABLE dbo.ReceiptBatches (Id uniqueidentifier NOT NULL CONSTRAINT PK_ReceiptBatches PRIMARY KEY DEFAULT NEWID(), ReceiptId uniqueidentifier NOT NULL REFERENCES dbo.Receipts(Id), BatchNo int NOT NULL CHECK (BatchNo > 0), ReceivedDate date NOT NULL, Status nvarchar(20) NOT NULL CHECK (Status IN ('Draft','Confirmed','Cancelled')), ConfirmedAt datetimeoffset NULL, CreatedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(), CONSTRAINT UQ_ReceiptBatches_ReceiptId_BatchNo UNIQUE (ReceiptId, BatchNo), CONSTRAINT CK_ReceiptBatches_ConfirmedAt CHECK ((Status = 'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> 'Confirmed' AND ConfirmedAt IS NULL)));
CREATE TABLE dbo.ReceiptLots (Id uniqueidentifier NOT NULL CONSTRAINT PK_ReceiptLots PRIMARY KEY DEFAULT NEWID(), ReceiptBatchId uniqueidentifier NOT NULL REFERENCES dbo.ReceiptBatches(Id), LotCode nvarchar(100) NOT NULL, Note nvarchar(500) NULL, CONSTRAINT UQ_ReceiptLots_Batch_LotCode UNIQUE (ReceiptBatchId, LotCode));
-- Ngày sản xuất/hạn dùng thuộc từng SKU trong lô vì một lô chứa nhiều SKU.
CREATE TABLE dbo.LotProducts (Id uniqueidentifier NOT NULL CONSTRAINT PK_LotProducts PRIMARY KEY DEFAULT NEWID(), ReceiptLotId uniqueidentifier NOT NULL REFERENCES dbo.ReceiptLots(Id), ProductId uniqueidentifier NOT NULL REFERENCES dbo.Products(Id), ReceivedQuantity decimal(18,3) NOT NULL CHECK (ReceivedQuantity > 0), Unit nvarchar(50) NOT NULL, ManufacturedDate date NULL, ExpiryDate date NULL, CONSTRAINT UQ_LotProducts_Lot_Product UNIQUE (ReceiptLotId, ProductId), CONSTRAINT CK_LotProducts_Dates CHECK (ManufacturedDate IS NULL OR ExpiryDate IS NULL OR ExpiryDate >= ManufacturedDate));
CREATE INDEX IX_LotProducts_ProductId ON dbo.LotProducts(ProductId);
CREATE TABLE dbo.StockBalances (LotProductId uniqueidentifier NOT NULL CONSTRAINT PK_StockBalances PRIMARY KEY REFERENCES dbo.LotProducts(Id), Quantity decimal(18,3) NOT NULL CHECK (Quantity >= 0), RowVersion rowversion NOT NULL, UpdatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());

CREATE TABLE dbo.Issues (Id uniqueidentifier NOT NULL CONSTRAINT PK_Issues PRIMARY KEY DEFAULT NEWID(), IssueNo nvarchar(50) NOT NULL UNIQUE, Status nvarchar(20) NOT NULL CHECK (Status IN ('Draft','Confirmed','Cancelled')), Recipient nvarchar(200) NULL, IssueDate date NOT NULL, Note nvarchar(1000) NULL, CreatedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(), ConfirmedAt datetimeoffset NULL, CONSTRAINT CK_Issues_ConfirmedAt CHECK ((Status = 'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> 'Confirmed' AND ConfirmedAt IS NULL)));
CREATE TABLE dbo.IssueLines (Id uniqueidentifier NOT NULL CONSTRAINT PK_IssueLines PRIMARY KEY DEFAULT NEWID(), IssueId uniqueidentifier NOT NULL REFERENCES dbo.Issues(Id), LotProductId uniqueidentifier NOT NULL REFERENCES dbo.LotProducts(Id), Quantity decimal(18,3) NOT NULL CHECK (Quantity > 0), CONSTRAINT UQ_IssueLines_Issue_LotProduct UNIQUE (IssueId, LotProductId), CONSTRAINT UQ_IssueLines_Id_LotProduct UNIQUE (Id, LotProductId));
-- Một dòng nhập một biến động dương; một dòng xuất một biến động âm.
CREATE TABLE dbo.StockMovements (Id uniqueidentifier NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY DEFAULT NEWID(), LotProductId uniqueidentifier NOT NULL REFERENCES dbo.LotProducts(Id), IssueLineId uniqueidentifier NULL, QuantityDelta decimal(18,3) NOT NULL CHECK (QuantityDelta <> 0), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(), CONSTRAINT FK_StockMovements_IssueLines FOREIGN KEY (IssueLineId, LotProductId) REFERENCES dbo.IssueLines(Id, LotProductId), CONSTRAINT CK_StockMovements_Direction CHECK ((IssueLineId IS NULL AND QuantityDelta > 0) OR (IssueLineId IS NOT NULL AND QuantityDelta < 0)));
CREATE UNIQUE INDEX IX_StockMovements_Receipt ON dbo.StockMovements(LotProductId) WHERE IssueLineId IS NULL;
CREATE UNIQUE INDEX IX_StockMovements_IssueLine ON dbo.StockMovements(IssueLineId) WHERE IssueLineId IS NOT NULL;
CREATE INDEX IX_StockMovements_LotProductId_CreatedAt ON dbo.StockMovements(LotProductId, CreatedAt);

CREATE TABLE dbo.ChatSessions (Id uniqueidentifier NOT NULL CONSTRAINT PK_ChatSessions PRIMARY KEY DEFAULT NEWID(), UserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), Title nvarchar(200) NULL, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(), UpdatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE TABLE dbo.ChatMessages (Id uniqueidentifier NOT NULL CONSTRAINT PK_ChatMessages PRIMARY KEY DEFAULT NEWID(), ChatSessionId uniqueidentifier NOT NULL REFERENCES dbo.ChatSessions(Id), Role nvarchar(20) NOT NULL CHECK (Role IN ('user','assistant')), Content nvarchar(max) NOT NULL, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE TABLE dbo.ImportUploads (Id uniqueidentifier NOT NULL CONSTRAINT PK_ImportUploads PRIMARY KEY DEFAULT NEWID(), ChatSessionId uniqueidentifier NOT NULL REFERENCES dbo.ChatSessions(Id), UploadedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), OriginalName nvarchar(260) NOT NULL, StorageKey nvarchar(500) NOT NULL, FileHash varchar(64) NOT NULL, Status nvarchar(30) NOT NULL, ReceiptBatchId uniqueidentifier NULL REFERENCES dbo.ReceiptBatches(Id), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE INDEX IX_ImportUploads_ReceiptBatchId ON dbo.ImportUploads(ReceiptBatchId);
CREATE TABLE dbo.ImportValidationErrors (Id uniqueidentifier NOT NULL CONSTRAINT PK_ImportValidationErrors PRIMARY KEY DEFAULT NEWID(), ImportUploadId uniqueidentifier NOT NULL REFERENCES dbo.ImportUploads(Id), SheetName nvarchar(128) NULL, RowNumber int NULL, ColumnName nvarchar(128) NULL, Message nvarchar(1000) NOT NULL);
CREATE TABLE dbo.AuditLogs (Id uniqueidentifier NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY DEFAULT NEWID(), UserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), Action nvarchar(100) NOT NULL, EntityType nvarchar(100) NOT NULL, EntityId uniqueidentifier NOT NULL, Result nvarchar(100) NOT NULL, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
CREATE TABLE dbo.IdempotencyKeys (UserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), Operation nvarchar(100) NOT NULL, [Key] nvarchar(128) NOT NULL, RequestHash varchar(64) NOT NULL, ResultReference nvarchar(200) NULL, CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET(), CONSTRAINT PK_IdempotencyKeys PRIMARY KEY (UserId, Operation, [Key]));
COMMIT TRANSACTION;

-- CAFE EXTENSION V1: có thể chạy riêng phần này trên database đã áp dụng baseline.
-- Mỗi bảng chỉ được tạo khi chưa tồn tại; không thay đổi hoặc xóa dữ liệu kho hiện có.
IF OBJECT_ID(N'dbo.MenuCategories', N'U') IS NULL
    CREATE TABLE dbo.MenuCategories (Id uniqueidentifier NOT NULL CONSTRAINT PK_MenuCategories PRIMARY KEY DEFAULT NEWID(), Name nvarchar(200) NOT NULL, IsActive bit NOT NULL DEFAULT 1, CONSTRAINT UQ_MenuCategories_Name UNIQUE(Name));
IF OBJECT_ID(N'dbo.MenuItems', N'U') IS NULL
    CREATE TABLE dbo.MenuItems (Id uniqueidentifier NOT NULL CONSTRAINT PK_MenuItems PRIMARY KEY DEFAULT NEWID(), MenuCategoryId uniqueidentifier NOT NULL REFERENCES dbo.MenuCategories(Id), Code nvarchar(50) NOT NULL UNIQUE, Name nvarchar(200) NOT NULL, Description nvarchar(1000) NULL, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'dbo.MenuSizes', N'U') IS NULL
    CREATE TABLE dbo.MenuSizes (Id uniqueidentifier NOT NULL CONSTRAINT PK_MenuSizes PRIMARY KEY DEFAULT NEWID(), Code nvarchar(50) NOT NULL UNIQUE, Name nvarchar(100) NOT NULL, SortOrder int NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'dbo.MenuItemSizes', N'U') IS NULL
    CREATE TABLE dbo.MenuItemSizes (Id uniqueidentifier NOT NULL CONSTRAINT PK_MenuItemSizes PRIMARY KEY DEFAULT NEWID(), MenuItemId uniqueidentifier NOT NULL REFERENCES dbo.MenuItems(Id), MenuSizeId uniqueidentifier NOT NULL REFERENCES dbo.MenuSizes(Id), Price decimal(18,2) NOT NULL CHECK(Price>=0), IsActive bit NOT NULL DEFAULT 1, CONSTRAINT UQ_MenuItemSizes_Item_Size UNIQUE(MenuItemId, MenuSizeId));
IF OBJECT_ID(N'dbo.OptionGroups', N'U') IS NULL
    CREATE TABLE dbo.OptionGroups (Id uniqueidentifier NOT NULL CONSTRAINT PK_OptionGroups PRIMARY KEY DEFAULT NEWID(), Name nvarchar(100) NOT NULL UNIQUE, MinSelections int NOT NULL DEFAULT 0 CHECK(MinSelections>=0), MaxSelections int NOT NULL, IsActive bit NOT NULL DEFAULT 1, CONSTRAINT CK_OptionGroups_Selections CHECK(MaxSelections>0 AND MaxSelections>=MinSelections));
IF OBJECT_ID(N'dbo.MenuOptions', N'U') IS NULL
    CREATE TABLE dbo.MenuOptions (Id uniqueidentifier NOT NULL CONSTRAINT PK_MenuOptions PRIMARY KEY DEFAULT NEWID(), OptionGroupId uniqueidentifier NOT NULL REFERENCES dbo.OptionGroups(Id), Name nvarchar(100) NOT NULL, PriceAdjustment decimal(18,2) NOT NULL DEFAULT 0 CHECK(PriceAdjustment>=0), IsActive bit NOT NULL DEFAULT 1, CONSTRAINT UQ_MenuOptions_Group_Name UNIQUE(OptionGroupId, Name));
IF OBJECT_ID(N'dbo.MenuItemOptionGroups', N'U') IS NULL
    CREATE TABLE dbo.MenuItemOptionGroups (MenuItemId uniqueidentifier NOT NULL REFERENCES dbo.MenuItems(Id), OptionGroupId uniqueidentifier NOT NULL REFERENCES dbo.OptionGroups(Id), CONSTRAINT PK_MenuItemOptionGroups PRIMARY KEY(MenuItemId,OptionGroupId));
IF OBJECT_ID(N'dbo.MenuItemRecipes', N'U') IS NULL
    CREATE TABLE dbo.MenuItemRecipes (MenuItemSizeId uniqueidentifier NOT NULL REFERENCES dbo.MenuItemSizes(Id), ProductId uniqueidentifier NOT NULL REFERENCES dbo.Products(Id), Quantity decimal(18,3) NOT NULL CHECK(Quantity>0), CONSTRAINT PK_MenuItemRecipes PRIMARY KEY(MenuItemSizeId,ProductId));
IF OBJECT_ID(N'dbo.MenuOptionRecipes', N'U') IS NULL
    CREATE TABLE dbo.MenuOptionRecipes (MenuOptionId uniqueidentifier NOT NULL REFERENCES dbo.MenuOptions(Id), ProductId uniqueidentifier NOT NULL REFERENCES dbo.Products(Id), Quantity decimal(18,3) NOT NULL CHECK(Quantity>0), CONSTRAINT PK_MenuOptionRecipes PRIMARY KEY(MenuOptionId,ProductId));
IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
    CREATE TABLE dbo.Permissions (Id uniqueidentifier NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY DEFAULT NEWID(), Code nvarchar(100) NOT NULL CONSTRAINT UQ_Permissions_Code UNIQUE, Name nvarchar(200) NOT NULL);
IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
    CREATE TABLE dbo.RolePermissions (RoleId uniqueidentifier NOT NULL REFERENCES dbo.Roles(Id), PermissionId uniqueidentifier NOT NULL REFERENCES dbo.Permissions(Id), CONSTRAINT PK_RolePermissions PRIMARY KEY(RoleId,PermissionId));

-- Dynamic batches bảo đảm CREATE OR ALTER là câu lệnh đầu batch mà không cần GO.
EXEC(N'CREATE OR ALTER VIEW dbo.vw_InventoryProducts AS SELECT Id, Sku, Name, Unit, MinStock, IsActive FROM dbo.Products');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_InventoryStock AS SELECT lp.Id AS LotProductId, p.Id AS ProductId, p.Sku, p.Name AS ProductName, l.LotCode, s.Quantity, lp.Unit, lp.ExpiryDate FROM dbo.StockBalances s JOIN dbo.LotProducts lp ON lp.Id=s.LotProductId JOIN dbo.Products p ON p.Id=lp.ProductId JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId WHERE b.Status=''Confirmed''');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_InventoryReceipts AS SELECT r.Id AS ReceiptId,r.ReceiptNo,r.Status AS ReceiptStatus,r.SupplierName,r.ReceiptDate,b.Id AS BatchId,b.BatchNo,b.ReceivedDate,b.Status AS BatchStatus,l.Id AS LotId,l.LotCode,lp.Id AS LotProductId,p.Id AS ProductId,p.Sku,p.Name AS ProductName,lp.ReceivedQuantity,lp.Unit,lp.ExpiryDate FROM dbo.Receipts r LEFT JOIN dbo.ReceiptBatches b ON b.ReceiptId=r.Id LEFT JOIN dbo.ReceiptLots l ON l.ReceiptBatchId=b.Id LEFT JOIN dbo.LotProducts lp ON lp.ReceiptLotId=l.Id LEFT JOIN dbo.Products p ON p.Id=lp.ProductId');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_InventoryIssues AS SELECT i.Id AS IssueId,i.IssueNo,i.Status,i.Recipient,i.IssueDate,il.Id AS IssueLineId,lp.Id AS LotProductId,p.Sku,p.Name AS ProductName,l.LotCode,il.Quantity,lp.Unit FROM dbo.Issues i LEFT JOIN dbo.IssueLines il ON il.IssueId=i.Id LEFT JOIN dbo.LotProducts lp ON lp.Id=il.LotProductId LEFT JOIN dbo.Products p ON p.Id=lp.ProductId LEFT JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId');
EXEC(N'CREATE OR ALTER FUNCTION dbo.fn_CanIssueQuantity(@Available decimal(18,3), @Requested decimal(18,3)) RETURNS bit AS BEGIN RETURN CASE WHEN @Requested>0 AND @Available>=@Requested THEN 1 ELSE 0 END END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_InventoryProducts_List AS BEGIN SET NOCOUNT ON; SELECT Id,Sku,Name,Unit,MinStock,IsActive FROM dbo.vw_InventoryProducts ORDER BY Name,Sku; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_InventoryStock_List AS BEGIN SET NOCOUNT ON; SELECT LotProductId,ProductId,Sku,ProductName,LotCode,Quantity,Unit,ExpiryDate FROM dbo.vw_InventoryStock ORDER BY ProductName,LotCode,LotProductId; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_InventoryReceipts_List AS BEGIN SET NOCOUNT ON; SELECT ReceiptId,ReceiptNo,ReceiptStatus,SupplierName,ReceiptDate,BatchId,BatchNo,ReceivedDate,BatchStatus,LotId,LotCode,LotProductId,ProductId,Sku,ProductName,ReceivedQuantity,Unit,ExpiryDate FROM dbo.vw_InventoryReceipts ORDER BY ReceiptDate DESC,ReceiptNo,BatchNo,LotCode,Sku; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_InventoryIssues_List @id uniqueidentifier=NULL AS BEGIN SET NOCOUNT ON; SELECT IssueId,IssueNo,Status,Recipient,IssueDate,IssueLineId,LotProductId,Sku,ProductName,LotCode,Quantity,Unit FROM dbo.vw_InventoryIssues WHERE @id IS NULL OR IssueId=@id ORDER BY IssueDate DESC,IssueNo,Sku,LotCode; END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_AuthUsers AS SELECT Id, UserName, DisplayName, PasswordHash, IsActive FROM dbo.Users');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_AuthUser_Find @id uniqueidentifier=NULL, @userName nvarchar(100)=NULL AS BEGIN SET NOCOUNT ON; SELECT Id,UserName,DisplayName,PasswordHash,IsActive FROM dbo.vw_AuthUsers WHERE (@id IS NOT NULL AND Id=@id) OR (@userName IS NOT NULL AND UserName=@userName); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Product_Create @id uniqueidentifier,@sku nvarchar(100),@name nvarchar(200),@unit nvarchar(50),@min decimal(18,3),@active bit AS BEGIN SET NOCOUNT OFF; INSERT dbo.Products(Id,Sku,Name,Unit,MinStock,IsActive) VALUES(@id,@sku,@name,@unit,@min,@active); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Product_Update @id uniqueidentifier,@sku nvarchar(100),@name nvarchar(200),@unit nvarchar(50),@min decimal(18,3),@active bit AS BEGIN SET NOCOUNT OFF; UPDATE dbo.Products SET Sku=@sku,Name=@name,Unit=@unit,MinStock=@min,IsActive=@active WHERE Id=@id; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Receipt_Create @id uniqueidentifier,@number nvarchar(50),@supplier nvarchar(200),@date date,@user uniqueidentifier AS BEGIN SET NOCOUNT OFF; INSERT dbo.Receipts(Id,ReceiptNo,Status,SupplierName,ReceiptDate,CreatedByUserId) SELECT @id,@number,''Open'',@supplier,@date,Id FROM dbo.Users WHERE Id=@user AND IsActive=1; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ReceiptBatch_Check @receipt uniqueidentifier,@user uniqueidentifier AS BEGIN SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.Receipts WITH (UPDLOCK,HOLDLOCK) WHERE Id=@receipt AND Status=''Open'' AND EXISTS(SELECT 1 FROM dbo.Users WHERE Id=@user AND IsActive=1); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ReceiptBatch_Create @id uniqueidentifier,@receipt uniqueidentifier,@number int,@date date,@user uniqueidentifier AS BEGIN SET NOCOUNT OFF; INSERT dbo.ReceiptBatches(Id,ReceiptId,BatchNo,ReceivedDate,Status,CreatedByUserId) VALUES(@id,@receipt,@number,@date,''Draft'',@user); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ReceiptLot_Create @id uniqueidentifier,@batch uniqueidentifier,@code nvarchar(100) AS BEGIN SET NOCOUNT OFF; INSERT dbo.ReceiptLots(Id,ReceiptBatchId,LotCode) VALUES(@id,@batch,@code); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_LotProduct_Create @id uniqueidentifier,@lot uniqueidentifier,@product uniqueidentifier,@qty decimal(18,3),@unit nvarchar(50),@manufactured date=NULL,@expiry date=NULL AS BEGIN SET NOCOUNT OFF; INSERT dbo.LotProducts(Id,ReceiptLotId,ProductId,ReceivedQuantity,Unit,ManufacturedDate,ExpiryDate) SELECT @id,@lot,Id,@qty,Unit,@manufactured,@expiry FROM dbo.Products WHERE Id=@product AND IsActive=1 AND Unit=@unit; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ReceiptBatch_Confirm @batch uniqueidentifier,@receipt uniqueidentifier AS BEGIN SET NOCOUNT ON; UPDATE b SET Status=''Confirmed'',ConfirmedAt=SYSDATETIMEOFFSET() FROM dbo.ReceiptBatches b JOIN dbo.Receipts r WITH (UPDLOCK,HOLDLOCK) ON r.Id=b.ReceiptId WHERE b.Id=@batch AND b.ReceiptId=@receipt AND b.Status=''Draft'' AND r.Status=''Open'' AND EXISTS(SELECT 1 FROM dbo.ReceiptLots l JOIN dbo.LotProducts p ON p.ReceiptLotId=l.Id WHERE l.ReceiptBatchId=b.Id) AND NOT EXISTS(SELECT 1 FROM dbo.ReceiptLots l WHERE l.ReceiptBatchId=b.Id AND NOT EXISTS(SELECT 1 FROM dbo.LotProducts p WHERE p.ReceiptLotId=l.Id)); IF @@ROWCOUNT=0 SELECT CAST(0 AS bit); ELSE BEGIN INSERT dbo.StockBalances(LotProductId,Quantity) SELECT p.Id,p.ReceivedQuantity FROM dbo.LotProducts p JOIN dbo.ReceiptLots l ON l.Id=p.ReceiptLotId WHERE l.ReceiptBatchId=@batch; INSERT dbo.StockMovements(Id,LotProductId,QuantityDelta) SELECT NEWID(),p.Id,p.ReceivedQuantity FROM dbo.LotProducts p JOIN dbo.ReceiptLots l ON l.Id=p.ReceiptLotId WHERE l.ReceiptBatchId=@batch; SELECT CAST(1 AS bit); END END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Issue_Create @id uniqueidentifier,@number nvarchar(50),@recipient nvarchar(200),@date date,@user uniqueidentifier AS BEGIN SET NOCOUNT OFF; INSERT dbo.Issues(Id,IssueNo,Status,Recipient,IssueDate,CreatedByUserId) SELECT @id,@number,''Draft'',@recipient,@date,Id FROM dbo.Users WHERE Id=@user AND IsActive=1; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_IssueLine_Create @id uniqueidentifier,@issue uniqueidentifier,@product uniqueidentifier,@quantity decimal(18,3) AS BEGIN SET NOCOUNT OFF; INSERT dbo.IssueLines(Id,IssueId,LotProductId,Quantity) SELECT @id,@issue,lp.Id,@quantity FROM dbo.LotProducts lp JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId JOIN dbo.StockBalances s ON s.LotProductId=lp.Id WHERE lp.Id=@product AND b.Status=''Confirmed''; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Issue_Confirm @issue uniqueidentifier AS BEGIN SET NOCOUNT ON; DECLARE @lineCount int; SELECT @lineCount=COUNT(*) FROM dbo.IssueLines WHERE IssueId=@issue; UPDATE dbo.Issues SET Status=''Confirmed'',ConfirmedAt=SYSDATETIMEOFFSET() WHERE Id=@issue AND Status=''Draft'' AND @lineCount>0; IF @@ROWCOUNT=0 SELECT CAST(0 AS int); ELSE BEGIN UPDATE s SET Quantity=s.Quantity-l.Quantity,UpdatedAt=SYSDATETIMEOFFSET() FROM dbo.StockBalances s JOIN dbo.IssueLines l ON l.LotProductId=s.LotProductId WHERE l.IssueId=@issue AND dbo.fn_CanIssueQuantity(s.Quantity,l.Quantity)=1; IF @@ROWCOUNT<>@lineCount SELECT CAST(0 AS int); ELSE BEGIN INSERT dbo.StockMovements(Id,LotProductId,IssueLineId,QuantityDelta) SELECT NEWID(),LotProductId,Id,-Quantity FROM dbo.IssueLines WHERE IssueId=@issue; SELECT CAST(1 AS int); END END END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuItems AS SELECT i.Id,i.Code,i.Name,i.Description,i.IsActive,c.Id AS CategoryId,c.Name AS CategoryName FROM dbo.MenuItems i JOIN dbo.MenuCategories c ON c.Id=i.MenuCategoryId');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuItemSizes AS SELECT s.Id AS MenuItemSizeId,s.MenuItemId,z.Id AS MenuSizeId,z.Code,z.Name,s.Price,s.IsActive FROM dbo.MenuItemSizes s JOIN dbo.MenuSizes z ON z.Id=s.MenuSizeId');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuItemOptions AS SELECT g.MenuItemId,o.Id AS OptionGroupId,o.Name AS GroupName,o.MinSelections,o.MaxSelections,x.Id AS MenuOptionId,x.Name AS OptionName,x.PriceAdjustment,x.IsActive FROM dbo.MenuItemOptionGroups g JOIN dbo.OptionGroups o ON o.Id=g.OptionGroupId LEFT JOIN dbo.MenuOptions x ON x.OptionGroupId=o.Id');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuCatalog_List AS BEGIN SET NOCOUNT ON; SELECT Id,Code,Name,Description,IsActive,CategoryId,CategoryName FROM dbo.vw_MenuItems ORDER BY CategoryName,Name,Code; SELECT MenuItemSizeId,MenuItemId,MenuSizeId,Code,Name,Price,IsActive FROM dbo.vw_MenuItemSizes ORDER BY Name; SELECT MenuItemId,OptionGroupId,GroupName,MinSelections,MaxSelections,MenuOptionId,OptionName,PriceAdjustment,IsActive FROM dbo.vw_MenuItemOptions ORDER BY GroupName,OptionName; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuCategory_Create @id uniqueidentifier,@name nvarchar(200) AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuCategories(Id,Name) VALUES(@id,@name); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuSize_Create @id uniqueidentifier,@code nvarchar(50),@name nvarchar(100),@sort int AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuSizes(Id,Code,Name,SortOrder) VALUES(@id,@code,@name,@sort); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuOptionGroup_Create @id uniqueidentifier,@name nvarchar(100),@min int,@max int AS BEGIN SET NOCOUNT ON; INSERT dbo.OptionGroups(Id,Name,MinSelections,MaxSelections) VALUES(@id,@name,@min,@max); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuOption_Create @id uniqueidentifier,@groupId uniqueidentifier,@name nvarchar(100),@price decimal(18,2) AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuOptions(Id,OptionGroupId,Name,PriceAdjustment) VALUES(@id,@groupId,@name,@price); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItem_Create @id uniqueidentifier,@category uniqueidentifier,@code nvarchar(50),@name nvarchar(200),@description nvarchar(1000)=NULL AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuItems(Id,MenuCategoryId,Code,Name,Description) VALUES(@id,@category,@code,@name,@description); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItemSize_Create @id uniqueidentifier,@item uniqueidentifier,@size uniqueidentifier,@price decimal(18,2) AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuItemSizes(Id,MenuItemId,MenuSizeId,Price) VALUES(@id,@item,@size,@price); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItemGroup_Create @item uniqueidentifier,@groupId uniqueidentifier AS BEGIN SET NOCOUNT ON; INSERT dbo.MenuItemOptionGroups(MenuItemId,OptionGroupId) VALUES(@item,@groupId); END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_StaffRoles AS SELECT u.Id AS UserId,u.UserName,u.DisplayName,u.IsActive,r.Code AS RoleCode,r.Name AS RoleName FROM dbo.Users u LEFT JOIN dbo.UserRoles ur ON ur.UserId=u.Id LEFT JOIN dbo.Roles r ON r.Id=ur.RoleId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Staff_List @requestUserId uniqueidentifier AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.UserRoles ur ON ur.UserId=u.Id JOIN dbo.RolePermissions rp ON rp.RoleId=ur.RoleId JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE u.Id=@requestUserId AND u.IsActive=1 AND p.Code=''staff.manage'') THROW 51010, ''Permission denied'', 1; SELECT UserId,UserName,DisplayName,IsActive,RoleCode,RoleName FROM dbo.vw_StaffRoles ORDER BY DisplayName,UserName,RoleName; END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuCategories AS SELECT Id,Name,IsActive FROM dbo.MenuCategories');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuSizes AS SELECT Id,Code,Name,SortOrder,IsActive FROM dbo.MenuSizes');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuOptionGroups AS SELECT Id,Name,MinSelections,MaxSelections,IsActive FROM dbo.OptionGroups');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuOptions AS SELECT Id,OptionGroupId,Name,PriceAdjustment,IsActive FROM dbo.MenuOptions');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuMetadata_List AS BEGIN SET NOCOUNT ON; SELECT Id,Name,IsActive FROM dbo.vw_MenuCategories ORDER BY Name; SELECT Id,Code,Name,SortOrder,IsActive FROM dbo.vw_MenuSizes ORDER BY SortOrder,Name; SELECT Id,Name,MinSelections,MaxSelections,IsActive FROM dbo.vw_MenuOptionGroups ORDER BY Name; SELECT Id,OptionGroupId,Name,PriceAdjustment,IsActive FROM dbo.vw_MenuOptions ORDER BY Name; END');

-- Sales ordering without payment. An order is stored as an internal operational record.
IF OBJECT_ID(N'dbo.SalesOrders', N'U') IS NULL
    CREATE TABLE dbo.SalesOrders (Id uniqueidentifier NOT NULL CONSTRAINT PK_SalesOrders PRIMARY KEY, OrderNo nvarchar(50) NOT NULL CONSTRAINT UQ_SalesOrders_OrderNo UNIQUE, Status nvarchar(20) NOT NULL CONSTRAINT CK_SalesOrders_Status CHECK(Status IN ('Open','Completed','Cancelled')), CreatedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), CreatedAt datetimeoffset NOT NULL CONSTRAINT DF_SalesOrders_CreatedAt DEFAULT SYSDATETIMEOFFSET());
IF OBJECT_ID(N'dbo.SalesOrderLines', N'U') IS NULL
    CREATE TABLE dbo.SalesOrderLines (Id uniqueidentifier NOT NULL CONSTRAINT PK_SalesOrderLines PRIMARY KEY, SalesOrderId uniqueidentifier NOT NULL REFERENCES dbo.SalesOrders(Id), MenuItemSizeId uniqueidentifier NOT NULL REFERENCES dbo.MenuItemSizes(Id), ItemName nvarchar(200) NOT NULL, SizeName nvarchar(100) NOT NULL, Quantity int NOT NULL CONSTRAINT CK_SalesOrderLines_Quantity CHECK(Quantity BETWEEN 1 AND 1000), UnitPrice decimal(18,2) NOT NULL CONSTRAINT CK_SalesOrderLines_Price CHECK(UnitPrice>=0));
IF OBJECT_ID(N'dbo.SalesOrderLineOptions', N'U') IS NULL
    CREATE TABLE dbo.SalesOrderLineOptions (SalesOrderLineId uniqueidentifier NOT NULL REFERENCES dbo.SalesOrderLines(Id), MenuOptionId uniqueidentifier NOT NULL REFERENCES dbo.MenuOptions(Id), OptionName nvarchar(100) NOT NULL, PriceAdjustment decimal(18,2) NOT NULL, CONSTRAINT PK_SalesOrderLineOptions PRIMARY KEY(SalesOrderLineId,MenuOptionId));
EXEC(N'CREATE OR ALTER VIEW dbo.vw_SalesOrders AS SELECT o.Id,o.OrderNo,o.Status,o.CreatedByUserId,o.CreatedAt,l.Id AS LineId,l.ItemName,l.SizeName,l.Quantity,l.UnitPrice,COALESCE(SUM(x.PriceAdjustment),0) AS OptionTotal FROM dbo.SalesOrders o LEFT JOIN dbo.SalesOrderLines l ON l.SalesOrderId=o.Id LEFT JOIN dbo.SalesOrderLineOptions x ON x.SalesOrderLineId=l.Id GROUP BY o.Id,o.OrderNo,o.Status,o.CreatedByUserId,o.CreatedAt,l.Id,l.ItemName,l.SizeName,l.Quantity,l.UnitPrice');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrder_Create @id uniqueidentifier,@number nvarchar(50),@user uniqueidentifier AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.Users WHERE Id=@user AND IsActive=1) THROW 51120,''User unavailable'',1; INSERT dbo.SalesOrders(Id,OrderNo,Status,CreatedByUserId) VALUES(@id,@number,''Open'',@user); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrderLine_Create @id uniqueidentifier,@order uniqueidentifier,@size uniqueidentifier,@quantity int AS BEGIN SET NOCOUNT ON; DECLARE @item nvarchar(200),@name nvarchar(100),@price decimal(18,2); SELECT @item=m.Name,@name=z.Name,@price=s.Price FROM dbo.MenuItemSizes s JOIN dbo.MenuItems m ON m.Id=s.MenuItemId JOIN dbo.MenuSizes z ON z.Id=s.MenuSizeId WHERE s.Id=@size AND s.IsActive=1 AND m.IsActive=1; IF @item IS NULL THROW 51121,''Menu size unavailable'',1; INSERT dbo.SalesOrderLines(Id,SalesOrderId,MenuItemSizeId,ItemName,SizeName,Quantity,UnitPrice) VALUES(@id,@order,@size,@item,@name,@quantity,@price); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrderOption_Create @line uniqueidentifier,@option uniqueidentifier AS BEGIN SET NOCOUNT ON; DECLARE @name nvarchar(100),@price decimal(18,2); SELECT @name=o.Name,@price=o.PriceAdjustment FROM dbo.MenuOptions o JOIN dbo.MenuItemOptionGroups g ON g.OptionGroupId=o.OptionGroupId JOIN dbo.SalesOrderLines l ON l.MenuItemSizeId IN (SELECT Id FROM dbo.MenuItemSizes WHERE MenuItemId=g.MenuItemId) WHERE o.Id=@option AND o.IsActive=1 AND l.Id=@line; IF @name IS NULL THROW 51122,''Option unavailable for item'',1; INSERT dbo.SalesOrderLineOptions(SalesOrderLineId,MenuOptionId,OptionName,PriceAdjustment) VALUES(@line,@option,@name,@price); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrders_List @from date=NULL,@to date=NULL AS BEGIN SET NOCOUNT ON; SELECT Id,OrderNo,Status,CreatedByUserId,CreatedAt,LineId,ItemName,SizeName,Quantity,UnitPrice,OptionTotal FROM dbo.vw_SalesOrders WHERE (@from IS NULL OR CAST(CreatedAt AS date)>=@from) AND (@to IS NULL OR CAST(CreatedAt AS date)<=@to) ORDER BY CreatedAt DESC,OrderNo; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrder_Validate @order uniqueidentifier AS BEGIN SET NOCOUNT ON; IF EXISTS(SELECT 1 FROM dbo.SalesOrderLines l JOIN dbo.MenuItemSizes s ON s.Id=l.MenuItemSizeId JOIN dbo.MenuItemOptionGroups ig ON ig.MenuItemId=s.MenuItemId JOIN dbo.OptionGroups g ON g.Id=ig.OptionGroupId AND g.IsActive=1 OUTER APPLY(SELECT COUNT(*) AS n FROM dbo.SalesOrderLineOptions x JOIN dbo.MenuOptions o ON o.Id=x.MenuOptionId WHERE x.SalesOrderLineId=l.Id AND o.OptionGroupId=g.Id) c WHERE l.SalesOrderId=@order AND (c.n<g.MinSelections OR c.n>g.MaxSelections)) THROW 51123,''Invalid option selection'',1; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_User_HasPermission @user uniqueidentifier,@permission nvarchar(100) AS BEGIN SET NOCOUNT ON; SELECT CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.UserRoles ur ON ur.UserId=u.Id JOIN dbo.RolePermissions rp ON rp.RoleId=ur.RoleId JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE u.Id=@user AND u.IsActive=1 AND p.Code=@permission) THEN 1 ELSE 0 END AS bit); END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuRecipes AS SELECT r.MenuItemSizeId,r.ProductId,p.Name,p.Sku,p.Unit,r.Quantity FROM dbo.MenuItemRecipes r JOIN dbo.Products p ON p.Id=r.ProductId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuRecipes_List @size uniqueidentifier AS BEGIN SET NOCOUNT ON; SELECT ProductId,Name,Sku,Unit,Quantity FROM dbo.vw_MenuRecipes WHERE MenuItemSizeId=@size ORDER BY Name; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuRecipe_Set @size uniqueidentifier,@product uniqueidentifier,@quantity decimal(18,3) AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.MenuItemSizes WHERE Id=@size AND IsActive=1) OR NOT EXISTS(SELECT 1 FROM dbo.Products WHERE Id=@product AND IsActive=1) THROW 51130,''Invalid recipe'',1; UPDATE dbo.MenuItemRecipes SET Quantity=@quantity WHERE MenuItemSizeId=@size AND ProductId=@product; IF @@ROWCOUNT=0 INSERT dbo.MenuItemRecipes(MenuItemSizeId,ProductId,Quantity) VALUES(@size,@product,@quantity); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuRecipe_Delete @size uniqueidentifier,@product uniqueidentifier AS BEGIN SET NOCOUNT ON; DELETE dbo.MenuItemRecipes WHERE MenuItemSizeId=@size AND ProductId=@product; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrder_ChangeStatus @id uniqueidentifier,@status nvarchar(20) AS BEGIN SET NOCOUNT ON; IF @status NOT IN (''Completed'',''Cancelled'') THROW 51140,''Invalid status'',1; UPDATE dbo.SalesOrders SET Status=@status WHERE Id=@id AND Status=''Open''; SELECT @@ROWCOUNT; END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuOptionRecipes AS SELECT r.MenuOptionId,r.ProductId,p.Name,p.Sku,p.Unit,r.Quantity FROM dbo.MenuOptionRecipes r JOIN dbo.Products p ON p.Id=r.ProductId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuOptionRecipes_List @option uniqueidentifier AS BEGIN SET NOCOUNT ON; SELECT ProductId,Name,Sku,Unit,Quantity FROM dbo.vw_MenuOptionRecipes WHERE MenuOptionId=@option ORDER BY Name; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuOptionRecipe_Set @option uniqueidentifier,@product uniqueidentifier,@quantity decimal(18,3) AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.MenuOptions WHERE Id=@option AND IsActive=1) OR NOT EXISTS(SELECT 1 FROM dbo.Products WHERE Id=@product AND IsActive=1) THROW 51130,''Invalid recipe'',1; UPDATE dbo.MenuOptionRecipes SET Quantity=@quantity WHERE MenuOptionId=@option AND ProductId=@product; IF @@ROWCOUNT=0 INSERT dbo.MenuOptionRecipes(MenuOptionId,ProductId,Quantity) VALUES(@option,@product,@quantity); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuOptionRecipe_Delete @option uniqueidentifier,@product uniqueidentifier AS BEGIN SET NOCOUNT ON; DELETE dbo.MenuOptionRecipes WHERE MenuOptionId=@option AND ProductId=@product; END');

-- Confirming an order consumes ingredients from unexpired lots in expiry order.
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_SalesOrder_Complete @id uniqueidentifier,@user uniqueidentifier AS
BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 51150,''Transaction required'',1;
 IF NOT EXISTS(SELECT 1 FROM dbo.SalesOrders WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id AND Status=''Open'') THROW 51151,''Order is not open'',1;
 IF EXISTS(SELECT 1 FROM dbo.SalesOrderLines l WHERE l.SalesOrderId=@id AND NOT EXISTS(SELECT 1 FROM dbo.MenuItemRecipes r WHERE r.MenuItemSizeId=l.MenuItemSizeId)) THROW 51152,''Missing recipe'',1;
 DECLARE @requirements TABLE(ProductId uniqueidentifier PRIMARY KEY, Quantity decimal(18,3));
 INSERT @requirements(ProductId,Quantity)
 SELECT ProductId,SUM(Quantity) FROM (
   SELECT r.ProductId,CONVERT(decimal(18,3),r.Quantity*l.Quantity) AS Quantity FROM dbo.SalesOrderLines l JOIN dbo.MenuItemRecipes r ON r.MenuItemSizeId=l.MenuItemSizeId WHERE l.SalesOrderId=@id
   UNION ALL SELECT r.ProductId,CONVERT(decimal(18,3),r.Quantity*l.Quantity) FROM dbo.SalesOrderLines l JOIN dbo.SalesOrderLineOptions x ON x.SalesOrderLineId=l.Id JOIN dbo.MenuOptionRecipes r ON r.MenuOptionId=x.MenuOptionId WHERE l.SalesOrderId=@id
 ) q GROUP BY ProductId;
 DECLARE @issue uniqueidentifier=NEWID(),@number nvarchar(50)=CONCAT(''ORDER-'',CONVERT(nvarchar(36),@id));
 INSERT dbo.Issues(Id,IssueNo,Status,Recipient,IssueDate,CreatedByUserId) VALUES(@issue,@number,''Draft'',N''Đơn bán'',CONVERT(date,SYSDATETIMEOFFSET()),@user);
 DECLARE @product uniqueidentifier,@needed decimal(18,3),@lot uniqueidentifier,@available decimal(18,3),@take decimal(18,3),@line uniqueidentifier;
 DECLARE products CURSOR LOCAL FAST_FORWARD FOR SELECT ProductId,Quantity FROM @requirements ORDER BY ProductId;
 OPEN products; FETCH NEXT FROM products INTO @product,@needed;
 WHILE @@FETCH_STATUS=0
 BEGIN
   WHILE @needed>0
   BEGIN
     SET @lot=NULL;
     SELECT TOP(1) @lot=s.LotProductId,@available=s.Quantity FROM dbo.StockBalances s WITH(UPDLOCK,HOLDLOCK) JOIN dbo.LotProducts lp ON lp.Id=s.LotProductId JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId WHERE lp.ProductId=@product AND b.Status=''Confirmed'' AND s.Quantity>0 AND (lp.ExpiryDate IS NULL OR lp.ExpiryDate>=CONVERT(date,SYSDATETIMEOFFSET())) ORDER BY CASE WHEN lp.ExpiryDate IS NULL THEN 1 ELSE 0 END,lp.ExpiryDate,b.ReceivedDate,s.LotProductId;
     IF @lot IS NULL THROW 51153,''Insufficient stock'',1;
     SET @take=CASE WHEN @available<@needed THEN @available ELSE @needed END;
     SET @line=NEWID();
     INSERT dbo.IssueLines(Id,IssueId,LotProductId,Quantity) VALUES(@line,@issue,@lot,@take);
     UPDATE dbo.StockBalances SET Quantity=Quantity-@take,UpdatedAt=SYSDATETIMEOFFSET() WHERE LotProductId=@lot;
     INSERT dbo.StockMovements(Id,LotProductId,IssueLineId,QuantityDelta) VALUES(NEWID(),@lot,@line,-@take);
     SET @needed=@needed-@take;
   END
   FETCH NEXT FROM products INTO @product,@needed;
 END
 CLOSE products; DEALLOCATE products;
 UPDATE dbo.Issues SET Status=''Confirmed'',ConfirmedAt=SYSDATETIMEOFFSET() WHERE Id=@issue;
 UPDATE dbo.SalesOrders SET Status=''Completed'' WHERE Id=@id AND Status=''Open'';
END');

EXEC(N'CREATE OR ALTER VIEW dbo.vw_StockMovementHistory AS SELECT m.Id,m.CreatedAt,m.QuantityDelta,p.Id AS ProductId,p.Sku,p.Name AS ProductName,lp.Unit,l.LotCode,i.IssueNo,r.ReceiptNo FROM dbo.StockMovements m JOIN dbo.LotProducts lp ON lp.Id=m.LotProductId JOIN dbo.Products p ON p.Id=lp.ProductId JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId JOIN dbo.Receipts r ON r.Id=b.ReceiptId LEFT JOIN dbo.IssueLines il ON il.Id=m.IssueLineId LEFT JOIN dbo.Issues i ON i.Id=il.IssueId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_StockMovementHistory_List AS BEGIN SET NOCOUNT ON; SELECT TOP(1000) Id,CreatedAt,QuantityDelta,ProductId,Sku,ProductName,Unit,LotCode,IssueNo,ReceiptNo FROM dbo.vw_StockMovementHistory ORDER BY CreatedAt DESC,Id DESC; END');

EXEC(N'CREATE OR ALTER VIEW dbo.vw_StaffRoleDefinitions AS SELECT Id,Code,Name FROM dbo.Roles');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_StaffRoles_List AS BEGIN SET NOCOUNT ON; SELECT Id,Code,Name FROM dbo.vw_StaffRoleDefinitions ORDER BY Name; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Staff_Save @id uniqueidentifier,@username nvarchar(100),@display nvarchar(200),@password nvarchar(512)=NULL,@active bit,@roles nvarchar(max),@actor uniqueidentifier AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON;
 IF @@TRANCOUNT=0 THROW 51160,''Transaction required'',1;
 IF @id=@actor THROW 51161,''Cannot modify own account'',1;
 DECLARE @selected TABLE(Code nvarchar(50) PRIMARY KEY); INSERT @selected SELECT DISTINCT value FROM OPENJSON(@roles) WHERE [type]=1;
 IF NOT EXISTS(SELECT 1 FROM @selected) OR EXISTS(SELECT 1 FROM @selected s LEFT JOIN dbo.Roles r ON r.Code=s.Code WHERE r.Id IS NULL) THROW 51162,''Invalid roles'',1;
 IF EXISTS(SELECT 1 FROM dbo.Users WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id)
 BEGIN
  IF EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.RolePermissions rp ON rp.RoleId=ur.RoleId JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE ur.UserId=@id AND p.Code=''staff.manage'')
    AND (@active=0 OR NOT EXISTS(SELECT 1 FROM @selected s JOIN dbo.Roles r ON r.Code=s.Code JOIN dbo.RolePermissions rp ON rp.RoleId=r.Id JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE p.Code=''staff.manage''))
    AND NOT EXISTS(SELECT 1 FROM dbo.Users u WITH(UPDLOCK,HOLDLOCK) JOIN dbo.UserRoles ur ON ur.UserId=u.Id JOIN dbo.RolePermissions rp ON rp.RoleId=ur.RoleId JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE u.Id<>@id AND u.IsActive=1 AND p.Code=''staff.manage'') THROW 51163,''Cannot remove last staff administrator'',1;
  UPDATE dbo.Users SET DisplayName=@display,IsActive=@active WHERE Id=@id;
  DELETE dbo.UserRoles WHERE UserId=@id;
 END
 ELSE BEGIN IF @password IS NULL OR @active=0 THROW 51162,''Password required'',1; INSERT dbo.Users(Id,UserName,DisplayName,PasswordHash,IsActive) VALUES(@id,@username,@display,@password,1); END
 INSERT dbo.UserRoles(UserId,RoleId) SELECT @id,r.Id FROM dbo.Roles r JOIN @selected s ON s.Code=r.Code;
END');

-- Stocktake corrections are recorded per existing lot and never overwrite movement history.
IF OBJECT_ID(N'dbo.StockAdjustments',N'U') IS NULL
 CREATE TABLE dbo.StockAdjustments (Id uniqueidentifier NOT NULL CONSTRAINT PK_StockAdjustments PRIMARY KEY, LotProductId uniqueidentifier NOT NULL REFERENCES dbo.LotProducts(Id), PreviousQuantity decimal(18,3) NOT NULL, CountedQuantity decimal(18,3) NOT NULL CHECK(CountedQuantity>=0), Reason nvarchar(500) NOT NULL, CreatedByUserId uniqueidentifier NOT NULL REFERENCES dbo.Users(Id), CreatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
IF COL_LENGTH('dbo.StockMovements','AdjustmentId') IS NULL
 ALTER TABLE dbo.StockMovements ADD AdjustmentId uniqueidentifier NULL REFERENCES dbo.StockAdjustments(Id);
IF OBJECT_ID(N'dbo.CK_StockMovements_Direction',N'C') IS NOT NULL
 ALTER TABLE dbo.StockMovements DROP CONSTRAINT CK_StockMovements_Direction;
EXEC(N'ALTER TABLE dbo.StockMovements WITH CHECK ADD CONSTRAINT CK_StockMovements_Direction CHECK ((AdjustmentId IS NOT NULL AND IssueLineId IS NULL) OR (AdjustmentId IS NULL AND ((IssueLineId IS NULL AND QuantityDelta>0) OR (IssueLineId IS NOT NULL AND QuantityDelta<0))))');
IF EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'IX_StockMovements_Receipt') DROP INDEX IX_StockMovements_Receipt ON dbo.StockMovements;
EXEC(N'CREATE UNIQUE INDEX IX_StockMovements_Receipt ON dbo.StockMovements(LotProductId) WHERE IssueLineId IS NULL AND AdjustmentId IS NULL');
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.StockMovements') AND name=N'IX_StockMovements_Adjustment') EXEC(N'CREATE UNIQUE INDEX IX_StockMovements_Adjustment ON dbo.StockMovements(AdjustmentId) WHERE AdjustmentId IS NOT NULL');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_StockAdjustment_Create @id uniqueidentifier,@lot uniqueidentifier,@expected decimal(18,3),@counted decimal(18,3),@reason nvarchar(500),@user uniqueidentifier AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON; IF @@TRANCOUNT=0 THROW 51170,''Transaction required'',1;
 DECLARE @current decimal(18,3);
 SELECT @current=s.Quantity FROM dbo.StockBalances s WITH(UPDLOCK,HOLDLOCK) JOIN dbo.LotProducts p ON p.Id=s.LotProductId JOIN dbo.ReceiptLots l ON l.Id=p.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId WHERE s.LotProductId=@lot AND b.Status=''Confirmed'';
 IF @current IS NULL THROW 51171,''Lot unavailable'',1;
 IF @current<>@expected THROW 51172,''Stock changed'',1;
 IF @counted=@current THROW 51173,''No adjustment needed'',1;
 INSERT dbo.StockAdjustments(Id,LotProductId,PreviousQuantity,CountedQuantity,Reason,CreatedByUserId) VALUES(@id,@lot,@current,@counted,@reason,@user);
 UPDATE dbo.StockBalances SET Quantity=@counted,UpdatedAt=SYSDATETIMEOFFSET() WHERE LotProductId=@lot;
 INSERT dbo.StockMovements(Id,LotProductId,QuantityDelta,AdjustmentId) VALUES(NEWID(),@lot,@counted-@current,@id);
END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_StockMovementHistory AS SELECT m.Id,m.CreatedAt,m.QuantityDelta,p.Id AS ProductId,p.Sku,p.Name AS ProductName,lp.Unit,l.LotCode,i.IssueNo,r.ReceiptNo,a.Reason AS AdjustmentReason FROM dbo.StockMovements m JOIN dbo.LotProducts lp ON lp.Id=m.LotProductId JOIN dbo.Products p ON p.Id=lp.ProductId JOIN dbo.ReceiptLots l ON l.Id=lp.ReceiptLotId JOIN dbo.ReceiptBatches b ON b.Id=l.ReceiptBatchId JOIN dbo.Receipts r ON r.Id=b.ReceiptId LEFT JOIN dbo.IssueLines il ON il.Id=m.IssueLineId LEFT JOIN dbo.Issues i ON i.Id=il.IssueId LEFT JOIN dbo.StockAdjustments a ON a.Id=m.AdjustmentId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_StockMovementHistory_List AS BEGIN SET NOCOUNT ON; SELECT TOP(1000) Id,CreatedAt,QuantityDelta,ProductId,Sku,ProductName,Unit,LotCode,IssueNo,ReceiptNo,AdjustmentReason FROM dbo.vw_StockMovementHistory ORDER BY CreatedAt DESC,Id DESC; END');
-- Role permissions can be managed by staff administrators; never remove the final active administrator.
EXEC(N'CREATE OR ALTER VIEW dbo.vw_RolePermissions AS SELECT r.Id AS RoleId,r.Code AS RoleCode,r.Name AS RoleName,p.Id AS PermissionId,p.Code AS PermissionCode,p.Name AS PermissionName FROM dbo.Roles r LEFT JOIN dbo.RolePermissions rp ON rp.RoleId=r.Id LEFT JOIN dbo.Permissions p ON p.Id=rp.PermissionId');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_RolePermissions_List AS BEGIN SET NOCOUNT ON; SELECT RoleId,RoleCode,RoleName,PermissionCode,PermissionName FROM dbo.vw_RolePermissions ORDER BY RoleName,PermissionCode; SELECT Id,Code,Name FROM dbo.Permissions ORDER BY Name; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Role_Save @id uniqueidentifier,@code nvarchar(50),@name nvarchar(100),@permissions nvarchar(max),@create bit AS BEGIN
 SET NOCOUNT ON; SET XACT_ABORT ON; IF @@TRANCOUNT=0 THROW 51160,''Transaction required'',1;
 DECLARE @selected TABLE(Code nvarchar(100) PRIMARY KEY); INSERT @selected SELECT DISTINCT value FROM OPENJSON(@permissions) WHERE [type]=1;
 IF EXISTS(SELECT 1 FROM @selected s LEFT JOIN dbo.Permissions p ON p.Code=s.Code WHERE p.Id IS NULL) THROW 51162,''Invalid permission'',1;
 IF @create=1 INSERT dbo.Roles(Id,Code,Name) VALUES(@id,@code,@name);
 ELSE BEGIN
  IF NOT EXISTS(SELECT 1 FROM dbo.Roles WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id) THROW 51164,''Role not found'',1;
  IF EXISTS(SELECT 1 FROM dbo.RolePermissions rp JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE rp.RoleId=@id AND p.Code=''staff.manage'') AND NOT EXISTS(SELECT 1 FROM @selected WHERE Code=''staff.manage'')
    AND NOT EXISTS(SELECT 1 FROM dbo.Users u WITH(UPDLOCK,HOLDLOCK) JOIN dbo.UserRoles ur ON ur.UserId=u.Id AND ur.RoleId<>@id JOIN dbo.RolePermissions rp ON rp.RoleId=ur.RoleId JOIN dbo.Permissions p ON p.Id=rp.PermissionId WHERE u.IsActive=1 AND p.Code=''staff.manage'') THROW 51163,''Cannot remove last staff administrator'',1;
  UPDATE dbo.Roles SET Name=@name WHERE Id=@id; DELETE dbo.RolePermissions WHERE RoleId=@id;
 END
 INSERT dbo.RolePermissions(RoleId,PermissionId) SELECT @id,p.Id FROM dbo.Permissions p JOIN @selected s ON s.Code=p.Code;
END');

-- Menu images and internal shop profile.
IF OBJECT_ID(N'dbo.MenuItemImages',N'U') IS NULL
 CREATE TABLE dbo.MenuItemImages (MenuItemId uniqueidentifier NOT NULL CONSTRAINT PK_MenuItemImages PRIMARY KEY REFERENCES dbo.MenuItems(Id), ContentType varchar(30) NOT NULL, ImageData varbinary(max) NOT NULL, UpdatedAt datetimeoffset NOT NULL DEFAULT SYSDATETIMEOFFSET());
IF OBJECT_ID(N'dbo.ShopSettings',N'U') IS NULL
 CREATE TABLE dbo.ShopSettings (Id int NOT NULL CONSTRAINT PK_ShopSettings PRIMARY KEY CONSTRAINT CK_ShopSettings_Id CHECK(Id=1), ShopName nvarchar(200) NOT NULL, Phone nvarchar(50) NULL, Address nvarchar(500) NULL);
IF NOT EXISTS(SELECT 1 FROM dbo.ShopSettings WHERE Id=1) INSERT dbo.ShopSettings(Id,ShopName) VALUES(1,N'Quán cà phê');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_MenuItemImages AS SELECT MenuItemId,ContentType,ImageData,UpdatedAt FROM dbo.MenuItemImages');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItemImage_Get @item uniqueidentifier AS BEGIN SET NOCOUNT ON; SELECT ContentType,ImageData FROM dbo.vw_MenuItemImages WHERE MenuItemId=@item; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItemImage_Set @item uniqueidentifier,@type varchar(30),@data varbinary(max) AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.MenuItems WHERE Id=@item) THROW 51180,''Item not found'',1; UPDATE dbo.MenuItemImages SET ContentType=@type,ImageData=@data,UpdatedAt=SYSDATETIMEOFFSET() WHERE MenuItemId=@item; IF @@ROWCOUNT=0 INSERT dbo.MenuItemImages(MenuItemId,ContentType,ImageData) VALUES(@item,@type,@data); END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItemImage_Delete @item uniqueidentifier AS BEGIN SET NOCOUNT ON; DELETE dbo.MenuItemImages WHERE MenuItemId=@item; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_MenuItem_Update @id uniqueidentifier,@category uniqueidentifier,@code nvarchar(50),@name nvarchar(200),@description nvarchar(1000),@active bit AS BEGIN SET NOCOUNT ON; IF NOT EXISTS(SELECT 1 FROM dbo.MenuCategories WHERE Id=@category AND IsActive=1) THROW 51181,''Category unavailable'',1; UPDATE dbo.MenuItems SET MenuCategoryId=@category,Code=@code,Name=@name,Description=@description,IsActive=@active WHERE Id=@id; SELECT @@ROWCOUNT; END');
EXEC(N'CREATE OR ALTER VIEW dbo.vw_ShopSettings AS SELECT Id,ShopName,Phone,Address FROM dbo.ShopSettings');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ShopSettings_Get AS BEGIN SET NOCOUNT ON; SELECT ShopName,Phone,Address FROM dbo.vw_ShopSettings WHERE Id=1; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_ShopSettings_Update @name nvarchar(200),@phone nvarchar(50),@address nvarchar(500) AS BEGIN SET NOCOUNT ON; UPDATE dbo.ShopSettings SET ShopName=@name,Phone=@phone,Address=@address WHERE Id=1; END');
EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_Product_SetMinStock @id uniqueidentifier,@expected decimal(18,3),@value decimal(18,3) AS BEGIN SET NOCOUNT ON; UPDATE dbo.Products SET MinStock=@value WHERE Id=@id AND MinStock=@expected; SELECT @@ROWCOUNT; END');
