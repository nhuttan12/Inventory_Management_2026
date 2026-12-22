-- Danh mục đồ uống phục vụ thử nghiệm, tham khảo nguồn công khai ngày 19/12/2026 (UTC).
-- Giá VND tại thời điểm truy cập, có thể khác theo địa điểm/thời gian và không phải giá quán của bạn.
-- Chỉ seed MenuItems, MenuCategories, MenuSizes, MenuItemSizes; không tạo nguyên liệu, topping hoặc công thức giả.
-- BASE = giá được trang niêm yết nhưng không xác định được size; không suy đoán giá các size còn lại.
-- Có thể chạy lại: không cập nhật/xóa bản ghi hay giá đã tồn tại. Có transaction và kiểm tra va chạm mã seed.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.MenuItems',N'U') IS NULL OR OBJECT_ID(N'dbo.MenuItemSizes',N'U') IS NULL
    THROW 51100, N'Cần áp dụng schema thực đơn trước khi nạp dữ liệu.', 1;

DECLARE @Items TABLE (
    Id uniqueidentifier PRIMARY KEY, Code nvarchar(50) UNIQUE, CategoryName nvarchar(200),
    Name nvarchar(200), SourceUrl nvarchar(500), PriceBase decimal(18,2) NULL,
    PriceS decimal(18,2) NULL, PriceM decimal(18,2) NULL, PriceL decimal(18,2) NULL
);
-- Giá size Vừa/Lớn trên từng trang chi tiết; giá L = giá Vừa + mức phụ thu được công bố.
INSERT @Items VALUES
('b1000000-0000-0000-0000-000000000001','SRC_TCH_BAC_XIU',N'Cà phê',N'Bạc Xỉu',N'https://info.thecoffeehouse.com/products/bac-xiu',NULL,NULL,39000,45000),
('b1000000-0000-0000-0000-000000000002','SRC_TCH_DEN_DA',N'Cà phê',N'Cà Phê Đen Đá',N'https://info.thecoffeehouse.com/products/ca-phe-den-da',NULL,NULL,39000,45000),
('b1000000-0000-0000-0000-000000000003','SRC_TCH_SUA_DA',N'Cà phê',N'Cà Phê Sữa Đá',N'https://info.thecoffeehouse.com/products/ca-phe-sua-da',NULL,NULL,39000,45000),
('b1000000-0000-0000-0000-000000000004','SRC_TCH_BAC_XIU_DUA',N'Cà phê',N'Bạc Xỉu Foam Dừa',N'https://info.thecoffeehouse.com/products/bac-xiu-foam-dua-1',NULL,NULL,45000,49000),
('b1000000-0000-0000-0000-000000000005','SRC_TCH_BAC_XIU_CARAMEL',N'Cà phê',N'Bạc Xỉu Caramel Muối',N'https://info.thecoffeehouse.com/products/bac-xiu-caramel-muoi-1',NULL,NULL,45000,49000),
('b1000000-0000-0000-0000-000000000006','SRC_TCH_SUA_NONG',N'Cà phê',N'Cà Phê Sữa Nóng',N'https://info.thecoffeehouse.com/products/ca-phe-sua-nong',39000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000007','SRC_TCH_SHAN_HOANG_KIM',N'Trà sữa',N'Trà sữa Shan Khói Hoàng Kim',N'https://info.thecoffeehouse.com/products/tra-sua-shan-khoi-hoang-kim',NULL,NULL,65000,75000),
('b1000000-0000-0000-0000-000000000008','SRC_TCH_SHAN_CHEESE',N'Trà sữa',N'Trà Shan Cheese Foam',N'https://info.thecoffeehouse.com/products/tra-shan-cheese-foam',NULL,NULL,65000,75000),
('b1000000-0000-0000-0000-000000000009','SRC_TCH_MATCHA_TAY_BAC',N'Matcha',N'Matcha Latte Tây Bắc',N'https://order.thecoffeehouse.com/?code=10010225',NULL,49000,55000,59000),
-- Highlands hiển thị giá và các size nhưng không nêu giá tương ứng từng size: giữ giá niêm yết riêng.
('b1000000-0000-0000-0000-000000000010','SRC_HL_BAC_XIU_DA',N'Cà phê',N'Bạc Xỉu Đá',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',29000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000011','SRC_HL_LATTE',N'Cà phê',N'Latte',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',59000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000012','SRC_HL_CAPPUCCINO',N'Cà phê',N'Cappuccino',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',59000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000013','SRC_HL_AMERICANO',N'Cà phê',N'Americano',N'https://www.highlandscoffee.com.vn/vn/americano.html',45000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000014','SRC_HL_ESPRESSO',N'Cà phê',N'Espresso',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',45000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000015','SRC_HL_PHIN_SUA_DA',N'Cà phê',N'Phin Sữa Đá',N'https://www.highlandscoffee.com.vn/vn/phin-sua.html',29000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000016','SRC_HL_PHIN_DEN_DA',N'Cà phê',N'Phin Đen Đá',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',29000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000017','SRC_HL_PHIN_DEN_NONG',N'Cà phê',N'Phin Đen Nóng',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',29000,NULL,NULL,NULL),
('b1000000-0000-0000-0000-000000000018','SRC_HL_PHIN_SUA_NONG',N'Cà phê',N'Phin Sữa Nóng',N'https://www.highlandscoffee.com.vn/vn/ca-phe-truyen-thong.html',29000,NULL,NULL,NULL);

BEGIN TRANSACTION;
-- Không gắn giá mới vào một món không thuộc bộ seed khi trùng Code hoặc Id.
IF EXISTS(SELECT 1 FROM dbo.MenuItems m JOIN @Items s ON (m.Code=s.Code AND m.Id<>s.Id) OR (m.Id=s.Id AND m.Code<>s.Code))
    THROW 51101, N'Id hoặc mã món seed đã được sử dụng; không thực hiện nạp dữ liệu.', 1;
IF EXISTS(SELECT 1 FROM dbo.MenuSizes WHERE Code='BASE' AND Name<>N'Giá niêm yết (chưa rõ size)')
    THROW 51102, N'Mã size BASE đang được dùng với ý nghĩa khác; không thực hiện nạp dữ liệu.', 1;

INSERT dbo.MenuCategories(Id,Name)
SELECT NEWID(),x.Name FROM (SELECT DISTINCT CategoryName AS Name FROM @Items) x
WHERE NOT EXISTS(SELECT 1 FROM dbo.MenuCategories c WHERE c.Name=x.Name);

DECLARE @Sizes TABLE (Code nvarchar(50) PRIMARY KEY, Name nvarchar(100), SortOrder int);
INSERT @Sizes VALUES ('BASE',N'Giá niêm yết (chưa rõ size)',0),('S',N'Nhỏ',1),('M',N'Vừa',2),('L',N'Lớn',3);
INSERT dbo.MenuSizes(Id,Code,Name,SortOrder)
SELECT NEWID(),s.Code,s.Name,s.SortOrder FROM @Sizes s WHERE NOT EXISTS(SELECT 1 FROM dbo.MenuSizes x WHERE x.Code=s.Code);

INSERT dbo.MenuItems(Id,MenuCategoryId,Code,Name)
SELECT s.Id,c.Id,s.Code,s.Name FROM @Items s JOIN dbo.MenuCategories c ON c.Name=s.CategoryName
WHERE NOT EXISTS(SELECT 1 FROM dbo.MenuItems m WHERE m.Id=s.Id);

INSERT dbo.MenuItemSizes(Id,MenuItemId,MenuSizeId,Price)
SELECT NEWID(),s.Id,z.Id,prices.Price
FROM @Items s
CROSS APPLY (VALUES ('BASE',s.PriceBase),('S',s.PriceS),('M',s.PriceM),('L',s.PriceL)) prices(SizeCode,Price)
JOIN dbo.MenuSizes z ON z.Code=prices.SizeCode
WHERE prices.Price IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.MenuItemSizes existing WHERE existing.MenuItemId=s.Id AND existing.MenuSizeId=z.Id);
COMMIT TRANSACTION;
