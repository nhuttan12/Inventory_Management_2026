using be.Infrastructure.Ai;

namespace be.Features.AiChat;

public static class AiChatEndpoints
{
    public static IEndpointRouteBuilder MapAiChat(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/chat/messages", async (ChatRequest request, GeminiClient client, CancellationToken cancellationToken) =>
        {
            if (request.Messages is null || request.Messages.Count is < 1 or > 20 ||
                request.Messages.Any(m => m is null || m.Role is not ("user" or "assistant") ||
                    string.IsNullOrWhiteSpace(m.Content) || m.Content.Length > 4000) ||
                request.Messages[^1].Role != "user")
                return Results.BadRequest(new { message = "Tin nhắn không hợp lệ." });
            try
            {
                var reply = await client.ReplyAsync(request.Messages, cancellationToken);
                return Results.Ok(new ChatResponse(reply));
            }
            catch (GeminiException ex)
            {
                return Results.Problem(statusCode: ex.StatusCode, title: ex.Message);
            }
        });
        return endpoints;
    }
}
