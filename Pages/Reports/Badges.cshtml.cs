using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Reports;

public class BadgesModel(ReportService reports, EventService events) : PageModel
{
    public Event? Event { get; set; }
    public List<EventRegistration> Items { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int eventId)
    {
        Event = await events.GetByIdAsync(eventId);
        if (Event is null) return NotFound();
        Items = await reports.GetForBadgesAsync(eventId);
        return Page();
    }
}
