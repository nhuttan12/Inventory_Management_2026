using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be.Features.AiChat;
using Microsoft.Extensions.Options;

namespace be.Infrastructure.Ai;

public sealed class GeminiException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class GeminiClient(HttpClient http, IOptionsMonitor<GeminiOptions> options)
{
    public async Task<string> ReplyAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(settings.ApiKey) || string.IsNullOrWhiteSpace(settings.Model))
            throw new GeminiException("Chưa cấu hình Gemini ở backend.", 503);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{Uri.EscapeDataString(settings.Model)}:generateContent");
        request.Headers.Add("x-goog-api-key", settings.ApiKey);
        request.Content = JsonContent.Create(new
        {
            systemInstruction = new { parts = new[] { new { text = "Bạn là trợ lý thử nghiệm quản lý kho. Trả lời bằng tiếng Việt. Hệ thống hỗ trợ tra cứu tồn kho bằng cách hỏi tồn kèm mã SKU hoặc tên đầy đủ; dữ liệu được backend trả trực tiếp, bạn không có công cụ truy cập dữ liệu. Bạn chưa thể tạo phiếu hay nhập kho. Không tự bịa số liệu hoặc khẳng định đã thực hiện thao tác; hãy nêu rõ giới hạn khi được hỏi." } } },
            contents = messages.Select(m => new { role = m.Role == "assistant" ? "model" : "user", parts = new[] { new { text = m.Content } } })
        });
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new GeminiException("Gemini đã hết hạn mức hoặc đang bận. Vui lòng thử lại sau.", 429);
            if (!response.IsSuccessStatusCode)
                throw new GeminiException("Không thể kết nối Gemini. Hãy kiểm tra cấu hình và quyền truy cập model.", 502);
            using var result = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (result.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts))
            {
                var text = string.Join("\n", parts.EnumerateArray().Where(p => p.TryGetProperty("text", out _)).Select(p => p.GetProperty("text").GetString()));
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
            throw new GeminiException("Gemini không trả về nội dung. Vui lòng thử lại.", 502);
        }
        catch (HttpRequestException) { throw new GeminiException("Không thể kết nối dịch vụ Gemini.", 502); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { throw new GeminiException("Gemini phản hồi quá chậm. Vui lòng thử lại.", 504); }
    }
}
