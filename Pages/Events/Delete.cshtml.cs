using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Events;

public class DeleteModel(EventService events) : PageModel
{
    public Event? Event { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Event = await events.GetByIdAsync(id);
        return Event is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        await events.DeleteAsync(id);
        TempData["Message"] = "Мероприятие удалено.";
        return RedirectToPage("Index");
    }
}
