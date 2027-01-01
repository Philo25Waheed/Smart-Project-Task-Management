namespace SptmBackend.Models;

/// <summary>
/// Third-party cloud hosting subscription (AWS / Microsoft Azure) managed by Administrative Manager (FR-08).
/// </summary>
public class CloudSubscription
{
    public int SubId { get; set; }
    public string Provider { get; set; } = "AWS"; // AWS, Microsoft Azure, GCP
    public string ServiceName { get; set; } = string.Empty;
    public string InvoiceCode { get; set; } = string.Empty;
    public decimal MonthlyCostUsd { get; set; }
    public int DeptId { get; set; }
    public string RenewalDate { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
