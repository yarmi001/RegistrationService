using System.Text;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Tests;

[TestFixture]
public class IcsCalendarServiceTests
{
    private readonly IcsCalendarService _sut = new();

    [Test]
    public void Build_ContainsCalendarAndEventBlocks()
    {
        var ev = new Event
        {
            Id = 42,
            Title = "Meetup",
            Location = "Room 1",
            Type = "Workshop",
            StartDateTime = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc),
            Capacity = 10,
            EditDeadline = DateTime.UtcNow
        };

        var ics = Encoding.UTF8.GetString(_sut.Build(ev));

        Assert.That(ics, Does.Contain("BEGIN:VCALENDAR"));
        Assert.That(ics, Does.Contain("END:VCALENDAR"));
        Assert.That(ics, Does.Contain("BEGIN:VEVENT"));
        Assert.That(ics, Does.Contain("END:VEVENT"));
        Assert.That(ics, Does.Contain("UID:event-42@registration.web"));
        Assert.That(ics, Does.Contain("SUMMARY:Meetup"));
        Assert.That(ics, Does.Contain("LOCATION:Room 1"));
        Assert.That(ics, Does.Contain("DESCRIPTION:Workshop"));
        Assert.That(ics, Does.Contain("DTSTART:20260601T100000Z"));
        Assert.That(ics, Does.Contain("DTEND:20260601T120000Z")); // default 2h
        Assert.That(ics, Does.Contain("\r\n"));
    }

    [Test]
    public void Build_UsesCustomDuration()
    {
        var ev = new Event
        {
            Id = 1,
            Title = "T",
            Location = "L",
            Type = "X",
            StartDateTime = new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc),
            Capacity = 1,
            EditDeadline = DateTime.UtcNow
        };

        var ics = Encoding.UTF8.GetString(_sut.Build(ev, TimeSpan.FromHours(3)));
        Assert.That(ics, Does.Contain("DTEND:20260101T110000Z"));
    }

    [Test]
    public void Build_EscapesSpecialCharacters()
    {
        var ev = new Event
        {
            Id = 7,
            Title = "A;B,C\\D",
            Location = "Line1\nLine2",
            Type = "T",
            StartDateTime = DateTime.UtcNow,
            Capacity = 1,
            EditDeadline = DateTime.UtcNow
        };

        var ics = Encoding.UTF8.GetString(_sut.Build(ev));
        Assert.That(ics, Does.Contain("SUMMARY:A\\;B\\,C\\\\D"));
        Assert.That(ics, Does.Contain("LOCATION:Line1\\nLine2"));
    }
}
