using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Questions;

public class IndexModel(EventService events) : PageModel
{
    public int EventId { get; set; }
    public string EventTitle { get; set; } = "";
    public List<EventQuestion> Questions { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int eventId)
    {
        var ev = await events.GetByIdAsync(eventId);
        if (ev is null) return NotFound();
        EventId = eventId;
        EventTitle = ev.Title;
        Questions = ev.Questions.ToList();
        return Page();
    }
}
