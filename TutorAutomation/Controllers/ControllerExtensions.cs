using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace TutorAutomation.Controllers;

public static class ControllerExtensions
{
    public static Guid GetUserId(this Controller controller)
    {
        var claim = controller.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}