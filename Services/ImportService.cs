using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class ImportRow
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Organization { get; set; } = "";
    public string Category { get; set; } = "";
    public string? Source { get; set; }
}

public class ImportResult
{
    public int SuccessCount { get; set; }
    public List<string> Errors { get; set; } = [];
}

public class ImportService(AppDbContext db, RegistrationService registrations)
{
    public async Task<ImportResult> ImportAsync(Stream csvStream, int eventId, string? userId)
    {
        var result = new ImportResult();
        var categories = await db.Categories.Where(c => c.EventId == eventId).ToListAsync();

        using var reader = new StreamReader(csvStream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            TrimOptions = TrimOptions.Trim
        });

        var rows = csv.GetRecords<ImportRow>().ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var line = i + 2;
            try
            {
                if (string.IsNullOrWhiteSpace(row.FirstName) ||
                    string.IsNullOrWhiteSpace(row.LastName) ||
                    string.IsNullOrWhiteSpace(row.Email) ||
                    string.IsNullOrWhiteSpace(row.Phone) ||
                    string.IsNullOrWhiteSpace(row.Organization) ||
                    string.IsNullOrWhiteSpace(row.Category))
                {
                    result.Errors.Add($"Line {line}: missing required fields.");
                    continue;
                }

                var cat = categories.FirstOrDefault(c =>
                    c.Name.Equals(row.Category, StringComparison.OrdinalIgnoreCase));
                if (cat is null)
                {
                    result.Errors.Add($"Line {line}: category '{row.Category}' not found.");
                    continue;
                }

                var reg = new EventRegistration
                {
                    FirstName = row.FirstName,
                    LastName = row.LastName,
                    Email = row.Email,
                    Phone = row.Phone,
                    Organization = row.Organization,
                    CategoryId = cat.Id,
                    Source = string.IsNullOrWhiteSpace(row.Source) ? "CSV" : row.Source
                };

                var (created, error) = await registrations.RegisterAsync(reg, new Dictionary<int, string?>(), userId);
                if (error is not null)
                    result.Errors.Add($"Line {line}: {error}");
                else
                    result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Line {line}: {ex.Message}");
            }
        }

        return result;
    }
}
