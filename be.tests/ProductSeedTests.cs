using Microsoft.Data.SqlClient;

namespace be.tests;

public sealed class ProductSeedTests
{
    [LocalDbFact]
    public async Task ProductSeed_IsRepeatable_AndPreservesExistingPrices()
    {
        var database = "InventorySeedTest_" + Guid.NewGuid().ToString("N");
        var master = new SqlConnectionStringBuilder { DataSource = @"(localdb)\InventoryRegression_20261218", InitialCatalog = "master", IntegratedSecurity = true, TrustServerCertificate = true, Pooling = false }.ConnectionString;
        var target = new SqlConnectionStringBuilder(master) { InitialCatalog = database }.ConnectionString;
        await using var admin = new SqlConnection(master);
        await admin.OpenAsync();
        await using (var create = new SqlCommand($"CREATE DATABASE [{database}]", admin)) await create.ExecuteNonQueryAsync();
        try
        {
            await using var db = new SqlConnection(target);
            await db.OpenAsync();
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var schema = await File.ReadAllTextAsync(Path.Combine(root, "script", "schema", "InventorySchema.sql"));
            var seed = await File.ReadAllTextAsync(Path.Combine(root, "script", "seed", "product.sql"));
            await using (var cmd = new SqlCommand(schema, db)) await cmd.ExecuteNonQueryAsync();
            await using (var cmd = new SqlCommand(seed, db)) { await cmd.ExecuteNonQueryAsync(); await cmd.ExecuteNonQueryAsync(); }
            await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.MenuItems", db)) Assert.Equal(18, (int)(await cmd.ExecuteScalarAsync())!);
            await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.MenuItemSizes", db)) Assert.Equal(27, (int)(await cmd.ExecuteScalarAsync())!);
            await using (var cmd = new SqlCommand("SELECT s.Price FROM dbo.MenuItemSizes s JOIN dbo.MenuItems i ON i.Id=s.MenuItemId JOIN dbo.MenuSizes z ON z.Id=s.MenuSizeId WHERE i.Code='SRC_TCH_BAC_XIU' AND z.Code='L'", db)) Assert.Equal(45000m, (decimal)(await cmd.ExecuteScalarAsync())!);
            await using (var cmd = new SqlCommand("UPDATE s SET Price=12345 FROM dbo.MenuItemSizes s JOIN dbo.MenuItems i ON i.Id=s.MenuItemId JOIN dbo.MenuSizes z ON z.Id=s.MenuSizeId WHERE i.Code='SRC_TCH_BAC_XIU' AND z.Code='M'", db)) await cmd.ExecuteNonQueryAsync();
            await using (var cmd = new SqlCommand(seed, db)) await cmd.ExecuteNonQueryAsync();
            await using (var cmd = new SqlCommand("SELECT s.Price FROM dbo.MenuItemSizes s JOIN dbo.MenuItems i ON i.Id=s.MenuItemId JOIN dbo.MenuSizes z ON z.Id=s.MenuSizeId WHERE i.Code='SRC_TCH_BAC_XIU' AND z.Code='M'", db)) Assert.Equal(12345m, (decimal)(await cmd.ExecuteScalarAsync())!);
            await using (var cmd = new SqlCommand("UPDATE dbo.MenuItems SET Code='CUSTOM_CHANGED' WHERE Code='SRC_TCH_BAC_XIU'", db)) await cmd.ExecuteNonQueryAsync();
            await using (var cmd = new SqlCommand(seed, db)) Assert.Equal(51101, (await Assert.ThrowsAsync<SqlException>(() => cmd.ExecuteNonQueryAsync())).Number);
        }
        finally
        {
            await using var drop = new SqlCommand($"DROP DATABASE [{database}]", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
