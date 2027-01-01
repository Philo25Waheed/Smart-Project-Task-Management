namespace SptmBackend.Models;

/// <summary>
/// Represents an organizational department (Management, Development, Design, QA, HR/Admin).
/// UML Relationship: Aggregation (Department 1 <>--- 1..* Employee).
/// </summary>
public class Department
{
    private int _deptId;
    private string _deptName = string.Empty;
    private string _location = string.Empty;
    private readonly List<EmployeeRecord> _employees = new();

    public int DeptId { get => _deptId; set => _deptId = value; }
    public string DeptName { get => _deptName; set => _deptName = value; }
    public string Location { get => _location; set => _location = value; }

    public Department() { }

    public Department(int deptId, string deptName, string location)
    {
        _deptId = deptId;
        _deptName = deptName;
        _location = location;
    }

    public void AddEmployee(EmployeeRecord employee)
    {
        if (_employees.All(e => e.EmpId != employee.EmpId))
        {
            _employees.Add(employee);
        }
    }

    public int GetStaffCount() => _employees.Count;
}
