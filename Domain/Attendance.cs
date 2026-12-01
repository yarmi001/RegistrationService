namespace Registration.Web.Domain;

public class Attendance
{
    public int Id { get; set; }

    public DateTime? CheckedInAt { get; set; }

    public string? MarkedByUserId { get; set; }
    public ApplicationUser? MarkedByUser { get; set; }

    public int RegistrationId { get; set; }
    public EventRegistration Registration { get; set; } = null!;
}
