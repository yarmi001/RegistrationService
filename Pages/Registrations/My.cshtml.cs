using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Registrations;

public class MyModel(RegistrationService registrations) : PageModel
{
    public List<EventRegistration> Items { get; set; } = [];

    public async Task OnGetAsync()
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        Items = await registrations.GetByUserAsync(uid);
    }
}
