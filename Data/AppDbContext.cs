using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Domain;

namespace Registration.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<EventQuestion> EventQuestions => Set<EventQuestion>();
    public DbSet<EventRegistration> Registrations => Set<EventRegistration>();
    public DbSet<RegistrationAnswer> RegistrationAnswers => Set<RegistrationAnswer>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<RegistrationChange> RegistrationChanges => Set<RegistrationChange>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<EventRegistration>()
            .HasIndex(r => r.Code)
            .IsUnique();

        builder.Entity<EventRegistration>()
            .HasOne(r => r.Attendance)
            .WithOne(a => a.Registration)
            .HasForeignKey<Attendance>(a => a.RegistrationId);

        builder.Entity<EventQuestion>()
            .Property(q => q.Type)
            .HasConversion<string>();

        builder.Entity<EventRegistration>()
            .Property(r => r.Status)
            .HasConversion<string>();
    }
}
