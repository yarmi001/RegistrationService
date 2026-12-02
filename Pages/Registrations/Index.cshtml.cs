using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Registrations;

public class IndexModel(RegistrationService registrations, EventService events) : PageModel
{
    public List<EventRegistration> Items { get; set; } = [];
    public SelectList EventOptions { get; set; } = null!;
    public SelectList CategoryOptions { get; set; } = null!;

    [BindProperty(SupportsGet = true)]
    public int? EventId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public RegistrationStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    public async Task OnGetAsync()
    {
        var allEvents = await events.GetAllAsync();
        EventOptions = new SelectList(allEvents, "Id", "Title", EventId);

        if (EventId.HasValue)
        {
            var cats = await events.GetCategoriesAsync(EventId.Value);
            CategoryOptions = new SelectList(cats, "Id", "Name", CategoryId);
        }
        else
        {
            CategoryOptions = new SelectList(Enumerable.Empty<Category>(), "Id", "Name");
        }

        Items = await registrations.QueryAsync(EventId, CategoryId, Status, From, To);
    }

    public async Task<IActionResult> OnPostMarkAsync(int id)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
        await registrations.MarkAttendanceAsync(id, userId);
        TempData["Message"] = "Присутствие отмечено.";
        return RedirectToPage(new { EventId, CategoryId, Status, From, To });
    }
}
