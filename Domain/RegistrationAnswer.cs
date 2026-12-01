using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public class RegistrationAnswer
{
    public int Id { get; set; }

    [MaxLength(1000)]
    public string? Value { get; set; }

    public int RegistrationId { get; set; }
    public EventRegistration Registration { get; set; } = null!;

    public int EventQuestionId { get; set; }
    public EventQuestion EventQuestion { get; set; } = null!;
}
