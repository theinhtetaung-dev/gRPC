using System.Collections.Concurrent;
using System.Threading.Channels;

namespace gRPC.Server.RealTime.Services;

/// <summary>
/// Manages connected chat clients and broadcasts messages to each client's outbound channel.
/// </summary>
public class ChatRoom
{
    private readonly ConcurrentDictionary<Guid, Channel<ChatMessage>> _clients = new();

    public (Guid ClientId, ChannelReader<ChatMessage> Reader) Join()
    {
        Guid clientId = Guid.NewGuid();
        Channel<ChatMessage> channel = Channel.CreateBounded<ChatMessage>(
            new BoundedChannelOptions(100)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        _clients[clientId] = channel;
        return (clientId, channel.Reader);
    }

    public void Leave(Guid clientId)
    {
        if (_clients.TryRemove(clientId, out Channel<ChatMessage>? channel))
        {
            channel.Writer.TryComplete();
        }
    }

    public void Broadcast(ChatMessage message)
    {
        foreach (Channel<ChatMessage> channel in _clients.Values)
        {
            channel.Writer.TryWrite(message);
        }
    }
}
