using System.Text.Json;
using System.Text;

namespace StudentGroupManagement2;

public class StudentGroup
{
    private List<UniversityMember> _members;
    public string GroupName { get; set; }
    public string Specialty { get; set; }
    public int Course { get; set; }
    public int GroupSize => _members.Count;

    public double AverageGroupGrade
    {
        get
        {
            var students = _members.OfType<Student>().ToList();
            if (students.Count == 0) return 0;
            double sum = 0;
            foreach (Student s in students)
                sum += s.AverageGrade;
            return Math.Round(sum / students.Count, 2);
        }
    }

    public StudentGroup(string groupName, string specialty, int course)
    {
        GroupName = groupName;
        Specialty = specialty;
        Course = course;
        _members = new List<UniversityMember>();
    }

    public void AddMember(UniversityMember member)
    {
        if (member is Student student)
        {
            if (_members.OfType<Student>().Any(s => s.RecordBookNumber == student.RecordBookNumber))
            {
                Console.WriteLine($"  ⚠ Студент із залікової {student.RecordBookNumber} вже є в групі!");
                return;
            }
        }
        _members.Add(member);
        Console.WriteLine($"  ✓ Члена {member.FullName} додано до групи {GroupName}.");
    }
    
    // For backwards compatibility
    public void AddStudent(Student student) => AddMember(student);

    public List<T> GetMembersByType<T>() where T : UniversityMember
    {
        return _members.OfType<T>().ToList();
    }

    public decimal GetTotalScholarship()
    {
        decimal total = 0;
        foreach (var member in _members)
        {
            total += member.CalculateScholarship();
        }
        return total;
    }

    public void RemoveStudent(string recordBookNumber)
    {
        Student? student = FindStudent(recordBookNumber);
        if (student == null)
        {
            Console.WriteLine($"  ⚠ Студента з залікової {recordBookNumber} не знайдено!");
            return;
        }
        _members.Remove(student);
        Console.WriteLine($"  ✓ Студента {student.FullName} видалено з групи.");
    }

    public Student? FindStudent(string recordBookNumber)
    {
        return _members.OfType<Student>().FirstOrDefault(s => s.RecordBookNumber == recordBookNumber);
    }

    // Indexer []
    public Student? this[string recordBookNumber] => FindStudent(recordBookNumber);

    public List<UniversityMember> FindStudentByName(string namePart)
    {
        return _members
            .Where(s => s.FullName.Contains(namePart, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public List<Student> GetExcellentStudents() => _members.OfType<Student>().Where(s => s.IsExcellent()).ToList();
    public List<Student> GetFailingStudents() => _members.OfType<Student>().Where(s => s.IsFailing()).ToList();
    public List<Student> GetAllStudents() => _members.OfType<Student>().ToList();

    // --- PR #2 Specific Methods ---

    public void AssignStudentToPort(Student s, int row, int col, PortMatrix matrix)
    {
        // Remove from old port if assigned
        if (s.AssignedPortRow != -1)
        {
            var oldPort = matrix.GetPort(s.AssignedPortRow, s.AssignedPortCol);
            oldPort.AssignedStudentId = null;
        }

        matrix.AssignStudent(row, col, s.RecordBookNumber);
        s.AssignedPortRow = row;
        s.AssignedPortCol = col;
        Console.WriteLine($"  ✓ Студент {s.FullName} закріплений за місцем [{row},{col}].");
    }

    public List<Student> GetStudentsByPortStatus(bool isOpen, PortMatrix matrix)
    {
        var result = new List<Student>();
        foreach (var s in _members.OfType<Student>())
        {
            if (s.AssignedPortRow != -1)
            {
                var port = matrix.GetPort(s.AssignedPortRow, s.AssignedPortCol);
                if (port.IsOpen == isOpen)
                    result.Add(s);
            }
        }
        return result;
    }

    public void SimulateLabWork(Student s, int labNumber, byte grade, PortMatrix matrix)
    {
        if (s.AssignedPortRow == -1)
            throw new InvalidOperationException("Студент не закріплений за портом!");

        // 1. Add grade to 1D array
        s.AddLabGrade(labNumber, grade);

        // 2. Write data to port (Simulation)
        var port = matrix.GetPort(s.AssignedPortRow, s.AssignedPortCol);
        if (!port.IsOpen) port.Open();

        byte[] labData = Encoding.UTF8.GetBytes($"LAB_{labNumber}_GRADE_{grade}");
        matrix.WriteToPort(s.AssignedPortRow, s.AssignedPortCol, labData);

        Console.WriteLine($"  🚀 Симуляція: Студент {s.FullName} виконав Лаб №{labNumber} на {grade} балів.");
    }

    public string GenerateMegaReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("╔" + new string('═', 70) + "╗");
        sb.AppendLine("║" + " ГЛОБАЛЬНИЙ ЗВІТ ГРУПИ (StringBuilder Performance Demo)".PadLeft(60) + " ║");
        sb.AppendLine("╠" + new string('═', 70) + "╣");
        
        foreach (var s in _members.OfType<Student>())
        {
            sb.AppendLine($"║ Студент: {s.FullName,-30} | Залікова: {s.RecordBookNumber,-10} ║");
            sb.AppendLine($"║   Середній бал: {s.AverageGrade,6} | Оцінки Лаб: {string.Join(", ", s.LabGrades)} ║");
            if (s.AssignedPortRow != -1)
                sb.AppendLine($"║   Порт: [{s.AssignedPortRow,2},{s.AssignedPortCol,2}] | Середній лаб-бал: {s.GetAverageLabGrade(),5} ║");
            sb.AppendLine("╟" + new string('─', 70) + "╢");
        }

        // Simulating 100+ records for the task requirement
        sb.AppendLine("║" + " АРХІВНІ ЗАПИСИ ПОПЕРЕДНІХ РОКІВ ".PadLeft(50) + " ║");
        for (int i = 1; i <= 100; i++)
        {
            sb.AppendLine($"║ Record #{i:D3}: ARCHIVE_DATA_{Guid.NewGuid().ToString().Substring(0,8)} | STATUS: PROCESSED ║");
        }

        sb.AppendLine("╚" + new string('═', 70) + "╝");
        return sb.ToString();
    }

    // Operator + for merging groups
    public static StudentGroup operator +(StudentGroup g1, StudentGroup g2)
    {
        string newName = $"{g1.GroupName}+{g2.GroupName}";
        var merged = new StudentGroup(newName, g1.Specialty, g1.Course);
        
        foreach (var s in g1._members) 
        {
            if (s is Student student) merged.AddMember((Student)student.Clone());
        }
        foreach (var s in g2._members) 
        {
            if (s is Student student) merged.AddMember((Student)student.Clone());
        }
        
        return merged;
    }

    public void MergeGroups(StudentGroup other)
    {
        foreach (var s in other._members)
        {
            if (s is Student student) AddMember((Student)student.Clone());
        }
    }

    public Student? BestStudent()
    {
        var students = _members.OfType<Student>().ToList();
        if (students.Count == 0) return null;
        
        Student best = students[0];
        foreach (var s in students.Skip(1))
        {
            if (s > best) // Using overloaded > operator
                best = s;
        }
        return best;
    }

    public void ShowGroupStats()
    {
        var sb = new StringBuilder();
        sb.AppendLine("\n  ─── СТАТИСТИКА ГРУПИ ───");
        sb.AppendLine($"  Група: {GroupName} | Спеціальність: {Specialty} | Курс: {Course}");
        sb.AppendLine($"  Членів: {GroupSize}");
        sb.AppendLine($"  Середній бал групи: {AverageGroupGrade}");
        sb.AppendLine($"  Загальна стипендія: {GetTotalScholarship()}");

        int excellent = GetExcellentStudents().Count;
        int failing = GetFailingStudents().Count;
        int studentsCount = _members.OfType<Student>().Count();
        double percentExcellent = studentsCount > 0 ? Math.Round((double)excellent / studentsCount * 100, 1) : 0;

        sb.AppendLine($"  Відмінників: {excellent} ({percentExcellent}%)");
        sb.AppendLine($"  Загроза відрахування: {failing}");
        
        Console.Write(sb);
    }

    public string SearchByNameFragment(string fragment)
    {
        var found = _members.Where(s => s.FullName.Contains(fragment, StringComparison.OrdinalIgnoreCase)).ToList();
        if (found.Count == 0) return "  ⚠ Студентів за фрагментом '" + fragment + "' не знайдено.";

        var sb = new StringBuilder();
        sb.AppendLine($"\n  Результати пошуку за фрагментом '{fragment}':");
        foreach (var s in found)
        {
            sb.AppendLine($"  → {s.GetInfo()}");
        }
        return sb.ToString();
    }

    public string ExportToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("FullName;DateOfBirth;RecordBookNumber;AverageGrade;Email;Status;EnrollmentDate;Notes;Group");
        foreach (var m in _members)
        {
            if (m is Student s)
            {
                sb.AppendLine($"{s.FullName};{s.DateOfBirth:dd.MM.yyyy};{s.RecordBookNumber};{s.AverageGrade};{s.PersonalEmail};{s.Status};{s.EnrollmentDate:dd.MM.yyyy};{s.Notes};{s.Group}");
            }
        }
        return sb.ToString();
    }

    public void ImportStudentsFromText(string rawText)
    {
        string[] lines = rawText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        int count = 0;
        foreach (string line in lines)
        {
            if (line.StartsWith("FullName", StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                string[] parts = line.Split(';');
                if (parts.Length < 4) continue;

                string name = parts[0].Trim();
                DateTime dob = DateTime.ParseExact(parts[1].Trim(), "dd.MM.yyyy", null);
                string record = parts[2].Trim();
                double grade = double.Parse(parts[3].Trim());
                
                string email = parts.Length > 4 && !string.IsNullOrWhiteSpace(parts[4]) ? parts[4].Trim() : "student@example.com";
                DateTime enroll = parts.Length > 6 && !string.IsNullOrWhiteSpace(parts[6]) ? DateTime.ParseExact(parts[6].Trim(), "dd.MM.yyyy", null) : DateTime.Now;

                Student s = new Student(name, dob, record, enroll) 
                { 
                    PersonalEmail = email,
                    Group = this.GroupName 
                };
                s.UpdateAverageGrade(grade);
                
                if (parts.Length > 5 && !string.IsNullOrWhiteSpace(parts[5])) 
                    s.Status = Enum.TryParse<StudentStatus>(parts[5].Trim(), out var res) ? res : StudentStatus.Active;
                
                if (parts.Length > 7) s.Notes = parts[7].Trim();

                AddMember(s);
                count++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ⚠ Помилка при імпорті рядка '{line}': {ex.Message}");
            }
        }
        Console.WriteLine($"  ✓ Завершено імпорт: {count} записів оброблено.");
    }

    public void SaveToFile()
    {
        var data = new GroupData
        {
            GroupName = this.GroupName,
            Specialty = this.Specialty,
            Course = this.Course,
            Students = _members.OfType<Student>().Select(s => new StudentData
            {
                FullName = s.FullName,
                DateOfBirth = s.DateOfBirth,
                RecordBookNumber = s.RecordBookNumber,
                AverageGrade = s.AverageGrade,
                Status = s.Status.ToString(),
                EnrollmentDate = s.EnrollmentDate,
                PersonalEmail = s.PersonalEmail,
                Notes = s.Notes,
                Group = s.Group,
                LabGrades = s.LabGrades,
                AssignedPortRow = s.AssignedPortRow,
                AssignedPortCol = s.AssignedPortCol
            }).ToList()
        };

        string fileName = $"{GroupName}_PR2_data.json";
        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(fileName, json);
        Console.WriteLine($"  ✓ Дані збережено у файл: {fileName}");
    }

    public static StudentGroup? LoadFromFile(string fileName)
    {
        if (!File.Exists(fileName)) return null;
        try
        {
            string json = File.ReadAllText(fileName);
            GroupData? data = JsonSerializer.Deserialize<GroupData>(json);
            if (data == null) return null;

            StudentGroup group = new StudentGroup(data.GroupName, data.Specialty, data.Course);
            foreach (StudentData sd in data.Students)
            {
                Student student = new Student(sd.FullName, sd.DateOfBirth, sd.RecordBookNumber, sd.EnrollmentDate)
                {
                    Group = sd.Group,
                    PersonalEmail = sd.PersonalEmail,
                    Notes = sd.Notes,
                    Status = Enum.Parse<StudentStatus>(sd.Status),
                    AssignedPortRow = sd.AssignedPortRow,
                    AssignedPortCol = sd.AssignedPortCol
                };
                student.UpdateAverageGrade(sd.AverageGrade);
                
                // Load lab grades
                if (sd.LabGrades != null)
                    for (int i = 0; i < Math.Min(10, sd.LabGrades.Length); i++)
                        student.AddLabGrade(i + 1, sd.LabGrades[i]);

                group.AddMember(student);
            }
            return group;
        }
        catch (Exception ex) { Console.WriteLine($"  ⚠ Помилка завантаження: {ex.Message}"); return null; }
    }
    public double GetTotalAreaOfAllShapes()
    {
        double total = 0;
        foreach (var student in _members.OfType<Student>())
        {
            foreach (var shape in student.Shapes)
            {
                total += shape.CalculateArea();
            }
        }
        return total;
    }

    public void DrawAllShapes()
    {
        Console.WriteLine("\n  ─── DRAWING ALL SHAPES OF THE GROUP ───");
        foreach (var student in _members.OfType<Student>())
        {
            if (student.Shapes.Count == 0) continue;
            Console.WriteLine($"  [{student.FullName}]");
            foreach (var shape in student.Shapes)
            {
                shape.Draw();
            }
        }
    }

    public void ResizeAllShapes(double factor)
    {
        Console.WriteLine($"\n  ─── RESIZING ALL SHAPES BY FACTOR {factor} ───");
        foreach (var student in _members.OfType<Student>())
        {
            foreach (var shape in student.Shapes)
            {
                if (shape is IResizable resizable)
                {
                    resizable.Resize(factor);
                }
            }
        }
        Console.WriteLine("  ✓ Done.");
    }

    public void ShowAllShapes()
    {
        Console.WriteLine("\n  ─── ALL SHAPES IN THE GROUP ───");
        foreach (var student in _members.OfType<Student>())
        {
            if (student.Shapes.Count == 0) continue;
            Console.WriteLine($"  [{student.FullName}] projects:");
            foreach (var shape in student.Shapes)
            {
                Console.WriteLine($"    - {shape.GetPrintInfo()}");
            }
        }
    }
}

public class GroupData
{
    public string GroupName { get; set; } = "";
    public string Specialty { get; set; } = "";
    public int Course { get; set; }
    public List<StudentData> Students { get; set; } = new();
}

public class StudentData
{
    public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string RecordBookNumber { get; set; } = "";
    public double AverageGrade { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime EnrollmentDate { get; set; }
    public string PersonalEmail { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Group { get; set; } = "";
    public byte[]? LabGrades { get; set; }
    public int AssignedPortRow { get; set; }
    public int AssignedPortCol { get; set; }
}
