using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Services;

namespace Registration.Web.Pages.Categories;

public class EditModel(AppDbContext db, EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int Id { get; set; }
        public int EventId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, int.MaxValue)]
        public int SeatLimit { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        Input = new InputModel { Id = c.Id, EventId = c.EventId, Name = c.Name, SeatLimit = c.SeatLimit };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var c = await db.Categories.FindAsync(Input.Id);
        if (c is null) return NotFound();
        c.Name = Input.Name;
        c.SeatLimit = Input.SeatLimit;
        await events.UpdateCategoryAsync(c);
        return RedirectToPage("Index", new { eventId = c.EventId });
    }
}
