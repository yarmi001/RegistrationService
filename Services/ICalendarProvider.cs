using Registration.Web.Domain;

namespace Registration.Web.Services;

public interface ICalendarProvider
{
    Task SyncEventAsync(Event ev, string provider);
}
