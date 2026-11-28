using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorAutomation.Data;
using TutorAutomation.Models;
using Microsoft.AspNetCore.Authorization;

namespace TutorAutomation.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db) => _db = db;

    [HttpGet]
    public IActionResult Login() => View();

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = this.GetUserId();
        var user = await _db.Users
            .Include(u => u.TutorProfile)
            .ThenInclude(tp => tp!.TutorSubjects)
            .ThenInclude(ts => ts.Subject)
            .Include(u => u.TutorProfile)
            .ThenInclude(tp => tp!.Reviews)
            .Include(u => u.RoomMemberships)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return RedirectToAction(nameof(Login));
        return View(user);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Profile(
        string firstName,
        string? lastName,
        string? middleName,
        string? phone,
        string timezone,
        string? bio,
        short? experienceYears,
        string? education,
        string? methodology)
    {
        var userId = this.GetUserId();
        var user = await _db.Users
            .Include(u => u.TutorProfile)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return RedirectToAction(nameof(Login));

        user.FirstName = firstName;
        user.LastName = lastName;
        user.MiddleName = middleName;
        user.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone;
        user.Timezone = string.IsNullOrWhiteSpace(timezone) ? "Europe/Minsk" : timezone;

        if (user.TutorProfile != null)
        {
            user.TutorProfile.Bio = bio;
            user.TutorProfile.ExperienceYears = experienceYears;
            user.TutorProfile.Education = education;
            user.TutorProfile.Methodology = methodology;
        }

        await _db.SaveChangesAsync();

        // Обновляем Cookie, чтобы новое имя сразу отобразилось в шапке
        await SignInUser(user);

        TempData["Success"] = "Личные данные успешно обновлены!";
        return RedirectToAction(nameof(Profile));
    }
    
    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            ViewBag.Error = "Неверный e-mail или пароль.";
            return View();
        }

        await SignInUser(user);
        return RedirectToAction("Index", "Rooms");
    }
    
    [HttpPost]
    public async Task<IActionResult> QuickLogin(string email)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user != null) await SignInUser(user);
        return RedirectToAction("Index", "Rooms");
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(string email, string password, string firstName, string? lastName, string? phone, bool isTutor)
    {
        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            ViewBag.Error = "Пользователь с таким e-mail уже существует.";
            return View();
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FirstName = firstName,
            LastName = lastName,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            IsEmailVerified = true,
            IsActive = true,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        _db.Users.Add(user);

        if (isTutor)
        {
            _db.TutorProfiles.Add(new TutorProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Bio = "Новый преподаватель",
                ExperienceYears = 1,
                IsPublished = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }

        await _db.SaveChangesAsync();
        await SignInUser(user);
        return RedirectToAction("Index", "Ads");
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Ads");
    }

    private async Task SignInUser(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
    
    
}