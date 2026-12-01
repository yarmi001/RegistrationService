using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Questions;

public class CreateModel(EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int EventId { get; set; }

        [Required, MaxLength(300)]
        public string Text { get; set; } = string.Empty;

        [Required]
        public QuestionType Type { get; set; }

        [MaxLength(1000)]
        public string? Choices { get; set; }

        public bool IsRequired { get; set; }
    }

    public IActionResult OnGet(int eventId)
    {
        Input.EventId = eventId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        await events.AddQuestionAsync(new EventQuestion
        {
            EventId = Input.EventId,
            Text = Input.Text,
            Type = Input.Type,
            Choices = Input.Choices,
            IsRequired = Input.IsRequired
        });
        return RedirectToPage("Index", new { eventId = Input.EventId });
    }
}
