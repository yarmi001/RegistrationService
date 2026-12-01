using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Categories;

public class CreateModel(EventService events) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int EventId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, int.MaxValue)]
        public int SeatLimit { get; set; }

        public bool IsPaid { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }
    }


    public IActionResult OnGet(int eventId)
    {
        Input.EventId = eventId;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        await events.AddCategoryAsync(new Category
        {
            EventId = Input.EventId,
            Name = Input.Name,
            SeatLimit = Input.SeatLimit,
            IsPaid = Input.IsPaid,
            Price = Input.Price
        });

        return RedirectToPage("Index", new { eventId = Input.EventId });
    }
}
