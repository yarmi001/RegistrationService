using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Registrations;

public class EditModel(RegistrationService registrations, EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public SelectList CategoryOptions { get; set; } = null!;
    public EventRegistration? Item { get; set; }

    public class InputModel
    {
        public int Id { get; set; }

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

        public RegistrationStatus Status { get; set; }

        public NotificationChannel PreferredChannel { get; set; }
    }


    public async Task<IActionResult> OnGetAsync(int id)
    {
        Item = await registrations.GetByIdAsync(id);
        if (Item is null) return NotFound();
        if (!CanEdit(Item)) return Forbid();

        Input = new InputModel
        {
            Id = Item.Id,
            CategoryId = Item.CategoryId,
            FirstName = Item.FirstName,
            LastName = Item.LastName,
            Email = Item.Email,
            Phone = Item.Phone,
            Organization = Item.Organization,
            Status = Item.Status,
            PreferredChannel = Item.PreferredChannel
        };

        var cats = await events.GetCategoriesAsync(Item.EventId);
        CategoryOptions = new SelectList(cats, "Id", "Name", Item.CategoryId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Item = await registrations.GetByIdAsync(Input.Id);
        if (Item is null) return NotFound();
        if (!CanEdit(Item)) return Forbid();

        var cats = await events.GetCategoriesAsync(Item.EventId);
        CategoryOptions = new SelectList(cats, "Id", "Name", Input.CategoryId);

        if (!ModelState.IsValid) return Page();

        if (!User.IsInRole("Admin") && !User.IsInRole("Organizer"))
            Input.Status = Item.Status;

        var updated = new EventRegistration
        {
            FirstName = Input.FirstName,
            LastName = Input.LastName,
            Email = Input.Email,
            Phone = Input.Phone,
            Organization = Input.Organization,
            CategoryId = Input.CategoryId,
            Status = Input.Status,
            PreferredChannel = Input.PreferredChannel
        };


        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var (ok, error) = await registrations.UpdateAsync(Item, updated, userId);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, error!);
            return Page();
        }

        TempData["Message"] = "Сохранено.";
        return RedirectToPage("Details", new { id = Input.Id });
    }

    private bool CanEdit(EventRegistration r)
    {
        if (User.IsInRole("Admin") || User.IsInRole("Organizer")) return true;
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return uid is not null && r.UserId == uid;
    }
}
