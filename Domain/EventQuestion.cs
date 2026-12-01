using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public enum QuestionType
{
    Text,
    Choice,
    Bool
}

public class EventQuestion
{
    public int Id { get; set; }

    [Required, MaxLength(300)]
    public string Text { get; set; } = string.Empty;

    public QuestionType Type { get; set; }

    [MaxLength(1000)]
    public string? Choices { get; set; }

    public bool IsRequired { get; set; }

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public ICollection<RegistrationAnswer> Answers { get; set; } = new List<RegistrationAnswer>();
}
