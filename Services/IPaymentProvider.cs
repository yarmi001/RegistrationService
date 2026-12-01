using Registration.Web.Domain;

namespace Registration.Web.Services;

public interface IPaymentProvider
{
    Task<Payment> CreatePaymentAsync(EventRegistration reg, decimal amount);
    Task MarkPaidAsync(Payment payment);
    Task RefundAsync(Payment payment);
}
