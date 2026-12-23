using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace be.Features.Notifications;

public sealed class NotificationSocket
{
    private readonly ConcurrentDictionary<Guid, WebSocket> clients = new();
    private readonly SemaphoreSlim sendLock = new(1, 1);
    public async Task RunAsync(WebSocket socket, CancellationToken ct)
    {
        var id = Guid.NewGuid(); clients[id] = socket;
        var buffer = new byte[1024];
        try { while (!ct.IsCancellationRequested && socket.State == WebSocketState.Open) { var result = await socket.ReceiveAsync(buffer, ct); if (result.MessageType == WebSocketMessageType.Close) break; } }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException) { }
        finally { clients.TryRemove(id, out _); socket.Dispose(); }
    }
    public async Task ChangedAsync()
    {
        var payload = Encoding.UTF8.GetBytes("changed");
        await sendLock.WaitAsync();
        try { foreach (var pair in clients.ToArray()) { try { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)); if (pair.Value.State == WebSocketState.Open) await pair.Value.SendAsync(payload, WebSocketMessageType.Text, true, timeout.Token); } catch (Exception ex) when (ex is WebSocketException or ObjectDisposedException or InvalidOperationException or OperationCanceledException) { } } }
        finally { sendLock.Release(); }
    }
}
