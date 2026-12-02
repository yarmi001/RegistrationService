using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Attendance;

public class IndexModel(RegistrationService registrations) : PageModel
{
    [BindProperty]
    public string Query { get; set; } = string.Empty;

    public EventRegistration? Found { get; set; }
    public string? Message { get; set; }

    public void OnGet() { }

    public async Task OnPostSearchAsync()
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            Message = "Введите код или email.";
            return;
        }
        Found = await registrations.FindByCodeOrEmailAsync(Query.Trim());
        if (Found is null) Message = "Не найдено.";
    }

    public async Task<IActionResult> OnPostMarkAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        await registrations.MarkAttendanceAsync(id, userId);
        Found = await registrations.GetByIdAsync(id);
        Message = "Присутствие отмечено.";
        Query = Found?.Code ?? "";
        return Page();
    }
}
