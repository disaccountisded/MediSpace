using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace MultiMediaRoomReservationSystem.Controllers;

// Small base class with helpers to read who is signed in.
public abstract class AppController : Controller
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    protected string CurrentUserName => User.Identity?.Name ?? "User";
}
