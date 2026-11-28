using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorAutomation.Data;
using TutorAutomation.Models;

namespace TutorAutomation.Controllers;

[Authorize]
public class LessonsController : Controller
{
    private readonly AppDbContext _db;

    public LessonsController(AppDbContext db) => _db = db;
    
    [HttpPost]
    public async Task<IActionResult> Create(Guid roomId, DateTime startsAt, DateTime endsAt, string? topic, string? onlineUrl)
    {
        try
        {
            var lesson = new Lesson
            {
                Id = Guid.NewGuid(),
                ConnectionRoomId = roomId,
                Status = LessonStatus.scheduled,
                StartsAt = startsAt,
                EndsAt = endsAt,
                Topic = topic,
                OnlineUrl = onlineUrl,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _db.Lessons.Add(lesson);
            await _db.SaveChangesAsync();
            
            var recipients = await _db.ConnectionRoomUsers
                .Where(u => u.ConnectionRoomId == roomId && u.ConnectionType != ConnectionType.tutor)
                .Select(u => u.UserId)
                .ToListAsync();

            foreach (var uid in recipients)
            {
                var notif = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = uid,
                    Type = NotificationType.lesson_reminder,
                    Title = "Запланировано новое занятие",
                    Text = $"Тема: {topic ?? "Без темы"}. Начало: {startsAt:dd.MM.yyyy HH:mm}",
                    CreatedAt = DateTime.Now
                };
                _db.Notifications.Add(notif);
                _db.NotificationDeliveries.Add(new NotificationDelivery
                {
                    Id = Guid.NewGuid(),
                    NotificationId = notif.Id,
                    Channel = NotificationChannel.email,
                    Status = NotificationDeliveryStatus.sent,
                    SentAt = DateTime.Now,
                    CreatedAt = DateTime.Now
                });
            }
            await _db.SaveChangesAsync();

            TempData["Success"] = "Занятие успешно добавлено в расписание!";
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx)
        {
            TempData["Error"] = $"Ошибка расписания (триггер БД): {pgEx.MessageText}";
        }

        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(Guid lessonId, Guid roomId, string newStatus)
    {
        try
        {
            await _db.Database.ExecuteSqlRawAsync(
                "CALL sp_change_lesson_status({0}, {1}::lesson_status)",
                lessonId, newStatus);

            TempData["Success"] = $"Статус занятия изменён на '{newStatus}' (sp_change_lesson_status).";
        }
        catch (PostgresException ex)
        {
            TempData["Error"] = $"Ошибка БД: {ex.MessageText}";
        }

        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
}