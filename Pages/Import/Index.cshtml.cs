using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Registration.Web.Services;
using System.Security.Claims;

namespace Registration.Web.Pages.Import;

public class IndexModel(EventService events, ImportService import) : PageModel
{
    public SelectList EventOptions { get; set; } = null!;

    [BindProperty]
    public int EventId { get; set; }

    [BindProperty]
    public IFormFile? CsvFile { get; set; }

    public ImportResult? Result { get; set; }

    public async Task OnGetAsync()
    {
        EventOptions = new SelectList(await events.GetAllAsync(), "Id", "Title");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        EventOptions = new SelectList(await events.GetAllAsync(), "Id", "Title", EventId);
        if (CsvFile is null || CsvFile.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Choose a CSV file.");
            return Page();
        }

        await using var stream = CsvFile.OpenReadStream();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Result = await import.ImportAsync(stream, EventId, userId);
        return Page();
    }
}
