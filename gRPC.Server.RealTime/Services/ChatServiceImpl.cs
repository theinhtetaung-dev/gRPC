using System.Threading.Channels;
using Grpc.Core;

namespace gRPC.Server.RealTime.Services;

public class ChatServiceImpl(
    ChatRoom chatRoom,
    ILogger<ChatServiceImpl> logger) : ChatService.ChatServiceBase
{
    public override async Task Chat(
        IAsyncStreamReader<ChatMessage> requestStream,
        IServerStreamWriter<ChatMessage> responseStream,
        ServerCallContext context)
    {
        (Guid clientId, ChannelReader<ChatMessage> reader) = chatRoom.Join();
        string? clientName = null;

        Task writerTask = WriteMessagesAsync(
            reader,
            responseStream,
            context.CancellationToken);

        try
        {
            await foreach (ChatMessage incoming in requestStream.ReadAllAsync(
                context.CancellationToken))
            {
                string user = incoming.User.Trim();
                string text = incoming.Text.Trim();

                if (string.IsNullOrEmpty(user))
                {
                    continue;
                }

                if (clientName is null)
                {
                    clientName = user;
                    logger.LogInformation("{User} joined the chat.", clientName);
                    chatRoom.Broadcast(CreateSystemMessage($"{clientName} joined the chat."));
                }

                if (!string.IsNullOrEmpty(text))
                {
                    chatRoom.Broadcast(new ChatMessage
                    {
                        User = clientName,
                        Text = text,
                        Timestamp = FormatNow()
                    });
                }
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            // Client disconnected.
        }
        catch (IOException)
        {
            // Stream closed abruptly by the client.
        }
        finally
        {
            chatRoom.Leave(clientId);
            await writerTask;

            if (!string.IsNullOrEmpty(clientName))
            {
                logger.LogInformation("{User} left the chat.", clientName);
                chatRoom.Broadcast(CreateSystemMessage($"{clientName} left the chat."));
            }
        }
    }

    private static async Task WriteMessagesAsync(
        ChannelReader<ChatMessage> reader,
        IServerStreamWriter<ChatMessage> responseStream,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (ChatMessage message in reader.ReadAllAsync(cancellationToken))
            {
                await responseStream.WriteAsync(message, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Client disconnected.
        }
        catch (InvalidOperationException)
        {
            // Response stream is already completed.
        }
        catch (IOException)
        {
            // Transport closed before write completed.
        }
    }

    private static ChatMessage CreateSystemMessage(string text)
    {
        return new ChatMessage
        {
            User = "System",
            Text = text,
            Timestamp = FormatNow()
        };
    }

    private static string FormatNow()
    {
        return DateTime.Now.ToString("HH:mm:ss");
    }
}
