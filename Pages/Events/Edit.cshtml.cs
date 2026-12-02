using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Services;

namespace Registration.Web.Pages.Events;

public class EditModel(EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required, MaxLength(300)]
        public string Location { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Type { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int Capacity { get; set; }

        [Required]
        public DateTime EditDeadline { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var ev = await events.GetByIdAsync(id);
        if (ev is null) return NotFound();
        Input = new InputModel
        {
            Id = ev.Id,
            Title = ev.Title,
            StartDateTime = ev.StartDateTime,
            Location = ev.Location,
            Type = ev.Type,
            Capacity = ev.Capacity,
            EditDeadline = ev.EditDeadline
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var ev = await events.GetByIdAsync(Input.Id);
        if (ev is null) return NotFound();
        ev.Title = Input.Title;
        ev.StartDateTime = Input.StartDateTime;
        ev.Location = Input.Location;
        ev.Type = Input.Type;
        ev.Capacity = Input.Capacity;
        ev.EditDeadline = Input.EditDeadline;
        await events.UpdateAsync(ev);
        TempData["Message"] = "Мероприятие обновлено.";
        return RedirectToPage("Details", new { id = ev.Id });
    }
}
