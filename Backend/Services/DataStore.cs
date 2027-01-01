using System.Text.Json;
using SptmBackend.Models;

namespace SptmBackend.Services;

public class DatabaseSnapshot
{
    public List<Department> Departments { get; set; } = new();
    public List<EmployeeRecord> Employees { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public List<ShiftReport> ShiftReports { get; set; } = new();
    public List<AuditLog> AuditLogs { get; set; } = new();
    public List<Defect> Defects { get; set; } = new();
    public List<CloudSubscription> CloudSubscriptions { get; set; } = new();
    public List<NotificationMessage> Notifications { get; set; } = new();
}

/// <summary>
/// Thread-safe Native C# JSON persistence store modeling the 6 normalized relational entities + notifications.
/// </summary>
public class DataStore
{
    private readonly string _dbFilePath;
    private readonly object _syncLock = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public DatabaseSnapshot Data { get; private set; } = new();

    public DataStore(string dataDir)
    {
        Directory.CreateDirectory(dataDir);
        _dbFilePath = Path.Combine(dataDir, "sptm_db.json");
        LoadOrSeed();
    }

    public object SyncRoot => _syncLock;

    private void LoadOrSeed()
    {
        lock (_syncLock)
        {
            if (File.Exists(_dbFilePath))
            {
                string raw = File.ReadAllText(_dbFilePath);
                var loaded = JsonSerializer.Deserialize<DatabaseSnapshot>(raw, _jsonOptions);
                if (loaded != null && loaded.Employees.Count > 0)
                {
                    Data = loaded;
                    HydrateDerivedFields();
                    return;
                }
            }

            Data = CreateEnterpriseSeed();
            HydrateDerivedFields();
            Save();
        }
    }

    public void HydrateDerivedFields()
    {
        var empMap = Data.Employees.ToDictionary(e => e.EmpId, e => e.Name);
        var projMap = Data.Projects.ToDictionary(p => p.ProjId, p => p.Title);

        foreach (var task in Data.Tasks)
        {
            task.AssignedEmployeeName = empMap.GetValueOrDefault(task.AssignedEmpId, "Unassigned");
            task.ProjectTitle = projMap.GetValueOrDefault(task.ProjId, "General");
        }

        foreach (var proj in Data.Projects)
        {
            proj.CalcProgress(Data.Tasks);
        }

        foreach (var shift in Data.ShiftReports)
        {
            if (string.IsNullOrWhiteSpace(shift.EmployeeName))
                shift.EmployeeName = empMap.GetValueOrDefault(shift.EmpId, "Developer");
        }
    }

    public void Save()
    {
        lock (_syncLock)
        {
            HydrateDerivedFields();
            string json = JsonSerializer.Serialize(Data, _jsonOptions);
            File.WriteAllText(_dbFilePath, json);
        }
    }

    private static DatabaseSnapshot CreateEnterpriseSeed()
    {
        var snapshot = new DatabaseSnapshot
        {
            Departments =
            [
                new Department(1, "Management & PMO", "Munich HQ - Floor 4"),
                new Department(2, "Backend & Core Development", "Berlin Tech Hub - Floor 2"),
                new Department(3, "UI/UX & Product Design", "Berlin Tech Hub - Floor 3"),
                new Department(4, "Quality Assurance & Staging", "Frankfurt Lab - Floor 1"),
                new Department(5, "HR & Cloud Administration", "Munich HQ - Floor 1")
            ],
            Employees =
            [
                new EmployeeRecord { EmpId = 101, Name = "Philopateer Wahed", Email = "pm@sptm.de", PasswordHash = "sptm123", Role = "ProjectManager", Specialization = "Agile Scrum & PMO Lead", DeptId = 1 },
                new EmployeeRecord { EmpId = 102, Name = "Yousef Mohamed", Email = "yousef@sptm.de", PasswordHash = "sptm123", Role = "Developer", Specialization = "C# Backend & REST APIs", DeptId = 2 },
                new EmployeeRecord { EmpId = 103, Name = "Noran Ahmed", Email = "noran@sptm.de", PasswordHash = "sptm123", Role = "Developer", Specialization = "Frontend UI & Bilingual RTL", DeptId = 3 },
                new EmployeeRecord { EmpId = 104, Name = "Hans Mueller", Email = "hans@sptm.de", PasswordHash = "sptm123", Role = "Developer", Specialization = "Distributed Systems (C#)", DeptId = 2 },
                new EmployeeRecord { EmpId = 105, Name = "Shrouk Khalaf", Email = "qa@sptm.de", PasswordHash = "sptm123", Role = "QATester", Specialization = "Staging Lab Frankfurt-01", DeptId = 4 },
                new EmployeeRecord { EmpId = 106, Name = "Kerolos Nady", Email = "admin@sptm.de", PasswordHash = "sptm123", Role = "AdminManager", Specialization = "CC-DE-CLOUD-900", DeptId = 5 }
            ],
            Projects =
            [
                new Project { ProjId = 1, Title = "SPTM Core Enterprise Platform", Description = "Centralized task lifecycle, immutable audit logging, and QA staging synchronization.", Deadline = "2026-12-28", Budget = 48500m, Status = "Active", ManagerId = 101 },
                new Project { ProjId = 2, Title = "Digital Shift Handover & Cloud FinOps", Description = "Automated shift reconciliation engine with AWS/Azure cost governance and RTL support.", Deadline = "2027-01-15", Budget = 32000m, Status = "Active", ManagerId = 101 }
            ],
            Tasks =
            [
                new TaskItem { TaskId = 1001, Title = "Design Normalized Relational Schema & C# Domain Entities", Description = "Implement 6 core entities with referential integrity and OOP inheritance.", Status = "Done", Priority = "High", DueDate = "2026-11-20", BranchName = "feature/sptm-5-schema", ProjId = 1, AssignedEmpId = 102 },
                new TaskItem { TaskId = 1002, Title = "Implement Workload Cap Guard (< 5 Active Tasks)", Description = "Block developer over-allocation with HTTP 409 warning.", Status = "Done", Priority = "High", DueDate = "2026-11-25", BranchName = "feature/sptm-5-workload", ProjId = 1, AssignedEmpId = 102 },
                new TaskItem { TaskId = 1003, Title = "Build Immutable Audit Log Trigger on Status Change", Description = "Capture ActorId, OldStatus, NewStatus, and UTC timestamp on every transition.", Status = "Ready for QA", Priority = "High", DueDate = "2026-12-12", BranchName = "feature/sptm-7-audit", ProjId = 1, AssignedEmpId = 102 },
                new TaskItem { TaskId = 1004, Title = "Bilingual EN/AR RTL Shift Handover Module", Description = "Support Arabic right-to-left shift notes and export alignment (Fixes SPTM-14).", Status = "Ready for QA", Priority = "Medium", DueDate = "2026-12-14", BranchName = "feature/sptm-8-rtl-handover", ProjId = 2, AssignedEmpId = 103 },
                new TaskItem { TaskId = 1005, Title = "Idempotent Overdue Email Alert Dispatcher", Description = "Eliminate duplicate overdue email triggers on page refresh (Fixes SPTM-13).", Status = "In Progress", Priority = "High", DueDate = "2026-12-01", BranchName = "bugfix/sptm-13-idempotent-alert", ProjId = 2, AssignedEmpId = 102 },
                new TaskItem { TaskId = 1006, Title = "AWS & Azure Invoice Cost Reconciliation API", Description = "Aggregate monthly cloud vendor invoices by department.", Status = "Pending", Priority = "Medium", DueDate = "2026-12-18", BranchName = "feature/sptm-12-finops", ProjId = 2, AssignedEmpId = 103 },
                // Give Hans Mueller 5 active tasks so demonstrating the >= 5 Over-Allocation Warning works out-of-the-box!
                new TaskItem { TaskId = 1007, Title = "Legacy Excel Importer Parser", Description = "Migrate historical department task sheets.", Status = "In Progress", Priority = "Low", DueDate = "2026-12-19", BranchName = "feature/excel-import", ProjId = 1, AssignedEmpId = 104 },
                new TaskItem { TaskId = 1008, Title = "SMTP Relay Retry Queue", Description = "Resilient mail delivery with exponential backoff.", Status = "In Progress", Priority = "High", DueDate = "2026-12-03", BranchName = "feature/smtp-retry", ProjId = 2, AssignedEmpId = 104 },
                new TaskItem { TaskId = 1009, Title = "Nightly Database Backup Worker", Description = "Automated encrypted snapshots at 02:00 CET.", Status = "Pending", Priority = "Medium", DueDate = "2026-12-20", BranchName = "feature/db-backup", ProjId = 1, AssignedEmpId = 104 },
                new TaskItem { TaskId = 1010, Title = "RBAC Session Token Validator", Description = "Enforce role boundaries across REST endpoints.", Status = "Ready for QA", Priority = "High", DueDate = "2026-12-10", BranchName = "feature/rbac-guard", ProjId = 1, AssignedEmpId = 104 },
                new TaskItem { TaskId = 1011, Title = "Sprint Velocity Telemetry Aggregator", Description = "Compute real-time completion ratio under 2.0s SLA.", Status = "Pending", Priority = "Low", DueDate = "2026-12-22", BranchName = "feature/velocity-calc", ProjId = 2, AssignedEmpId = 104 }
            ],
            ShiftReports =
            [
                new ShiftReport { ReportId = 501, EmpId = 102, EmployeeName = "Yousef Mohamed", ShiftDate = "2026-12-05", HoursWorked = 8.0, ActiveBranch = "feature/sptm-7-audit", SummaryNotes = "Completed immutable AuditLog repository and pushed build to Frankfurt QA staging queue.", HasDiscrepancyFlag = false },
                new ShiftReport { ReportId = 502, EmpId = 103, EmployeeName = "Noran Ahmed", ShiftDate = "2026-12-05", HoursWorked = 7.5, ActiveBranch = "feature/sptm-8-rtl-handover", SummaryNotes = "تم تفعيل دعم اللغة العربية (RTL) بالكامل في شاشة تسليم الورديات وتصدير التقارير بدون أخطاء محاذاة.", HasDiscrepancyFlag = false },
                new ShiftReport { ReportId = 503, EmpId = 104, EmployeeName = "Hans Mueller", ShiftDate = "2026-12-06", HoursWorked = 9.5, ActiveBranch = "feature/smtp-retry", SummaryNotes = "Investigating overdue SMTP retry timeout on staging server; branch uncommitted changes noted.", HasDiscrepancyFlag = true }
            ],
            AuditLogs =
            [
                new AuditLog { LogId = 9001, TaskId = 1001, TaskTitle = "Design Normalized Relational Schema & C# Domain Entities", ActorId = 102, ActorName = "Yousef Mohamed", ActorRole = "Developer", OldStatus = "In Progress", NewStatus = "Ready for QA", ActionNote = "Submitted to staging", CreatedAt = "2026-11-19 16:20:00" },
                new AuditLog { LogId = 9002, TaskId = 1001, TaskTitle = "Design Normalized Relational Schema & C# Domain Entities", ActorId = 105, ActorName = "Shrouk Khalaf", ActorRole = "QATester", OldStatus = "Ready for QA", NewStatus = "Done", ActionNote = "QA Build Approved", CreatedAt = "2026-11-20 11:05:12" },
                new AuditLog { LogId = 9003, TaskId = 1003, TaskTitle = "Build Immutable Audit Log Trigger on Status Change", ActorId = 102, ActorName = "Yousef Mohamed", ActorRole = "Developer", OldStatus = "In Progress", NewStatus = "Ready for QA", ActionNote = "QA Staging Notification Dispatched", CreatedAt = "2026-12-05 17:45:30" },
                new AuditLog { LogId = 9004, TaskId = 1004, TaskTitle = "Bilingual EN/AR RTL Shift Handover Module", ActorId = 103, ActorName = "Noran Ahmed", ActorRole = "Developer", OldStatus = "In Progress", NewStatus = "Ready for QA", ActionNote = "RTL verified in Chrome & Edge", CreatedAt = "2026-12-06 14:10:05" }
            ],
            Defects =
            [
                new Defect { BugId = 301, TaskId = 1005, TaskTitle = "Idempotent Overdue Email Alert Dispatcher", ReportedById = 105, ReporterName = "Shrouk Khalaf", Severity = "Major", StepsToReproduce = "1. Open overdue high-priority task #1005. 2. Refresh browser F5 twice. 3. Observe duplicate alert entries prior to idempotency key patch.", IsResolved = false, CreatedAt = "2026-12-04 13:22:00" }
            ],
            CloudSubscriptions =
            [
                new CloudSubscription { SubId = 701, Provider = "AWS", ServiceName = "RDS PostgreSQL Multi-AZ & EC2 Cluster (eu-central-1)", InvoiceCode = "INV-AWS-2026-1184", MonthlyCostUsd = 1420.50m, DeptId = 2, RenewalDate = "2027-01-01", IsActive = true },
                new CloudSubscription { SubId = 702, Provider = "Microsoft Azure", ServiceName = "Azure DevOps Pipelines & Staging App Service", InvoiceCode = "INV-AZR-2026-9042", MonthlyCostUsd = 890.00m, DeptId = 4, RenewalDate = "2027-01-01", IsActive = true },
                new CloudSubscription { SubId = 703, Provider = "AWS", ServiceName = "Amazon SES Automated Alerting & S3 Daily Backups", InvoiceCode = "INV-AWS-2026-1209", MonthlyCostUsd = 315.75m, DeptId = 5, RenewalDate = "2027-01-01", IsActive = true }
            ],
            Notifications =
            [
                new NotificationMessage { Id = 1, Category = "QAReady", RecipientRole = "QATester", Subject = "[QA STAGING QUEUE] Build Ready for Task #1004", Body = "Branch 'feature/sptm-8-rtl-handover' transitioned to Ready for QA.", CreatedAt = "2026-12-06 14:10:05" },
                new NotificationMessage { Id = 2, Category = "QAReady", RecipientRole = "QATester", Subject = "[QA STAGING QUEUE] Build Ready for Task #1003", Body = "Branch 'feature/sptm-7-audit' transitioned to Ready for QA.", CreatedAt = "2026-12-05 17:45:30" }
            ]
        };

        return snapshot;
    }
}
