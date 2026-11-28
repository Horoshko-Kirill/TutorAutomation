using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorAutomation.Data;
using TutorAutomation.Models;

namespace TutorAutomation.Controllers;

[Authorize]
public class HomeworksController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public HomeworksController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }
    
    [HttpPost]
    public async Task<IActionResult> Create(Guid lessonId, Guid roomId, string title, string? description, DateTime? deadline, IFormFile? file)
    {
        var hw = new Homework
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Title = title,
            Description = description,
            Deadline = deadline,
            Status = HomeworkStatus.assigned,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };
        _db.Homeworks.Add(hw);

        if (file != null && file.Length > 0)
        {
            var url = await SaveFileAsync(file);
            _db.HomeworkFiles.Add(new HomeworkFile
            {
                Id = Guid.NewGuid(),
                HomeworkId = hw.Id,
                FileName = file.FileName,
                FileUrl = url,
                FileSize = file.Length,
                MimeType = file.ContentType,
                CreatedAt = DateTime.Now
            });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Домашнее задание выдано!";
        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
    
    [HttpPost]
    public async Task<IActionResult> Submit(Guid homeworkId, Guid roomId, string? text, IFormFile? file)
    {
        var studentId = this.GetUserId();
        var hw = await _db.Homeworks.FindAsync(homeworkId);
        if (hw == null) return NotFound();

        var sub = new HomeworkSubmission
        {
            Id = Guid.NewGuid(),
            HomeworkId = homeworkId,
            StudentId = studentId,
            Text = text,
            SubmittedAt = DateTime.Now,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };
        _db.HomeworkSubmissions.Add(sub);

        if (file != null && file.Length > 0)
        {
            var url = await SaveFileAsync(file);
            _db.HomeworkSubmissionFiles.Add(new HomeworkSubmissionFile
            {
                Id = Guid.NewGuid(),
                SubmissionId = sub.Id,
                FileName = file.FileName,
                FileUrl = url,
                FileSize = file.Length,
                MimeType = file.ContentType,
                CreatedAt = DateTime.Now
            });
        }

        hw.Status = HomeworkStatus.submitted;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Решение отправлено на проверку!";
        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
    
    [HttpPost]
    public async Task<IActionResult> Review(Guid homeworkId, Guid roomId, short grade, string? reviewComment)
    {
        var reviewerId = this.GetUserId();
        try
        {
            await _db.Database.ExecuteSqlRawAsync(
                "CALL sp_review_homework({0}, {1}::smallint, {2}, {3})",
                homeworkId, grade, reviewComment ?? "", reviewerId);

            TempData["Success"] = "Домашнее задание проверено (sp_review_homework)!";
        }
        catch (PostgresException ex)
        {
            TempData["Error"] = $"Ошибка БД: {ex.MessageText}";
        }

        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }

    private async Task<string> SaveFileAsync(IFormFile file)
    {
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsDir);
        var uniqueName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
        var fullPath = Path.Combine(uploadsDir, uniqueName);
        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/{uniqueName}";
    }
}

[Authorize]
public class ProgressController : Controller
{
    private readonly AppDbContext _db;

    public ProgressController(AppDbContext db) => _db = db;
    
    [HttpPost]
    public async Task<IActionResult> UpdateCard(Guid cardId, Guid roomId, string? goals, string? currentLevel)
    {
        var card = await _db.StudentCards.FindAsync(cardId);
        if (card != null)
        {
            card.Goals = goals;
            card.CurrentLevel = currentLevel;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Карточка ученика обновлена.";
        }
        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
    
    [HttpPost]
    public async Task<IActionResult> AddGrade(Guid cardId, Guid roomId, short grade, string? comment)
    {
        try
        {
            _db.StudentGrades.Add(new StudentGrade
            {
                Id = Guid.NewGuid(),
                StudentCardId = cardId,
                Grade = grade,
                Comment = comment,
                GradedAt = DateTime.Now,
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Оценка добавлена!";
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx)
        {
            TempData["Error"] = $"Ошибка БД (CHECK): {pgEx.MessageText}";
        }
        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
    
    [HttpPost]
    public async Task<IActionResult> AddNote(Guid cardId, Guid roomId, NoteVisibility visibility, string text)
    {
        var tutorId = this.GetUserId();
        _db.StudentNotes.Add(new StudentNote
        {
            Id = Guid.NewGuid(),
            StudentCardId = cardId,
            TutorId = tutorId,
            Visibility = visibility,
            Text = text,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Заметка сохранена.";
        return RedirectToAction("Details", "Rooms", new { id = roomId });
    }
}

[Authorize]
public class ChatController : Controller
{
    private readonly AppDbContext _db;

    public ChatController(AppDbContext db) => _db = db;
    
    public async Task<IActionResult> Index(Guid? partnerId)
    {
        var me = this.GetUserId();

        var myConversations = await _db.ChatConversations
            .Include(c => c.User1)
            .Include(c => c.User2)
            .Where(c => c.User1Id == me || c.User2Id == me)
            .ToListAsync();

        ChatConversation? activeConv = null;

        if (partnerId.HasValue && partnerId.Value != me)
        {
            var u1 = me.CompareTo(partnerId.Value) < 0 ? me : partnerId.Value;
            var u2 = me.CompareTo(partnerId.Value) < 0 ? partnerId.Value : me;

            activeConv = await _db.ChatConversations
                .Include(c => c.User1)
                .Include(c => c.User2)
                .Include(c => c.Messages).ThenInclude(m => m.Sender)
                .FirstOrDefaultAsync(c => c.User1Id == u1 && c.User2Id == u2);

            if (activeConv == null)
            {
                activeConv = new ChatConversation
                {
                    Id = Guid.NewGuid(),
                    User1Id = u1,
                    User2Id = u2,
                    CreatedAt = DateTime.Now
                };
                _db.ChatConversations.Add(activeConv);
                await _db.SaveChangesAsync();

                activeConv = await _db.ChatConversations
                    .Include(c => c.User1)
                    .Include(c => c.User2)
                    .Include(c => c.Messages).ThenInclude(m => m.Sender)
                    .FirstAsync(c => c.Id == activeConv.Id);
            }
        }
        else if (myConversations.Any())
        {
            var firstId = myConversations.First().Id;
            activeConv = await _db.ChatConversations
                .Include(c => c.User1)
                .Include(c => c.User2)
                .Include(c => c.Messages).ThenInclude(m => m.Sender)
                .FirstAsync(c => c.Id == firstId);
        }

        ViewBag.Me = me;
        ViewBag.ActiveConversation = activeConv;
        return View(myConversations);
    }

    [HttpPost]
    public async Task<IActionResult> Send(Guid conversationId, Guid partnerId, string text)
    {
        var me = this.GetUserId();
        if (!string.IsNullOrWhiteSpace(text))
        {
            _db.ChatMessages.Add(new ChatMessage
            {
                Id = Guid.NewGuid(),
                ConversationId = conversationId,
                SenderId = me,
                Text = text,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
            
            var notif = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = partnerId,
                Type = NotificationType.new_message,
                Title = "Новое сообщение в чате",
                Text = text.Length > 80 ? text[..80] + "..." : text,
                CreatedAt = DateTime.Now
            };
            _db.Notifications.Add(notif);
            _db.NotificationDeliveries.Add(new NotificationDelivery
            {
                Id = Guid.NewGuid(),
                NotificationId = notif.Id,
                Channel = NotificationChannel.push,
                Status = NotificationDeliveryStatus.sent,
                SentAt = DateTime.Now,
                CreatedAt = DateTime.Now
            });

            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index), new { partnerId });
    }

    [HttpPost]
    public async Task<IActionResult> MarkNotificationsRead()
    {
        var me = this.GetUserId();
        var unread = await _db.Notifications.Where(n => n.UserId == me && !n.IsRead).ToListAsync();
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.Now;
        }
        await _db.SaveChangesAsync();
        return RedirectToAction("Index", "Rooms");
    }
}