using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;
using Registration.Web.Tests.Helpers;

namespace Registration.Web.Tests;

[TestFixture]
public class NotificationDispatcherTests
{
    [Test]
    public async Task SendAsync_DefaultChannel_UsesEmail()
    {
        var email = new Mock<INotificationSender>();
        var sms = new Mock<ISmsSender>();
        var push = new Mock<IPushSender>();
        email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var dispatcher = new NotificationDispatcher(email.Object, sms.Object, push.Object);
        var reg = TestDb.NewReg();
        reg.PreferredChannel = NotificationChannel.Email;

        await dispatcher.SendAsync(reg, "Subj", "Body");

        email.Verify(e => e.SendAsync(reg.Email, "Subj", "Body"), Times.Once);
        sms.Verify(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        push.Verify(p => p.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SendAsync_SmsChannel_UsesSms()
    {
        var email = new Mock<INotificationSender>();
        var sms = new Mock<ISmsSender>();
        var push = new Mock<IPushSender>();
        sms.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<string>())).Returns(Task.CompletedTask);

        var dispatcher = new NotificationDispatcher(email.Object, sms.Object, push.Object);
        var reg = TestDb.NewReg();
        reg.PreferredChannel = NotificationChannel.Sms;

        await dispatcher.SendAsync(reg, "Subj", "Body");

        sms.Verify(s => s.SendAsync(reg.Phone, "Subj: Body"), Times.Once);
        email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task SendAsync_PushChannel_UsesPush_WithUserId()
    {
        var email = new Mock<INotificationSender>();
        var sms = new Mock<ISmsSender>();
        var push = new Mock<IPushSender>();
        push.Setup(p => p.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var dispatcher = new NotificationDispatcher(email.Object, sms.Object, push.Object);
        var reg = TestDb.NewReg();
        reg.PreferredChannel = NotificationChannel.Push;
        reg.UserId = "user-1";

        await dispatcher.SendAsync(reg, "Title", "Text");

        push.Verify(p => p.SendAsync("user-1", "Title", "Text"), Times.Once);
    }

    [Test]
    public async Task SendAsync_PushChannel_FallsBackToEmail_WhenNoUserId()
    {
        var email = new Mock<INotificationSender>();
        var sms = new Mock<ISmsSender>();
        var push = new Mock<IPushSender>();
        push.Setup(p => p.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        var dispatcher = new NotificationDispatcher(email.Object, sms.Object, push.Object);
        var reg = TestDb.NewReg(email: "fallback@ex.com");
        reg.PreferredChannel = NotificationChannel.Push;
        reg.UserId = null;

        await dispatcher.SendAsync(reg, "Title", "Text");

        push.Verify(p => p.SendAsync("fallback@ex.com", "Title", "Text"), Times.Once);
    }
}
