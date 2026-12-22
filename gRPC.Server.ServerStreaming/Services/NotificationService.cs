using Grpc.Core;

namespace gRPC.Server.ServerStreaming.Services;

public class NotificationServer : NotificationService.NotificationServiceBase
{
    public override async Task Subscribe(
        SubscribeRequest request,
        IServerStreamWriter<NotificationMessage> responseStream,
        ServerCallContext context)
    {
        // These sample notifications represent messages created by an application.
        NotificationMessage[] notifications =
        [
            new NotificationMessage
            {
                Title = "New message",
                Message = $"Hi {request.UserName}, you have a new message."
            },
            new NotificationMessage
            {
                Title = "Class reminder",
                Message = "Your class starts in 30 minutes."
            },
            new NotificationMessage
            {
                Title = "Assignment update",
                Message = "A new assignment has been posted."
            }
        ];

        try
        {
            while (!context.CancellationToken.IsCancellationRequested)
            {
                foreach (NotificationMessage notification in notifications)
                {
                    await responseStream.WriteAsync(notification);

                    // Pause between notifications, then start the list again.
                    await Task.Delay(TimeSpan.FromSeconds(2), context.CancellationToken);
                }
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            // The client disconnected.
        }
    }
}
