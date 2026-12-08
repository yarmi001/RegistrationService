using Microsoft.EntityFrameworkCore;
using Moq;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Tests.Helpers;

public static class TestDb
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static NotificationDispatcher CreateDispatcher(
        Mock<INotificationSender>? email = null,
        Mock<ISmsSender>? sms = null,
        Mock<IPushSender>? push = null)
    {
        email ??= new Mock<INotificationSender>();
        sms ??= new Mock<ISmsSender>();
        push ??= new Mock<IPushSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        push.Setup(p => p.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        return new NotificationDispatcher(email.Object, sms.Object, push.Object);
    }

    public static Event SeedEvent(AppDbContext db,
        string title = "Demo Conf",
        int capacity = 100,
        DateTime? start = null,
        DateTime? editDeadline = null,
        string location = "Hall A",
        string type = "Conference")
    {
        var ev = new Event
        {
            Title = title,
            StartDateTime = start ?? DateTime.UtcNow.AddDays(10),
            Location = location,
            Type = type,
            Capacity = capacity,
            EditDeadline = editDeadline ?? DateTime.UtcNow.AddDays(5)
        };
        db.Events.Add(ev);
        db.SaveChanges();
        return ev;
    }

    public static Category SeedCategory(AppDbContext db, Event ev,
        string name = "Standard",
        int seatLimit = 50,
        bool isPaid = false,
        decimal price = 0)
    {
        var cat = new Category
        {
            Name = name,
            SeatLimit = seatLimit,
            IsPaid = isPaid,
            Price = price,
            EventId = ev.Id,
            Event = ev
        };
        db.Categories.Add(cat);
        db.SaveChanges();
        return cat;
    }

    public static EventRegistration NewReg(
        string first = "Ivan",
        string last = "Petrov",
        string email = "ivan@example.com",
        string phone = "+79001234567",
        string org = "Org") =>
        new()
        {
            FirstName = first,
            LastName = last,
            Email = email,
            Phone = phone,
            Organization = org
        };
}
