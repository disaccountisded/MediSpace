using Microsoft.AspNetCore.Mvc;
using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Controllers;

public class HomeController : Controller
{
    // The site's front door: send everybody to the right place, so nobody
    // has to choose between "user" and "admin".
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        return User.IsInRole(Roles.Admin)
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction("Index", "Reservations");
    }
}
