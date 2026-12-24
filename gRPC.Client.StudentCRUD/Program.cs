using Grpc.Core;
using Grpc.Net.Client;
using gRPC.Server.StuentCRUD;

namespace gRPC.Client.StudentCRUD
{
    internal class Program
    {
        private const string ServerAddress = "http://localhost:5245";

        static async Task Main(string[] args)
        {
            using GrpcChannel channel = GrpcChannel.ForAddress(ServerAddress);
            StudentCrud.StudentCrudClient client = new StudentCrud.StudentCrudClient(channel);

            Console.WriteLine("Connected to Student gRPC Server at " + ServerAddress);

            bool isRunning = true;

            while (isRunning)
            {
                PrintMenu();
                Console.Write("Choose an option (1-6): ");
                string? choice = Console.ReadLine();

                if (choice == null)
                {
                    break;
                }

                Console.WriteLine();

                if (choice == "1")
                {
                    Console.WriteLine("--- Create Student ---");
                    string name = ReadNonEmptyText("Enter Student Name: ");
                    int age = ReadPositiveInt("Enter Student Age: ");
                    string email = ReadNonEmptyText("Enter Student Email: ");
                    CreateStudentRequest request = new CreateStudentRequest
                    {
                        Name = name,
                        Age = age,
                        Email = email
                    };

                    try
                    {
                        StudentResponse response = await client.CreateStudentAsync(request);
                        if (response.Success)
                        {
                            Console.WriteLine("Student created successfully:");
                            PrintStudent(response.Student);
                        }
                        else
                        {
                            Console.WriteLine(
                                "Failed to create student: " + response.ErrorMessage);
                        }
                    }
                    catch (RpcException ex)
                    {
                        PrintGrpcError(ex);
                    }
                }
                else if (choice == "2")
                {
                    Console.WriteLine("--- All Students ---");
                    try
                    {
                        GetStudentsResponse response = await client.GetStudentsAsync(
                            new GetStudentsRequest());

                        if (!response.Success)
                        {
                            Console.WriteLine(
                                "Failed to get students: " + response.ErrorMessage);
                        }
                        else if (response.Students.Count == 0)
                        {
                            Console.WriteLine("No students found.");
                        }
                        else
                        {
                            foreach (StudentModel student in response.Students)
                            {
                                PrintStudent(student);
                            }
                        }
                    }
                    catch (RpcException ex)
                    {
                        PrintGrpcError(ex);
                    }
                }
                else if (choice == "3")
                {
                    Console.WriteLine("--- Get Student By ID ---");
                    int id = ReadPositiveInt("Enter Student ID: ");
                    GetStudentRequest request = new GetStudentRequest { Id = id };
                    try
                    {
                        StudentResponse response = await client.GetStudentAsync(request);
                        if (response.Success)
                        {
                            Console.WriteLine("Student found:");
                            PrintStudent(response.Student);
                        }
                        else
                        {
                            Console.WriteLine("Not Found: " + response.ErrorMessage);
                        }
                    }
                    catch (RpcException ex)
                    {
                        PrintGrpcError(ex);
                    }
                }
                else if (choice == "4")
                {
                    Console.WriteLine("--- Update Student ---");
                    int id = ReadPositiveInt("Enter Student ID to update: ");
                    string name = ReadNonEmptyText("Enter New Student Name: ");
                    int age = ReadPositiveInt("Enter New Student Age: ");
                    string email = ReadNonEmptyText("Enter New Student Email: ");
                    UpdateStudentRequest request = new UpdateStudentRequest
                    {
                        Id = id,
                        Name = name,
                        Age = age,
                        Email = email
                    };
                    try
                    {
                        StudentResponse response = await client.UpdateStudentAsync(request);
                        if (response.Success)
                        {
                            Console.WriteLine("Student updated successfully:");
                            PrintStudent(response.Student);
                        }
                        else
                        {
                            Console.WriteLine(
                                "Failed to update student: " + response.ErrorMessage);
                        }
                    }
                    catch (RpcException ex)
                    {
                        PrintGrpcError(ex);
                    }
                }
                else if (choice == "5")
                {
                    Console.WriteLine("--- Delete Student ---");
                    int id = ReadPositiveInt("Enter Student ID to delete: ");
                    DeleteStudentRequest request = new DeleteStudentRequest { Id = id };
                    try
                    {
                        DeleteStudentResponse response = await client.DeleteStudentAsync(request);
                        if (response.Success)
                        {
                            Console.WriteLine(response.Message);
                        }
                        else
                        {
                            Console.WriteLine(
                                "Failed to delete student: " + response.Message);
                        }
                    }
                    catch (RpcException ex)
                    {
                        PrintGrpcError(ex);
                    }
                }
                else if (choice == "6")
                {
                    isRunning = false;
                    Console.WriteLine("Goodbye!");
                }
                else
                {
                    Console.WriteLine("Invalid choice. Please enter a number from 1 to 6.");
                }

                Console.WriteLine();
            }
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

        private static void PrintStudent(StudentModel student)
        {
            Console.WriteLine(
                "ID: " + student.Id +
                " | Name: " + student.Name +
                " | Age: " + student.Age +
                " | Email: " + student.Email);
        }

        private static void PrintGrpcError(RpcException ex)
        {
            if (ex.StatusCode == StatusCode.NotFound)
            {
                Console.WriteLine("Not Found: " + ex.Status.Detail);
            }
            else if (ex.StatusCode == StatusCode.InvalidArgument)
            {
                Console.WriteLine("Invalid Input: " + ex.Status.Detail);
            }
            else if (ex.StatusCode == StatusCode.Unavailable)
            {
                Console.WriteLine(
                    "Could not connect to the gRPC Server. " +
                    "Make sure the Server is running at " + ServerAddress);
            }
            else
            {
                Console.WriteLine("gRPC Error (" + ex.StatusCode + "): " + ex.Status.Detail);
            }
        }
    }
}
