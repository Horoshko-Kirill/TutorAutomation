using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorAutomation.Data;
using TutorAutomation.Models;

namespace TutorAutomation.Controllers;

[Authorize]
public class RoomsController : Controller
{
    private readonly AppDbContext _db;

    public RoomsController(AppDbContext db) => _db = db;
    
    public async Task<IActionResult> Index()
    {
        var userId = this.GetUserId();

        var rooms = await _db.ConnectionRooms
            .Include(r => r.TutorSubject).ThenInclude(ts => ts.Subject)
            .Include(r => r.TutorSubject).ThenInclude(ts => ts.TutorProfile).ThenInclude(tp => tp.User)
            .Include(r => r.Users).ThenInclude(u => u.User)
            .Include(r => r.Balance)
            .Where(r => r.Users.Any(u => u.UserId == userId))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.CurrentUserId = userId;
        ViewBag.UnreadNotifications = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();

        return View(rooms);
    }
    
    [HttpPost]
    public async Task<IActionResult> Create(Guid tutorSubjectId, Guid tutorUserId)
    {
        var studentUserId = this.GetUserId();

        if (studentUserId == tutorUserId)
        {
            TempData["Error"] = "Нельзя создать комнату с самим собой.";
            return RedirectToAction("Index", "Ads");
        }
        
        var existingRoom = await _db.ConnectionRooms
            .FirstOrDefaultAsync(r => r.TutorSubjectId == tutorSubjectId &&
                                      r.Users.Any(u => u.UserId == studentUserId));

        if (existingRoom != null)
            return RedirectToAction(nameof(Details), new { id = existingRoom.Id });

        await _db.Database.ExecuteSqlRawAsync(
            "CALL sp_create_connection_room({0}, {1}, {2})",
            tutorSubjectId, tutorUserId, studentUserId);

        var createdRoom = await _db.ConnectionRooms
            .OrderByDescending(r => r.CreatedAt)
            .FirstAsync(r => r.TutorSubjectId == tutorSubjectId && r.InitiatorId == studentUserId);

        TempData["Success"] = "Комната взаимодействия создана (через процедуру sp_create_connection_room)!";
        return RedirectToAction(nameof(Details), new { id = createdRoom.Id });
    }
    
    public async Task<IActionResult> Details(Guid id)
    {
        var userId = this.GetUserId();

        var room = await _db.ConnectionRooms
            .Include(r => r.TutorSubject).ThenInclude(ts => ts.Subject)
            .Include(r => r.Users).ThenInclude(u => u.User)
            .Include(r => r.Users).ThenInclude(u => u.StudentCard!).ThenInclude(sc => sc.Grades)
            .Include(r => r.Users).ThenInclude(u => u.StudentCard!).ThenInclude(sc => sc.Notes).ThenInclude(n => n.Tutor)
            .Include(r => r.Balance)
            .Include(r => r.TopUps).ThenInclude(t => t.Creator)
            .Include(r => r.Lessons).ThenInclude(l => l.Homeworks).ThenInclude(h => h.Files)
            .Include(r => r.Lessons).ThenInclude(l => l.Homeworks).ThenInclude(h => h.Submissions).ThenInclude(s => s.Files)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (room == null || !room.Users.Any(u => u.UserId == userId))
            return NotFound();

        ViewBag.CurrentUserId = userId;
        ViewBag.CurrentRole = room.Users.First(u => u.UserId == userId).ConnectionType;
        return View(room);
    }
    
    [HttpPost]
    public async Task<IActionResult> TopUp(Guid roomId, int lessonsCount)
    {
        var userId = this.GetUserId();
        try
        {
            await _db.Database.ExecuteSqlRawAsync(
                "CALL sp_create_lesson_top_up({0}, {1}, {2})",
                roomId, lessonsCount, userId);

            TempData["Success"] = $"Баланс пополнен на {lessonsCount} зан. (sp_create_lesson_top_up).";
        }
        catch (PostgresException ex)
        {
            TempData["Error"] = $"Ошибка БД: {ex.MessageText}";
        }

        return RedirectToAction(nameof(Details), new { id = roomId });
    }
    
    [HttpPost]
    public async Task<IActionResult> AddParent(Guid roomId, string parentEmail)
    {
        var parent = await _db.Users.FirstOrDefaultAsync(u => u.Email == parentEmail);
        if (parent == null)
        {
            TempData["Error"] = "Пользователь с таким e-mail не найден.";
            return RedirectToAction(nameof(Details), new { id = roomId });
        }

        if (await _db.ConnectionRoomUsers.AnyAsync(cru => cru.ConnectionRoomId == roomId && cru.UserId == parent.Id))
        {
            TempData["Error"] = "Этот пользователь уже состоит в комнате.";
            return RedirectToAction(nameof(Details), new { id = roomId });
        }

        _db.ConnectionRoomUsers.Add(new ConnectionRoomUser
        {
            Id = Guid.NewGuid(),
            ConnectionRoomId = roomId,
            UserId = parent.Id,
            ConnectionType = ConnectionType.parent,
            Status = ConnectionStatus.accepted,
            RespondedAt = DateTime.Now,
            CreatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Родитель {parent.FullName} добавлен в комнату.";
        return RedirectToAction(nameof(Details), new { id = roomId });
    }
}