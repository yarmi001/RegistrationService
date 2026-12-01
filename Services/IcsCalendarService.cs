using System.Text;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class IcsCalendarService
{
    public byte[] Build(Event ev, TimeSpan? duration = null)
    {
        var dur = duration ?? TimeSpan.FromHours(2);
        var start = ev.StartDateTime.ToUniversalTime();
        var end = start.Add(dur);
        var uid = $"event-{ev.Id}@registration.web";
        var sb = new StringBuilder();
        sb.AppendLine("BEGIN:VCALENDAR");
        sb.AppendLine("VERSION:2.0");
        sb.AppendLine("PRODID:-//Registration.Web//EN");
        sb.AppendLine("CALSCALE:GREGORIAN");
        sb.AppendLine("METHOD:PUBLISH");
        sb.AppendLine("BEGIN:VEVENT");
        sb.AppendLine($"UID:{uid}");
        sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}");
        sb.AppendLine($"DTSTART:{start:yyyyMMdd'T'HHmmss'Z'}");
        sb.AppendLine($"DTEND:{end:yyyyMMdd'T'HHmmss'Z'}");
        sb.AppendLine($"SUMMARY:{Escape(ev.Title)}");
        sb.AppendLine($"LOCATION:{Escape(ev.Location)}");
        sb.AppendLine($"DESCRIPTION:{Escape(ev.Type)}");
        sb.AppendLine("END:VEVENT");
        sb.AppendLine("END:VCALENDAR");
        return Encoding.UTF8.GetBytes(sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n"));
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\n", "\\n");
}
