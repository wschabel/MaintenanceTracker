using Microsoft.EntityFrameworkCore;

namespace MaintenanceTracker.WinForms;

public class ReportService
{
    private readonly MaintenanceContext _db;

    public ReportService(MaintenanceContext db)
    {
        _db = db;
    }

    public async Task<List<TechnicianSummaryRow>> GetTechnicianSummaryAsync()
    {
        var technicians = await _db.Technicians
            .Include(t => t.WorkOrders)
            .AsNoTracking()
            .ToListAsync();

        return technicians
            .Select(t =>
            {
                var closed = t.WorkOrders
                    .Where(w => w.Status == "Closed" && w.CompletionDate != null)
                    .ToList();

                return new TechnicianSummaryRow
                {
                    TechName = t.Name,
                    Orders = t.WorkOrders.Count,
                    AvgHours = t.WorkOrders.Count > 0 ? Math.Round(t.WorkOrders.Average(w => w.HoursWorked), 2) : 0,
                    AvgDaysToClose = closed.Count > 0
                        ? Math.Round(closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays), 2)
                        : 0
                };
            })
            .OrderBy(t => t.TechName)
            .ToList();
    }

    public async Task<List<CompletionTimeRow>> GetAverageCompletionTimeAsync()
    {
        var technicians = await _db.Technicians
            .Include(t => t.WorkOrders)
            .AsNoTracking()
            .ToListAsync();

        return technicians
            .Select(t =>
            {
                var closed = t.WorkOrders
                    .Where(w => w.Status == "Closed" && w.CompletionDate != null)
                    .ToList();

                return new CompletionTimeRow
                {
                    TechName = t.Name,
                    AvgDaysToClose = closed.Count > 0
                        ? Math.Round(closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays), 2)
                        : 0
                };
            })
            .OrderBy(t => t.AvgDaysToClose)
            .ToList();
    }

    public async Task<List<StatusSummaryRow>> GetOverallStatusSummaryAsync()
    {
        return await _db.WorkOrders
            .GroupBy(w => w.Status)
            .Select(g => new StatusSummaryRow
            {
                Technician = "All Technicians",
                Status = g.Key,
                Count = g.Count()
            })
            .OrderBy(r => r.Status)
            .ToListAsync();
    }

    public async Task<List<StatusSummaryRow>> GetStatusSummaryPerTechnicianAsync()
    {
        return await _db.WorkOrders
            .Include(w => w.Technician)
            .GroupBy(w => new { Technician = w.Technician!.Name, w.Status })
            .Select(g => new StatusSummaryRow
            {
                Technician = g.Key.Technician,
                Status = g.Key.Status,
                Count = g.Count()
            })
            .OrderBy(r => r.Technician)
            .ThenBy(r => r.Status)
            .ToListAsync();
    }

    public async Task<List<WeeklyLaborRow>> GetWeeklyLaborHoursAsync()
    {
        var orders = await _db.WorkOrders.AsNoTracking().ToListAsync();

        return orders
            .GroupBy(w => StartOfWeek(w.RequestDate))
            .Select(g => new WeeklyLaborRow
            {
                WeekStart = g.Key,
                WeekEnd = g.Key.AddDays(6),
                TotalHours = Math.Round(g.Sum(x => x.HoursWorked), 2)
            })
            .OrderBy(r => r.WeekStart)
            .ToList();
    }

    public async Task<TopPerformerRow?> GetTopPerformerByFastestCompletionAsync()
    {
        var technicians = await _db.Technicians
            .Include(t => t.WorkOrders)
            .AsNoTracking()
            .ToListAsync();

        return technicians
            .Select(t =>
            {
                var closed = t.WorkOrders
                    .Where(w => w.Status == "Closed" && w.CompletionDate != null)
                    .ToList();

                return new TopPerformerRow
                {
                    TechName = t.Name,
                    CompletedJobs = closed.Count,
                    AvgDaysToClose = closed.Count > 0
                        ? Math.Round(closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays), 2)
                        : double.MaxValue
                };
            })
            .Where(t => t.CompletedJobs > 0)
            .OrderBy(t => t.AvgDaysToClose)
            .FirstOrDefault();
    }

    public async Task<TopPerformerRow?> GetTopPerformerByCompletedJobsAsync()
    {
        var technicians = await _db.Technicians
            .Include(t => t.WorkOrders)
            .AsNoTracking()
            .ToListAsync();

        return technicians
            .Select(t =>
            {
                var closed = t.WorkOrders
                    .Where(w => w.Status == "Closed" && w.CompletionDate != null)
                    .ToList();

                return new TopPerformerRow
                {
                    TechName = t.Name,
                    CompletedJobs = closed.Count,
                    AvgDaysToClose = closed.Count > 0
                        ? Math.Round(closed.Average(w => (w.CompletionDate!.Value - w.RequestDate).TotalDays), 2)
                        : 0
                };
            })
            .OrderByDescending(t => t.CompletedJobs)
            .ThenBy(t => t.AvgDaysToClose)
            .FirstOrDefault();
    }

    public async Task<(DateTime WeekStart, DateTime WeekEnd, int CompletedCount)?> GetBusiestCompletionWeekAsync()
    {
        var closedOrders = await _db.WorkOrders
            .Where(w => w.Status == "Closed" && w.CompletionDate != null)
            .AsNoTracking()
            .ToListAsync();

        var result = closedOrders
            .GroupBy(w => StartOfWeek(w.CompletionDate!.Value))
            .Select(g => new
            {
                WeekStart = g.Key,
                WeekEnd = g.Key.AddDays(6),
                CompletedCount = g.Count()
            })
            .OrderByDescending(g => g.CompletedCount)
            .FirstOrDefault();

        if (result == null) return null;
        return (result.WeekStart, result.WeekEnd, result.CompletedCount);
    }

    public async Task<List<OverdueJobRow>> GetOverdueJobsAsync()
    {
        var cutoff = DateTime.Now.AddDays(-7);

        var openOrders = await _db.WorkOrders
            .Include(w => w.Technician)
            .Where(w => w.Status == "Open" && w.RequestDate < cutoff)
            .AsNoTracking()
            .ToListAsync();

        return openOrders
            .Select(w => new OverdueJobRow
            {
                WorkOrderId = w.WorkOrderId,
                Technician = w.Technician?.Name ?? "Unassigned",
                RequestDate = w.RequestDate,
                DaysOpen = (int)(DateTime.Now - w.RequestDate).TotalDays
            })
            .OrderByDescending(w => w.DaysOpen)
            .ToList();
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.Date.AddDays(-diff);
    }
}
