using Grpc.Core;
using gRPC.StudentData;

namespace gRPC.Server.StuentCRUD.Services
{
    public class StudentService : StudentCrud.StudentCrudBase
    {
        private static readonly List<Student> _students = new();
        private static int _nextId = 1;

        // CREATE
        public override Task<StudentResponse> CreateStudent(
            CreateStudentRequest request,
            ServerCallContext context)
        {
            string? error = ValidateStudentInput(
                request.Name, request.Age, request.Email);

            if (error != null)
            {
                return Task.FromResult(StudentError(error));
            }

            Student student = new Student
            {
                Id = _nextId++,
                Name = request.Name.Trim(),
                Age = request.Age,
                Email = request.Email.Trim()
            };

            _students.Add(student);

            StudentResponse response = new StudentResponse
            {
                Success = true,
                Student = ToProtoModel(student)
            };

            return Task.FromResult(response);
        }

        // READ ALL
        public override Task<GetStudentsResponse> GetStudents(
            GetStudentsRequest request,
            ServerCallContext context)
        {
            GetStudentsResponse response = new GetStudentsResponse
            {
                Success = true
            };

            foreach (Student student in _students)
            {
                response.Students.Add(ToProtoModel(student));
            }

            return Task.FromResult(response);
        }

        // READ BY ID
        public override Task<StudentResponse> GetStudent(
            GetStudentRequest request,
            ServerCallContext context)
        {
            if (request.Id <= 0)
            {
                return Task.FromResult(
                    StudentError("Invalid student ID."));
            }

            Student? student = FindStudent(request.Id);

            if (student == null)
            {
                return Task.FromResult(
                    StudentError("Student not found."));
            }

            StudentResponse response = new StudentResponse
            {
                Success = true,
                Student = ToProtoModel(student)
            };

            return Task.FromResult(response);
        }

        // UPDATE
        public override Task<StudentResponse> UpdateStudent(
            UpdateStudentRequest request,
            ServerCallContext context)
        {
            if (request.Id <= 0)
            {
                return Task.FromResult(
                    StudentError("Invalid student ID."));
            }

            string? error = ValidateStudentInput(
                request.Name, request.Age, request.Email);

            if (error != null)
            {
                return Task.FromResult(StudentError(error));
            }

            Student? student = FindStudent(request.Id);

            if (student == null)
            {
                return Task.FromResult(
                    StudentError("Student not found."));
            }

            student.Name = request.Name.Trim();
            student.Age = request.Age;
            student.Email = request.Email.Trim();

            StudentResponse response = new StudentResponse
            {
                Success = true,
                Student = ToProtoModel(student)
            };

            return Task.FromResult(response);
        }

        // DELETE
        public override Task<DeleteStudentResponse> DeleteStudent(
            DeleteStudentRequest request,
            ServerCallContext context)
        {
            Student? student = FindStudent(request.Id);

            if (student == null)
            {
                return Task.FromResult(new DeleteStudentResponse
                {
                    Success = false,
                    Message = "Student not found."
                });
            }

            _students.Remove(student);

            DeleteStudentResponse response = new DeleteStudentResponse
            {
                Success = true,
                Message = "Student deleted successfully."
            };

            return Task.FromResult(response);
        }

        // HELPER METHODS

        private static Student? FindStudent(int id)
        {
            foreach (Student student in _students)
            {
                if (student.Id == id)
                {
                    return student;
                }
            }

            return null;
        }

        private static string? ValidateStudentInput(
            string name, int age, string email)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Student name cannot be empty.";
            }

            if (age <= 0)
            {
                return "Student age must be greater than 0.";
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                return "Student email cannot be empty.";
            }

            return null;
        }

        private static StudentResponse StudentError(string message)
        {
            return new StudentResponse
            {
                Success = false,
                ErrorMessage = message
            };
        }

        private static StudentModel ToProtoModel(Student student)
        {
            return new StudentModel
            {
                Id = student.Id,
                Name = student.Name,
                Age = student.Age,
                Email = student.Email
            };
        }
    }
}