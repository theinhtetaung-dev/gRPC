using Grpc.Net.Client;
using gRPC.Server.ServerStreaming;

// Connect to the notification server.
using var channel = GrpcChannel.ForAddress("http://localhost:5219");
var client = new NotificationService.NotificationServiceClient(channel);

Console.Write("Enter your user name: ");
string userName = Console.ReadLine() ?? "Student";

// Subscribe once. The server will send notifications through this call.
using var call = client.Subscribe(new SubscribeRequest { UserName = userName });

Console.WriteLine("Waiting for notifications...\n");

// Keep reading until the server finishes sending notifications.
while (await call.ResponseStream.MoveNext(CancellationToken.None))
{
    NotificationMessage notification = call.ResponseStream.Current;

    Console.WriteLine($"[{notification.Title}]");
    Console.WriteLine(notification.Message);
    Console.WriteLine();
}

Console.WriteLine("The notification stream has ended.");
