namespace SptmBackend.Models;

/// <summary>
/// Immutable security audit record capturing every task status transition (FR-02, FR-07, NFR Security).
/// </summary>
public class AuditLog
{
    public int LogId { get; init; }
    public int TaskId { get; init; }
    public string TaskTitle { get; init; } = string.Empty;
    public int ActorId { get; init; }
    public string ActorName { get; init; } = string.Empty;
    public string ActorRole { get; init; } = string.Empty;
    public string OldStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
    public string ActionNote { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
}
