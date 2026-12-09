using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiMediaRoomReservationSystem.Models;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Controllers;

// The USER side of the site: a dashboard of the person's own requests.
// Administrators have their own area (AdminController).
[Authorize(Roles = Roles.User)]
public class ReservationsController : AppController
{
    private readonly IReservationService _reservations;
    private readonly IUserService _users;

    public ReservationsController(IReservationService reservations, IUserService users)
    {
        _reservations = reservations;
        _users = users;
    }

    // User dashboard: a month calendar with every approved event, so users can see
    // which days are taken before they request the room.
    public async Task<IActionResult> Index(int? year, int? month)
    {
        var today = AppClock.Today;
        var y = year is >= 2000 and <= 2100 ? year.Value : today.Year;
        var m = month is >= 1 and <= 12 ? month.Value : today.Month;

        var mine = await _reservations.GetForUserAsync(CurrentUserId);
        var approved = await _reservations.GetApprovedAsync();

        // Include the few days of the neighbouring months that fill the first/last calendar week.
        var first = new DateTime(y, m, 1);
        var gridStart = first.AddDays(-(int)first.DayOfWeek);
        var last = first.AddMonths(1).AddDays(-1);
        var gridEnd = last.AddDays(6 - (int)last.DayOfWeek);

        return View(new CalendarViewModel
        {
            FullName = CurrentUserName,
            CurrentUserId = CurrentUserId,
            Year = y,
            Month = m,
            Events = approved.Where(r => r.ReservationDate.Date >= gridStart &&
                                         r.ReservationDate.Date <= gridEnd).ToList(),
            Total = mine.Count,
            Pending = mine.Count(r => r.Status == ReservationStatus.Pending),
            Approved = mine.Count(r => r.Status == ReservationStatus.Approved),
            Rejected = mine.Count(r => r.Status == ReservationStatus.Rejected)
        });
    }

    // My requests: All / Pending / Approved / Disapproved tabs
    public async Task<IActionResult> MyRequests(string? status)
    {
        var mine = await _reservations.GetForUserAsync(CurrentUserId);
        var items = mine;
        if (Enum.TryParse<ReservationStatus>(status, true, out var parsed))
            items = mine.Where(r => r.Status == parsed).ToList();
        else
            status = null;

        return View(new MyRequestsViewModel
        {
            Status = status,
            Items = items,
            Total = mine.Count,
            Pending = mine.Count(r => r.Status == ReservationStatus.Pending),
            Approved = mine.Count(r => r.Status == ReservationStatus.Approved),
            Rejected = mine.Count(r => r.Status == ReservationStatus.Rejected)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await _reservations.GetByIdAsync(id);
        if (reservation is null || reservation.UserId != CurrentUserId)
            return NotFound();

        return View(reservation);
    }

    [HttpGet]
    public async Task<IActionResult> Create(DateTime? date)
    {
        var me = await _users.GetByIdAsync(CurrentUserId);
        return View(new ReservationFormModel
        {
            ReservedBy = me?.FullName ?? string.Empty,
            Email = me?.Email ?? string.Empty,
            Department = me?.Department ?? string.Empty,
            ReservationDate = date is not null && date.Value.Date >= AppClock.Today ? date.Value.Date : AppClock.Today,
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(9, 0, 0),
            NumberOfAttendees = 1
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationFormModel form)
    {
        var (data, name, uploadError) = await LetterUpload.ReadAsync(form.LetterFile);
        if (uploadError is not null)
            ModelState.AddModelError(nameof(form.LetterFile), uploadError);
        else if (data is null)
            ModelState.AddModelError(nameof(form.LetterFile), "Please attach your request letter.");

        if (!ModelState.IsValid)
            return View(form);

        var error = await _reservations.CreateAsync(CurrentUserId, form, data, name);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(form);
        }

        TempData["Success"] = "Your reservation request has been submitted. The administrator will review it.";
        return RedirectToAction(nameof(MyRequests));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _reservations.GetByIdAsync(id);
        if (r is null || r.UserId != CurrentUserId)
            return NotFound();

        if (r.Status != ReservationStatus.Pending)
        {
            TempData["Error"] = "Only pending reservations can be edited.";
            return RedirectToAction(nameof(MyRequests));
        }

        return View(new ReservationFormModel
        {
            Id = r.Id,
            ReservedBy = r.ReservedBy,
            Email = r.Email,
            Department = r.Department,
            Purpose = r.Purpose,
            EquipmentNeeded = r.EquipmentNeeded,
            ReservationDate = r.ReservationDate,
            StartTime = r.StartTime,
            EndTime = r.EndTime,
            NumberOfAttendees = r.NumberOfAttendees,
            ExistingLetterName = r.LetterFileName
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationFormModel form)
    {
        if (id != form.Id)
            return BadRequest();

        var (data, name, uploadError) = await LetterUpload.ReadAsync(form.LetterFile);
        if (uploadError is not null)
            ModelState.AddModelError(nameof(form.LetterFile), uploadError);

        if (!ModelState.IsValid)
        {
            form.ExistingLetterName ??= (await _reservations.GetByIdAsync(id))?.LetterFileName;
            return View(form);
        }

        var error = await _reservations.UpdateAsync(CurrentUserId, form, data, name);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            form.ExistingLetterName = (await _reservations.GetByIdAsync(id))?.LetterFileName;
            return View(form);
        }

        TempData["Success"] = "Reservation updated successfully.";
        return RedirectToAction(nameof(MyRequests));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var error = await _reservations.CancelAsync(id, CurrentUserId);
        if (error is null)
            TempData["Success"] = "Your reservation request was cancelled.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(MyRequests));
    }
}
