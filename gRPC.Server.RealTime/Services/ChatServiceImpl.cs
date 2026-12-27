using Grpc.Core;

namespace gRPC.Server.RealTime.Services;

public class ChatServiceImpl : ChatService.ChatServiceBase
{
    private static readonly List<IServerStreamWriter<ChatMessage>> Clients = [];
    private static readonly object ClientsLock = new();
    private readonly ILogger<ChatServiceImpl> _logger;

    public ChatServiceImpl(ILogger<ChatServiceImpl> logger)
    {
        _logger = logger;
    }

    public override async Task Chat(
        IAsyncStreamReader<ChatMessage> requestStream,
        IServerStreamWriter<ChatMessage> responseStream,
        ServerCallContext context)
    {
        AddClient(responseStream);
        string? userName = null;

        try
        {
            await foreach (ChatMessage message in requestStream.ReadAllAsync(context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(message.User))
                {
                    continue;
                }

                if (userName is null)
                {
                    userName = message.User.Trim();
                    _logger.LogInformation("{UserName} joined the chat", userName);
                    await BroadcastAsync("System", $"{userName} joined the chat.");
                }

                if (!string.IsNullOrWhiteSpace(message.Text))
                {
                    await BroadcastAsync(userName, message.Text.Trim());
                }
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Chat stream ended unexpectedly for {UserName}", userName ?? "Unknown");
        }
        finally
        {
            RemoveClient(responseStream);

            if (userName is not null)
            {
                _logger.LogInformation("{UserName} left the chat", userName);
                await BroadcastAsync("System", $"{userName} left the chat.");
            }
        }
    }

    private static void AddClient(IServerStreamWriter<ChatMessage> client)
    {
        lock (ClientsLock)
        {
            Clients.Add(client);
        }
    }

    private static void RemoveClient(IServerStreamWriter<ChatMessage> client)
    {
        lock (ClientsLock)
        {
            Clients.Remove(client);
        }
    }

    private static List<IServerStreamWriter<ChatMessage>> GetClientsSnapshot()
    {
        lock (ClientsLock)
        {
            return [.. Clients];
        }
    }

    private static async Task BroadcastAsync(string user, string text)
    {
        ChatMessage message = CreateMessage(user, text);

        foreach (IServerStreamWriter<ChatMessage> client in GetClientsSnapshot())
        {
            try
            {
                await client.WriteAsync(message);
            }
            catch
            {
            }
        }
    }

    private static ChatMessage CreateMessage(string user, string text)
    {
        return new ChatMessage
        {
            User = user,
            Text = text,
            Timestamp = DateTime.Now.ToString("HH:mm:ss")
        };
    }
}
