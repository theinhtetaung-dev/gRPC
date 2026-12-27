using Grpc.Core;

namespace gRPC.Server.ServerStreaming.Services;

public class NotificationServer : NotificationService.NotificationServiceBase
{
    private readonly ILogger<NotificationServer> _logger;

    public NotificationServer(ILogger<NotificationServer> logger)
    {
        _logger = logger;
    }

    public override async Task Subscribe(
        SubscribeRequest request,
        IServerStreamWriter<NotificationMessage> responseStream,
        ServerCallContext context)
    {
        string userName = ValidateUserName(request.UserName);
        NotificationMessage[] notifications = CreateNotifications(userName);

        _logger.LogInformation("User {UserName} subscribed to notifications", userName);

        try
        {
            while (!context.CancellationToken.IsCancellationRequested)
            {
                foreach (NotificationMessage notification in notifications)
                {
                    await responseStream.WriteAsync(notification, context.CancellationToken);
                    await Task.Delay(TimeSpan.FromSeconds(2), context.CancellationToken);
                }
            }
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("User {UserName} unsubscribed from notifications", userName);
        }
    }

    private static string ValidateUserName(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "User name is required."));
        }

        return userName.Trim();
    }

    private static NotificationMessage[] CreateNotifications(string userName)
    {
        return
        [
            new NotificationMessage
            {
                Title = "New message",
                Message = $"Hi {userName}, you have a new message."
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
    }
}
