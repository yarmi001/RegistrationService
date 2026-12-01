using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Registrations;

public class DetailsModel(RegistrationService registrations) : PageModel
{
    public EventRegistration? Item { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Item = await registrations.GetByIdAsync(id);
        if (Item is null) return NotFound();

        if (!CanView(Item)) return Forbid();
        return Page();
    }

    private bool CanView(EventRegistration r)
    {
        if (!(User.Identity?.IsAuthenticated ?? false)) return true;
        if (User.IsInRole("Admin") || User.IsInRole("Organizer") || User.IsInRole("Volunteer"))
            return true;
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return uid is not null && r.UserId == uid;
    }
}
