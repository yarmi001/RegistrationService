using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public enum RegistrationStatus
{
    Confirmed,
    Cancelled,
    Waitlist,
    PendingPayment
}

public enum NotificationChannel
{
    Email,
    Sms,
    Push
}


public class EventRegistration
{
    public int Id { get; set; }

    [Required, MaxLength(8)]
    public string Code { get; set; } = string.Empty;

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

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Confirmed;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReminderSentAt { get; set; }

    public NotificationChannel PreferredChannel { get; set; } = NotificationChannel.Email;

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public Attendance? Attendance { get; set; }
    public Payment? Payment { get; set; }
    public ICollection<RegistrationAnswer> Answers { get; set; } = new List<RegistrationAnswer>();
    public ICollection<RegistrationChange> Changes { get; set; } = new List<RegistrationChange>();
}

