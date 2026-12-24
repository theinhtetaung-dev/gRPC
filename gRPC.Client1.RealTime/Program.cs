using Grpc.Core;
using Grpc.Net.Client;
using gRPC.Server.RealTime;

string serverAddress = args.Length > 0 ? args[0] : "http://localhost:5208";
string userName = ReadUserName();

using GrpcChannel channel = GrpcChannel.ForAddress(serverAddress);
var client = new ChatService.ChatServiceClient(channel);

using CancellationTokenSource cts = new();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

Console.WriteLine($"Connecting to {serverAddress} as '{userName}'...");
Console.WriteLine("Type a message and press Enter to send. Type /exit to quit.\n");

using AsyncDuplexStreamingCall<ChatMessage, ChatMessage> call =
    client.Chat(cancellationToken: cts.Token);

try
{
    // Send initial message with empty text so the server registers this user immediately.
    await call.RequestStream.WriteAsync(
        new ChatMessage
        {
            User = userName,
            Text = string.Empty
        },
        cts.Token);

    Task receiveTask = ReceiveMessagesAsync(call.ResponseStream, cts.Token);

    while (!cts.Token.IsCancellationRequested)
    {
        string? input = Console.ReadLine();
        if (input is null || input.Trim().Equals("/exit", StringComparison.OrdinalIgnoreCase))
        {
            break;
        }

        string text = input.Trim();
        if (string.IsNullOrEmpty(text))
        {
            continue;
        }

        await call.RequestStream.WriteAsync(
            new ChatMessage
            {
                User = userName,
                Text = text
            },
            cts.Token);
    }

    await call.RequestStream.CompleteAsync();
    await receiveTask;
}
catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
{
    // User interrupted via Ctrl+C.
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
{
    Console.WriteLine(
        $"Could not connect to the chat server at {serverAddress}. " +
        "Make sure gRPC.Server.RealTime is running.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
{
    // Stream cancelled on exit.
}
catch (Exception ex) when (ex is HttpRequestException or IOException)
{
    Console.WriteLine(
        $"Connection error at {serverAddress}: {ex.Message}");
}

Console.WriteLine("Disconnected from chat.");

static string ReadUserName()
{
    while (true)
    {
        Console.Write("Enter your name: ");
        string? input = Console.ReadLine();
        if (input is null)
        {
            return "User";
        }

        string trimmed = input.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            return trimmed;
        }

        Console.WriteLine("Name cannot be empty.");
    }
}

static async Task ReceiveMessagesAsync(
    IAsyncStreamReader<ChatMessage> responseStream,
    CancellationToken cancellationToken)
{
    try
    {
        await foreach (ChatMessage message in responseStream.ReadAllAsync(cancellationToken))
        {
            Console.WriteLine($"[{message.Timestamp}] {message.User}: {message.Text}");
        }
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        // Shutdown requested by client.
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
    {
        // Stream cancelled on shutdown.
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"Stream error ({ex.StatusCode}): {ex.Status.Detail}");
    }
}
