namespace Registration.Web.Services;

public class LogPushSender(ILogger<LogPushSender> logger) : IPushSender
{
    public Task SendAsync(string userKey, string title, string body)
    {
        logger.LogInformation("Push to {UserKey}: {Title} — {Body}", userKey, title, body);
        return Task.CompletedTask;
    }
}
