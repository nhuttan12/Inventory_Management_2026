using be.Infrastructure.Ai;
using Microsoft.AspNetCore.Http.HttpResults;
using be.Features.Inventory;

namespace be.Features.AiChat;

public static class AiChatEndpoints
{
    public static IEndpointRouteBuilder MapAiChat(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/chat/messages", async Task<Results<Ok<ChatResponse>, BadRequest<ChatError>, ProblemHttpResult>> (ChatRequest request, GeminiClient client, IInventoryReader inventory, CancellationToken cancellationToken) =>
        {
            if (request.Messages is null || request.Messages.Count is < 1 or > 20 ||
                request.Messages.Any(m => m is null || m.Role is not ("user" or "assistant") ||
                    string.IsNullOrWhiteSpace(m.Content) || m.Content.Length > 4000) ||
                request.Messages[^1].Role != "user")
                return TypedResults.BadRequest(new ChatError("Tin nhắn không hợp lệ."));
            try
            {
                var question = request.Messages[^1].Content;
                var awaitingProduct = request.Messages.Count >= 2 && request.Messages[^2].Role == "assistant" &&
                    (request.Messages[^2].Content.StartsWith("Bạn muốn tra cứu tồn kho nguyên liệu nào?", StringComparison.Ordinal) || request.Messages[^2].Content.StartsWith("Có nhiều nguyên liệu phù hợp:", StringComparison.Ordinal));
                if (question.Contains("tồn", StringComparison.OrdinalIgnoreCase) || awaitingProduct)
                {
                    var products = await inventory.GetProductsAsync(cancellationToken);
                    var matches = products.Where(p => p.IsActive && (question.Contains(p.Sku, StringComparison.OrdinalIgnoreCase) || question.Contains(p.Name, StringComparison.OrdinalIgnoreCase))).ToList();
                    if (matches.Count == 0) return TypedResults.Ok(new ChatResponse("Bạn muốn tra cứu tồn kho nguyên liệu nào? Vui lòng cung cấp mã SKU hoặc tên đầy đủ."));
                    if (matches.Count > 1) return TypedResults.Ok(new ChatResponse("Có nhiều nguyên liệu phù hợp: " + string.Join(", ", matches.Select(p => $"{p.Name} ({p.Sku})")) + ". Vui lòng chọn mã SKU cụ thể."));
                    var product = matches[0];
                    var stock = await inventory.GetStockAsync(cancellationToken);
                    var total = stock.Where(item => item.ProductId == product.Id).Sum(item => item.Quantity);
                    return TypedResults.Ok(new ChatResponse($"Tồn kho hiện tại của {product.Name} ({product.Sku}): {total:0.###} {product.Unit}."));
                }
                var reply = await client.ReplyAsync(request.Messages, cancellationToken);
                return TypedResults.Ok(new ChatResponse(reply));
            }
            catch (InventoryConfigurationException) { return TypedResults.Problem(statusCode: 503, title: "Không thể kết nối dữ liệu kho."); }
            catch (Microsoft.Data.SqlClient.SqlException) { return TypedResults.Problem(statusCode: 503, title: "Không thể kết nối dữ liệu kho."); }
            catch (GeminiException ex)
            {
                return TypedResults.Problem(statusCode: ex.StatusCode, title: ex.Message);
            }
        }).WithName("SendChatMessage").WithTags("AI Chat").ProducesProblem(429).ProducesProblem(502).ProducesProblem(503).ProducesProblem(504);
        return endpoints;
    }
}
