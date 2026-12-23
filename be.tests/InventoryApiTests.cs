using System.Net;
using System.Net.Http.Json;
using be.Features.Inventory;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using be.Infrastructure.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace be.tests;

public sealed class InventoryApiTests
{
    [Fact]
    public async Task Products_Returns_Values_From_Inventory_Reader()
    {
        await using var factory = CreateFactory(new FakeInventoryReader());
        using var client = factory.CreateClient();
        var products = await client.GetFromJsonAsync<List<ProductDto>>("/api/inventory/products");
        Assert.NotNull(products);
        var product = Assert.Single(products);
        Assert.Equal("SP001", product.Sku);
        Assert.Equal(5m, product.MinStock);
    }

    [Fact]
    public async Task Stock_Returns_Empty_Array_When_No_Inventory()
    {
        await using var factory = CreateFactory(new FakeInventoryReader());
        using var client = factory.CreateClient();
        var stock = await client.GetFromJsonAsync<List<StockDto>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Empty(stock);
    }

    [Fact]
    public async Task Receipts_Preserves_Batch_Lot_Product_Hierarchy()
    {
        await using var factory = CreateFactory(new FakeInventoryReader());
        using var client = factory.CreateClient();
        var receipts = await client.GetFromJsonAsync<List<ReceiptDto>>("/api/inventory/receipts");
        Assert.NotNull(receipts);
        var batch = Assert.Single(Assert.Single(receipts).Batches);
        var product = Assert.Single(Assert.Single(batch.Lots).Products);
        Assert.Equal("SP001", product.Sku);
        Assert.Equal(20m, product.ReceivedQuantity);
    }

    [Theory]
    [InlineData("/api/inventory/products")]
    [InlineData("/api/inventory/stock")]
    [InlineData("/api/inventory/receipts")]
    public async Task Missing_Configuration_Returns_503_Without_Details(string path)
    {
        await using var factory = CreateFactory(new UnavailableInventoryReader());
        using var client = factory.CreateClient();
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("ConnectionStrings", body);
    }

    [Fact]
    public async Task Chat_Rejects_Invalid_Role_Before_Calling_Model()
    {
        await using var factory = CreateFactory(new FakeInventoryReader());
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var response = await client.PostAsJsonAsync("/api/chat/messages", new { messages = new[] { new { role = "system", content = "test" } } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Chat_StockLookup_Uses_Inventory_And_Asks_When_Product_Is_Missing()
    {
        await using var factory = CreateFactory(new FakeInventoryReader());
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var found = await client.PostAsJsonAsync("/api/chat/messages", new { messages = new[] { new { role = "user", content = "Tồn kho SP001 còn bao nhiêu?" } } });
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Contains("0 Cái", (await found.Content.ReadFromJsonAsync<be.Features.AiChat.ChatResponse>())!.Content);
        var missing = await client.PostAsJsonAsync("/api/chat/messages", new { messages = new[] { new { role = "user", content = "Kiểm tra tồn kho" } } });
        var clarification = (await missing.Content.ReadFromJsonAsync<be.Features.AiChat.ChatResponse>())!.Content;
        Assert.Contains("mã SKU", clarification);
        var followUp = await client.PostAsJsonAsync("/api/chat/messages", new { messages = new[] { new { role = "user", content = "Kiểm tra tồn kho" }, new { role = "assistant", content = clarification }, new { role = "user", content = "SP001" } } });
        Assert.Contains("0 Cái", (await followUp.Content.ReadFromJsonAsync<be.Features.AiChat.ChatResponse>())!.Content);
    }

    [Fact]
    public async Task Product_Writes_Require_Authentication_In_Production()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/inventory/products", new { sku = "S", name = "N", unit = "Cái", minStock = 0m });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory(IInventoryReader reader) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        builder.UseEnvironment("Development").ConfigureTestServices(services =>
        {
            services.RemoveAll<IInventoryReader>();
            services.AddSingleton(reader);
            services.RemoveAll<IPermissionChecker>();
            services.AddSingleton<IPermissionChecker, AllowTestPermissions>();
            services.AddAuthentication(options => { options.DefaultAuthenticateScheme = "Test"; options.DefaultChallengeScheme = "Test"; }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        }));

    private sealed class AllowTestPermissions : IPermissionChecker { public Task<bool> HasPermission(HttpContext context, string permission, CancellationToken ct) => Task.FromResult(true); }
    private sealed class TestAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "11111111-1111-1111-1111-111111111111")], Scheme.Name)), Scheme.Name)));
    }

    private sealed class FakeInventoryReader : IInventoryReader
    {
        private static readonly Guid ProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ProductDto>>([new(ProductId, "SP001", "Bàn phím", "Cái", 5, true)]);
        public Task<IReadOnlyList<StockDto>> GetStockAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<StockDto>>([]);
        public Task<IReadOnlyList<ReceiptDto>> GetReceiptsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ReceiptDto>>([
            new(Guid.NewGuid(), "PN001", "Open", null, new DateOnly(2026, 1, 1), [
                new(Guid.NewGuid(), 1, new DateOnly(2026, 1, 2), "Confirmed", [
                    new(Guid.NewGuid(), "LO-A", [new(Guid.NewGuid(), ProductId, "SP001", "Bàn phím", 20, "Cái", null)])])])]);
    }
    private sealed class UnavailableInventoryReader : IInventoryReader
    {
        public Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken ct) => throw new InventoryConfigurationException();
        public Task<IReadOnlyList<StockDto>> GetStockAsync(CancellationToken ct) => throw new InventoryConfigurationException();
        public Task<IReadOnlyList<ReceiptDto>> GetReceiptsAsync(CancellationToken ct) => throw new InventoryConfigurationException();
    }
}
