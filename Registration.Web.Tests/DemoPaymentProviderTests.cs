using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class DemoPaymentProviderTests
{
    [Test]
    public async Task CreatePaymentAsync_CreatesPendingPayment()
    {
        await using var db = TestDb.Create();
        var provider = new DemoPaymentProvider(db);
        var reg = TestDb.NewReg();
        reg.Code = "ABCD1234";
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        reg.EventId = ev.Id;
        reg.CategoryId = cat.Id;
        db.Registrations.Add(reg);
        await db.SaveChangesAsync();

        var payment = await provider.CreatePaymentAsync(reg, 1500m);

        Assert.That(payment.Amount, Is.EqualTo(1500m));
        Assert.That(payment.Status, Is.EqualTo(PaymentStatus.Pending));
        Assert.That(payment.RegistrationId, Is.EqualTo(reg.Id));
        Assert.That(payment.ProviderRef, Does.StartWith("DEMO-"));
        Assert.That(payment.ProviderRef!.Length, Is.EqualTo(16));
        Assert.That(db.Payments.Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task MarkPaidAsync_SetsPaidStatusAndPaidAt()
    {
        await using var db = TestDb.Create();
        var provider = new DemoPaymentProvider(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev);
        var reg = TestDb.NewReg();
        reg.Code = "CODE0001";
        reg.EventId = ev.Id;
        reg.CategoryId = cat.Id;
        db.Registrations.Add(reg);
        await db.SaveChangesAsync();

        var payment = await provider.CreatePaymentAsync(reg, 100);
        await provider.MarkPaidAsync(payment);

        Assert.That(payment.Status, Is.EqualTo(PaymentStatus.Paid));
        Assert.That(payment.PaidAt, Is.Not.Null);
    }

    [Test]
    public async Task RefundAsync_SetsRefundedStatus()
    {
        await using var db = TestDb.Create();
        var provider = new DemoPaymentProvider(db);
        var ev = TestDb.SeedEvent(db);
        var cat = TestDb.SeedCategory(db, ev, isPaid: true, price: 50);
        var reg = TestDb.NewReg();
        reg.Code = "CODE0002";
        reg.EventId = ev.Id;
        reg.CategoryId = cat.Id;
        db.Registrations.Add(reg);
        await db.SaveChangesAsync();

        var payment = await provider.CreatePaymentAsync(reg, 50);
        await provider.MarkPaidAsync(payment);
        await provider.RefundAsync(payment);

        Assert.That(payment.Status, Is.EqualTo(PaymentStatus.Refunded));
    }
}
