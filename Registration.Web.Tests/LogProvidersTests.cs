using Microsoft.Extensions.Logging;
using Moq;
using Registration.Web.Domain;
using Registration.Web.Services;

namespace Registration.Web.Tests;

[TestFixture]
public class LogProvidersTests
{
    [Test]
    public async Task LogNotificationSender_LogsEmail()
    {
        var logger = new Mock<ILogger<LogNotificationSender>>();
        var sender = new LogNotificationSender(logger.Object);
        await sender.SendAsync("a@b.com", "Hi", "Body");
        logger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => (v.ToString() ?? "").Contains("a@b.com")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Test]
    public async Task LogSmsSender_LogsSms()
    {
        var logger = new Mock<ILogger<LogSmsSender>>();
        var sender = new LogSmsSender(logger.Object);
        await sender.SendAsync("+7900", "msg");
        logger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => (v.ToString() ?? "").Contains("+7900")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Test]
    public async Task LogPushSender_LogsPush()
    {
        var logger = new Mock<ILogger<LogPushSender>>();
        var sender = new LogPushSender(logger.Object);
        await sender.SendAsync("user", "t", "b");
        logger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => (v.ToString() ?? "").Contains("user")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Test]
    public async Task LogCalendarProvider_LogsSync()
    {
        var logger = new Mock<ILogger<LogCalendarProvider>>();
        var provider = new LogCalendarProvider(logger.Object);
        await provider.SyncEventAsync(new Event
        {
            Id = 1,
            Title = "E",
            StartDateTime = DateTime.UtcNow,
            Location = "L",
            Type = "T",
            Capacity = 1,
            EditDeadline = DateTime.UtcNow
        }, "google");

        logger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => (v.ToString() ?? "").Contains("google")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }
}
