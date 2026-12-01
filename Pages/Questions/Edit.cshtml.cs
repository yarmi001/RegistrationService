using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Questions;

public class EditModel(AppDbContext db, EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int Id { get; set; }
        public int EventId { get; set; }

        [Required, MaxLength(300)]
        public string Text { get; set; } = string.Empty;

        [Required]
        public QuestionType Type { get; set; }

        [MaxLength(1000)]
        public string? Choices { get; set; }

        public bool IsRequired { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var q = await db.EventQuestions.FindAsync(id);
        if (q is null) return NotFound();
        Input = new InputModel
        {
            Id = q.Id, EventId = q.EventId, Text = q.Text,
            Type = q.Type, Choices = q.Choices, IsRequired = q.IsRequired
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var q = await db.EventQuestions.FindAsync(Input.Id);
        if (q is null) return NotFound();
        q.Text = Input.Text;
        q.Type = Input.Type;
        q.Choices = Input.Choices;
        q.IsRequired = Input.IsRequired;
        await events.UpdateQuestionAsync(q);
        return RedirectToPage("Index", new { eventId = q.EventId });
    }
}
