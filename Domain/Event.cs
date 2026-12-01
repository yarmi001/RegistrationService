using System.ComponentModel.DataAnnotations;

namespace Registration.Web.Domain;

public class Event
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public DateTime StartDateTime { get; set; }

    [Required, MaxLength(300)]
    public string Location { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Type { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Capacity { get; set; }

    public DateTime EditDeadline { get; set; }

    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<EventQuestion> Questions { get; set; } = new List<EventQuestion>();
    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
