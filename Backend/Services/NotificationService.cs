using SptmBackend.Models;

namespace SptmBackend.Services;

public class NotificationMessage
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty; // OverdueAlert, QAReady, DefectRework, TaskAssigned
    public string RecipientRole { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
}

/// <summary>
/// Centralized notification & automated alert engine (UML Dependency target).
/// Includes idempotency deduplication key to prevent duplicate overdue alerts on refresh (Fixes Jira BUG-1 / SPTM-13).
/// </summary>
public class NotificationService
{
    private readonly HashSet<string> _dispatchedOverdueKeys = new();

    public bool SendOverdueAlert(TaskItem task, List<NotificationMessage> store)
    {
        string dedupKey = $"OVERDUE-{task.TaskId}-{DateTime.UtcNow:yyyy-MM-dd}";
        if (_dispatchedOverdueKeys.Contains(dedupKey) ||
            store.Any(n => n.Category == "OverdueAlert" && n.Subject.Contains($"#{task.TaskId}") && n.CreatedAt.StartsWith(DateTime.UtcNow.ToString("yyyy-MM-dd"))))
        {
            _dispatchedOverdueKeys.Add(dedupKey);
            return false; // Idempotent guard prevents duplicate emails on page refresh (SPTM-13 fix)
        }

        _dispatchedOverdueKeys.Add(dedupKey);
        store.Insert(0, new NotificationMessage
        {
            Id = store.Count + 1,
            Category = "OverdueAlert",
            RecipientRole = "ProjectManager",
            Subject = $"[OR1 OVERDUE ALERT] Task #{task.TaskId}: {task.Title}",
            Body = $"Task '{task.Title}' (Priority: {task.Priority}, Due: {task.DueDate}) assigned to {task.AssignedEmployeeName} violated SLA deadline."
        });
        return true;
    }

    public bool DispatchQAReadyAlert(TaskItem task, List<NotificationMessage> store)
    {
        store.Insert(0, new NotificationMessage
        {
            Id = store.Count + 1,
            Category = "QAReady",
            RecipientRole = "QATester",
            Subject = $"[QA STAGING QUEUE] Build Ready for Task #{task.TaskId}",
            Body = $"Branch '{task.BranchName}' for '{task.Title}' transitioned to Ready for QA and awaits staging verification."
        });
        return true;
    }

    public bool NotifyDeveloperDefect(TaskItem task, Defect defect, List<NotificationMessage> store)
    {
        store.Insert(0, new NotificationMessage
        {
            Id = store.Count + 1,
            Category = "DefectRework",
            RecipientRole = "Developer",
            Subject = $"[QA DEFECT #{defect.BugId}] Reopened Task #{task.TaskId} ({defect.Severity})",
            Body = $"Build failed QA validation. Task '{task.Title}' returned to In Progress. Steps: {defect.StepsToReproduce}"
        });
        return true;
    }

    public bool NotifyTaskAssigned(TaskItem task, List<NotificationMessage> store)
    {
        store.Insert(0, new NotificationMessage
        {
            Id = store.Count + 1,
            Category = "TaskAssigned",
            RecipientRole = "Developer",
            Subject = $"[NEW ASSIGNMENT] Task #{task.TaskId}: {task.Title}",
            Body = $"Assigned to {task.AssignedEmployeeName} on branch '{task.BranchName}' (Priority: {task.Priority}, Due: {task.DueDate})."
        });
        return true;
    }
}
