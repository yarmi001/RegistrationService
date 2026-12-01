using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Registration.Web.Services;

namespace Registration.Web.Pages.Reports;

public class IndexModel(EventService events, ReportService reports) : PageModel
{
    public SelectList EventOptions { get; set; } = null!;

    [BindProperty(SupportsGet = true)]
    public int? EventId { get; set; }

    public Dictionary<string, int> ByCategory { get; set; } = new();
    public Dictionary<string, int> BySource { get; set; } = new();

    public async Task OnGetAsync()
    {
        var all = await events.GetAllAsync();
        EventOptions = new SelectList(all, "Id", "Title", EventId);
        if (EventId.HasValue)
        {
            ByCategory = await reports.CountByCategoryAsync(EventId.Value);
            BySource = await reports.CountBySourceAsync(EventId.Value);
        }
    }

    public async Task<IActionResult> OnGetExportAsync(int eventId)
    {
        var bytes = await reports.ExportCsvAsync(eventId);
        return File(bytes, "text/csv", $"registrations-{eventId}.csv");
    }

    public async Task<IActionResult> OnGetExportExcelAsync(int eventId)
    {
        var bytes = await reports.ExportExcelAsync(eventId);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"registrations-{eventId}.xlsx");
    }

    public async Task<IActionResult> OnGetExportPdfAsync(int eventId)
    {
        var bytes = await reports.ExportPdfAsync(eventId);
        return File(bytes, "application/pdf", $"registrations-{eventId}.pdf");
    }
}
