namespace SptmBackend.Models;

/// <summary>
/// Abstract base class representing any authenticated staff member in the system.
/// UML Inheritance: ProjectManager, Developer, QATester, AdministrativeManager : Employee
/// </summary>
public abstract class Employee
{
    protected int EmpIdValue;
    protected string NameValue = string.Empty;
    protected string EmailValue = string.Empty;
    protected string PasswordHashValue = string.Empty;
    protected string RoleValue = string.Empty;
    protected int DeptIdValue;

    public int EmpId { get => EmpIdValue; set => EmpIdValue = value; }
    public string Name { get => NameValue; set => NameValue = value; }
    public string Email { get => EmailValue; set => EmailValue = value; }
    public string PasswordHash { get => PasswordHashValue; set => PasswordHashValue = value; }
    public string Role { get => RoleValue; set => RoleValue = value; }
    public int DeptId { get => DeptIdValue; set => DeptIdValue = value; }

    public bool Login(string email, string password)
    {
        return string.Equals(EmailValue, email, StringComparison.OrdinalIgnoreCase)
               && PasswordHashValue == password;
    }

    public void Logout()
    {
        // Stateless token/session sign-out hook
    }
}

public class ProjectManager : Employee
{
    private int _managedProjectsCount;
    public int ManagedProjectsCount { get => _managedProjectsCount; set => _managedProjectsCount = value; }

    public ProjectManager() { RoleValue = "ProjectManager"; }

    public Project CreateProject(int projId, string title, string description, DateTime deadline, decimal budget)
    {
        _managedProjectsCount++;
        return new Project(projId, title, description, deadline, budget, EmpIdValue);
    }

    public bool CanAssignTask(Developer dev, IEnumerable<TaskItem> currentTasks)
    {
        return dev.GetActiveTaskCount(currentTasks) < Developer.MaxActiveTasksLimit;
    }

    public double ReviewVelocity(IEnumerable<TaskItem> tasks)
    {
        var list = tasks.ToList();
        if (list.Count == 0) return 0.0;
        return Math.Round(list.Count(t => t.Status == "Done") * 100.0 / list.Count, 1);
    }
}

public class Developer : Employee
{
    public const int MaxActiveTasksLimit = 5;
    private int _maxActiveTasks = MaxActiveTasksLimit;
    private string _specialization = "C# / Backend";

    public int MaxActiveTasks { get => _maxActiveTasks; set => _maxActiveTasks = value; }
    public string Specialization { get => _specialization; set => _specialization = value; }

    public Developer() { RoleValue = "Developer"; }

    public int GetActiveTaskCount(IEnumerable<TaskItem> allTasks)
    {
        return allTasks.Count(t => t.AssignedEmpId == EmpIdValue && t.Status != "Done");
    }

    public void UpdateStatus(TaskItem task, string newStatus)
    {
        task.ChangeStatus(newStatus);
    }

    public ShiftReport SubmitHandover(int reportId, double hoursWorked, string activeBranch, string summaryNotes, bool hasDiscrepancy)
    {
        return new ShiftReport
        {
            ReportId = reportId,
            EmpId = EmpIdValue,
            EmployeeName = NameValue,
            ShiftDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            HoursWorked = hoursWorked,
            ActiveBranch = activeBranch,
            SummaryNotes = summaryNotes,
            HasDiscrepancyFlag = hasDiscrepancy
        };
    }
}

public class QATester : Employee
{
    private string _testingLab = "Staging Lab Berlin-01";
    public string TestingLab { get => _testingLab; set => _testingLab = value; }

    public QATester() { RoleValue = "QATester"; }

    public bool ValidateBuild(TaskItem task, bool buildPassed)
    {
        task.ChangeStatus(buildPassed ? "Done" : "In Progress");
        return buildPassed;
    }

    public Defect LogDefect(int bugId, TaskItem task, string severity, string stepsToReproduce)
    {
        task.ChangeStatus("In Progress");
        return new Defect
        {
            BugId = bugId,
            TaskId = task.TaskId,
            TaskTitle = task.Title,
            ReportedById = EmpIdValue,
            ReporterName = NameValue,
            Severity = severity,
            StepsToReproduce = stepsToReproduce,
            IsResolved = false,
            CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }
}

public class AdministrativeManager : Employee
{
    private string _costCenterCode = "CC-DE-400";
    public string CostCenterCode { get => _costCenterCode; set => _costCenterCode = value; }

    public AdministrativeManager() { RoleValue = "AdminManager"; }

    public decimal CalculateMonthlyCloudSpend(IEnumerable<CloudSubscription> subscriptions)
    {
        return subscriptions.Where(s => s.IsActive).Sum(s => s.MonthlyCostUsd);
    }
}

/// <summary>
/// Flat DTO representation for JSON persistence and polymorphic hydration of Employee subclasses.
/// </summary>
public class EmployeeRecord
{
    public int EmpId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // ProjectManager, Developer, QATester, AdminManager
    public string Specialization { get; set; } = string.Empty;
    public int DeptId { get; set; }

    public Employee ToDomainObject()
    {
        return Role switch
        {
            "ProjectManager" => new ProjectManager
            {
                EmpId = EmpId, Name = Name, Email = Email, PasswordHash = PasswordHash, DeptId = DeptId
            },
            "Developer" => new Developer
            {
                EmpId = EmpId, Name = Name, Email = Email, PasswordHash = PasswordHash, DeptId = DeptId, Specialization = Specialization
            },
            "QATester" => new QATester
            {
                EmpId = EmpId, Name = Name, Email = Email, PasswordHash = PasswordHash, DeptId = DeptId, TestingLab = Specialization
            },
            _ => new AdministrativeManager
            {
                EmpId = EmpId, Name = Name, Email = Email, PasswordHash = PasswordHash, DeptId = DeptId, CostCenterCode = Specialization
            }
        };
    }
}
