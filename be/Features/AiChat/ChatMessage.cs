namespace be.Features.AiChat;

public sealed record ChatMessage(string Role, string Content);
public sealed record ChatRequest(List<ChatMessage> Messages);
public sealed record ChatResponse(string Content);
public sealed record ChatError(string Message);
