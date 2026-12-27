using Grpc.Net.Client;
using gRPC.Server.RealTime;

string serverAddress = args.Length > 0 ? args[0] : "http://localhost:5208";

Console.Write("Enter your name: ");
string userName = Console.ReadLine() ?? "User";
if (string.IsNullOrWhiteSpace(userName))
{
    userName = "User";
}

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new ChatService.ChatServiceClient(channel);

Console.WriteLine($"Connecting to {serverAddress} as '{userName}'...");
Console.WriteLine("Type a message and press Enter. Type /exit to quit.\n");

try
{
    using var call = client.Chat();

    // Register user right away so others see the join message.
    await call.RequestStream.WriteAsync(new ChatMessage
    {
        User = userName,
        Text = string.Empty
    });

    // Listen for incoming messages in the background.
    Task receiveTask = Task.Run(async () =>
    {
        try
        {
            while (await call.ResponseStream.MoveNext(CancellationToken.None))
            {
                ChatMessage msg = call.ResponseStream.Current;
                Console.WriteLine($"[{msg.Timestamp}] {msg.User}: {msg.Text}");
            }
        }
        catch
        {
            // Stream closed.
        }
    });

    // Send messages until the user types /exit.
    while (true)
    {
        string? text = Console.ReadLine();
        if (text is null || text.Trim() == "/exit")
        {
            break;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            await call.RequestStream.WriteAsync(new ChatMessage
            {
                User = userName,
                Text = text.Trim()
            });
        }
    }

    await call.RequestStream.CompleteAsync();
    await receiveTask;
}
catch (Exception ex)
{
    Console.WriteLine($"Could not chat with server at {serverAddress}: {ex.Message}");
}

Console.WriteLine("Disconnected from chat.");
