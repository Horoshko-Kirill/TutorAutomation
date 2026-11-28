using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TutorAutomation.Data;
using TutorAutomation.Models;

namespace TutorAutomation.Controllers;

public class AdsController : Controller
{
    private readonly AppDbContext _db;

    public AdsController(AppDbContext db) => _db = db;
    
    public async Task<IActionResult> Index(Guid? subjectId, string? city, LessonFormat? format, decimal? maxPrice)
    {
        var query = _db.TutorAds
            .Include(a => a.TutorProfile).ThenInclude(tp => tp.User)
            .Include(a => a.TutorProfile).ThenInclude(tp => tp.Reviews)
            .Include(a => a.TutorSubject).ThenInclude(ts => ts.Subject)
            .Include(a => a.LessonPlans)
            .Where(a => a.Status == TutorAdStatus.published)
            .AsQueryable();

        if (subjectId.HasValue)
            query = query.Where(a => a.TutorSubject.SubjectId == subjectId.Value);

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(a => a.City != null && a.City.ToLower().Contains(city.ToLower()));

        if (format.HasValue)
            query = query.Where(a => a.LessonFormat == format.Value);

        if (maxPrice.HasValue)
            query = query.Where(a => a.LessonPlans.Any(lp => lp.IsActive && lp.Price <= maxPrice.Value));

        ViewBag.Subjects = await _db.Subjects.OrderBy(s => s.Name).ToListAsync();
        ViewBag.SelectedSubject = subjectId;
        ViewBag.City = city;
        ViewBag.Format = format;
        ViewBag.MaxPrice = maxPrice;

        var ads = await query.OrderByDescending(a => a.PublishedAt).ToListAsync();
        return View(ads);
    }
    
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var userId = this.GetUserId();
        var profile = await _db.TutorProfiles
            .Include(tp => tp.TutorSubjects).ThenInclude(ts => ts.Subject)
            .FirstOrDefaultAsync(tp => tp.UserId == userId);

        if (profile == null)
        {
            profile = new TutorProfile
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                IsPublished = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            _db.TutorProfiles.Add(profile);
            await _db.SaveChangesAsync();
        }

        ViewBag.AllSubjects = await _db.Subjects.OrderBy(s => s.Name).ToListAsync();
        ViewBag.TutorProfile = profile;
        return View();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> AddSubject(Guid subjectId)
    {
        var userId = this.GetUserId();
        var profile = await _db.TutorProfiles.FirstAsync(tp => tp.UserId == userId);

        if (!await _db.TutorSubjects.AnyAsync(ts => ts.TutorProfileId == profile.Id && ts.SubjectId == subjectId))
        {
            _db.TutorSubjects.Add(new TutorSubject
            {
                Id = Guid.NewGuid(),
                TutorProfileId = profile.Id,
                SubjectId = subjectId,
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Create));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(Guid tutorSubjectId, string title, string description, LessonFormat lessonFormat, string? city, string planName, int lessonsCount, decimal price)
    {
        var userId = this.GetUserId();
        var profile = await _db.TutorProfiles.FirstAsync(tp => tp.UserId == userId);

        try
        {
            var ad = new TutorAd
            {
                Id = Guid.NewGuid(),
                TutorProfileId = profile.Id,
                TutorSubjectId = tutorSubjectId,
                Title = title,
                Description = description,
                LessonFormat = lessonFormat,
                City = city,
                Status = TutorAdStatus.published,
                PublishedAt = DateTime.Now,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            _db.TutorAds.Add(ad);

            _db.LessonPlans.Add(new LessonPlan
            {
                Id = Guid.NewGuid(),
                TutorAdId = ad.Id,
                Name = string.IsNullOrWhiteSpace(planName) ? "Разовое занятие" : planName,
                LessonsCount = lessonsCount > 0 ? lessonsCount : 1,
                Price = price,
                Currency = "BYN",
                IsActive = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });

            await _db.SaveChangesAsync();
            TempData["Success"] = "Объявление опубликовано!";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx)
        {
            TempData["Error"] = $"Ошибка БД: {pgEx.MessageText}";
            return RedirectToAction(nameof(Create));
        }
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> AddReview(Guid tutorProfileId, short rating, string? text)
    {
        var userId = this.GetUserId();
        _db.TutorReviews.Add(new TutorReview
        {
            Id = Guid.NewGuid(),
            TutorProfileId = tutorProfileId,
            AuthorId = userId,
            Rating = rating,
            Text = text,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Отзыв добавлен!";
        return RedirectToAction(nameof(Index));
    }
}