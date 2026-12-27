using Grpc.Core;

namespace gRPC.Server.RealTime.Services;

public class ChatServiceImpl : ChatService.ChatServiceBase
{
    private static readonly List<IServerStreamWriter<ChatMessage>> Clients = [];

    public override async Task Chat(
        IAsyncStreamReader<ChatMessage> requestStream,
        IServerStreamWriter<ChatMessage> responseStream,
        ServerCallContext context)
    {
        Clients.Add(responseStream);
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
            Clients.Remove(responseStream);

            if (userName is not null)
            {
                await BroadcastAsync("System", $"{userName} left the chat.");
            }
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
}
