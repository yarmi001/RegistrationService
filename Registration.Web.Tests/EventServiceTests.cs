using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class EventServiceTests
{
    private static (EventService Sut, RegistrationService Regs) Create(Data.AppDbContext db, Mock<INotificationSender>? email = null)
    {
        var payments = new Mock<IPaymentProvider>();
        payments.Setup(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), It.IsAny<decimal>()))
            .ReturnsAsync((EventRegistration r, decimal a) => new Payment
            {
                RegistrationId = r.Id,
                Amount = a,
                Status = PaymentStatus.Pending
            });
        var dispatcher = TestDb.CreateDispatcher(email);
        var regs = new RegistrationService(db, dispatcher, payments.Object);
        return (new EventService(db, regs), regs);
    }

    [Test]
    public async Task Create_Get_Update_Delete_Event()
    {
        await using var db = TestDb.Create();
        var (sut, _) = Create(db);

        var ev = await sut.CreateAsync(new Event
        {
            Title = "New",
            StartDateTime = DateTime.UtcNow.AddDays(3),
            Location = "Loc",
            Type = "Type",
            Capacity = 20,
            EditDeadline = DateTime.UtcNow.AddDays(1)
        });

        Assert.That(ev.Id, Is.GreaterThan(0));
        Assert.That(await sut.GetByIdAsync(ev.Id), Is.Not.Null);
        Assert.That(await sut.GetAllAsync(), Has.Count.EqualTo(1));

        ev.Title = "Updated";
        await sut.UpdateAsync(ev);
        Assert.That((await sut.GetByIdAsync(ev.Id))!.Title, Is.EqualTo("Updated"));

        await sut.DeleteAsync(ev.Id);
        Assert.That(await sut.GetByIdAsync(ev.Id), Is.Null);

        await sut.DeleteAsync(999); // no-op
        await sut.UpdateAsync(new Event { Id = 999, Title = "x", StartDateTime = DateTime.UtcNow, Location = "l", Type = "t", Capacity = 1, EditDeadline = DateTime.UtcNow });
    }

    [Test]
    public async Task UpdateAsync_Notifies_WhenDateOrLocationChanges()
    {
        await using var db = TestDb.Create();
        var email = new Mock<INotificationSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        var (sut, regs) = Create(db, email);

        var ev = await sut.CreateAsync(new Event
        {
            Title = "Conf",
            StartDateTime = DateTime.UtcNow.AddDays(10),
            Location = "Hall A",
            Type = "Conf",
            Capacity = 50,
            EditDeadline = DateTime.UtcNow.AddDays(5)
        });
        var cat = await sut.AddCategoryAsync(new Category
        {
            Name = "Std",
            SeatLimit = 50,
            EventId = ev.Id
        });
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        await regs.RegisterAsync(reg, new Dictionary<int, string?>(), null);

        ev.Location = "Hall B";
        ev.StartDateTime = ev.StartDateTime.AddHours(2);
        await sut.UpdateAsync(ev);

        email.Verify(e => e.SendAsync(It.IsAny<string>(), "Мероприятие изменено", It.Is<string>(b => b.Contains("location") && b.Contains("start"))), Times.Once);
    }

    [Test]
    public async Task CategoryCrud_Works()
    {
        await using var db = TestDb.Create();
        var (sut, _) = Create(db);
        var ev = TestDb.SeedEvent(db);

        var cat = await sut.AddCategoryAsync(new Category { Name = "VIP", SeatLimit = 5, EventId = ev.Id, IsPaid = true, Price = 100 });
        Assert.That((await sut.GetCategoriesAsync(ev.Id)).Count, Is.EqualTo(1));

        cat.Name = "VIP+";
        await sut.UpdateCategoryAsync(cat);
        Assert.That((await sut.GetCategoriesAsync(ev.Id)).Single().Name, Is.EqualTo("VIP+"));

        await sut.DeleteCategoryAsync(cat.Id);
        Assert.That(await sut.GetCategoriesAsync(ev.Id), Is.Empty);
        await sut.DeleteCategoryAsync(999);
    }

    [Test]
    public async Task QuestionCrud_Works()
    {
        await using var db = TestDb.Create();
        var (sut, _) = Create(db);
        var ev = TestDb.SeedEvent(db);

        var q = await sut.AddQuestionAsync(new EventQuestion
        {
            Text = "Diet?",
            Type = QuestionType.Text,
            IsRequired = true,
            EventId = ev.Id
        });
        Assert.That(await sut.GetQuestionsAsync(ev.Id), Has.Count.EqualTo(1));

        q.Text = "Food?";
        await sut.UpdateQuestionAsync(q);
        Assert.That((await sut.GetQuestionsAsync(ev.Id)).Single().Text, Is.EqualTo("Food?"));

        await sut.DeleteQuestionAsync(q.Id);
        Assert.That(await sut.GetQuestionsAsync(ev.Id), Is.Empty);
        await sut.DeleteQuestionAsync(999);
    }
}
