using System;

namespace MaintenanceTracker.WinForms;

public class TechnicianSummaryRow
{
    public string TechName { get; set; } = string.Empty;
    public int Orders { get; set; }
    public double AvgHours { get; set; }
    public double AvgDaysToClose { get; set; }
}

public class CompletionTimeRow
{
    public string TechName { get; set; } = string.Empty;
    public double AvgDaysToClose { get; set; }
}

public class StatusSummaryRow
{
    public string Technician { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class WeeklyLaborRow
{
    public DateTime WeekStart { get; set; }
    public DateTime WeekEnd { get; set; }
    public double TotalHours { get; set; }
}

public class TopPerformerRow
{
    public string TechName { get; set; } = string.Empty;
    public double AvgDaysToClose { get; set; }
    public int CompletedJobs { get; set; }
}

public class OverdueJobRow
{
    public int WorkOrderId { get; set; }
    public string Technician { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public int DaysOpen { get; set; }
}
