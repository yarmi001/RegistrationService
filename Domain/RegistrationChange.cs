using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public class RegistrationChange
{
    public int Id { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    [Required, MaxLength(100)]
    public string FieldName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? OldValue { get; set; }

    [MaxLength(500)]
    public string? NewValue { get; set; }

    public string? ChangedByUserId { get; set; }
    public ApplicationUser? ChangedByUser { get; set; }

    public int RegistrationId { get; set; }
    public EventRegistration Registration { get; set; } = null!;
}
