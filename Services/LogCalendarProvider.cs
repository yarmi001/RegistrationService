using Registration.Web.Domain;

namespace Registration.Web.Services;

public class LogCalendarProvider(ILogger<LogCalendarProvider> logger) : ICalendarProvider
{
    public Task SyncEventAsync(Event ev, string provider)
    {
        logger.LogInformation("Calendar sync ({Provider}): event {Id} '{Title}' at {Start}",
            provider, ev.Id, ev.Title, ev.StartDateTime);
        return Task.CompletedTask;
    }
}
