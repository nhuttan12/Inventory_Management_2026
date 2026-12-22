using be.Infrastructure.Ai;
using Microsoft.AspNetCore.Http.HttpResults;

namespace be.Features.AiChat;

public static class AiChatEndpoints
{
    public static IEndpointRouteBuilder MapAiChat(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/chat/messages", async Task<Results<Ok<ChatResponse>, BadRequest<ChatError>, ProblemHttpResult>> (ChatRequest request, GeminiClient client, CancellationToken cancellationToken) =>
        {
            if (request.Messages is null || request.Messages.Count is < 1 or > 20 ||
                request.Messages.Any(m => m is null || m.Role is not ("user" or "assistant") ||
                    string.IsNullOrWhiteSpace(m.Content) || m.Content.Length > 4000) ||
                request.Messages[^1].Role != "user")
                return TypedResults.BadRequest(new ChatError("Tin nhắn không hợp lệ."));
            try
            {
                var reply = await client.ReplyAsync(request.Messages, cancellationToken);
                return TypedResults.Ok(new ChatResponse(reply));
            }
            catch (GeminiException ex)
            {
                return TypedResults.Problem(statusCode: ex.StatusCode, title: ex.Message);
            }
        }).WithName("SendChatMessage").WithTags("AI Chat").ProducesProblem(429).ProducesProblem(502).ProducesProblem(503).ProducesProblem(504);
        return endpoints;
    }
}
