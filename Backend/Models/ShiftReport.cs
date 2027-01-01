namespace SptmBackend.Models;

/// <summary>
/// Digital End-of-Shift Handover Report submitted by Back-end Employees (Developers).
/// Supports bilingual (English LTR & Arabic RTL) operational notes.
/// </summary>
public class ShiftReport
{
    private int _reportId;
    private int _empId;
    private string _shiftDate = string.Empty;
    private double _hoursWorked;
    private string _activeBranch = string.Empty;
    private string _summaryNotes = string.Empty;
    private bool _hasDiscrepancyFlag;

    public int ReportId { get => _reportId; set => _reportId = value; }
    public int EmpId { get => _empId; set => _empId = value; }
    public string EmployeeName { get; set; } = string.Empty;
    public string ShiftDate { get => _shiftDate; set => _shiftDate = value; }
    public double HoursWorked { get => _hoursWorked; set => _hoursWorked = value; }
    public string ActiveBranch { get => _activeBranch; set => _activeBranch = value; }
    public string SummaryNotes { get => _summaryNotes; set => _summaryNotes = value; }
    public bool HasDiscrepancyFlag { get => _hasDiscrepancyFlag; set => _hasDiscrepancyFlag = value; }

    public bool HasDiscrepancy()
    {
        return _hasDiscrepancyFlag || _hoursWorked <= 0 || _hoursWorked > 12 || string.IsNullOrWhiteSpace(_activeBranch);
    }
}
