using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class DemoPaymentProvider(AppDbContext db) : IPaymentProvider
{
    public async Task<Payment> CreatePaymentAsync(EventRegistration reg, decimal amount)
    {
        var payment = new Payment
        {
            RegistrationId = reg.Id,
            Amount = amount,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            ProviderRef = $"DEMO-{Guid.NewGuid():N}"[..16]
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        return payment;
    }

    public async Task MarkPaidAsync(Payment payment)
    {
        payment.Status = PaymentStatus.Paid;
        payment.PaidAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task RefundAsync(Payment payment)
    {
        payment.Status = PaymentStatus.Refunded;
        await db.SaveChangesAsync();
    }
}
