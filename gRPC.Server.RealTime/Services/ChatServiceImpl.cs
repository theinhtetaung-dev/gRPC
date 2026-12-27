using Grpc.Core;

namespace gRPC.Server.RealTime.Services;

public class ChatServiceImpl : ChatService.ChatServiceBase
{
    private static readonly List<IServerStreamWriter<ChatMessage>> Clients = [];
    private static readonly SemaphoreSlim Lock = new(1, 1);

    public override async Task Chat(
        IAsyncStreamReader<ChatMessage> requestStream,
        IServerStreamWriter<ChatMessage> responseStream,
        ServerCallContext context)
    {
        await AddClientAsync(responseStream);
        string? userName = null;

        try
        {
            while (await requestStream.MoveNext(context.CancellationToken))
            {
                ChatMessage message = requestStream.Current;
                if (string.IsNullOrWhiteSpace(message.User))
                {
                    continue;
                }

                if (userName is null)
                {
                    userName = message.User.Trim();
                    await BroadcastAsync("System", $"{userName} joined the chat.");
                }

                if (!string.IsNullOrWhiteSpace(message.Text))
                {
                    await BroadcastAsync(userName, message.Text.Trim());
                }
            }
        }
        catch (Exception)
        {
            // Client disconnected.
        }
        finally
        {
            await RemoveClientAsync(responseStream);

            if (userName is not null)
            {
                await BroadcastAsync("System", $"{userName} left the chat.");
            }
        }
    }

    private static async Task AddClientAsync(IServerStreamWriter<ChatMessage> client)
    {
        await Lock.WaitAsync();
        try
        {
            Clients.Add(client);
        }
        finally
        {
            Lock.Release();
        }
    }

    private static async Task RemoveClientAsync(IServerStreamWriter<ChatMessage> client)
    {
        await Lock.WaitAsync();
        try
        {
            Clients.Remove(client);
        }
        finally
        {
            Lock.Release();
        }
    }

    private static async Task BroadcastAsync(string user, string text)
    {
        ChatMessage message = new()
        {
            User = user,
            Text = text,
            Timestamp = DateTime.Now.ToString("HH:mm:ss")
        };

        await Lock.WaitAsync();
        try
        {
            foreach (IServerStreamWriter<ChatMessage> client in Clients)
            {
                try
                {
                    await client.WriteAsync(message);
                }
                catch
                {
                    // Ignore disconnected client while broadcasting.
                }
            }
        }
        finally
        {
            Lock.Release();
        }
    }
}
