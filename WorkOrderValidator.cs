using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaintenanceTracker.WinForms;

public static class WorkOrderValidator
{
    public static void Validate(WorkOrder workOrder)
    {
        if (workOrder.HoursWorked < 0)
            throw new ArgumentException("Hours worked cannot be negative.");

        if (string.IsNullOrWhiteSpace(workOrder.Status))
            throw new ArgumentException("Status is required.");

        if (workOrder.Status != "Open" && workOrder.Status != "Closed")
            throw new ArgumentException("Status must be Open or Closed.");

        if (workOrder.Status == "Open" && workOrder.CompletionDate != null)
            throw new ArgumentException("Open work orders should not have a completion date.");

        if (workOrder.Status == "Closed" && workOrder.CompletionDate == null)
            throw new ArgumentException("Closed work orders must have a completion date.");

        if (workOrder.CompletionDate.HasValue && workOrder.CompletionDate.Value < workOrder.RequestDate)
            throw new ArgumentException("Completion date cannot be earlier than request date.");
    }
}
