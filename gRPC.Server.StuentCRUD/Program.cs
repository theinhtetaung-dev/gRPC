using gRPC.Server.StuentCRUD.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<StudentService>();
app.MapGet("/", GetGrpcInfoMessage);

app.Run();

static string GetGrpcInfoMessage()
{
    return "Communication with gRPC endpoints must be made through a gRPC client. " +
           "To learn how to create a client, visit: " +
           "https://go.microsoft.com/fwlink/?linkid=2086909";
}
