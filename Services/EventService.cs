using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;

namespace Registration.Web.Services;

public class EventService(AppDbContext db, RegistrationService registrations)
{
    public Task<List<Event>> GetAllAsync() =>
        db.Events
            .Include(e => e.Categories)
            .OrderByDescending(e => e.StartDateTime)
            .ToListAsync();


    public Task<Event?> GetByIdAsync(int id) =>
        db.Events
            .Include(e => e.Categories)
            .Include(e => e.Questions)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task<Event> CreateAsync(Event ev)
    {
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return ev;
    }

    public async Task UpdateAsync(Event ev)
    {
        var original = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == ev.Id);
        if (original is null) return;

        var dateChanged = original.StartDateTime != ev.StartDateTime;
        var locChanged = original.Location != ev.Location;

        db.Events.Update(ev);
        await db.SaveChangesAsync();

        if (dateChanged || locChanged)
        {
            var parts = new List<string>();
            if (dateChanged)
                parts.Add($"start {original.StartDateTime:u} → {ev.StartDateTime:u}");
            if (locChanged)
                parts.Add($"location '{original.Location}' → '{ev.Location}'");
            await registrations.NotifyAllAsync(ev.Id, string.Join("; ", parts));
        }
    }

    public async Task DeleteAsync(int id)
    {
        var ev = await db.Events.FindAsync(id);
        if (ev is null) return;
        db.Events.Remove(ev);
        await db.SaveChangesAsync();
    }

    public Task<List<Category>> GetCategoriesAsync(int eventId) =>
        db.Categories.Where(c => c.EventId == eventId).OrderBy(c => c.Name).ToListAsync();

    public async Task<Category> AddCategoryAsync(Category category)
    {
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    public async Task UpdateCategoryAsync(Category category)
    {
        db.Categories.Update(category);
        await db.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c is null) return;
        db.Categories.Remove(c);
        await db.SaveChangesAsync();
    }

    public Task<List<EventQuestion>> GetQuestionsAsync(int eventId) =>
        db.EventQuestions.Where(q => q.EventId == eventId).ToListAsync();

    public async Task<EventQuestion> AddQuestionAsync(EventQuestion question)
    {
        db.EventQuestions.Add(question);
        await db.SaveChangesAsync();
        return question;
    }

    public async Task UpdateQuestionAsync(EventQuestion question)
    {
        db.EventQuestions.Update(question);
        await db.SaveChangesAsync();
    }

    public async Task DeleteQuestionAsync(int id)
    {
        var q = await db.EventQuestions.FindAsync(id);
        if (q is null) return;
        db.EventQuestions.Remove(q);
        await db.SaveChangesAsync();
    }
}
