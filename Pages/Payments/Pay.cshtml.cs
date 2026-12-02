using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Pages.Payments;

public class PayModel(
    AppDbContext db,
    IPaymentProvider payments,
    RegistrationService registrations) : PageModel
{
    public Payment? Payment { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Payment = await db.Payments
            .Include(p => p.Registration).ThenInclude(r => r.Event)
            .Include(p => p.Registration).ThenInclude(r => r.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
        return Payment is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostPayAsync(int id)
    {
        Payment = await db.Payments
            .Include(p => p.Registration).ThenInclude(r => r.Event)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (Payment is null) return NotFound();
        if (Payment.Status != PaymentStatus.Pending)
        {
            TempData["Error"] = "Платёж уже обработан.";
            return RedirectToPage(new { id });
        }

        await payments.MarkPaidAsync(Payment);
        await registrations.ConfirmAfterPaymentAsync(Payment.Registration);
        TempData["Message"] = "Демо-оплата прошла успешно. Регистрация подтверждена.";
        return RedirectToPage("/Registrations/Details", new { id = Payment.RegistrationId });
    }

    public async Task<IActionResult> OnPostRefundAsync(int id)
    {
        if (!User.IsInRole("Admin") && !User.IsInRole("Organizer"))
            return Forbid();

        Payment = await db.Payments
            .Include(p => p.Registration)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (Payment is null) return NotFound();

        await payments.RefundAsync(Payment);
        Payment.Registration.Status = RegistrationStatus.Cancelled;
        await db.SaveChangesAsync();
        TempData["Message"] = "Платёж возвращён (демо).";
        return RedirectToPage(new { id });
    }
}

