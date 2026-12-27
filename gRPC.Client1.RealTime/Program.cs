using Grpc.Core;
using Grpc.Net.Client;
using gRPC.Client1.RealTime.Services;
using gRPC.Server.RealTime;

string serverAddress = args.Length > 0 ? args[0] : "http://localhost:5208";
string userName = ReadUserName();

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new ChatGrpcClient(new ChatService.ChatServiceClient(channel));

Console.WriteLine($"Connecting to {serverAddress} as '{userName}'...");
Console.WriteLine("Type a message and press Enter. Type /exit to quit.\n");

try
{
    using var session = client.StartChat();
    await session.SendAsync(userName, string.Empty);

    Task receiveTask = ReceiveMessagesAsync(session);
    await SendUserMessagesAsync(session, userName);

    await session.CompleteAsync();
    await receiveTask;
}
catch (RpcException ex)
{
    Console.WriteLine($"Could not chat with server at {serverAddress}: {ex.Status.Detail}");
}
catch (Exception ex)
{
    Console.WriteLine($"Could not chat with server at {serverAddress}: {ex.Message}");
}

Console.WriteLine("Disconnected from chat.");

static string ReadUserName()
{
    Console.Write("Enter your name: ");
    string? input = Console.ReadLine();
    return string.IsNullOrWhiteSpace(input) ? "User" : input.Trim();
}

static async Task ReceiveMessagesAsync(ChatGrpcClient.ChatSession session)
{
    try
    {
        await foreach (ChatEntry msg in session.ReadAllAsync())
        {
            Console.WriteLine($"[{msg.Timestamp}] {msg.User}: {msg.Text}");
        }
    }
    catch
    {
    }
}

static async Task SendUserMessagesAsync(ChatGrpcClient.ChatSession session, string userName)
{
    while (true)
    {
        string? text = Console.ReadLine();
        if (text is null || text.Trim() == "/exit")
        {
            break;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            await session.SendAsync(userName, text.Trim());
        }
    }
}
