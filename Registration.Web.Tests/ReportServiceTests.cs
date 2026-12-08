using System.Text;
using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class ReportServiceTests
{
    private static async Task<(ReportService Reports, int EventId)> SeedAsync()
    {
        var db = TestDb.Create();
        var payments = new Mock<IPaymentProvider>();
        payments.Setup(p => p.CreatePaymentAsync(It.IsAny<EventRegistration>(), It.IsAny<decimal>()))
            .ReturnsAsync((EventRegistration r, decimal a) => new Payment
            {
                RegistrationId = r.Id,
                Amount = a,
                Status = PaymentStatus.Pending
            });
        var regs = new RegistrationService(db, TestDb.CreateDispatcher(), payments.Object);
        var ev = TestDb.SeedEvent(db, title: "Report Event");
        var cat = TestDb.SeedCategory(db, ev, name: "Standard");
        var vip = TestDb.SeedCategory(db, ev, name: "VIP", seatLimit: 10);

        var r1 = TestDb.NewReg(email: "a@a.com");
        r1.CategoryId = cat.Id;
        r1.Source = "Web";
        await regs.RegisterAsync(r1, new Dictionary<int, string?>(), null);

        var r2 = TestDb.NewReg(first: "Anna", last: "Sidorova", email: "b@b.com");
        r2.CategoryId = vip.Id;
        r2.Source = "CSV";
        var (saved2, _, _) = await regs.RegisterAsync(r2, new Dictionary<int, string?>(), null);
        await regs.MarkAttendanceAsync(saved2!.Id, "vol");

        return (new ReportService(db), ev.Id);
    }

    [Test]
    public async Task CountByCategoryAsync_CountsConfirmed()
    {
        var (reports, eventId) = await SeedAsync();
        var byCat = await reports.CountByCategoryAsync(eventId);
        Assert.That(byCat["Standard"], Is.EqualTo(1));
        Assert.That(byCat["VIP"], Is.EqualTo(1));
    }

    [Test]
    public async Task CountBySourceAsync_CountsConfirmed()
    {
        var (reports, eventId) = await SeedAsync();
        var bySource = await reports.CountBySourceAsync(eventId);
        Assert.That(bySource["Web"], Is.EqualTo(1));
        Assert.That(bySource["CSV"], Is.EqualTo(1));
    }

    [Test]
    public async Task GetChartDataAsync_ReturnsByDayAndCategory()
    {
        var (reports, eventId) = await SeedAsync();
        var data = await reports.GetChartDataAsync(eventId);
        Assert.That(data, Is.Not.Null);
        var json = System.Text.Json.JsonSerializer.Serialize(data);
        Assert.That(json, Does.Contain("byDay"));
        Assert.That(json, Does.Contain("byCategory"));
    }

    [Test]
    public async Task ExportCsvAsync_ContainsHeadersAndRows()
    {
        var (reports, eventId) = await SeedAsync();
        var bytes = await reports.ExportCsvAsync(eventId);
        var text = Encoding.UTF8.GetString(bytes);
        Assert.That(text, Does.Contain("Code"));
        Assert.That(text, Does.Contain("FirstName"));
        Assert.That(text, Does.Contain("a@a.com"));
    }

    [Test]
    public async Task ExportExcelAsync_ReturnsNonEmptyXlsx()
    {
        var (reports, eventId) = await SeedAsync();
        var bytes = await reports.ExportExcelAsync(eventId);
        Assert.That(bytes.Length, Is.GreaterThan(100));
        // XLSX is a zip: starts with PK
        Assert.That(bytes[0], Is.EqualTo((byte)'P'));
        Assert.That(bytes[1], Is.EqualTo((byte)'K'));
    }

    [Test]
    public async Task ExportPdfAsync_ReturnsNonEmptyPdf()
    {
        var (reports, eventId) = await SeedAsync();
        var bytes = await reports.ExportPdfAsync(eventId);
        Assert.That(bytes.Length, Is.GreaterThan(100));
        Assert.That(Encoding.ASCII.GetString(bytes, 0, 4), Is.EqualTo("%PDF"));
    }

    [Test]
    public async Task GetForBadgesAsync_ReturnsConfirmedOrdered()
    {
        var (reports, eventId) = await SeedAsync();
        var badges = await reports.GetForBadgesAsync(eventId);
        Assert.That(badges.Count, Is.EqualTo(2));
        Assert.That(badges.Select(b => b.LastName), Is.Ordered);
    }
}
