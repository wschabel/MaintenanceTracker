namespace MaintenanceTracker.WinForms;

public partial class MainForm : Form
{
    private readonly MaintenanceContext _db;
    private readonly ReportService _reports;
    private object? _lastReportData;

    public MainForm()
    {
        InitializeComponent();
        _db = new MaintenanceContext();
        _reports = new ReportService(_db);
    }

    private async void MainForm_Load(object sender, EventArgs e)
    {
        try
        {
            await SeedData.EnsureCreatedAndSeedAsync(_db);
            lblHeader.Text = "Database ready. Choose a report.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Database initialization failed: {ex.Message}", "Startup Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void btnTechSummary_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var data = await _reports.GetTechnicianSummaryAsync();
            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Technician Summary ===";
            lblFooter.Text = $"Total technicians: {data.Count}";
        });
    }

    private async void btnAvgCompletion_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var data = await _reports.GetAverageCompletionTimeAsync();
            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Average Completion Time ===";
            lblFooter.Text = $"Rows shown: {data.Count}";
        });
    }

    private async void btnStatusSummary_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var overall = await _reports.GetOverallStatusSummaryAsync();
            var byTech = await _reports.GetStatusSummaryPerTechnicianAsync();
            var data = overall.Concat(byTech).ToList();

            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Work Order Status Summary ===";
            lblFooter.Text = $"Rows shown: {data.Count}";
        });
    }

    private async void btnWeeklyHours_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var data = await _reports.GetWeeklyLaborHoursAsync();
            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Weekly Labor Hours ===";
            lblFooter.Text = $"Total weeks: {data.Count} | Total labor hours: {data.Sum(x => x.TotalHours):0.##}";
        });
    }

    private async void btnTopPerformer_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var top = await _reports.GetTopPerformerByFastestCompletionAsync();
            if (top == null)
            {
                dgvReports.DataSource = null;
                lblHeader.Text = "=== Top Performer ===";
                lblFooter.Text = "No closed work orders found.";
                _lastReportData = null;
                return;
            }

            var data = new List<TopPerformerRow> { top };
            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Top Performer ===";
            lblFooter.Text = $"Top Performer: {top.TechName} ({top.AvgDaysToClose:0.##} days average)";
        });
    }

    private async void btnBonus_Click(object sender, EventArgs e)
    {
        await LoadReportAsync(async () =>
        {
            var data = await _reports.GetOverdueJobsAsync();
            _lastReportData = data;
            dgvReports.DataSource = data;
            lblHeader.Text = "=== Bonus: Overdue Jobs ===";

            var busiestWeek = await _reports.GetBusiestCompletionWeekAsync();
            lblFooter.Text = busiestWeek == null
                ? $"Overdue jobs found: {data.Count}"
                : $"Overdue jobs: {data.Count} | Busiest completed week: {busiestWeek.Value.WeekStart:d} - {busiestWeek.Value.WeekEnd:d} ({busiestWeek.Value.CompletedCount} jobs)";
        });
    }

    private void btnExportCsv_Click(object sender, EventArgs e)
    {
        try
        {
            if (_lastReportData == null)
            {
                MessageBox.Show("Run a report before exporting.", "Nothing to Export",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "MaintenanceReport.csv"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            switch (_lastReportData)
            {
                case List<TechnicianSummaryRow> a:
                    CsvExporter.Export(a, dialog.FileName);
                    break;
                case List<CompletionTimeRow> b:
                    CsvExporter.Export(b, dialog.FileName);
                    break;
                case List<StatusSummaryRow> c:
                    CsvExporter.Export(c, dialog.FileName);
                    break;
                case List<WeeklyLaborRow> d:
                    CsvExporter.Export(d, dialog.FileName);
                    break;
                case List<TopPerformerRow> e2:
                    CsvExporter.Export(e2, dialog.FileName);
                    break;
                case List<OverdueJobRow> f:
                    CsvExporter.Export(f, dialog.FileName);
                    break;
                default:
                    MessageBox.Show("This report type is not supported for export.", "Export Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
            }

            MessageBox.Show("Report exported successfully.", "Export Complete",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Export Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static async Task LoadReportAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to generate report: {ex.Message}", "Report Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _db.Dispose();
        base.OnFormClosed(e);
    }
}
