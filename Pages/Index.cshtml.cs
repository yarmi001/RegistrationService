using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages;

public class IndexModel(EventService events) : PageModel
{
    public List<Event> Events { get; set; } = [];

    public async Task OnGetAsync()
    {
        Events = await events.GetAllAsync();
    }
}
