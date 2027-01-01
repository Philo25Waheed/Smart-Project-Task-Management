namespace SptmBackend.Models;

/// <summary>
/// Represents an engineering task managed across Pending -> In Progress -> Ready for QA -> Done.
/// Implements Decision Table Alert Routing (OR1, OR2, OR3).
/// </summary>
public class TaskItem
{
    private int _taskId;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _status = "Pending";
    private string _priority = "Medium"; // High, Medium, Low
    private string _dueDate = string.Empty;
    private string _branchName = "feature/sptm-task";
    private int _projId;
    private int _assignedEmpId;

    public int TaskId { get => _taskId; set => _taskId = value; }
    public string Title { get => _title; set => _title = value; }
    public string Description { get => _description; set => _description = value; }
    public string Status { get => _status; set => _status = value; }
    public string Priority { get => _priority; set => _priority = value; }
    public string DueDate { get => _dueDate; set => _dueDate = value; }
    public string BranchName { get => _branchName; set => _branchName = value; }
    public int ProjId { get => _projId; set => _projId = value; }
    public int AssignedEmpId { get => _assignedEmpId; set => _assignedEmpId = value; }

    public string AssignedEmployeeName { get; set; } = string.Empty;
    public string ProjectTitle { get; set; } = string.Empty;
    public bool IsOverdueFlag => IsOverdue();
    public string DecisionRule => EvaluateDecisionRule();

    public void ChangeStatus(string newStatus)
    {
        string[] validStates = ["Pending", "In Progress", "Ready for QA", "Done"];
        if (!validStates.Contains(newStatus))
        {
            throw new ArgumentException($"Invalid task status '{newStatus}'.");
        }
        _status = newStatus;
    }

    public bool IsOverdue()
    {
        if (_status == "Done") return false;
        if (DateTime.TryParse(_dueDate, out var parsedDue))
        {
            return parsedDue.Date < DateTime.UtcNow.Date;
        }
        return false;
    }

    /// <summary>
    /// Evaluates Section 06 Decision Table (Don't-Care Consolidated OR1, OR2, OR3):
    /// OR1: Overdue == Y (regardless of Priority/Dependencies) -> Immediate Manager Alert + Critical Checklist Matrix
    /// OR2: Overdue == N AND Priority == High -> Critical Path (Critical Checklist Matrix)
    /// OR3: Overdue == N AND Priority != High -> Standard Pending Workflow
    /// </summary>
    public string EvaluateDecisionRule()
    {
        if (IsOverdue()) return "OR1: Immediate Alert & Critical Matrix";
        if (string.Equals(_priority, "High", StringComparison.OrdinalIgnoreCase) && _status != "Done")
            return "OR2: Critical Path Matrix";
        return "OR3: Standard Workflow";
    }
}
