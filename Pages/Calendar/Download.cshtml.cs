using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Services;

namespace Registration.Web.Pages.Calendar;

public class DownloadModel(EventService events, IcsCalendarService ics, ICalendarProvider calendar) : PageModel
{
    public async Task<IActionResult> OnGetAsync(int eventId, string? provider = null)
    {
        var ev = await events.GetByIdAsync(eventId);
        if (ev is null) return NotFound();

        if (!string.IsNullOrEmpty(provider))
            await calendar.SyncEventAsync(ev, provider);

        var bytes = ics.Build(ev);
        return File(bytes, "text/calendar", $"{ev.Title.Replace(' ', '_')}.ics");
    }
}
