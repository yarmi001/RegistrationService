using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class RegistrationService(
    AppDbContext db,
    NotificationDispatcher dispatcher,
    IPaymentProvider payments)
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private static readonly RegistrationStatus[] ActiveSeats =
        [RegistrationStatus.Confirmed, RegistrationStatus.PendingPayment];

    public static string GenerateCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(8);
        var sb = new StringBuilder(8);
        for (var i = 0; i < 8; i++)
            sb.Append(Alphabet[bytes[i] % Alphabet.Length]);
        return sb.ToString();
    }

    public async Task<(EventRegistration? Reg, Payment? Payment, string? Error)> RegisterAsync(
        EventRegistration reg, Dictionary<int, string?> answers, string? userId)
    {
        var category = await db.Categories
            .Include(c => c.Event)
            .FirstOrDefaultAsync(c => c.Id == reg.CategoryId);
        if (category is null)
            return (null, null, "Категория не найдена.");

        var taken = await db.Registrations.CountAsync(r =>
            r.CategoryId == reg.CategoryId && ActiveSeats.Contains(r.Status));
        if (taken >= category.SeatLimit)
            return (null, null, "Лимит мест в категории исчерпан.");

        var total = await db.Registrations.CountAsync(r =>
            r.EventId == category.EventId && ActiveSeats.Contains(r.Status));
        if (total >= category.Event.Capacity)
            return (null, null, "Вместимость мероприятия исчерпана.");


        string code;
        do { code = GenerateCode(); }
        while (await db.Registrations.AnyAsync(r => r.Code == code));

        reg.Code = code;
        reg.EventId = category.EventId;
        reg.UserId = userId;
        reg.RegisteredAt = DateTime.UtcNow;
        reg.Status = category.IsPaid ? RegistrationStatus.PendingPayment : RegistrationStatus.Confirmed;
        reg.Source ??= "Web";

        foreach (var (qId, value) in answers)
        {
            reg.Answers.Add(new RegistrationAnswer
            {
                EventQuestionId = qId,
                Value = value
            });
        }

        db.Registrations.Add(reg);
        await db.SaveChangesAsync();

        Payment? payment = null;
        if (category.IsPaid)
        {
            payment = await payments.CreatePaymentAsync(reg, category.Price);
        }
        else
        {
            await dispatcher.SendAsync(reg, "Регистрация подтверждена",
                $"Здравствуйте, {reg.FirstName}! Ваш код: {reg.Code}. Мероприятие: «{category.Event.Title}».");
        }

        return (reg, payment, null);
    }

    public async Task NotifyAllAsync(int eventId, string changeText)
    {
        var regs = await db.Registrations
            .Include(r => r.Event)
            .Where(r => r.EventId == eventId &&
                        (r.Status == RegistrationStatus.Confirmed ||
                         r.Status == RegistrationStatus.PendingPayment))
            .ToListAsync();

        foreach (var reg in regs)
        {
            await dispatcher.SendAsync(reg, "Мероприятие изменено",
                $"Мероприятие «{reg.Event.Title}» изменено: {changeText}");
            reg.Changes.Add(new RegistrationChange
            {
                FieldName = "Мероприятие (системное)",
                OldValue = null,
                NewValue = changeText,
                ChangedByUserId = null,
                ChangedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }

    public async Task ConfirmAfterPaymentAsync(EventRegistration reg)
    {
        reg.Status = RegistrationStatus.Confirmed;
        await db.SaveChangesAsync();
        await dispatcher.SendAsync(reg, "Регистрация подтверждена",
            $"Здравствуйте, {reg.FirstName}! Оплата получена. Ваш код: {reg.Code}. Мероприятие: «{reg.Event.Title}».");
    }


    public Task<EventRegistration?> GetByIdAsync(int id) =>
        db.Registrations
            .Include(r => r.Event)
            .Include(r => r.Category)
            .Include(r => r.Answers).ThenInclude(a => a.EventQuestion)
            .Include(r => r.Attendance)
            .Include(r => r.Changes)
            .Include(r => r.Payment)
            .FirstOrDefaultAsync(r => r.Id == id);

    public Task<EventRegistration?> FindByCodeOrEmailAsync(string query) =>
        db.Registrations
            .Include(r => r.Event)
            .Include(r => r.Category)
            .Include(r => r.Attendance)
            .FirstOrDefaultAsync(r => r.Code == query || r.Email == query);

    public async Task<List<EventRegistration>> QueryAsync(
        int? eventId, int? categoryId, RegistrationStatus? status, DateTime? from, DateTime? to)
    {
        var q = db.Registrations
            .Include(r => r.Category)
            .Include(r => r.Event)
            .Include(r => r.Attendance)
            .AsQueryable();

        if (eventId.HasValue) q = q.Where(r => r.EventId == eventId);
        if (categoryId.HasValue) q = q.Where(r => r.CategoryId == categoryId);
        if (status.HasValue) q = q.Where(r => r.Status == status);
        if (from.HasValue) q = q.Where(r => r.RegisteredAt >= from);
        if (to.HasValue) q = q.Where(r => r.RegisteredAt <= to);

        return await q.OrderByDescending(r => r.RegisteredAt).ToListAsync();
    }

    public Task<List<EventRegistration>> GetByUserAsync(string userId) =>
        db.Registrations
            .Include(r => r.Event)
            .Include(r => r.Category)
            .Include(r => r.Payment)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RegisteredAt)
            .ToListAsync();

    public async Task<(bool Ok, string? Error)> UpdateAsync(
        EventRegistration existing, EventRegistration updated, string? changedByUserId)
    {
        if (DateTime.UtcNow > existing.Event.EditDeadline &&
            !string.IsNullOrEmpty(changedByUserId) &&
            existing.UserId == changedByUserId)
            return (false, "Срок редактирования истёк.");


        Track(existing, "FirstName", existing.FirstName, updated.FirstName, changedByUserId);
        Track(existing, "LastName", existing.LastName, updated.LastName, changedByUserId);
        Track(existing, "Email", existing.Email, updated.Email, changedByUserId);
        Track(existing, "Phone", existing.Phone, updated.Phone, changedByUserId);
        Track(existing, "Organization", existing.Organization, updated.Organization, changedByUserId);
        Track(existing, "Status", existing.Status.ToString(), updated.Status.ToString(), changedByUserId);
        Track(existing, "PreferredChannel", existing.PreferredChannel.ToString(), updated.PreferredChannel.ToString(), changedByUserId);

        if (existing.CategoryId != updated.CategoryId)
        {
            var cat = await db.Categories.FindAsync(updated.CategoryId);
            if (cat is null) return (false, "Категория не найдена.");
            var taken = await db.Registrations.CountAsync(r =>
                r.CategoryId == updated.CategoryId &&
                ActiveSeats.Contains(r.Status) &&
                r.Id != existing.Id);
            if (taken >= cat.SeatLimit)
                return (false, "Лимит мест в категории исчерпан.");
            Track(existing, "CategoryId", existing.CategoryId.ToString(), updated.CategoryId.ToString(), changedByUserId);
            existing.CategoryId = updated.CategoryId;
        }

        existing.FirstName = updated.FirstName;
        existing.LastName = updated.LastName;
        existing.Email = updated.Email;
        existing.Phone = updated.Phone;
        existing.Organization = updated.Organization;
        existing.Status = updated.Status;
        existing.PreferredChannel = updated.PreferredChannel;

        await db.SaveChangesAsync();
        return (true, null);
    }

    private void Track(EventRegistration reg, string field, string? oldVal, string? newVal, string? userId)
    {
        if (oldVal == newVal) return;
        reg.Changes.Add(new RegistrationChange
        {
            FieldName = field,
            OldValue = oldVal,
            NewValue = newVal,
            ChangedByUserId = userId,
            ChangedAt = DateTime.UtcNow
        });
    }

    public async Task MarkAttendanceAsync(int registrationId, string markedByUserId)
    {
        var reg = await db.Registrations
            .Include(r => r.Attendance)
            .FirstOrDefaultAsync(r => r.Id == registrationId);
        if (reg is null) return;

        if (reg.Attendance is null)
        {
            reg.Attendance = new Attendance
            {
                RegistrationId = reg.Id,
                CheckedInAt = DateTime.UtcNow,
                MarkedByUserId = markedByUserId
            };
        }
        else
        {
            reg.Attendance.CheckedInAt = DateTime.UtcNow;
            reg.Attendance.MarkedByUserId = markedByUserId;
        }

        await db.SaveChangesAsync();
    }
}
