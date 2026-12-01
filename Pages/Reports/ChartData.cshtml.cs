using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Services;

namespace Registration.Web.Pages.Reports;

public class ChartDataModel(ReportService reports) : PageModel
{
    public async Task<IActionResult> OnGetAsync(int eventId)
    {
        var data = await reports.GetChartDataAsync(eventId);
        return new JsonResult(data);
    }
}
