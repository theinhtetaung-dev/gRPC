using System.Runtime.CompilerServices;
using Grpc.Core;
using ChatServiceClient = global::gRPC.Server.RealTime.ChatService.ChatServiceClient;

namespace gRPC.Client1.RealTime.Services;

public sealed class ChatGrpcClient
{
    private readonly ChatServiceClient _client;

    public ChatGrpcClient(ChatServiceClient client)
    {
        _client = client;
    }

    public ChatSession StartChat()
    {
        return new ChatSession(_client.Chat());
    }

    public sealed class ChatSession : IDisposable
    {
        private readonly AsyncDuplexStreamingCall<global::gRPC.Server.RealTime.ChatMessage, global::gRPC.Server.RealTime.ChatMessage> _call;

        internal ChatSession(
            AsyncDuplexStreamingCall<global::gRPC.Server.RealTime.ChatMessage, global::gRPC.Server.RealTime.ChatMessage> call)
        {
            _call = call;
        }

        public Task SendAsync(string user, string text)
        {
            return _call.RequestStream.WriteAsync(new global::gRPC.Server.RealTime.ChatMessage
            {
                User = user,
                Text = text
            });
        }

        public async IAsyncEnumerable<ChatEntry> ReadAllAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var message in _call.ResponseStream.ReadAllAsync(cancellationToken))
            {
                yield return ToEntry(message);
            }
        }

        public Task CompleteAsync()
        {
            return _call.RequestStream.CompleteAsync();
        }

        public void Dispose()
        {
            _call.Dispose();
        }
    }

    private static ChatEntry ToEntry(global::gRPC.Server.RealTime.ChatMessage item)
    {
        return new ChatEntry(
            item.User,
            item.Text,
            item.Timestamp);
    }
}

public sealed record ChatEntry(string User, string Text, string Timestamp);
