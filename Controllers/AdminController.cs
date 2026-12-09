using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiMediaRoomReservationSystem.Data;
using MultiMediaRoomReservationSystem.Models;
using MultiMediaRoomReservationSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace MultiMediaRoomReservationSystem.Controllers;

// The ADMIN side of the site. Only accounts with the Admin role can enter.
[Authorize(Roles = Roles.Admin)]
public class AdminController : AppController
{
    private readonly IReservationService _reservations;
    private readonly ApplicationDbContext _context;

    public AdminController(IReservationService reservations, ApplicationDbContext context)
    {
        _reservations = reservations;
        _context = context;
    }

    // Admin dashboard
    public async Task<IActionResult> Index()
    {
        var all = await _reservations.GetAllAsync();
        var today = AppClock.Today;

        return View(new AdminDashboardViewModel
        {
            Total = all.Count,
            Pending = all.Count(r => r.Status == ReservationStatus.Pending),
            Approved = all.Count(r => r.Status == ReservationStatus.Approved),
            Rejected = all.Count(r => r.Status == ReservationStatus.Rejected),
            UserCount = await _context.Users.CountAsync(u => u.Role == Roles.User),
            PendingList = all.Where(r => r.Status == ReservationStatus.Pending)
                             .OrderBy(r => r.CreatedAt).Take(8).ToList(),
            UpcomingApproved = all.Where(r => r.Status == ReservationStatus.Approved &&
                                              r.ReservationDate >= today)
                                  .OrderBy(r => r.ReservationDate).ThenBy(r => r.StartTime)
                                  .Take(8).ToList()
        });
    }

    // All reservations, optionally filtered by status (?status=Pending|Approved|Rejected)
    public async Task<IActionResult> Reservations(string? status)
    {
        var all = await _reservations.GetAllAsync();
        if (Enum.TryParse<ReservationStatus>(status, true, out var parsed))
            all = all.Where(r => r.Status == parsed).ToList();
        else
            status = null;

        ViewBag.Status = status;
        return View(all);
    }

    [HttpGet]
    public async Task<IActionResult> Review(int id, bool preview = false)
    {
        ViewBag.OpenPreview = preview;
        var reservation = await _reservations.GetByIdAsync(id);
        if (reservation is null)
            return NotFound();

        ViewBag.Review = new ReviewViewModel
        {
            Id = id,
            Comment = reservation.AdminComment,
            ApprovedEndTime = reservation.ApprovedEndTime ?? reservation.EndTime
        };
        return View(reservation);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(ReviewViewModel review)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "The comment is too long (maximum 1000 characters).";
            return RedirectToAction(nameof(Review), new { id = review.Id });
        }

        var error = await _reservations.ApproveAsync(
            review.Id, CurrentUserName, review.Comment, review.ApprovedEndTime);

        TempData[error is null ? "Success" : "Error"] = error ?? "Reservation approved.";
        return error is null
            ? RedirectToAction(nameof(Reservations))
            : RedirectToAction(nameof(Review), new { id = review.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(ReviewViewModel review)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "The comment is too long (maximum 1000 characters).";
            return RedirectToAction(nameof(Review), new { id = review.Id });
        }

        if (string.IsNullOrWhiteSpace(review.Comment))
        {
            TempData["Error"] = "Please write a comment explaining why the request is disapproved.";
            return RedirectToAction(nameof(Review), new { id = review.Id });
        }

        var error = await _reservations.RejectAsync(review.Id, CurrentUserName, review.Comment);
        TempData[error is null ? "Success" : "Error"] = error ?? "Reservation disapproved.";
        return error is null
            ? RedirectToAction(nameof(Reservations))
            : RedirectToAction(nameof(Review), new { id = review.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var reservation = await _reservations.GetByIdAsync(id);
        return reservation is null ? NotFound() : View(reservation);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await _reservations.DeleteAsync(id))
            return NotFound();

        TempData["Success"] = "Reservation deleted.";
        return RedirectToAction(nameof(Reservations));
    }
}
