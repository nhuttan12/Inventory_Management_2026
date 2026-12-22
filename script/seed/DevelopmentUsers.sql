-- CHỈ DÀNH CHO LOCALDB PHÁT TRIỂN / KIỂM THỬ. TẤT CẢ TÀI KHOẢN DEMO DÙNG MẬT KHẨU YẾU 123123.
-- Không chạy trên môi trường thật. Không cập nhật hoặc đổi mật khẩu tài khoản đã tồn tại.
-- PasswordHash được tạo bằng Microsoft.AspNetCore.Identity.PasswordHasher<TUser>.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF COALESCE(CONVERT(int, SERVERPROPERTY('IsLocalDB')), 0) <> 1 OR
   (DB_NAME() <> N'InventoryManagementDev' AND DB_NAME() NOT LIKE N'InventorySeedTest[_]%')
    THROW 51000, N'Seed chỉ chạy trên LocalDB InventoryManagementDev hoặc database test InventorySeedTest_.', 1;

DECLARE @Roles TABLE (Id uniqueidentifier PRIMARY KEY, Code nvarchar(50), Name nvarchar(100));
INSERT @Roles VALUES
('a1000000-0000-0000-0000-000000000001','DEMO_ADMIN',N'Quản trị viên'),
('a1000000-0000-0000-0000-000000000002','DEMO_MANAGER',N'Quản lý quán'),
('a1000000-0000-0000-0000-000000000003','DEMO_CASHIER',N'Thu ngân'),
('a1000000-0000-0000-0000-000000000004','DEMO_BARISTA',N'Pha chế'),
('a1000000-0000-0000-0000-000000000005','DEMO_WAREHOUSE',N'Nhân viên kho');
DECLARE @Permissions TABLE (Id uniqueidentifier PRIMARY KEY, Code nvarchar(100), Name nvarchar(200));
INSERT @Permissions VALUES
('a2000000-0000-0000-0000-000000000001','inventory.read',N'Xem kho'),
('a2000000-0000-0000-0000-000000000002','inventory.write',N'Nhập và xuất kho'),
('a2000000-0000-0000-0000-000000000003','menu.read',N'Xem thực đơn'),
('a2000000-0000-0000-0000-000000000004','menu.write',N'Quản lý thực đơn'),
('a2000000-0000-0000-0000-000000000005','sales.read',N'Xem đơn hàng'),
('a2000000-0000-0000-0000-000000000006','sales.write',N'Tạo và thanh toán đơn'),
('a2000000-0000-0000-0000-000000000007','orders.prepare',N'Xử lý pha chế'),
('a2000000-0000-0000-0000-000000000008','reports.read',N'Xem báo cáo'),
('a2000000-0000-0000-0000-000000000009','staff.manage',N'Quản lý nhân viên');
DECLARE @Users TABLE (Id uniqueidentifier PRIMARY KEY, UserName nvarchar(100), DisplayName nvarchar(200), RoleCode nvarchar(50));
INSERT @Users VALUES
('a3000000-0000-0000-0000-000000000001','demo.admin',N'Quản trị viên', 'DEMO_ADMIN'),
('a3000000-0000-0000-0000-000000000002','demo.manager',N'Quản lý quán', 'DEMO_MANAGER'),
('a3000000-0000-0000-0000-000000000003','demo.cashier',N'Thu ngân', 'DEMO_CASHIER'),
('a3000000-0000-0000-0000-000000000004','demo.barista',N'Pha chế', 'DEMO_BARISTA'),
('a3000000-0000-0000-0000-000000000005','demo.warehouse',N'Nhân viên kho', 'DEMO_WAREHOUSE');
DECLARE @RolePermissions TABLE (RoleCode nvarchar(50), PermissionCode nvarchar(100), PRIMARY KEY(RoleCode,PermissionCode));
INSERT @RolePermissions SELECT 'DEMO_ADMIN', Code FROM @Permissions;
INSERT @RolePermissions VALUES
('DEMO_MANAGER','inventory.read'),('DEMO_MANAGER','inventory.write'),('DEMO_MANAGER','menu.read'),('DEMO_MANAGER','menu.write'),('DEMO_MANAGER','sales.read'),('DEMO_MANAGER','sales.write'),('DEMO_MANAGER','orders.prepare'),('DEMO_MANAGER','reports.read'),
('DEMO_CASHIER','menu.read'),('DEMO_CASHIER','sales.read'),('DEMO_CASHIER','sales.write'),
('DEMO_BARISTA','menu.read'),('DEMO_BARISTA','sales.read'),('DEMO_BARISTA','orders.prepare'),
('DEMO_WAREHOUSE','menu.read'),('DEMO_WAREHOUSE','inventory.read'),('DEMO_WAREHOUSE','inventory.write');
DECLARE @DemoHash nvarchar(512)=N'AQAAAAIAAYagAAAAEHkpVDTsZkZT+KzK0VI/23zny5d+n/QgM7RKfTIbgLEY9T/HQvUHcNeuV9l1IdPK1w==';

BEGIN TRANSACTION;
-- Không chiếm tài khoản, mã role hay permission đã có nếu định danh khác nhau.
IF EXISTS(SELECT 1 FROM dbo.Roles x JOIN @Roles s ON (x.Id=s.Id AND x.Code<>s.Code) OR (x.Code=s.Code AND x.Id<>s.Id))
    THROW 51001, N'Role demo trùng dữ liệu hiện có; không thực hiện seed.', 1;
IF EXISTS(SELECT 1 FROM dbo.Permissions x JOIN @Permissions s ON (x.Id=s.Id AND x.Code<>s.Code) OR (x.Code=s.Code AND x.Id<>s.Id))
    THROW 51002, N'Permission demo trùng dữ liệu hiện có; không thực hiện seed.', 1;
IF EXISTS(SELECT 1 FROM dbo.Users x JOIN @Users s ON (x.Id=s.Id AND x.UserName<>s.UserName) OR (x.UserName=s.UserName AND x.Id<>s.Id))
    THROW 51003, N'User demo trùng dữ liệu hiện có; không thực hiện seed.', 1;
INSERT dbo.Roles(Id,Code,Name) SELECT s.Id,s.Code,s.Name FROM @Roles s WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles x WHERE x.Id=s.Id);
INSERT dbo.Permissions(Id,Code,Name) SELECT s.Id,s.Code,s.Name FROM @Permissions s WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions x WHERE x.Id=s.Id);
INSERT dbo.Users(Id,UserName,DisplayName,PasswordHash) SELECT s.Id,s.UserName,s.DisplayName,@DemoHash FROM @Users s WHERE NOT EXISTS(SELECT 1 FROM dbo.Users x WHERE x.Id=s.Id);
INSERT dbo.UserRoles(UserId,RoleId) SELECT u.Id,r.Id FROM @Users u JOIN @Roles r ON r.Code=u.RoleCode WHERE NOT EXISTS(SELECT 1 FROM dbo.UserRoles x WHERE x.UserId=u.Id AND x.RoleId=r.Id);
INSERT dbo.RolePermissions(RoleId,PermissionId) SELECT r.Id,p.Id FROM @RolePermissions rp JOIN @Roles r ON r.Code=rp.RoleCode JOIN @Permissions p ON p.Code=rp.PermissionCode WHERE NOT EXISTS(SELECT 1 FROM dbo.RolePermissions x WHERE x.RoleId=r.Id AND x.PermissionId=p.Id);
COMMIT TRANSACTION;
