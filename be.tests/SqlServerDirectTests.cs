using System.Net.Http.Json;
using be.Features.Inventory;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using be.Features.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using System.Net.WebSockets;
using System.Text;

namespace be.tests;

// Chỉ tạo/xóa database tạm trong instance test do người chạy chỉ định.
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("INVENTORY_TEST_LOCALDB") != "1")
            Skip = "Chỉ chạy khi bật INVENTORY_TEST_LOCALDB=1 và có instance LocalDB kiểm thử.";
    }
}

public sealed class SqlServerDirectTests
{
    [LocalDbFact]
    public async Task Schema_And_Inventory_Endpoints_Read_Real_Database()
    {
        const string server = @"(localdb)\InventoryRegression_20261218";
        var database = "InventorySeedTest_" + Guid.NewGuid().ToString("N");
        var master = new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = "master", IntegratedSecurity = true, TrustServerCertificate = true, Pooling = false }.ConnectionString;
        var target = new SqlConnectionStringBuilder(master) { InitialCatalog = database }.ConnectionString;
        await using var admin = new SqlConnection(master);
        await admin.OpenAsync();
        await using (var create = new SqlCommand($"CREATE DATABASE [{database}]", admin)) await create.ExecuteNonQueryAsync();
        try
        {
            await using (var connection = new SqlConnection(target))
            {
                await connection.OpenAsync();
                var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
                var sql = await File.ReadAllTextAsync(Path.Combine(root, "script", "schema", "InventorySchema.sql"));
                await using (var schema = new SqlCommand(sql, connection)) await schema.ExecuteNonQueryAsync();
                var developmentSeed = await File.ReadAllTextAsync(Path.Combine(root, "script", "seed", "DevelopmentUsers.sql"));
                await using (var seedUsers = new SqlCommand(developmentSeed, connection))
                {
                    await seedUsers.ExecuteNonQueryAsync();
                    await seedUsers.ExecuteNonQueryAsync(); // Chạy lại không tạo trùng hoặc đổi mật khẩu.
                }
                await using (var counts = new SqlCommand("SELECT COUNT(*) FROM dbo.UserRoles WHERE UserId IN (SELECT Id FROM dbo.Users WHERE UserName LIKE 'demo.%')", connection))
                    Assert.Equal(5, (int)(await counts.ExecuteScalarAsync())!);
                await using (var counts = new SqlCommand("SELECT COUNT(*) FROM dbo.RolePermissions rp JOIN dbo.Roles r ON r.Id=rp.RoleId WHERE r.Code='DEMO_CASHIER'", connection))
                    Assert.Equal(3, (int)(await counts.ExecuteScalarAsync())!);
                const string seed = """
                    DECLARE @user uniqueidentifier=NEWID(), @product uniqueidentifier=NEWID(), @receipt uniqueidentifier=NEWID(), @batch uniqueidentifier=NEWID(), @lot uniqueidentifier=NEWID(), @item uniqueidentifier=NEWID(), @draft uniqueidentifier=NEWID(), @draftLot uniqueidentifier=NEWID(), @draftItem uniqueidentifier=NEWID();
                    INSERT dbo.Users(Id,UserName,DisplayName) VALUES(@user,'test','Test');
                    INSERT dbo.Products(Id,Sku,Name,Unit,MinStock) VALUES(@product,'SP001',N'Bàn phím',N'Cái',5);
                    INSERT dbo.Receipts(Id,ReceiptNo,Status,ReceiptDate,CreatedByUserId) VALUES(@receipt,'PN001','Open','2026-01-01',@user);
                    INSERT dbo.ReceiptBatches(Id,ReceiptId,BatchNo,ReceivedDate,Status,ConfirmedAt,CreatedByUserId) VALUES(@batch,@receipt,1,'2026-01-02','Confirmed',SYSDATETIMEOFFSET(),@user);
                    INSERT dbo.ReceiptBatches(Id,ReceiptId,BatchNo,ReceivedDate,Status,CreatedByUserId) VALUES(@draft,@receipt,2,'2026-01-03','Draft',@user);
                    INSERT dbo.ReceiptLots(Id,ReceiptBatchId,LotCode) VALUES(@lot,@batch,'LO-A'),(@draftLot,@draft,'LO-B');
                    INSERT dbo.LotProducts(Id,ReceiptLotId,ProductId,ReceivedQuantity,Unit) VALUES(@item,@lot,@product,20,N'Cái'),(@draftItem,@draftLot,@product,10,N'Cái');
                    INSERT dbo.StockBalances(LotProductId,Quantity) VALUES(@item,20),(@draftItem,10);
                    DECLARE @issue uniqueidentifier=NEWID();
                    INSERT dbo.Issues(Id,IssueNo,Status,IssueDate,CreatedByUserId) VALUES(@issue,'PX001','Draft','2026-01-04',@user);
                    INSERT dbo.IssueLines(Id,IssueId,LotProductId,Quantity) VALUES(NEWID(),@issue,@item,4);
                    DECLARE @category uniqueidentifier=NEWID(), @drink uniqueidentifier=NEWID(), @sizeM uniqueidentifier=NEWID(), @sizeL uniqueidentifier=NEWID(), @group uniqueidentifier=NEWID();
                    INSERT dbo.MenuCategories(Id,Name) VALUES(@category,N'Trà sữa');
                    INSERT dbo.MenuItems(Id,MenuCategoryId,Code,Name) VALUES(@drink,@category,'TS001',N'Trà sữa truyền thống');
                    INSERT dbo.MenuSizes(Id,Code,Name) VALUES(@sizeM,'M','M'),(@sizeL,'L','L');
                    INSERT dbo.MenuItemSizes(MenuItemId,MenuSizeId,Price) VALUES(@drink,@sizeM,30000),(@drink,@sizeL,40000);
                    INSERT dbo.OptionGroups(Id,Name,MaxSelections) VALUES(@group,'Topping',3);
                    INSERT dbo.MenuOptions(OptionGroupId,Name,PriceAdjustment) VALUES(@group,N'Trân châu',5000),(@group,N'Thạch',3000);
                    INSERT dbo.MenuItemOptionGroups(MenuItemId,OptionGroupId) VALUES(@drink,@group);
                    """;
                await using var command = new SqlCommand(seed, connection);
                await command.ExecuteNonQueryAsync();
                var authUser = new AuthUser(Guid.Empty, "test", "Test", null, true);
                var hash = new PasswordHasher<AuthUser>().HashPassword(authUser, "test-password-123");
                await using var setHash = new SqlCommand("UPDATE dbo.Users SET PasswordHash=@hash WHERE UserName='test'", connection);
                setHash.Parameters.AddWithValue("@hash", hash);
                await setHash.ExecuteNonQueryAsync();
            }
            await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
                builder.UseEnvironment("Testing").ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Inventory"] = target })));
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/search?q=SP001")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/notifications")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/chat/sessions")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "test", password = "test-password-123" })).StatusCode);
            Assert.Equal("test", (await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me"))!.UserName);
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/search?q=SP001")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/notifications")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/staff")).StatusCode);
            string? warehouseCookie = null;
            foreach (var demoUser in new[] { "demo.admin", "demo.manager", "demo.cashier", "demo.barista", "demo.warehouse" })
            {
                var demoLogin = await client.PostAsJsonAsync("/api/auth/login", new { userName = demoUser, password = "123123" });
                Assert.Equal(System.Net.HttpStatusCode.OK, demoLogin.StatusCode);
                if (demoUser == "demo.warehouse") warehouseCookie = demoLogin.Headers.GetValues("Set-Cookie").First(value => value.StartsWith("stockwise.session=")).Split(';')[0];
                Assert.Equal(demoUser, (await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me"))!.UserName);
                var staffResponse = await client.GetAsync("/api/staff");
                if (demoUser == "demo.cashier") {
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/notifications")).StatusCode);
                    var limitedResults = (await client.GetFromJsonAsync<List<be.Features.Search.SearchResult>>("/api/search?q=SP001"))!;
                    Assert.DoesNotContain(limitedResults, result => result.Kind is "product" or "receipt" or "issue");
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/inventory/imports/template")).StatusCode);
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/inventory/stock")).StatusCode);
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/menu/categories", new { name = "Không có quyền" })).StatusCode);
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/menu/categories/{Guid.NewGuid()}", new { name = "Không có quyền" })).StatusCode);
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/inventory/products/{Guid.NewGuid()}/details", new { sku = "X", name = "X", unit = "Cái", isActive = true })).StatusCode);
                    Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/staff", new { userName = "khongduoc", displayName = "Không được", password = "password-123", roles = new[] { "DEMO_ADMIN" } })).StatusCode);
                }
                Assert.Equal(demoUser == "demo.admin" ? System.Net.HttpStatusCode.OK : System.Net.HttpStatusCode.Forbidden, staffResponse.StatusCode);
                if (demoUser == "demo.admin")
                {
                    var staff = (await staffResponse.Content.ReadFromJsonAsync<List<be.Features.Staff.StaffDto>>())!;
                    Assert.Contains(staff, member => member.UserName == "demo.cashier" && member.Roles.Any(role => role.Code == "DEMO_CASHIER"));
                    Assert.DoesNotContain("passwordHash", await staffResponse.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
                    Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/api/staff/roles")).StatusCode);
                    var roleCreate = await client.PostAsJsonAsync("/api/staff/roles", new { code = "TEST_CUSTOM", name = "Vai trò thử", permissions = new[] { "sales.read" } });
                    Assert.Equal(System.Net.HttpStatusCode.OK, roleCreate.StatusCode);
                    var customRole = (await roleCreate.Content.ReadFromJsonAsync<be.Features.Staff.StaffSaved>())!;
                    Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/staff/roles/{customRole.Id}", new { name = "Vai trò sửa", permissions = new[] { "inventory.read" } })).StatusCode);
                    var roleCatalog = (await client.GetFromJsonAsync<be.Features.Staff.RoleCatalog>("/api/staff/role-permissions"))!;
                    Assert.Contains(roleCatalog.Roles, r => r.Id == customRole.Id && r.Name == "Vai trò sửa" && r.Permissions.SequenceEqual(new[] { "inventory.read" }));
                    Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/staff/roles/a1000000-0000-0000-0000-000000000001", new { name = "Quản trị viên", permissions = Array.Empty<string>() })).StatusCode);
                    var newStaffResponse = await client.PostAsJsonAsync("/api/staff", new { userName = "test.employee", displayName = "Nhân viên thử", password = "long-password-123", roles = new[] { "DEMO_CASHIER" } });
                    Assert.Equal(System.Net.HttpStatusCode.OK, newStaffResponse.StatusCode);
                    var newStaff = await newStaffResponse.Content.ReadFromJsonAsync<be.Features.Sales.SalesOrderCreated>();
                    Assert.NotNull(newStaff);
                    Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/staff/{newStaff.Id}", new { displayName = "Đã khóa", isActive = false, roles = new[] { "DEMO_WAREHOUSE" } })).StatusCode);
                    var staffAfterUpdate = (await client.GetFromJsonAsync<List<be.Features.Staff.StaffDto>>("/api/staff"))!;
                    Assert.Contains(staffAfterUpdate, member => member.Id == newStaff.Id && !member.IsActive && member.Roles.Any(role => role.Code == "DEMO_WAREHOUSE"));
                    var adminId = (await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me"))!.Id;
                    Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/staff/{adminId}", new { displayName = "Admin", isActive = false, roles = new[] { "DEMO_CASHIER" } })).StatusCode);
                }
                Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
            }
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "demo.admin", password = "123123" })).StatusCode);
            var products = await client.GetFromJsonAsync<List<ProductDto>>("/api/inventory/products");
            var menu = await client.GetFromJsonAsync<List<be.Features.Menu.MenuItemDto>>("/api/menu/items");
            var drink = Assert.Single(menu!);
            Assert.Equal("Trà sữa", drink.CategoryName);
            Assert.Equal(2, drink.Sizes.Count);
            Assert.Equal(40000m, Assert.Single(drink.Sizes, s => s.Code == "L").Price);
            Assert.Equal(2, Assert.Single(drink.OptionGroups).Options.Count);
            Assert.Equal(5000m, Assert.Single(drink.OptionGroups[0].Options, o => o.Name == "Trân châu").PriceAdjustment);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await client.GetAsync("/api/sales/orders")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "demo.warehouse", password = "123123" })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/api/sales/orders")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { userName = "demo.cashier", password = "123123" })).StatusCode);
            var choice = drink.OptionGroups[0].Options[0];
            var orderResult = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-ORDER-001", lines = new[] { new { menuItemSizeId = drink.Sizes[0].Id, quantity = 2, optionIds = new[] { choice.Id } } } });
            Assert.Equal(System.Net.HttpStatusCode.Created, orderResult.StatusCode);
            var savedOrder = Assert.Single((await client.GetFromJsonAsync<List<be.Features.Sales.SalesOrderDto>>("/api/sales/orders"))!);
            Assert.Equal(2, Assert.Single(savedOrder.Lines).Quantity);
            Assert.Equal(choice.PriceAdjustment, savedOrder.Lines[0].OptionTotal);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/sales/orders/{savedOrder.Id}/status", new { status = "Cancelled" })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/sales/orders/{savedOrder.Id}/status", new { status = "Completed" })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
            var adminLogin = await client.PostAsJsonAsync("/api/auth/login", new { userName = "demo.admin", password = "123123" });
            Assert.Equal(System.Net.HttpStatusCode.OK, adminLogin.StatusCode);
            var sessionCookie = adminLogin.Headers.GetValues("Set-Cookie").First(value => value.StartsWith("stockwise.session=")).Split(';')[0];
            var newConversation = await client.PostAsync("/api/chat/sessions", null);
            Assert.Equal(System.Net.HttpStatusCode.OK, newConversation.StatusCode);
            var conversationId = (await newConversation.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            Assert.Contains((await client.GetFromJsonAsync<List<be.Features.AiChat.ConversationDto>>("/api/chat/sessions"))!, item => item.Id == conversationId);
            Assert.Empty((await client.GetFromJsonAsync<List<be.Features.AiChat.ConversationMessageDto>>($"/api/chat/sessions/{conversationId}/messages"))!);
            var oldPrice = drink.Sizes[0].Price;
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{drink.Id}/sizes/{drink.Sizes[0].Id}/price", new { price = oldPrice + 1000m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{choice.Id}", new { name = choice.Name, priceAdjustment = choice.PriceAdjustment + 1000m })).StatusCode);
            var unchangedOrder = Assert.Single((await client.GetFromJsonAsync<List<be.Features.Sales.SalesOrderDto>>("/api/sales/orders"))!);
            Assert.Equal(oldPrice, Assert.Single(unchangedOrder.Lines).UnitPrice);
            Assert.Equal(choice.PriceAdjustment, unchangedOrder.Lines[0].OptionTotal);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{drink.Id}/sizes/{drink.Sizes[0].Id}/price", new { price = oldPrice })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{choice.Id}", new { name = choice.Name, priceAdjustment = choice.PriceAdjustment })).StatusCode);
            var categoryResponse = await client.PostAsJsonAsync("/api/menu/categories", new { name = "Cà phê" });
            Assert.Equal(System.Net.HttpStatusCode.OK, categoryResponse.StatusCode);
            var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            var sizeResponse = await client.PostAsJsonAsync("/api/menu/sizes", new { code = "XL", name = "XL", sortOrder = 3 });
            var sizeId = (await sizeResponse.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            var groupResponse = await client.PostAsJsonAsync("/api/menu/option-groups", new { name = "Độ ngọt", minSelections = 1, maxSelections = 1 });
            var groupId = (await groupResponse.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/menu/options", new { groupId, name = "Ít đường", priceAdjustment = 0 })).StatusCode);
            var metadata = await client.GetFromJsonAsync<be.Features.Menu.MenuMetadata>("/api/menu/metadata");
            Assert.Contains(metadata!.Categories, value => value.Id == categoryId);
            Assert.Contains(metadata.Sizes, value => value.Id == sizeId);
            Assert.Contains(metadata.OptionGroups, value => value.Id == groupId && value.Options.Any(option => option.Name == "Ít đường"));
            var menuResponse = await client.PostAsJsonAsync("/api/menu/items", new { categoryId, code = "CF001", name = "Cà phê sữa" });
            var menuId = (await menuResponse.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/menu/items/{menuId}/sizes", new { sizeId, price = 35000 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/menu/items/{menuId}/option-groups", new { groupId })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/menu/sizes", new { code = "XL", name = "XL", sortOrder = 3 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/menu/option-groups", new { name = "Sai", minSelections = 2, maxSelections = 1 })).StatusCode);
            var coffee = Assert.Single((await client.GetFromJsonAsync<List<be.Features.Menu.MenuItemDto>>("/api/menu/items"))!, m => m.Id == menuId);
            Assert.Equal(35000m, Assert.Single(coffee.Sizes).Price);
            Assert.Equal("Ít đường", Assert.Single(Assert.Single(coffee.OptionGroups).Options).Name);
            var editedOption = Assert.Single(Assert.Single(coffee.OptionGroups).Options);
            var itemSizeId = Assert.Single(coffee.Sizes).Id;
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/categories/{categoryId}", new { name = "Cà phê thử" })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/sizes/{sizeId}", new { code = "XXL", name = "Rất lớn", sortOrder = 4 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/menu/sizes/{sizeId}", new { code = "M", name = "Trùng", sortOrder = 4 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/menu/option-groups/{groupId}", new { name = "Sai", minSelections = 2, maxSelections = 1 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/option-groups/{groupId}", new { name = "Độ ngọt thử", minSelections = 1, maxSelections = 2 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{editedOption.Id}", new { name = "Ít đường thử", priceAdjustment = 1000m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/menu/items/{menuId}/sizes/{itemSizeId}/price", new { price = -1m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"/api/menu/items/{Guid.NewGuid()}/sizes/{itemSizeId}/price", new { price = 39000m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{menuId}/sizes/{itemSizeId}/price", new { price = 39000m })).StatusCode);
            var editedCoffee = Assert.Single((await client.GetFromJsonAsync<List<be.Features.Menu.MenuItemDto>>("/api/menu/items"))!, m => m.Id == menuId);
            Assert.Equal("Cà phê thử", editedCoffee.CategoryName);
            Assert.Equal(39000m, Assert.Single(editedCoffee.Sizes).Price);
            Assert.Equal("XXL", Assert.Single(editedCoffee.Sizes).Code);
            Assert.Equal(1000m, Assert.Single(Assert.Single(editedCoffee.OptionGroups).Options).PriceAdjustment);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/option-groups/{groupId}", new { name = "Độ ngọt", minSelections = 1, maxSelections = 1 })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{editedOption.Id}", new { name = "Ít đường", priceAdjustment = 0m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{menuId}/sizes/{itemSizeId}/price", new { price = 35000m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{menuId}", new { categoryId, code = "CF001", name = "Cà phê đổi tên", description = "Món nóng", isActive = false })).StatusCode);
            Assert.False(Assert.Single((await client.GetFromJsonAsync<List<be.Features.Menu.MenuItemDto>>("/api/menu/items"))!, m => m.Id == menuId).IsActive);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/items/{menuId}", new { categoryId, code = "CF001", name = "Cà phê sữa", description = (string?)null, isActive = true })).StatusCode);
            byte[] imageBytes = [137,80,78,71,13,10,26,10,0,0,0,0];
            using var imagePayload = new ByteArrayContent(imageBytes); imagePayload.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsync($"/api/menu/items/{menuId}/image", imagePayload)).StatusCode);
            Assert.Equal(imageBytes, await client.GetByteArrayAsync($"/api/menu/items/{menuId}/image"));
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/menu/items/{menuId}/image")).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await client.GetAsync($"/api/menu/items/{menuId}/image")).StatusCode);
            using var invalidImage = new ByteArrayContent(new byte[20]); invalidImage.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PutAsync($"/api/menu/items/{menuId}/image", invalidImage)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/settings/shop", new { shopName = "Quán thử", phone = "012345", address = "Địa chỉ" })).StatusCode);
            Assert.Equal("Quán thử", (await client.GetFromJsonAsync<be.Features.Settings.ShopSettingsDto>("/api/settings/shop"))!.ShopName);
            var thresholdProduct = Assert.Single(products!);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/inventory/products/{thresholdProduct.Id}/min-stock", new { expected = 5m, value = 6m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/inventory/products/{thresholdProduct.Id}/min-stock", new { expected = 5m, value = 7m })).StatusCode);
            Assert.Equal(6m, (await client.GetFromJsonAsync<ProductDto>($"/api/inventory/products/{thresholdProduct.Id}"))!.MinStock);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/inventory/products/{thresholdProduct.Id}/details", new { sku = thresholdProduct.Sku, name = "Nguyên liệu đã sửa", unit = thresholdProduct.Unit, isActive = true })).StatusCode);
            var updatedProduct = (await client.GetFromJsonAsync<ProductDto>($"/api/inventory/products/{thresholdProduct.Id}"))!;
            Assert.Equal("Nguyên liệu đã sửa", updatedProduct.Name);
            Assert.Equal(6m, updatedProduct.MinStock);
            var extraProductResponse = await client.PostAsJsonAsync("/api/inventory/products", new { sku = "SP-EDIT", name = "Kiểm thử sửa", unit = "Cái", minStock = 2m, isActive = true });
            Assert.Equal(System.Net.HttpStatusCode.Created, extraProductResponse.StatusCode);
            var extraProduct = (await extraProductResponse.Content.ReadFromJsonAsync<ProductDto>())!;
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/inventory/products/{extraProduct.Id}/details", new { sku = thresholdProduct.Sku, name = extraProduct.Name, unit = extraProduct.Unit, isActive = true })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/inventory/products/{extraProduct.Id}/details", new { sku = "SP-EDIT-2", name = "Đã sửa", unit = "Hộp", isActive = false })).StatusCode);
            var changedProduct = (await client.GetFromJsonAsync<ProductDto>($"/api/inventory/products/{extraProduct.Id}"))!;
            Assert.False(changedProduct.IsActive);
            Assert.Equal("Hộp", changedProduct.Unit);
            var stock = await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock");
            var secondOptionResponse = await client.PostAsJsonAsync("/api/menu/options", new { groupId, name = "Nhiều đường", priceAdjustment = 0 });
            Assert.Equal(System.Net.HttpStatusCode.OK, secondOptionResponse.StatusCode);
            var secondOptionId = (await secondOptionResponse.Content.ReadFromJsonAsync<be.Features.Menu.MenuCreated>())!.Id;
            var optionId = Assert.Single(Assert.Single(coffee.OptionGroups).Options).Id;
            var coffeeSize = Assert.Single(coffee.Sizes).Id;
            var missingChoice = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-CHOICE-MISSING", lines = new[] { new { menuItemSizeId = coffeeSize, quantity = 1, optionIds = Array.Empty<Guid>() } } });
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, missingChoice.StatusCode);
            var tooManyChoices = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-CHOICE-EXCESS", lines = new[] { new { menuItemSizeId = coffeeSize, quantity = 1, optionIds = new[] { optionId, secondOptionId } } } });
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, tooManyChoices.StatusCode);
            var validChoice = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-CHOICE-VALID", lines = new[] { new { menuItemSizeId = coffeeSize, quantity = 1, optionIds = new[] { optionId } } } });
            Assert.Equal(System.Net.HttpStatusCode.Created, validChoice.StatusCode);
            var ordersAfterValidation = (await client.GetFromJsonAsync<List<be.Features.Sales.SalesOrderDto>>("/api/sales/orders"))!;
            Assert.DoesNotContain(ordersAfterValidation, order => order.OrderNo is "TEST-CHOICE-MISSING" or "TEST-CHOICE-EXCESS");
            var recipeSize = drink.Sizes[0].Id;
            var recipeProduct = Assert.Single(products!).Id;
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/sizes/{recipeSize}/recipe", new { productId = recipeProduct, quantity = 1.25m })).StatusCode);
            var recipe = (await client.GetFromJsonAsync<List<be.Features.Menu.RecipeIngredient>>($"/api/menu/sizes/{recipeSize}/recipe"))!;
            Assert.Equal(1.25m, Assert.Single(recipe).Quantity);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{choice.Id}/recipe", new { productId = recipeProduct, quantity = 0.5m })).StatusCode);
            var optionRecipe = (await client.GetFromJsonAsync<List<be.Features.Menu.RecipeIngredient>>($"/api/menu/options/{choice.Id}/recipe"))!;
            Assert.Equal(0.5m, Assert.Single(optionRecipe).Quantity);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/menu/options/{choice.Id}/recipe/{recipeProduct}")).StatusCode);
            Assert.Empty((await client.GetFromJsonAsync<List<be.Features.Menu.RecipeIngredient>>($"/api/menu/options/{choice.Id}/recipe"))!);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/menu/sizes/{recipeSize}/recipe/{recipeProduct}")).StatusCode);
            Assert.Empty((await client.GetFromJsonAsync<List<be.Features.Menu.RecipeIngredient>>($"/api/menu/sizes/{recipeSize}/recipe"))!);
            var receipts = await client.GetFromJsonAsync<List<ReceiptDto>>("/api/inventory/receipts");
            Assert.Equal("SP001", Assert.Single(products!).Sku);
            Assert.Equal(20m, Assert.Single(stock!).Quantity); // Số dư nháp không hiển thị.
            var receipt = Assert.Single(receipts!);
            Assert.Equal(2, receipt.Batches.Count);
            Assert.Equal("LO-A", Assert.Single(receipt.Batches[0].Lots).LotCode);
            Assert.Equal(20m, Assert.Single(receipt.Batches[0].Lots[0].Products).ReceivedQuantity);
            var issues = await client.GetFromJsonAsync<List<be.Features.Issues.IssueDto>>("/api/inventory/issues");
            var issue = Assert.Single(issues!);
            Assert.Equal("PX001", issue.IssueNo);
            Assert.Equal(4m, Assert.Single(issue.Lines).Quantity);

            var create = await client.PostAsJsonAsync("/api/inventory/products", new { sku = " SP002 ", name = "Chuột", unit = "Cái", minStock = 2m, isActive = true });
            Assert.Equal(System.Net.HttpStatusCode.Created, create.StatusCode);
            var created = (await create.Content.ReadFromJsonAsync<ProductDto>())!;
            Assert.Equal("SP002", created.Sku);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync(create.Headers.Location)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/inventory/products", new { sku = "SP002", name = "Trùng", unit = "Cái", minStock = 0m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/inventory/products", new { sku = "", name = "", unit = "", minStock = -1m })).StatusCode);
            var update = await client.PutAsJsonAsync($"/api/inventory/products/{created.Id}", new { sku = "SP002", name = "Chuột mới", unit = "Cái", minStock = 3m, isActive = false });
            Assert.Equal(System.Net.HttpStatusCode.OK, update.StatusCode);
            var updated = (await update.Content.ReadFromJsonAsync<ProductDto>())!;
            Assert.Equal("Chuột mới", updated.Name);
            Assert.False(updated.IsActive);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"/api/inventory/products/{Guid.NewGuid()}", new { sku = "SP003", name = "Không có", unit = "Cái", minStock = 0m })).StatusCode);

            Guid userId;
            await using (var connection = new SqlConnection(target))
            {
                await connection.OpenAsync();
                await using var findUser = new SqlCommand("SELECT Id FROM dbo.Users WHERE UserName='test'", connection);
                userId = (Guid)(await findUser.ExecuteScalarAsync())!;
            }
            var newReceipt = await client.PostAsJsonAsync("/api/inventory/receipts", new { receiptNo = "PN002", supplierName = "Test", receiptDate = "2026-01-04", createdByUserId = userId });
            Assert.Equal(System.Net.HttpStatusCode.Created, newReceipt.StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync(newReceipt.Headers.Location)).StatusCode);
            var newReceiptId = (await newReceipt.Content.ReadFromJsonAsync<be.Features.Receipts.CreatedInventoryRecord>())!.Id;
            await using (var connection = new SqlConnection(target))
            {
                await connection.OpenAsync();
                await using var creator = new SqlCommand("SELECT u.UserName FROM dbo.Receipts r JOIN dbo.Users u ON u.Id=r.CreatedByUserId WHERE r.Id=@id", connection);
                creator.Parameters.AddWithValue("@id", newReceiptId);
                Assert.Equal("demo.admin", (string)(await creator.ExecuteScalarAsync())!);
            }
            var invalidBatch = await client.PostAsJsonAsync($"/api/inventory/receipts/{newReceiptId}/batches", new { batchNo = 1, receivedDate = "2026-01-04", createdByUserId = userId, lots = new[] { new { lotCode = "LO-X", products = new[] { new { productId = Guid.NewGuid(), quantity = 7, unit = "Cái" } } } } });
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, invalidBatch.StatusCode);
            var batch = await client.PostAsJsonAsync($"/api/inventory/receipts/{newReceiptId}/batches", new { batchNo = 1, receivedDate = "2026-01-04", createdByUserId = userId, lots = new[] { new { lotCode = "LO-X", products = new[] { new { productId = created.Id, quantity = 7, unit = "Cái" } } } } });
            // Sản phẩm đã ngừng kinh doanh, không thể thêm vào đợt.
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, batch.StatusCode);
            batch = await client.PostAsJsonAsync($"/api/inventory/receipts/{newReceiptId}/batches", new { batchNo = 1, receivedDate = "2026-01-04", createdByUserId = userId, lots = new[] { new { lotCode = "LO-X", products = new[] { new { productId = Assert.Single(products!).Id, quantity = 7, unit = "Cái" } } } } });
            Assert.Equal(System.Net.HttpStatusCode.Created, batch.StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync(batch.Headers.Location)).StatusCode);
            var batchId = (await batch.Content.ReadFromJsonAsync<be.Features.Receipts.CreatedInventoryRecord>())!.Id;
            Assert.DoesNotContain((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotCode == "LO-X");
            var searchReceipt = (await client.GetFromJsonAsync<List<be.Features.Search.SearchResult>>("/api/search?q=PN002"))!;
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.GetAsync("/api/search?q=%20")).StatusCode);
            Assert.Contains(searchReceipt, item => item.Kind == "receipt" && item.Id == newReceiptId);
            Assert.Empty((await client.GetFromJsonAsync<List<be.Features.Search.SearchResult>>("/api/search?q=ZZZ-khong-ton-tai"))!);
            var socketClient = factory.Server.CreateWebSocketClient();
            socketClient.ConfigureRequest = request => { request.Headers.Cookie = sessionCookie; request.Headers.Origin = "http://localhost"; };
            using var socketTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var socket = await socketClient.ConnectAsync(new Uri("ws://localhost/api/notifications/socket"), socketTimeout.Token);
            var messageBuffer = new byte[128];
            var changedMessage = socket.ReceiveAsync(messageBuffer, socketTimeout.Token);
            var confirms = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsync($"/api/inventory/receipts/{newReceiptId}/batches/{batchId}/confirm", null)));
            Assert.Equal(1, confirms.Count(r => r.StatusCode == System.Net.HttpStatusCode.OK));
            Assert.Equal(1, confirms.Count(r => r.StatusCode == System.Net.HttpStatusCode.Conflict));
            var socketResult = await changedMessage;
            Assert.Equal("changed", Encoding.UTF8.GetString(messageBuffer, 0, socketResult.Count));
            var notifications = (await client.GetFromJsonAsync<List<be.Features.Notifications.NotificationDto>>("/api/notifications"))!;
            var receiptNotification = Assert.Single(notifications, item => item.Kind == "receipt" && item.EntityId == newReceiptId);
            Assert.Equal(batchId, receiptNotification.DetailId);
            Assert.Null(receiptNotification.ReadAt);
            using var otherClient = factory.CreateClient();
            otherClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            otherClient.DefaultRequestHeaders.Add("Cookie", warehouseCookie!);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/chat/sessions/{conversationId}/messages")).StatusCode);
            Assert.DoesNotContain((await otherClient.GetFromJsonAsync<List<be.Features.AiChat.ConversationDto>>("/api/chat/sessions"))!, item => item.Id == conversationId);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await otherClient.PutAsync($"/api/notifications/{receiptNotification.Id}/read", null)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsync($"/api/notifications/{receiptNotification.Id}/read", null)).StatusCode);
            Assert.NotNull(Assert.Single((await client.GetFromJsonAsync<List<be.Features.Notifications.NotificationDto>>("/api/notifications"))!, item => item.Id == receiptNotification.Id).ReadAt);
            Assert.Null(Assert.Single((await otherClient.GetFromJsonAsync<List<be.Features.Notifications.NotificationDto>>("/api/notifications"))!, item => item.EntityId == newReceiptId).ReadAt);
            Assert.Equal(7m, Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotCode == "LO-X").Quantity);
            var lotProductId = Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotCode == "LO-X").LotProductId;
            var draftIssue = await client.PostAsJsonAsync("/api/inventory/issues", new { issueNo = "PX002", issueDate = "2026-01-05", createdByUserId = userId, lines = new[] { new { lotProductId, quantity = 3m } } });
            Assert.Equal(System.Net.HttpStatusCode.Created, draftIssue.StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync(draftIssue.Headers.Location)).StatusCode);
            var issueId = (await draftIssue.Content.ReadFromJsonAsync<be.Features.Issues.CreatedIssue>())!.Id;
            var issueConfirms = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsync($"/api/inventory/issues/{issueId}/confirm", null)));
            Assert.Equal(1, issueConfirms.Count(r => r.StatusCode == System.Net.HttpStatusCode.OK));
            Assert.Equal(1, issueConfirms.Count(r => r.StatusCode == System.Net.HttpStatusCode.Conflict));
            Assert.Single((await client.GetFromJsonAsync<List<be.Features.Notifications.NotificationDto>>("/api/notifications"))!, item => item.Kind == "issue" && item.EntityId == issueId);
            Assert.Equal(4m, Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotProductId == lotProductId).Quantity);
            var competing1 = await client.PostAsJsonAsync("/api/inventory/issues", new { issueNo = "PX004", issueDate = "2026-01-05", createdByUserId = userId, lines = new[] { new { lotProductId, quantity = 3m } } });
            var competing2 = await client.PostAsJsonAsync("/api/inventory/issues", new { issueNo = "PX005", issueDate = "2026-01-05", createdByUserId = userId, lines = new[] { new { lotProductId, quantity = 3m } } });
            var competingId1 = (await competing1.Content.ReadFromJsonAsync<be.Features.Issues.CreatedIssue>())!.Id;
            var competingId2 = (await competing2.Content.ReadFromJsonAsync<be.Features.Issues.CreatedIssue>())!.Id;
            var competingResults = await Task.WhenAll(client.PostAsync($"/api/inventory/issues/{competingId1}/confirm", null), client.PostAsync($"/api/inventory/issues/{competingId2}/confirm", null));
            Assert.Equal(1, competingResults.Count(r => r.StatusCode == System.Net.HttpStatusCode.OK));
            Assert.Equal(1, competingResults.Count(r => r.StatusCode == System.Net.HttpStatusCode.Conflict));
            var balances = (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!;
            Assert.Equal(1m, Assert.Single(balances, s => s.LotProductId == lotProductId).Quantity);
            var otherLot = Assert.Single(balances, s => s.LotCode == "LO-A");
            var multi = await client.PostAsJsonAsync("/api/inventory/issues", new { issueNo = "PX006", issueDate = "2026-01-05", createdByUserId = userId, lines = new[] { new { lotProductId, quantity = 1m }, new { lotProductId = otherLot.LotProductId, quantity = 30m } } });
            var multiId = (await multi.Content.ReadFromJsonAsync<be.Features.Issues.CreatedIssue>())!.Id;
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsync($"/api/inventory/issues/{multiId}/confirm", null)).StatusCode);
            balances = (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!;
            Assert.Equal(1m, Assert.Single(balances, s => s.LotProductId == lotProductId).Quantity);
            Assert.Equal(20m, Assert.Single(balances, s => s.LotProductId == otherLot.LotProductId).Quantity);
            var excessive = await client.PostAsJsonAsync("/api/inventory/issues", new { issueNo = "PX003", issueDate = "2026-01-05", createdByUserId = userId, lines = new[] { new { lotProductId, quantity = 5m } } });
            var excessiveId = (await excessive.Content.ReadFromJsonAsync<be.Features.Issues.CreatedIssue>())!.Id;
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsync($"/api/inventory/issues/{excessiveId}/confirm", null)).StatusCode);
            Assert.Equal(1m, Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotProductId == lotProductId).Quantity);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/sizes/{recipeSize}/recipe", new { productId = recipeProduct, quantity = 1.25m })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/menu/options/{choice.Id}/recipe", new { productId = recipeProduct, quantity = 0.5m })).StatusCode);
            var completeOrder = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-COMPLETE", lines = new[] { new { menuItemSizeId = recipeSize, quantity = 2, optionIds = new[] { choice.Id } } } });
            Assert.Equal(System.Net.HttpStatusCode.Created, completeOrder.StatusCode);
            var completedId = (await completeOrder.Content.ReadFromJsonAsync<be.Features.Sales.SalesOrderCreated>())!.Id;
            var beforeCompletion = (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!.Sum(s => s.Quantity);
            var completionResults = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostAsJsonAsync($"/api/sales/orders/{completedId}/status", new { status = "Completed" })));
            Assert.Equal(1, completionResults.Count(r => r.StatusCode == System.Net.HttpStatusCode.NoContent));
            Assert.Equal(1, completionResults.Count(r => r.StatusCode == System.Net.HttpStatusCode.Conflict));
            Assert.Equal(beforeCompletion - 3.5m, (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!.Sum(s => s.Quantity));
            var movements = (await client.GetFromJsonAsync<List<StockMovementDto>>("/api/inventory/movements"))!;
            Assert.Equal(-3.5m, movements.Where(m => string.Equals(m.IssueNo, $"ORDER-{completedId}", StringComparison.OrdinalIgnoreCase)).Sum(m => m.QuantityDelta));
            var excessiveOrder = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-INSUFFICIENT", lines = new[] { new { menuItemSizeId = recipeSize, quantity = 1000, optionIds = new[] { choice.Id } } } });
            var excessiveOrderId = (await excessiveOrder.Content.ReadFromJsonAsync<be.Features.Sales.SalesOrderCreated>())!.Id;
            var beforeFailure = (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!.Sum(s => s.Quantity);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/sales/orders/{excessiveOrderId}/status", new { status = "Completed" })).StatusCode);
            Assert.Equal(beforeFailure, (await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!.Sum(s => s.Quantity));
            var missingRecipeOrder = await client.PostAsJsonAsync("/api/sales/orders", new { orderNo = "TEST-NO-RECIPE", lines = new[] { new { menuItemSizeId = drink.Sizes[1].Id, quantity = 1, optionIds = Array.Empty<Guid>() } } });
            var missingRecipeOrderId = (await missingRecipeOrder.Content.ReadFromJsonAsync<be.Features.Sales.SalesOrderCreated>())!.Id;
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/sales/orders/{missingRecipeOrderId}/status", new { status = "Completed" })).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/api/inventory/imports/template")).StatusCode);
            using var workbook = new ClosedXML.Excel.XLWorkbook();
            var sheet = workbook.AddWorksheet("NhapKho");
            var headers = new[] { "Mã lô", "SKU", "Số lượng", "Đơn vị", "Hạn sử dụng (yyyy-MM-dd)" };
            for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            sheet.Cell(2, 1).Value = "LO-EXCEL"; sheet.Cell(2, 2).Value = "SP001"; sheet.Cell(2, 3).Value = 2m; sheet.Cell(2, 4).Value = "Cái";
            using var fileBytes = new MemoryStream(); workbook.SaveAs(fileBytes);
            using var form = new MultipartFormDataContent(); form.Add(new ByteArrayContent(fileBytes.ToArray()), "file", "nhap.xlsx");
            var previewResponse = await client.PostAsync("/api/inventory/imports/preview", form);
            Assert.Equal(System.Net.HttpStatusCode.OK, previewResponse.StatusCode);
            var preview = (await previewResponse.Content.ReadFromJsonAsync<be.Features.Imports.ImportPreview>())!;
            Assert.Empty(preview.Errors); Assert.Single(preview.Rows);
            var imported = await client.PostAsJsonAsync("/api/inventory/imports/confirm", new { receiptId = newReceiptId, batchNo = 77, receivedDate = "2026-01-04", rows = preview.Rows });
            Assert.Equal(System.Net.HttpStatusCode.OK, imported.StatusCode);
            Assert.DoesNotContain((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotCode == "LO-EXCEL");
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/inventory/imports/confirm", new { receiptId = newReceiptId, batchNo = 77, receivedDate = "2026-01-04", rows = preview.Rows })).StatusCode);
            var invalidRows = new[] { new { row = 2, lotCode = "LO-INVALID", sku = "UNKNOWN", quantity = 2, unit = "Cái", expiryDate = (string?)null } };
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/inventory/imports/confirm", new { receiptId = newReceiptId, batchNo = 78, receivedDate = "2026-01-04", rows = invalidRows })).StatusCode);
            var afterInvalidImport = (await client.GetFromJsonAsync<ReceiptDto>($"/api/inventory/receipts/{newReceiptId}"))!;
            Assert.DoesNotContain(afterInvalidImport.Batches, b => b.BatchNo == 78);
            var observedLot = Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotCode == "LO-A");
            var adjustment = new { lotProductId = observedLot.LotProductId, expectedQuantity = observedLot.Quantity, countedQuantity = observedLot.Quantity + 2m, reason = "Kiểm kê" };
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/inventory/adjustments", adjustment)).StatusCode);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/inventory/adjustments", adjustment)).StatusCode);
            Assert.Equal(observedLot.Quantity + 2m, Assert.Single((await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock"))!, s => s.LotProductId == observedLot.LotProductId).Quantity);
            Assert.Contains((await client.GetFromJsonAsync<List<StockMovementDto>>("/api/inventory/movements"))!, m => m.AdjustmentReason == "Kiểm kê" && m.QuantityDelta == 2m);
            Assert.Equal(System.Net.HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/inventory/adjustments", new { lotProductId = observedLot.LotProductId, expectedQuantity = observedLot.Quantity + 2m, countedQuantity = observedLot.Quantity + 1m, reason = "Hao hụt" })).StatusCode);
            Assert.Contains((await client.GetFromJsonAsync<List<StockMovementDto>>("/api/inventory/movements"))!, m => m.AdjustmentReason == "Hao hụt" && m.QuantityDelta == -1m);
        }
        finally
        {
            // Tên database tạo bằng GUID ở trên, chỉ xóa database do chính test tạo.
            await using var drop = new SqlCommand($"DROP DATABASE [{database}]", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
