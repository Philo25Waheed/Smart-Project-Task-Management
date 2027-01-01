using System.Text.Json;
using System.Text.RegularExpressions;
using SptmBackend.Models;
using SptmBackend.Services;

namespace SptmBackend.Controllers;

public class SimpleHttpRequest
{
    public string Method { get; init; } = "GET";
    public string Path { get; init; } = "/";
    public Dictionary<string, string> Query { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public string Body { get; init; } = string.Empty;
}

public class SimpleHttpResponse
{
    public int StatusCode { get; set; } = 200;
    public string ContentType { get; set; } = "application/json; charset=utf-8";
    public byte[] BodyBytes { get; set; } = [];
}

/// <summary>
/// Native C# HTTP Controller Layer implementing Auth, TaskController, QAController, and ReportController endpoints.
/// </summary>
public class ApiRouter
{
    private readonly DataStore _store;
    private readonly NotificationService _notifications;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public ApiRouter(DataStore store, NotificationService notifications)
    {
        _store = store;
        _notifications = notifications;
    }

    public SimpleHttpResponse HandleApi(SimpleHttpRequest req)
    {
        if (req.Method == "OPTIONS")
        {
            return new SimpleHttpResponse { StatusCode = 204 };
        }

        string path = req.Path.TrimEnd('/');
        if (string.IsNullOrEmpty(path)) path = "/";
        string method = req.Method.ToUpperInvariant();

        try
        {
            // 1. POST /api/auth/login
            if (method == "POST" && path == "/api/auth/login")
            {
                var body = ReadJson<LoginRequest>(req.Body);
                var empRecord = _store.Data.Employees.FirstOrDefault(e =>
                    string.Equals(e.Email, body?.Email, StringComparison.OrdinalIgnoreCase));

                if (empRecord == null)
                {
                    return Json(401, new { error = "Invalid email or password." });
                }

                var domainEmp = empRecord.ToDomainObject();
                if (!domainEmp.Login(body?.Email ?? "", body?.Password ?? ""))
                {
                    return Json(401, new { error = "Invalid email or password." });
                }

                return Json(200, new
                {
                    message = "Authenticated successfully.",
                    user = new
                    {
                        empRecord.EmpId,
                        empRecord.Name,
                        empRecord.Email,
                        empRecord.Role,
                        empRecord.Specialization,
                        empRecord.DeptId
                    }
                });
            }

            // 2. GET /api/state
            if (method == "GET" && path == "/api/state")
            {
                lock (_store.SyncRoot)
                {
                    _store.HydrateDerivedFields();
                    var developerWorkloads = _store.Data.Employees
                        .Where(e => e.Role == "Developer")
                        .Select(e =>
                        {
                            var dev = (Developer)e.ToDomainObject();
                            int activeCount = dev.GetActiveTaskCount(_store.Data.Tasks);
                            return new
                            {
                                e.EmpId,
                                e.Name,
                                e.Email,
                                e.Specialization,
                                activeTasks = activeCount,
                                maxActiveTasks = Developer.MaxActiveTasksLimit,
                                canAcceptMore = activeCount < Developer.MaxActiveTasksLimit
                            };
                        }).ToList();

                    return Json(200, new
                    {
                        departments = _store.Data.Departments,
                        employees = _store.Data.Employees.Select(e => new { e.EmpId, e.Name, e.Email, e.Role, e.Specialization, e.DeptId }),
                        developerWorkloads,
                        projects = _store.Data.Projects,
                        tasks = _store.Data.Tasks,
                        shiftReports = _store.Data.ShiftReports.OrderByDescending(s => s.ReportId),
                        auditLogs = _store.Data.AuditLogs.OrderByDescending(a => a.LogId),
                        defects = _store.Data.Defects.OrderByDescending(d => d.BugId),
                        cloudSubscriptions = _store.Data.CloudSubscriptions,
                        notifications = _store.Data.Notifications.Take(25)
                    });
                }
            }

            // 3. POST /api/projects (Create Project)
            if (method == "POST" && path == "/api/projects")
            {
                var body = ReadJson<CreateProjectRequest>(req.Body);
                if (body == null || string.IsNullOrWhiteSpace(body.Title))
                {
                    return Json(400, new { error = "Project title is required." });
                }

                lock (_store.SyncRoot)
                {
                    int nextId = _store.Data.Projects.Count == 0 ? 1 : _store.Data.Projects.Max(p => p.ProjId) + 1;
                    var pm = new ProjectManager { EmpId = body.ManagerId > 0 ? body.ManagerId : 101 };
                    DateTime deadline = DateTime.TryParse(body.Deadline, out var d) ? d : DateTime.UtcNow.AddDays(14);
                    var created = pm.CreateProject(nextId, body.Title.Trim(), body.Description?.Trim() ?? "", deadline, body.Budget);
                    _store.Data.Projects.Add(created);
                    _store.Save();
                    return Json(201, new { message = "Project created successfully.", project = created });
                }
            }

            // 4. POST /api/tasks/assign (Matches UC-01 & Sequence Diagram SD-01)
            if (method == "POST" && path == "/api/tasks/assign")
            {
                var body = ReadJson<AssignTaskRequest>(req.Body);
                if (body == null || string.IsNullOrWhiteSpace(body.Title))
                {
                    return Json(400, new { error = "Task title and developer ID are required." });
                }

                lock (_store.SyncRoot)
                {
                    var devRecord = _store.Data.Employees.FirstOrDefault(e => e.EmpId == body.AssignedEmpId && e.Role == "Developer");
                    if (devRecord == null)
                    {
                        return Json(404, new { error = "Selected developer does not exist." });
                    }

                    var developer = (Developer)devRecord.ToDomainObject();
                    int activeCount = developer.GetActiveTaskCount(_store.Data.Tasks);

                    // Enforce strict < 5 active tasks business rule (FR-01, UC-01 3a, SD-01 alt else)
                    if (activeCount >= Developer.MaxActiveTasksLimit)
                    {
                        return Json(409, new
                        {
                            error = $"Over-Allocation Warning: {devRecord.Name} already has {activeCount} active tasks (maximum allowed is < 5). Please select another developer.",
                            activeCount,
                            maxAllowed = Developer.MaxActiveTasksLimit
                        });
                    }

                    int nextTaskId = _store.Data.Tasks.Count == 0 ? 1001 : _store.Data.Tasks.Max(t => t.TaskId) + 1;
                    var newTask = new TaskItem
                    {
                        TaskId = nextTaskId,
                        Title = body.Title.Trim(),
                        Description = body.Description?.Trim() ?? "",
                        Priority = string.IsNullOrWhiteSpace(body.Priority) ? "Medium" : body.Priority,
                        DueDate = string.IsNullOrWhiteSpace(body.DueDate) ? DateTime.UtcNow.AddDays(7).ToString("yyyy-MM-dd") : body.DueDate,
                        BranchName = string.IsNullOrWhiteSpace(body.BranchName) ? $"feature/sptm-task-{nextTaskId}" : body.BranchName.Trim(),
                        Status = "Pending",
                        ProjId = body.ProjId > 0 ? body.ProjId : 1,
                        AssignedEmpId = devRecord.EmpId,
                        AssignedEmployeeName = devRecord.Name
                    };

                    _store.Data.Tasks.Add(newTask);

                    int nextLogId = _store.Data.AuditLogs.Count == 0 ? 9001 : _store.Data.AuditLogs.Max(a => a.LogId) + 1;
                    var actor = _store.Data.Employees.FirstOrDefault(e => e.EmpId == body.ActorId) ?? _store.Data.Employees.First();
                    _store.Data.AuditLogs.Add(new AuditLog
                    {
                        LogId = nextLogId,
                        TaskId = newTask.TaskId,
                        TaskTitle = newTask.Title,
                        ActorId = actor.EmpId,
                        ActorName = actor.Name,
                        ActorRole = actor.Role,
                        OldStatus = "None",
                        NewStatus = "Pending",
                        ActionNote = $"Assigned to {devRecord.Name} (Workload: {activeCount + 1}/5)"
                    });

                    _notifications.NotifyTaskAssigned(newTask, _store.Data.Notifications);
                    _store.Save();

                    return Json(201, new
                    {
                        message = $"Task #{newTask.TaskId} assigned to {devRecord.Name} ({activeCount + 1}/5 active tasks).",
                        task = newTask
                    });
                }
            }

            // 5. PATCH /api/tasks/{id}/status (Matches UC-02 & Sequence Diagram SD-02)
            var statusMatch = Regex.Match(path, @"^/api/tasks/(\d+)/status$");
            if ((method == "PATCH" || method == "POST") && statusMatch.Success)
            {
                int taskId = int.Parse(statusMatch.Groups[1].Value);
                var body = ReadJson<UpdateStatusRequest>(req.Body);
                if (body == null || string.IsNullOrWhiteSpace(body.NewStatus))
                {
                    return Json(400, new { error = "NewStatus is required." });
                }

                lock (_store.SyncRoot)
                {
                    var task = _store.Data.Tasks.FirstOrDefault(t => t.TaskId == taskId);
                    if (task == null)
                    {
                        return Json(404, new { error = $"Task #{taskId} not found." });
                    }

                    string oldStatus = task.Status;
                    task.ChangeStatus(body.NewStatus);

                    var actor = _store.Data.Employees.FirstOrDefault(e => e.EmpId == body.ActorId)
                                ?? _store.Data.Employees.First(e => e.Role == "Developer");

                    string note = !string.IsNullOrWhiteSpace(body.CommitNotes)
                        ? body.CommitNotes.Trim()
                        : (body.NewStatus == "Ready for QA" ? "Auto-dispatched to QA Staging Queue" : "Real-time status transition");

                    int nextLogId = _store.Data.AuditLogs.Count == 0 ? 9001 : _store.Data.AuditLogs.Max(a => a.LogId) + 1;
                    var audit = new AuditLog
                    {
                        LogId = nextLogId,
                        TaskId = task.TaskId,
                        TaskTitle = task.Title,
                        ActorId = actor.EmpId,
                        ActorName = actor.Name,
                        ActorRole = actor.Role,
                        OldStatus = oldStatus,
                        NewStatus = task.Status,
                        ActionNote = note
                    };
                    _store.Data.AuditLogs.Add(audit);

                    bool qaNotified = false;
                    if (task.Status == "Ready for QA")
                    {
                        qaNotified = _notifications.DispatchQAReadyAlert(task, _store.Data.Notifications);
                    }

                    _store.Save();

                    return Json(200, new
                    {
                        message = $"Task #{task.TaskId} updated from '{oldStatus}' to '{task.Status}'. Immutable Audit #{audit.LogId} recorded.",
                        qaNotified,
                        task,
                        audit
                    });
                }
            }

            // 6. POST /api/shifts (Matches FR-05 & Activity Diagram 1 Handover)
            if (method == "POST" && path == "/api/shifts")
            {
                var body = ReadJson<CreateShiftRequest>(req.Body);
                if (body == null || string.IsNullOrWhiteSpace(body.ActiveBranch))
                {
                    return Json(400, new { error = "Active branch and summary notes are required." });
                }

                lock (_store.SyncRoot)
                {
                    var emp = _store.Data.Employees.FirstOrDefault(e => e.EmpId == body.EmpId)
                              ?? _store.Data.Employees.First(e => e.Role == "Developer");
                    var dev = new Developer { EmpId = emp.EmpId, Name = emp.Name };

                    bool branchMatchesRepo = _store.Data.Tasks.Any(t =>
                        string.Equals(t.BranchName, body.ActiveBranch.Trim(), StringComparison.OrdinalIgnoreCase));
                    bool discrepancy = body.HasDiscrepancy || !branchMatchesRepo || body.HoursWorked <= 0 || body.HoursWorked > 12;

                    int nextId = _store.Data.ShiftReports.Count == 0 ? 501 : _store.Data.ShiftReports.Max(s => s.ReportId) + 1;
                    var report = dev.SubmitHandover(nextId, body.HoursWorked, body.ActiveBranch.Trim(), body.SummaryNotes?.Trim() ?? "", discrepancy);
                    _store.Data.ShiftReports.Add(report);
                    _store.Save();

                    return Json(201, new
                    {
                        message = discrepancy
                            ? "Shift handover recorded with repository/hours discrepancy flag for Admin audit."
                            : "Digital End-of-Shift Handover reconciled cleanly.",
                        shiftReport = report
                    });
                }
            }

            // 7. POST /api/qa/validate (Matches UC-03 & Sequence Diagram SD-03)
            if (method == "POST" && path == "/api/qa/validate")
            {
                var body = ReadJson<QAValidateRequest>(req.Body);
                if (body == null)
                {
                    return Json(400, new { error = "Validation payload is required." });
                }

                lock (_store.SyncRoot)
                {
                    var task = _store.Data.Tasks.FirstOrDefault(t => t.TaskId == body.TaskId);
                    if (task == null)
                    {
                        return Json(404, new { error = $"Task #{body.TaskId} not found." });
                    }

                    var qaRecord = _store.Data.Employees.FirstOrDefault(e => e.EmpId == body.ActorId && e.Role == "QATester")
                                   ?? _store.Data.Employees.First(e => e.Role == "QATester");
                    var qaTester = (QATester)qaRecord.ToDomainObject();
                    string oldStatus = task.Status;
                    int nextLogId = _store.Data.AuditLogs.Count == 0 ? 9001 : _store.Data.AuditLogs.Max(a => a.LogId) + 1;

                    if (body.BuildPassed)
                    {
                        qaTester.ValidateBuild(task, true);
                        foreach (var openBug in _store.Data.Defects.Where(d => d.TaskId == task.TaskId && !d.IsResolved))
                        {
                            openBug.IsResolved = true;
                        }

                        var project = _store.Data.Projects.FirstOrDefault(p => p.ProjId == task.ProjId);
                        double updatedPct = project?.CalcProgress(_store.Data.Tasks) ?? 0.0;

                        _store.Data.AuditLogs.Add(new AuditLog
                        {
                            LogId = nextLogId,
                            TaskId = task.TaskId,
                            TaskTitle = task.Title,
                            ActorId = qaRecord.EmpId,
                            ActorName = qaRecord.Name,
                            ActorRole = qaRecord.Role,
                            OldStatus = oldStatus,
                            NewStatus = "Done",
                            ActionNote = $"QA Staging Build Approved (Project Progress: {updatedPct}%)"
                        });

                        _store.Save();
                        return Json(200, new
                        {
                            message = $"Build Approved! Task #{task.TaskId} marked Done. Project progress updated to {updatedPct}%.",
                            updatedProgressPct = updatedPct,
                            task
                        });
                    }
                    else
                    {
                        int nextBugId = _store.Data.Defects.Count == 0 ? 301 : _store.Data.Defects.Max(d => d.BugId) + 1;
                        var defect = qaTester.LogDefect(
                            nextBugId,
                            task,
                            string.IsNullOrWhiteSpace(body.Severity) ? "Major" : body.Severity,
                            string.IsNullOrWhiteSpace(body.StepsToReproduce) ? "Failed staging regression checklist." : body.StepsToReproduce.Trim()
                        );
                        _store.Data.Defects.Add(defect);

                        _store.Data.AuditLogs.Add(new AuditLog
                        {
                            LogId = nextLogId,
                            TaskId = task.TaskId,
                            TaskTitle = task.Title,
                            ActorId = qaRecord.EmpId,
                            ActorName = qaRecord.Name,
                            ActorRole = qaRecord.Role,
                            OldStatus = oldStatus,
                            NewStatus = "In Progress",
                            ActionNote = $"QA Failed -> Logged Defect #{defect.BugId} ({defect.Severity}) & reopened task"
                        });

                        _notifications.NotifyDeveloperDefect(task, defect, _store.Data.Notifications);
                        _store.Save();

                        return Json(200, new
                        {
                            message = $"Defect #{defect.BugId} logged. Task #{task.TaskId} reopened to In Progress and developer alerted.",
                            defect,
                            task
                        });
                    }
                }
            }

            // 8. POST /api/clouds (Matches FR-08 Cloud Vendor Subscription Logging)
            if (method == "POST" && path == "/api/clouds")
            {
                var body = ReadJson<CreateCloudRequest>(req.Body);
                if (body == null || string.IsNullOrWhiteSpace(body.ServiceName))
                {
                    return Json(400, new { error = "Service name and invoice code are required." });
                }

                lock (_store.SyncRoot)
                {
                    int nextSubId = _store.Data.CloudSubscriptions.Count == 0 ? 701 : _store.Data.CloudSubscriptions.Max(c => c.SubId) + 1;
                    var sub = new CloudSubscription
                    {
                        SubId = nextSubId,
                        Provider = string.IsNullOrWhiteSpace(body.Provider) ? "AWS" : body.Provider,
                        ServiceName = body.ServiceName.Trim(),
                        InvoiceCode = string.IsNullOrWhiteSpace(body.InvoiceCode) ? $"INV-{nextSubId}" : body.InvoiceCode.Trim(),
                        MonthlyCostUsd = body.MonthlyCostUsd,
                        DeptId = body.DeptId > 0 ? body.DeptId : 2,
                        RenewalDate = string.IsNullOrWhiteSpace(body.RenewalDate) ? "2027-01-01" : body.RenewalDate,
                        IsActive = true
                    };
                    _store.Data.CloudSubscriptions.Add(sub);
                    _store.Save();

                    return Json(201, new { message = "Cloud vendor subscription logged.", subscription = sub });
                }
            }

            // 9. GET /api/reports/productivity (Matches UC-04, Decision Table OR1-OR3 & Sequence Diagram SD-04)
            if (method == "GET" && path == "/api/reports/productivity")
            {
                req.Query.TryGetValue("deptId", out string? deptParam);
                int filterDeptId = int.TryParse(deptParam, out var parsedDept) ? parsedDept : 0;

                lock (_store.SyncRoot)
                {
                    _store.HydrateDerivedFields();
                    var deptEmpIds = filterDeptId > 0
                        ? _store.Data.Employees.Where(e => e.DeptId == filterDeptId).Select(e => e.EmpId).ToHashSet()
                        : _store.Data.Employees.Select(e => e.EmpId).ToHashSet();

                    var scopedTasks = _store.Data.Tasks.Where(t => deptEmpIds.Contains(t.AssignedEmpId)).ToList();
                    var scopedShifts = _store.Data.ShiftReports.Where(s => deptEmpIds.Contains(s.EmpId)).ToList();
                    var scopedClouds = filterDeptId > 0
                        ? _store.Data.CloudSubscriptions.Where(c => c.DeptId == filterDeptId).ToList()
                        : _store.Data.CloudSubscriptions.ToList();

                    // Loop over overdue tasks and dispatch idempotent OR1 manager alerts (SD-04 loop fragment)
                    int newlyDispatchedAlerts = 0;
                    foreach (var overdueTask in scopedTasks.Where(t => t.IsOverdue()))
                    {
                        if (_notifications.SendOverdueAlert(overdueTask, _store.Data.Notifications))
                        {
                            newlyDispatchedAlerts++;
                        }
                    }

                    if (newlyDispatchedAlerts > 0)
                    {
                        _store.Save();
                    }

                    var adminModel = new AdministrativeManager();
                    decimal totalCloudUsd = adminModel.CalculateMonthlyCloudSpend(scopedClouds);
                    var pmModel = new ProjectManager();
                    double sprintVelocityPct = pmModel.ReviewVelocity(scopedTasks);

                    var criticalMatrix = scopedTasks
                        .Where(t => t.DecisionRule.StartsWith("OR1") || t.DecisionRule.StartsWith("OR2"))
                        .Select(t => new
                        {
                            t.TaskId,
                            t.Title,
                            t.AssignedEmployeeName,
                            t.Priority,
                            t.DueDate,
                            t.Status,
                            rule = t.DecisionRule
                        }).ToList();

                    return Json(200, new
                    {
                        generatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"),
                        filterDeptId,
                        totalTasks = scopedTasks.Count,
                        completedTasks = scopedTasks.Count(t => t.Status == "Done"),
                        overdueTasksCount = scopedTasks.Count(t => t.IsOverdue()),
                        sprintVelocityPct,
                        newlyDispatchedAlerts,
                        totalShiftHours = Math.Round(scopedShifts.Sum(s => s.HoursWorked), 1),
                        shiftDiscrepanciesCount = scopedShifts.Count(s => s.HasDiscrepancy()),
                        totalMonthlyCloudCostUsd = totalCloudUsd,
                        criticalChecklistMatrix = criticalMatrix,
                        shiftReports = scopedShifts.OrderByDescending(s => s.ReportId),
                        cloudSubscriptions = scopedClouds
                    });
                }
            }

            return Json(404, new { error = $"Endpoint '{method} {path}' not found." });
        }
        catch (Exception ex)
        {
            return Json(500, new { error = ex.Message });
        }
    }

    private T? ReadJson<T>(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return default;
        return JsonSerializer.Deserialize<T>(raw, _jsonOptions);
    }

    private SimpleHttpResponse Json(int statusCode, object payload)
    {
        return new SimpleHttpResponse
        {
            StatusCode = statusCode,
            ContentType = "application/json; charset=utf-8",
            BodyBytes = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, _jsonOptions))
        };
    }
}

public record LoginRequest(string Email, string Password);
public record CreateProjectRequest(string Title, string? Description, string? Deadline, decimal Budget, int ManagerId);
public record AssignTaskRequest(string Title, string? Description, string? Priority, string? DueDate, string? BranchName, int ProjId, int AssignedEmpId, int ActorId);
public record UpdateStatusRequest(string NewStatus, int ActorId, string? CommitNotes = null);
public record CreateShiftRequest(int EmpId, double HoursWorked, string ActiveBranch, string? SummaryNotes, bool HasDiscrepancy);
public record QAValidateRequest(int TaskId, bool BuildPassed, string? Severity, string? StepsToReproduce, int ActorId);
public record CreateCloudRequest(string? Provider, string ServiceName, string? InvoiceCode, decimal MonthlyCostUsd, int DeptId, string? RenewalDate);
