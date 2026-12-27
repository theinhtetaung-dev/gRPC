using System.Runtime.CompilerServices;
using Grpc.Core;
using NotificationServiceClient = global::gRPC.Server.ServerStreaming.NotificationService.NotificationServiceClient;

namespace gRPC.Client.ServerStreaming.Services;

public sealed class NotificationGrpcClient
{
    private readonly NotificationServiceClient _client;

    public NotificationGrpcClient(NotificationServiceClient client)
    {
        _client = client;
    }

    public async IAsyncEnumerable<NotificationEntry> SubscribeAsync(
        string userName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var call = _client.Subscribe(
            new global::gRPC.Server.ServerStreaming.SubscribeRequest { UserName = userName },
            cancellationToken: cancellationToken);

        await foreach (var notification in call.ResponseStream.ReadAllAsync(cancellationToken))
        {
            yield return ToEntry(notification);
        }
    }

    private static NotificationEntry ToEntry(global::gRPC.Server.ServerStreaming.NotificationMessage item)
    {
        return new NotificationEntry(item.Title, item.Message);
    }
}

public sealed record NotificationEntry(string Title, string Message);
