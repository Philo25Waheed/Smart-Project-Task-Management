namespace SptmBackend.Models;

/// <summary>
/// Structured QA Defect (Bug) record linked to a TaskItem when staging build validation fails (UC-03, SD-03).
/// </summary>
public class Defect
{
    public int BugId { get; set; }
    public int TaskId { get; set; }
    public string TaskTitle { get; set; } = string.Empty;
    public int ReportedById { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public string Severity { get; set; } = "Major"; // Critical, Major, Minor
    public string StepsToReproduce { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public string CreatedAt { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
}
