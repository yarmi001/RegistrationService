using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Registration.Web.Data;
using Registration.Web.Domain;
using Registration.Web.Services;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));



builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<ImportService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<IcsCalendarService>();
builder.Services.AddScoped<NotificationDispatcher>();
builder.Services.AddScoped<INotificationSender, LogNotificationSender>();
builder.Services.AddScoped<ISmsSender, LogSmsSender>();
builder.Services.AddScoped<IPushSender, LogPushSender>();
builder.Services.AddScoped<ICalendarProvider, LogCalendarProvider>();
builder.Services.AddScoped<IPaymentProvider, DemoPaymentProvider>();
builder.Services.AddHostedService<ReminderWorker>();

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Events", "ManageEvents");
    options.Conventions.AuthorizeFolder("/Categories", "ManageEvents");
    options.Conventions.AuthorizeFolder("/Questions", "ManageEvents");
    options.Conventions.AuthorizePage("/Registrations/Index", "ManageEvents");
    options.Conventions.AllowAnonymousToPage("/Registrations/Create");
    options.Conventions.AllowAnonymousToPage("/Registrations/Details");
    options.Conventions.AuthorizePage("/Registrations/Edit", "ParticipantArea");
    options.Conventions.AuthorizePage("/Registrations/My", "ParticipantArea");
    options.Conventions.AuthorizeFolder("/Attendance", "CheckIn");
    options.Conventions.AuthorizeFolder("/Reports", "ManageEvents");
    options.Conventions.AuthorizeFolder("/Import", "ManageEvents");
    options.Conventions.AllowAnonymousToFolder("/Payments");
    options.Conventions.AllowAnonymousToFolder("/Calendar");
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ManageEvents", p => p.RequireRole("Admin", "Organizer"));
    options.AddPolicy("CheckIn", p => p.RequireRole("Admin", "Organizer", "Volunteer"));
    options.AddPolicy("ParticipantArea", p => p.RequireRole("Admin", "Organizer", "Participant"));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

await SeedData.InitializeAsync(app.Services, app.Configuration);

app.Run();
