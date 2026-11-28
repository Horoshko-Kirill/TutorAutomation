using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorAutomation.Data;
using TutorAutomation.Models;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);

// 1. Маппинг на уровне NpgsqlDataSource
dataSourceBuilder.MapEnum<ConnectionType>("connection_type");
dataSourceBuilder.MapEnum<ConnectionStatus>("connection_status");
dataSourceBuilder.MapEnum<NoteVisibility>("note_visibility");
dataSourceBuilder.MapEnum<LessonStatus>("lesson_status");
dataSourceBuilder.MapEnum<HomeworkStatus>("homework_status");
dataSourceBuilder.MapEnum<LessonTopUpStatus>("lesson_top_up_status");
dataSourceBuilder.MapEnum<TutorAdStatus>("tutor_ad_status");
dataSourceBuilder.MapEnum<LessonFormat>("lesson_format");
dataSourceBuilder.MapEnum<NotificationType>("notification_type");
dataSourceBuilder.MapEnum<NotificationChannel>("notification_channel");
dataSourceBuilder.MapEnum<NotificationDeliveryStatus>("notification_delivery_status");

var dataSource = dataSourceBuilder.Build();

// 2. Маппинг на уровне EF Core UseNpgsql (обязательно для EF Core 8/9!)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(dataSource, npgsqlOptions =>
    {
        npgsqlOptions.MapEnum<ConnectionType>("connection_type");
        npgsqlOptions.MapEnum<ConnectionStatus>("connection_status");
        npgsqlOptions.MapEnum<NoteVisibility>("note_visibility");
        npgsqlOptions.MapEnum<LessonStatus>("lesson_status");
        npgsqlOptions.MapEnum<HomeworkStatus>("homework_status");
        npgsqlOptions.MapEnum<LessonTopUpStatus>("lesson_top_up_status");
        npgsqlOptions.MapEnum<TutorAdStatus>("tutor_ad_status");
        npgsqlOptions.MapEnum<LessonFormat>("lesson_format");
        npgsqlOptions.MapEnum<NotificationType>("notification_type");
        npgsqlOptions.MapEnum<NotificationChannel>("notification_channel");
        npgsqlOptions.MapEnum<NotificationDeliveryStatus>("notification_delivery_status");
    }));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
    });

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Ads}/{action=Index}/{id?}");

app.Run();