using System.Globalization;
using System.Text;
using CsvHelper;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class ReportService(AppDbContext db)
{
    public async Task<Dictionary<string, int>> CountByCategoryAsync(int eventId)
    {
        return await db.Registrations
            .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.Category.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Name, x => x.Count);
    }

    public async Task<Dictionary<string, int>> CountBySourceAsync(int eventId)
    {
        return await db.Registrations
            .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.Source)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Name, x => x.Count);
    }

    public async Task<byte[]> ExportCsvAsync(int eventId)
    {
        var regs = await db.Registrations
            .Include(r => r.Category)
            .Include(r => r.Attendance)
            .Where(r => r.EventId == eventId)
            .OrderBy(r => r.LastName)
            .ToListAsync();

        using var ms = new MemoryStream();
        await using var writer = new StreamWriter(ms, Encoding.UTF8, leaveOpen: true);
        await using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        csv.WriteField("Code");
        csv.WriteField("FirstName");
        csv.WriteField("LastName");
        csv.WriteField("Email");
        csv.WriteField("Phone");
        csv.WriteField("Organization");
        csv.WriteField("Category");
        csv.WriteField("Source");
        csv.WriteField("Status");
        csv.WriteField("RegisteredAt");
        csv.WriteField("CheckedIn");
        await csv.NextRecordAsync();

        foreach (var r in regs)
        {
            csv.WriteField(r.Code);
            csv.WriteField(r.FirstName);
            csv.WriteField(r.LastName);
            csv.WriteField(r.Email);
            csv.WriteField(r.Phone);
            csv.WriteField(r.Organization);
            csv.WriteField(r.Category.Name);
            csv.WriteField(r.Source);
            csv.WriteField(r.Status.ToString());
            csv.WriteField(r.RegisteredAt.ToString("u"));
            csv.WriteField(r.Attendance?.CheckedInAt?.ToString("u") ?? "");
            await csv.NextRecordAsync();
        }

        await writer.FlushAsync();
        return ms.ToArray();
    }

    public Task<List<EventRegistration>> GetForBadgesAsync(int eventId) =>
        db.Registrations
            .Include(r => r.Category)
            .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Confirmed)
            .OrderBy(r => r.LastName)
            .ThenBy(r => r.FirstName)
            .ToListAsync();
}
