using StudentServiceClient = global::gRPC.Server.StuentCRUD.StudentCrud.StudentCrudClient;

namespace gRPC.Client.StudentCRUD.Services;

public sealed class StudentGrpcClient
{
    private readonly StudentServiceClient _client;

    public StudentGrpcClient(StudentServiceClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<StudentEntry>> GetStudentsAsync()
    {
        var reply = await _client.GetStudentsAsync(new global::gRPC.Server.StuentCRUD.GetStudentsRequest());

        if (!reply.Success)
        {
            throw new InvalidOperationException(reply.ErrorMessage);
        }

        return reply.Students
            .Select(ToEntry)
            .ToList();
    }

    public async Task<StudentEntry> GetStudentAsync(int id)
    {
        var reply = await _client.GetStudentAsync(new global::gRPC.Server.StuentCRUD.GetStudentRequest
        {
            Id = id
        });

        return ReadStudentReply(reply);
    }

    public async Task<StudentEntry> CreateStudentAsync(string name, int age, string email)
    {
        var reply = await _client.CreateStudentAsync(new global::gRPC.Server.StuentCRUD.CreateStudentRequest
        {
            Name = name,
            Age = age,
            Email = email
        });

        return ReadStudentReply(reply);
    }

    public async Task<StudentEntry> UpdateStudentAsync(int id, string name, int age, string email)
    {
        var reply = await _client.UpdateStudentAsync(new global::gRPC.Server.StuentCRUD.UpdateStudentRequest
        {
            Id = id,
            Name = name,
            Age = age,
            Email = email
        });

        return ReadStudentReply(reply);
    }

    public async Task<string> DeleteStudentAsync(int id)
    {
        var reply = await _client.DeleteStudentAsync(new global::gRPC.Server.StuentCRUD.DeleteStudentRequest
        {
            Id = id
        });

        if (!reply.Success)
        {
            throw new InvalidOperationException(reply.Message);
        }

        return reply.Message;
    }

    private static StudentEntry ReadStudentReply(global::gRPC.Server.StuentCRUD.StudentResponse reply)
    {
        if (!reply.Success)
        {
            throw new InvalidOperationException(reply.ErrorMessage);
        }

        return ToEntry(reply.Student);
    }

    private static StudentEntry ToEntry(global::gRPC.Server.StuentCRUD.StudentModel item)
    {
        return new StudentEntry(
            item.Id,
            item.Name,
            item.Age,
            item.Email);
    }
}

public sealed record StudentEntry(int Id, string Name, int Age, string Email);
