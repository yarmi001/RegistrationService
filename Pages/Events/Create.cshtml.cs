using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Events;

public class CreateModel(EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public DateTime StartDateTime { get; set; } = DateTime.Now.AddDays(7);

        [Required, MaxLength(300)]
        public string Location { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Type { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int Capacity { get; set; } = 100;

        [Required]
        public DateTime EditDeadline { get; set; } = DateTime.Now.AddDays(5);
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var ev = new Event
        {
            Title = Input.Title,
            StartDateTime = Input.StartDateTime,
            Location = Input.Location,
            Type = Input.Type,
            Capacity = Input.Capacity,
            EditDeadline = Input.EditDeadline
        };
        await events.CreateAsync(ev);
        TempData["Message"] = "Мероприятие создано.";
        return RedirectToPage("Details", new { id = ev.Id });
    }
}
