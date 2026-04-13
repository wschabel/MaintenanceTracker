using System;
using System.ComponentModel.DataAnnotations;

namespace MaintenanceTracker.WinForms;

public class WorkOrder
{
    public int WorkOrderId { get; set; }

    [Required]
    public int TechnicianId { get; set; }

    [Required]
    public DateTime RequestDate { get; set; }

    public DateTime? CompletionDate { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Open";

    [Range(0, double.MaxValue, ErrorMessage = "HoursWorked cannot be negative.")]
    public double HoursWorked { get; set; }

    public Technician? Technician { get; set; }
}
