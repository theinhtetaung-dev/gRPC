using Grpc.Core;
using Grpc.Net.Client;
using gRPC.Client.StudentCRUD.Services;
using gRPC.Server.StuentCRUD;

namespace gRPC.Client.StudentCRUD;

internal class Program
{
    private const string ServerAddress = "http://localhost:5245";

    private static async Task Main(string[] args)
    {
        using var channel = GrpcChannel.ForAddress(ServerAddress);
        var client = new StudentGrpcClient(new StudentCrud.StudentCrudClient(channel));

        Console.WriteLine($"Connected to Student gRPC Server at {ServerAddress}");

        while (true)
        {
            PrintMenu();
            Console.Write("Choose an option (1-6): ");
            string? choice = Console.ReadLine();

            if (choice is null)
            {
                break;
            }

            Console.WriteLine();

            if (choice == "6")
            {
                Console.WriteLine("Goodbye!");
                break;
            }

            await HandleMenuChoiceAsync(choice, client);
            Console.WriteLine();
        }
    }

    private static async Task HandleMenuChoiceAsync(string choice, StudentGrpcClient client)
    {
        try
        {
            switch (choice)
            {
                case "1":
                    await CreateStudentAsync(client);
                    break;
                case "2":
                    await GetAllStudentsAsync(client);
                    break;
                case "3":
                    await GetStudentByIdAsync(client);
                    break;
                case "4":
                    await UpdateStudentAsync(client);
                    break;
                case "5":
                    await DeleteStudentAsync(client);
                    break;
                default:
                    Console.WriteLine("Invalid choice. Please enter a number from 1 to 6.");
                    break;
            }
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Request failed: {ex.Message}");
        }
        catch (RpcException ex)
        {
            PrintGrpcError(ex);
        }
    }

    private static async Task CreateStudentAsync(StudentGrpcClient client)
    {
        Console.WriteLine("--- Create Student ---");
        string name = ReadNonEmptyText("Enter Student Name: ");
        int age = ReadPositiveInt("Enter Student Age: ");
        string email = ReadNonEmptyText("Enter Student Email: ");

        StudentEntry student = await client.CreateStudentAsync(name, age, email);
        Console.WriteLine("Student created successfully:");
        PrintStudent(student);
    }

    private static async Task GetAllStudentsAsync(StudentGrpcClient client)
    {
        Console.WriteLine("--- All Students ---");
        IReadOnlyList<StudentEntry> students = await client.GetStudentsAsync();

        if (students.Count == 0)
        {
            Console.WriteLine("No students found.");
            return;
        }

        foreach (StudentEntry student in students)
        {
            PrintStudent(student);
        }
    }

    private static async Task GetStudentByIdAsync(StudentGrpcClient client)
    {
        Console.WriteLine("--- Get Student By ID ---");
        int id = ReadPositiveInt("Enter Student ID: ");

        StudentEntry student = await client.GetStudentAsync(id);
        Console.WriteLine("Student found:");
        PrintStudent(student);
    }

    private static async Task UpdateStudentAsync(StudentGrpcClient client)
    {
        Console.WriteLine("--- Update Student ---");
        int id = ReadPositiveInt("Enter Student ID to update: ");
        string name = ReadNonEmptyText("Enter New Student Name: ");
        int age = ReadPositiveInt("Enter New Student Age: ");
        string email = ReadNonEmptyText("Enter New Student Email: ");

        StudentEntry student = await client.UpdateStudentAsync(id, name, age, email);
        Console.WriteLine("Student updated successfully:");
        PrintStudent(student);
    }

    private static async Task DeleteStudentAsync(StudentGrpcClient client)
    {
        Console.WriteLine("--- Delete Student ---");
        int id = ReadPositiveInt("Enter Student ID to delete: ");

        string message = await client.DeleteStudentAsync(id);
        Console.WriteLine(message);
    }

    private static void PrintMenu()
    {
        Console.WriteLine("=== Student CRUD Menu ===");
        Console.WriteLine("1. Create Student");
        Console.WriteLine("2. Get All Students");
        Console.WriteLine("3. Get Student By ID");
        Console.WriteLine("4. Update Student");
        Console.WriteLine("5. Delete Student");
        Console.WriteLine("6. Exit");
    }

    private static string ReadNonEmptyText(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.WriteLine("Input cannot be empty. Please try again.");
        }
    }

    private static int ReadPositiveInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int number) && number > 0)
            {
                return number;
            }

            Console.WriteLine("Please enter a valid number greater than 0.");
        }
    }

    private static void PrintStudent(StudentEntry student)
    {
        Console.WriteLine($"ID: {student.Id} | Name: {student.Name} | Age: {student.Age} | Email: {student.Email}");
    }

    private static void PrintGrpcError(RpcException ex)
    {
        string message = ex.StatusCode switch
        {
            StatusCode.NotFound => $"Not Found: {ex.Status.Detail}",
            StatusCode.InvalidArgument => $"Invalid Input: {ex.Status.Detail}",
            StatusCode.Unavailable => $"Could not connect to the gRPC Server. Make sure the Server is running at {ServerAddress}",
            _ => $"gRPC Error ({ex.StatusCode}): {ex.Status.Detail}"
        };

        Console.WriteLine(message);
    }
}
