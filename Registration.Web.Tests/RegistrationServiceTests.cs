using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class RegistrationServiceTests
{
    private static RegistrationService CreateSut(
        Data.AppDbContext db,
        Mock<IPaymentProvider>? payments = null,
        NotificationDispatcher? dispatcher = null)
    {
        payments ??= new Mock<IPaymentProvider>();
        payments.Setup(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), It.IsAny<decimal>()))
            .ReturnsAsync((EventRegistration r, decimal amount) => new Payment
            {
                RegistrationId = r.Id,
                Amount = amount,
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                ProviderRef = "TEST"
            });
        dispatcher ??= TestDb.CreateDispatcher();
        return new RegistrationService(db, dispatcher, payments.Object);
    }

    [Test]
    public void GenerateCode_Returns8CharsFromAlphabet()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var code = RegistrationService.GenerateCode();
        Assert.That(code.Length, Is.EqualTo(8));
        Assert.That(code.All(alphabet.Contains), Is.True);
    }

    [Test]
    public void GenerateCode_ProducesVaryingValues()
    {
        var codes = Enumerable.Range(0, 20).Select(_ => RegistrationService.GenerateCode()).ToHashSet();
        Assert.That(codes.Count, Is.GreaterThan(1));
    }

    [Test]
    public async Task RegisterAsync_FreeCategory_ConfirmsAndNotifies()
    {
        await using var db = TestDb.Create();
        var email = new Mock<INotificationSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        var dispatcher = TestDb.CreateDispatcher(email);
        var sut = CreateSut(db, dispatcher: dispatcher);

        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev, isPaid: false);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;

        var (saved, payment, error) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), "u1");

        Assert.That(error, Is.Null);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Status, Is.EqualTo(RegistrationStatus.Confirmed));
        Assert.That(saved.Code.Length, Is.EqualTo(8));
        Assert.That(saved.EventId, Is.EqualTo(ev.Id));
        Assert.That(saved.UserId, Is.EqualTo("u1"));
        Assert.That(saved.Source, Is.EqualTo("Web"));
        Assert.That(payment, Is.Null);
        email.Verify(e => e.SendAsync(reg.Email, "Регистрация подтверждена", It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task RegisterAsync_PaidCategory_PendingPaymentAndCreatesPayment()
    {
        await using var db = TestDb.Create();
        var payments = new Mock<IPaymentProvider>();
        payments.Setup(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), It.IsAny<decimal>()))
            .ReturnsAsync((EventRegistration r, decimal a) => new Payment
            {
                RegistrationId = r.Id,
                Amount = a,
                Status = PaymentStatus.Pending
            });
        var sut = CreateSut(db, payments);

        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev, name: "VIP", isPaid: true, price: 1500);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;

        var (saved, payment, error) = await sut.RegisterAsync(reg, new Dictionary<int, string?>
        {
            [1] = "yes"
        }, null);

        Assert.That(error, Is.Null);
        Assert.That(saved!.Status, Is.EqualTo(RegistrationStatus.PendingPayment));
        Assert.That(payment, Is.Not.Null);
        Assert.That(payment!.Amount, Is.EqualTo(1500m));
        Assert.That(saved.Answers.Count, Is.EqualTo(1));
        payments.Verify(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), 1500m), Times.Once);
    }

    [Test]
    public async Task RegisterAsync_UnknownCategory_ReturnsError()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var reg = TestDb.NewReg();
        reg.CategoryId = 999;

        var (saved, payment, error) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);

        Assert.That(saved, Is.Null);
        Assert.That(payment, Is.Null);
        Assert.That(error, Is.EqualTo("Категория не найдена."));
    }

    [Test]
    public async Task RegisterAsync_CategorySeatLimit_ReturnsError()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db, capacity: 100);
        var cat = TestDb.SeedCategory(db, ev, seatLimit: 1);

        var first = TestDb.NewReg(email: "a@a.com");
        first.CategoryId = cat.Id;
        await sut.RegisterAsync(first, new Dictionary<int, string?>(), null);

        var second = TestDb.NewReg(email: "b@b.com");
        second.CategoryId = cat.Id;
        var (_, _, error) = await sut.RegisterAsync(second, new Dictionary<int, string?>(), null);

        Assert.That(error, Is.EqualTo("Лимит мест в категории исчерпан."));
    }

    [Test]
    public async Task RegisterAsync_EventCapacity_ReturnsError()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db, capacity: 1);
        var cat1 = TestDb.SeedCategory(db, ev, name: "A", seatLimit: 10);
        var cat2 = TestDb.SeedCategory(db, ev, name: "B", seatLimit: 10);

        var first = TestDb.NewReg(email: "a@a.com");
        first.CategoryId = cat1.Id;
        await sut.RegisterAsync(first, new Dictionary<int, string?>(), null);

        var second = TestDb.NewReg(email: "b@b.com");
        second.CategoryId = cat2.Id;
        var (_, _, error) = await sut.RegisterAsync(second, new Dictionary<int, string?>(), null);

        Assert.That(error, Is.EqualTo("Вместимость мероприятия исчерпана."));
    }

    [Test]
    public async Task ConfirmAfterPaymentAsync_SetsConfirmedAndNotifies()
    {
        await using var db = TestDb.Create();
        var email = new Mock<INotificationSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        var sut = CreateSut(db, dispatcher: TestDb.CreateDispatcher(email));

        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev, isPaid: true, price: 100);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);
        saved!.Event = ev;

        await sut.ConfirmAfterPaymentAsync(saved);

        Assert.That(saved.Status, Is.EqualTo(RegistrationStatus.Confirmed));
        email.Verify(e => e.SendAsync(saved.Email, "Регистрация подтверждена", It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task NotifyAllAsync_NotifiesActiveRegsAndAddsChanges()
    {
        await using var db = TestDb.Create();
        var email = new Mock<INotificationSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        var sut = CreateSut(db, dispatcher: TestDb.CreateDispatcher(email));

        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var r1 = TestDb.NewReg(email: "1@a.com");
        r1.CategoryId = cat.Id;
        await sut.RegisterAsync(r1, new Dictionary<int, string?>(), null);

        var cancelled = TestDb.NewReg(email: "2@a.com");
        cancelled.Code = "CANCEL01";
        cancelled.EventId = ev.Id;
        cancelled.CategoryId = cat.Id;
        cancelled.Status = RegistrationStatus.Cancelled;
        db.Registrations.Add(cancelled);
        await db.SaveChangesAsync();

        await sut.NotifyAllAsync(ev.Id, "date changed");

        email.Verify(e => e.SendAsync(It.IsAny<string>(), "Мероприятие изменено", It.IsAny<string>()), Times.Once);
        var updated = await sut.GetByIdAsync(r1.Id);
        Assert.That(updated!.Changes.Any(c => c.NewValue == "date changed"), Is.True);
    }

    [Test]
    public async Task GetByIdAsync_And_FindByCodeOrEmailAsync_Work()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg(email: "find@me.com");
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);

        var byId = await sut.GetByIdAsync(saved!.Id);
        var byCode = await sut.FindByCodeOrEmailAsync(saved.Code);
        var byEmail = await sut.FindByCodeOrEmailAsync("find@me.com");
        var missing = await sut.FindByCodeOrEmailAsync("nope");

        Assert.That(byId, Is.Not.Null);
        Assert.That(byCode!.Id, Is.EqualTo(saved.Id));
        Assert.That(byEmail!.Id, Is.EqualTo(saved.Id));
        Assert.That(missing, Is.Null);
    }

    [Test]
    public async Task QueryAsync_FiltersByEventCategoryStatusAndDates()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);

        var all = await sut.QueryAsync(ev.Id, cat.Id, RegistrationStatus.Confirmed, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1));
        var empty = await sut.QueryAsync(ev.Id, cat.Id, RegistrationStatus.Cancelled, null, null);

        Assert.That(all.Any(r => r.Id == saved!.Id), Is.True);
        Assert.That(empty, Is.Empty);
    }

    [Test]
    public async Task GetByUserAsync_ReturnsUserRegistrations()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        await sut.RegisterAsync(reg, new Dictionary<int, string?>(), "user-x");

        var list = await sut.GetByUserAsync("user-x");
        Assert.That(list.Count, Is.EqualTo(1));
        Assert.That(await sut.GetByUserAsync("other"), Is.Empty);
    }

    [Test]
    public async Task UpdateAsync_TracksChanges()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db, editDeadline: DateTime.UtcNow.AddDays(2));
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), "owner");
        var existing = (await sut.GetByIdAsync(saved!.Id))!;

        var updated = TestDb.NewReg(first: "Petr", last: "Sidorov", email: "p@e.com", phone: "+7111", org: "NewOrg");
        updated.CategoryId = cat.Id;
        updated.Status = RegistrationStatus.Confirmed;
        updated.PreferredChannel = NotificationChannel.Sms;

        var (ok, error) = await sut.UpdateAsync(existing, updated, "admin");

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Null);
        Assert.That(existing.FirstName, Is.EqualTo("Petr"));
        Assert.That(existing.Changes.Any(c => c.FieldName == "FirstName"), Is.True);
        Assert.That(existing.Changes.Any(c => c.FieldName == "PreferredChannel"), Is.True);
    }

    [Test]
    public async Task UpdateAsync_RejectsOwnerAfterDeadline()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db, editDeadline: DateTime.UtcNow.AddDays(-1));
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), "owner");
        var existing = (await sut.GetByIdAsync(saved!.Id))!;

        var updated = TestDb.NewReg(first: "X");
        updated.CategoryId = cat.Id;

        var (ok, error) = await sut.UpdateAsync(existing, updated, "owner");

        Assert.That(ok, Is.False);
        Assert.That(error, Is.EqualTo("Срок редактирования истёк."));
    }

    [Test]
    public async Task UpdateAsync_CategoryChange_ValidatesSeatLimit()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var catA = TestDb.SeedCategory(db, ev, name: "A", seatLimit: 10);
        var catB = TestDb.SeedCategory(db, ev, name: "B", seatLimit: 1);

        var filler = TestDb.NewReg(email: "fill@a.com");
        filler.CategoryId = catB.Id;
        await sut.RegisterAsync(filler, new Dictionary<int, string?>(), null);

        var reg = TestDb.NewReg(email: "me@a.com");
        reg.CategoryId = catA.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);
        var existing = (await sut.GetByIdAsync(saved!.Id))!;

        var updated = TestDb.NewReg(email: "me@a.com");
        updated.CategoryId = catB.Id;

        var (ok, error) = await sut.UpdateAsync(existing, updated, "admin");
        Assert.That(ok, Is.False);
        Assert.That(error, Is.EqualTo("Лимит мест в категории исчерпан."));
    }

    [Test]
    public async Task UpdateAsync_CategoryChange_UnknownCategory()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);
        var existing = (await sut.GetByIdAsync(saved!.Id))!;

        var updated = TestDb.NewReg();
        updated.CategoryId = 9999;

        var (ok, error) = await sut.UpdateAsync(existing, updated, "admin");
        Assert.That(ok, Is.False);
        Assert.That(error, Is.EqualTo("Категория не найдена."));
    }

    [Test]
    public async Task UpdateAsync_SuccessfulCategoryChange()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var catA = TestDb.SeedCategory(db, ev, name: "A");
        var catB = TestDb.SeedCategory(db, ev, name: "B");
        var reg = TestDb.NewReg();
        reg.CategoryId = catA.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);
        var existing = (await sut.GetByIdAsync(saved!.Id))!;

        var updated = TestDb.NewReg();
        updated.CategoryId = catB.Id;

        var (ok, _) = await sut.UpdateAsync(existing, updated, "admin");
        Assert.That(ok, Is.True);
        Assert.That(existing.CategoryId, Is.EqualTo(catB.Id));
        Assert.That(existing.Changes.Any(c => c.FieldName == "CategoryId"), Is.True);
    }

    [Test]
    public async Task MarkAttendanceAsync_CreatesAndUpdatesAttendance()
    {
        await using var db = TestDb.Create();
        var sut = CreateSut(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.CategoryId = cat.Id;
        var (saved, _, _) = await sut.RegisterAsync(reg, new Dictionary<int, string?>(), null);

        await sut.MarkAttendanceAsync(saved!.Id, "volunteer-1");
        var first = await sut.GetByIdAsync(saved.Id);
        Assert.That(first!.Attendance, Is.Not.Null);
        Assert.That(first.Attendance!.MarkedByUserId, Is.EqualTo("volunteer-1"));
        var firstTime = first.Attendance.CheckedInAt;

        await Task.Delay(5);
        await sut.MarkAttendanceAsync(saved.Id, "volunteer-2");
        var second = await sut.GetByIdAsync(saved.Id);
        Assert.That(second!.Attendance!.MarkedByUserId, Is.EqualTo("volunteer-2"));
        Assert.That(second.Attendance.CheckedInAt, Is.GreaterThanOrEqualTo(firstTime));

        await sut.MarkAttendanceAsync(99999, "x"); // no-op
    }
}
