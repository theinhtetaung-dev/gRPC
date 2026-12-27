using Grpc.Core;
using Grpc.Net.Client;
using gRPC.Client.ServerStreaming.Services;
using gRPC.Server.ServerStreaming;

const string serverAddress = "http://localhost:5219";

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new NotificationGrpcClient(new NotificationService.NotificationServiceClient(channel));

Console.Write("Enter your user name: ");
string? input = Console.ReadLine();
string userName = string.IsNullOrWhiteSpace(input) ? "Student" : input.Trim();

Console.WriteLine("Waiting for notifications...\n");

try
{
    await foreach (NotificationEntry notification in client.SubscribeAsync(userName))
    {
        Console.WriteLine($"[{notification.Title}]");
        Console.WriteLine(notification.Message);
        Console.WriteLine();
    }
}
catch (RpcException ex)
{
    Console.WriteLine($"gRPC Error ({ex.StatusCode}): {ex.Status.Detail}");
}

Console.WriteLine("The notification stream has ended.");
