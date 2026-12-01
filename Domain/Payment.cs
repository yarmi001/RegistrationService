using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public enum PaymentStatus
{
    Pending,
    Paid,
    Failed,
    Refunded
}

public class Payment
{
    public int Id { get; set; }

    public int RegistrationId { get; set; }
    public EventRegistration Registration { get; set; } = null!;

    public decimal Amount { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }

    [MaxLength(100)]
    public string? ProviderRef { get; set; }
}
