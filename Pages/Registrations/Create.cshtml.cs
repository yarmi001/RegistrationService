using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Registrations;

public class CreateModel(EventService events, RegistrationService registrations) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public Event? Event { get; set; }
    public List<EventQuestion> Questions { get; set; } = [];
    public SelectList CategoryOptions { get; set; } = null!;

    [BindProperty]
    public Dictionary<int, string?> Answers { get; set; } = new();

    public class InputModel
    {
        public int EventId { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [Required, MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required, Phone, MaxLength(30)]
        public string Phone { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Organization { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Source { get; set; } = "Web";

        public NotificationChannel PreferredChannel { get; set; } = NotificationChannel.Email;
    }


    public async Task<IActionResult> OnGetAsync(int eventId)
    {
        await LoadAsync(eventId);
        if (Event is null) return NotFound();
        Input.EventId = eventId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync(Input.EventId);
        if (Event is null) return NotFound();

        foreach (var q in Questions.Where(q => q.IsRequired))
        {
            if (!Answers.TryGetValue(q.Id, out var v) || string.IsNullOrWhiteSpace(v))
                ModelState.AddModelError($"Answers[{q.Id}]", "Обязательное поле.");
        }

        if (!ModelState.IsValid) return Page();

        var reg = new EventRegistration
        {
            FirstName = Input.FirstName,
            LastName = Input.LastName,
            Email = Input.Email,
            Phone = Input.Phone,
            Organization = Input.Organization,
            CategoryId = Input.CategoryId,
            Source = string.IsNullOrWhiteSpace(Input.Source) ? "Web" : Input.Source,
            PreferredChannel = Input.PreferredChannel
        };

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var (created, payment, error) = await registrations.RegisterAsync(reg, Answers, userId);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return Page();
        }

        if (payment is not null)
        {
            TempData["Message"] = $"Запись создана. Завершите демо-оплату. Код: {created!.Code}";
            return RedirectToPage("/Payments/Pay", new { id = payment.Id });
        }

        TempData["Message"] = $"Регистрация оформлена. Ваш код: {created!.Code}";
        return RedirectToPage("Details", new { id = created.Id });
    }

    private async Task LoadAsync(int eventId)
    {
        Event = await events.GetByIdAsync(eventId);
        if (Event is null) return;
        Questions = Event.Questions.ToList();
        CategoryOptions = new SelectList(
            Event.Categories.Select(c => new
            {
                c.Id,
                Name = c.IsPaid ? $"{c.Name} — платно {c.Price:0.00} ₽" : c.Name
            }),
            "Id", "Name");
        foreach (var q in Questions)
            Answers.TryAdd(q.Id, null);
    }
}

