using System.Text;
using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class ImportServiceTests
{
    private static ImportService Create(Data.AppDbContext db)
    {
        var payments = new Mock<IPaymentProvider>();
        payments.Setup(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), It.IsAny<decimal>()))
            .ReturnsAsync((EventRegistration r, decimal a) => new Payment
            {
                RegistrationId = r.Id,
                Amount = a,
                Status = PaymentStatus.Pending
            });
        var regs = new RegistrationService(db, TestDb.CreateDispatcher(), payments.Object);
        return new ImportService(db, regs);
    }

    private static MemoryStream Csv(string content) =>
        new(Encoding.UTF8.GetBytes(content));

    [Test]
    public async Task ImportAsync_ImportsValidRows()
    {
        await using var db = TestDb.Create();
        var sut = Create(db);
        var ev = TestDb.SeedEvent(db);
        TestDb.SeedCategory(db, ev, name: "Standard");

        var csv = """
                  FirstName,LastName,Email,Phone,Organization,Category,Source
                  Ivan,Petrov,ivan@ex.com,+7900,Org,Standard,Partner
                  Anna,Sidorova,anna@ex.com,+7901,Co,standard,
                  """;

        var result = await sut.ImportAsync(Csv(csv), ev.Id, "admin");

        Assert.That(result.SuccessCount, Is.EqualTo(2));
        Assert.That(result.Errors, Is.Empty);
        Assert.That(db.Registrations.Count(), Is.EqualTo(2));
        Assert.That(db.Registrations.Any(r => r.Source == "Partner"), Is.True);
        Assert.That(db.Registrations.Any(r => r.Source == "CSV"), Is.True);
    }

    [Test]
    public async Task ImportAsync_ReportsMissingFields()
    {
        await using var db = TestDb.Create();
        var sut = Create(db);
        var ev = TestDb.SeedEvent(db);
        TestDb.SeedCategory(db, ev, name: "Standard");

        var csv = """
                  FirstName,LastName,Email,Phone,Organization,Category
                  ,Petrov,ivan@ex.com,+7900,Org,Standard
                  """;

        var result = await sut.ImportAsync(Csv(csv), ev.Id, null);

        Assert.That(result.SuccessCount, Is.EqualTo(0));
        Assert.That(result.Errors.Single(), Does.Contain("missing required fields"));
    }

    [Test]
    public async Task ImportAsync_ReportsUnknownCategory()
    {
        await using var db = TestDb.Create();
        var sut = Create(db);
        var ev = TestDb.SeedEvent(db);
        TestDb.SeedCategory(db, ev, name: "Standard");

        var csv = """
                  FirstName,LastName,Email,Phone,Organization,Category
                  Ivan,Petrov,ivan@ex.com,+7900,Org,Unknown
                  """;

        var result = await sut.ImportAsync(Csv(csv), ev.Id, null);

        Assert.That(result.Errors.Single(), Does.Contain("category 'Unknown' not found"));
    }

    [Test]
    public async Task ImportAsync_ReportsRegistrationErrors()
    {
        await using var db = TestDb.Create();
        var sut = Create(db);
        var ev = TestDb.SeedEvent(db, capacity: 1);
        TestDb.SeedCategory(db, ev, name: "Standard", seatLimit: 10);

        var csv = """
                  FirstName,LastName,Email,Phone,Organization,Category
                  Ivan,Petrov,ivan@ex.com,+7900,Org,Standard
                  Anna,Sidorova,anna@ex.com,+7901,Co,Standard
                  """;

        var result = await sut.ImportAsync(Csv(csv), ev.Id, null);

        Assert.That(result.SuccessCount, Is.EqualTo(1));
        Assert.That(result.Errors.Count, Is.EqualTo(1));
        Assert.That(result.Errors[0], Does.Contain("Вместимость"));
    }
}
