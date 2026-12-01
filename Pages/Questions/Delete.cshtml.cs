using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Questions;

public class DeleteModel(AppDbContext db, EventService events) : PageModel
{
    public EventQuestion? Question { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Question = await db.EventQuestions.FindAsync(id);
        return Question is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var q = await db.EventQuestions.FindAsync(id);
        if (q is null) return NotFound();
        var eventId = q.EventId;
        await events.DeleteQuestionAsync(id);
        return RedirectToPage("Index", new { eventId });
    }
}
