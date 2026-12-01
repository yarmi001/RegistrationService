using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Categories;

public class DeleteModel(AppDbContext db, EventService events) : PageModel
{
    public Category? Category { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Category = await db.Categories.FindAsync(id);
        return Category is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        var eventId = c.EventId;
        await events.DeleteCategoryAsync(id);
        return RedirectToPage("Index", new { eventId });
    }
}
