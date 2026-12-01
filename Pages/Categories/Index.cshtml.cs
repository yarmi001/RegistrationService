using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Categories;

public class IndexModel(EventService events) : PageModel
{
    public int EventId { get; set; }
    public string EventTitle { get; set; } = "";
    public List<Category> Categories { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int eventId)
    {
        var ev = await events.GetByIdAsync(eventId);
        if (ev is null) return NotFound();
        EventId = eventId;
        EventTitle = ev.Title;
        Categories = ev.Categories.OrderBy(c => c.Name).ToList();
        return Page();
    }
}
