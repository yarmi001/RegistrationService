using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class ReminderWorker(IServiceProvider sp, IConfiguration config, ILogger<ReminderWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "ReminderWorker failed");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        var days = config.GetValue("Reminders:DaysBefore", 3);
        var from = DateTime.UtcNow;
        var to = DateTime.UtcNow.AddDays(days);

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<NotificationDispatcher>();

        var regs = await db.Registrations
            .Include(r => r.Event)
            .Where(r =>
                r.Status == RegistrationStatus.Confirmed &&
                r.ReminderSentAt == null &&
                r.Event.StartDateTime >= from &&
                r.Event.StartDateTime <= to)
            .ToListAsync(ct);

        foreach (var reg in regs)
        {
            await dispatcher.SendAsync(reg, "Напоминание о мероприятии",
                $"Напоминание: «{reg.Event.Title}» начнётся {reg.Event.StartDateTime:g}, место: {reg.Event.Location}. Код: {reg.Code}");
            reg.ReminderSentAt = DateTime.UtcNow;
        }

        if (regs.Count > 0)
            await db.SaveChangesAsync(ct);

        logger.LogInformation("ReminderWorker отправил {Count} напоминаний", regs.Count);
    }
}
