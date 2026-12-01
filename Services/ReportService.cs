using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class ReportService(AppDbContext db)
{
    static ReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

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

    public async Task<object> GetChartDataAsync(int eventId)
    {
        var regs = await db.Registrations
            .Include(r => r.Category)
            .Where(r => r.EventId == eventId)
            .ToListAsync();

        var byDay = regs
            .GroupBy(r => r.RegisteredAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new { date = g.Key.ToString("yyyy-MM-dd"), count = g.Count() })
            .ToList();

        var byCategory = regs
            .Where(r => r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.Category.Name)
            .Select(g => new { name = g.Key, count = g.Count() })
            .ToList();

        return new { byDay, byCategory };
    }

    public async Task<byte[]> ExportCsvAsync(int eventId)
    {
        var regs = await LoadRegsAsync(eventId);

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

    public async Task<byte[]> ExportExcelAsync(int eventId)
    {
        var regs = await LoadRegsAsync(eventId);
        var byCat = await CountByCategoryAsync(eventId);
        var ev = await db.Events.FindAsync(eventId);

        using var wb = new XLWorkbook();
        var sheet = wb.Worksheets.Add("Participants");
        var headers = new[] { "Code", "FirstName", "LastName", "Email", "Phone", "Organization", "Category", "Source", "Status", "RegisteredAt", "CheckedIn" };
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        foreach (var r in regs)
        {
            sheet.Cell(row, 1).Value = r.Code;
            sheet.Cell(row, 2).Value = r.FirstName;
            sheet.Cell(row, 3).Value = r.LastName;
            sheet.Cell(row, 4).Value = r.Email;
            sheet.Cell(row, 5).Value = r.Phone;
            sheet.Cell(row, 6).Value = r.Organization;
            sheet.Cell(row, 7).Value = r.Category.Name;
            sheet.Cell(row, 8).Value = r.Source;
            sheet.Cell(row, 9).Value = r.Status.ToString();
            sheet.Cell(row, 10).Value = r.RegisteredAt.ToString("u");
            sheet.Cell(row, 11).Value = r.Attendance?.CheckedInAt?.ToString("u") ?? "";
            row++;
        }
        sheet.Columns().AdjustToContents();

        var summary = wb.Worksheets.Add("ByCategory");
        summary.Cell(1, 1).Value = "Category";
        summary.Cell(1, 2).Value = "Count";
        var srow = 2;
        foreach (var kv in byCat)
        {
            summary.Cell(srow, 1).Value = kv.Key;
            summary.Cell(srow, 2).Value = kv.Value;
            srow++;
        }
        summary.Cell(1, 4).Value = ev?.Title ?? "";

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportPdfAsync(int eventId)
    {
        var regs = await LoadRegsAsync(eventId);
        var byCat = await CountByCategoryAsync(eventId);
        var ev = await db.Events.FindAsync(eventId);
        var title = ev?.Title ?? $"Event {eventId}";

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(30);
                page.Header().Text($"Report: {title}").SemiBold().FontSize(16);
                page.Content().Column(col =>
                {
                    col.Item().PaddingBottom(10).Text("By category").SemiBold();
                    foreach (var kv in byCat)
                        col.Item().Text($"{kv.Key}: {kv.Value}");

                    col.Item().PaddingTop(15).PaddingBottom(10).Text("Participants").SemiBold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                            c.RelativeColumn(2);
                            c.RelativeColumn(2);
                            c.RelativeColumn(1);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Text("Code").SemiBold();
                            h.Cell().Text("Name").SemiBold();
                            h.Cell().Text("Email").SemiBold();
                            h.Cell().Text("Category").SemiBold();
                            h.Cell().Text("Status").SemiBold();
                        });
                        foreach (var r in regs)
                        {
                            table.Cell().Text(r.Code);
                            table.Cell().Text($"{r.LastName} {r.FirstName}");
                            table.Cell().Text(r.Email);
                            table.Cell().Text(r.Category.Name);
                            table.Cell().Text(r.Status.ToString());
                        }
                    });
                });
            });
        });

        return doc.GeneratePdf();
    }

    public Task<List<EventRegistration>> GetForBadgesAsync(int eventId) =>
        db.Registrations
            .Include(r => r.Category)
            .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Confirmed)
            .OrderBy(r => r.LastName)
            .ThenBy(r => r.FirstName)
            .ToListAsync();

    private Task<List<EventRegistration>> LoadRegsAsync(int eventId) =>
        db.Registrations
            .Include(r => r.Category)
            .Include(r => r.Attendance)
            .Where(r => r.EventId == eventId)
            .OrderBy(r => r.LastName)
            .ToListAsync();
}
