namespace SptmBackend.Models;

/// <summary>
/// Represents a software engineering project containing composed TaskItems.
/// UML Relationship: Composition (Project 1 <*>--- 1..* TaskItem) & Derived /ProgressPct.
/// </summary>
public class Project
{
    private int _projId;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private string _deadline = string.Empty;
    private decimal _budget;
    private string _status = "Active";
    private int _managerId;
    private List<TaskItem> _tasks = new();

    public int ProjId { get => _projId; set => _projId = value; }
    public string Title { get => _title; set => _title = value; }
    public string Description { get => _description; set => _description = value; }
    public string Deadline { get => _deadline; set => _deadline = value; }
    public decimal Budget { get => _budget; set => _budget = value; }
    public string Status { get => _status; set => _status = value; }
    public int ManagerId { get => _managerId; set => _managerId = value; }

    /// <summary>
    /// Derived attribute (/progressPct) calculated dynamically from composed tasks.
    /// </summary>
    public double ProgressPct { get; set; }

    public Project() { }

    public Project(int projId, string title, string description, DateTime deadline, decimal budget, int managerId)
    {
        _projId = projId;
        _title = title;
        _description = description;
        _deadline = deadline.ToString("yyyy-MM-dd");
        _budget = budget;
        _managerId = managerId;
    }

    public void AddTask(TaskItem task)
    {
        _tasks.Add(task);
        ProgressPct = CalcProgress(_tasks);
    }

    public double CalcProgress(IEnumerable<TaskItem> projectTasks)
    {
        var list = projectTasks.Where(t => t.ProjId == _projId).ToList();
        if (list.Count == 0) return 0.0;
        ProgressPct = Math.Round(list.Count(t => t.Status == "Done") * 100.0 / list.Count, 1);
        return ProgressPct;
    }
}
