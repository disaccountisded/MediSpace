using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Data;
using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Services;

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _context;

    public ReservationService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Lists never load the letter file (ReservationAttachment) - only its name.
    private static List<Reservation> Sort(IEnumerable<Reservation> items) =>
        items.OrderByDescending(r => r.ReservationDate)
             .ThenBy(r => r.StartTime)
             .ToList();

    public async Task<List<Reservation>> GetAllAsync() =>
        Sort(await _context.Reservations.AsNoTracking().ToListAsync());

    public async Task<List<Reservation>> GetForUserAsync(int userId) =>
        Sort(await _context.Reservations.AsNoTracking()
            .Where(r => r.UserId == userId).ToListAsync());

    // Approved reservations of every user (shown on the shared calendar).
    public async Task<List<Reservation>> GetApprovedAsync() =>
        Sort(await _context.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Approved).ToListAsync());

    public Task<Reservation?> GetByIdAsync(int id) =>
        _context.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

    public Task<ReservationAttachment?> GetAttachmentAsync(int reservationId) =>
        _context.ReservationAttachments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.ReservationId == reservationId);

    // There is NO maximum number of hours for a request and no fixed opening hours:
    // the administrator decides, when approving, until what time the room may be used.
    private static string? Validate(ReservationFormModel form)
    {
        if (form.ReservationDate.Date < AppClock.Today)
            return "You cannot reserve a date that has already passed.";

        // Today is allowed, but not a start time that has already gone by.
        if (form.ReservationDate.Date == AppClock.Today && form.StartTime < AppClock.Now.TimeOfDay)
            return "That start time has already passed. Please choose a later time today or another date.";

        if (form.StartTime >= form.EndTime)
            return "The end time must be later than the start time.";

        if (form.NumberOfAttendees < 1 || form.NumberOfAttendees > Reservation.MaxAttendees)
            return $"The Multi Media Room can hold a maximum of {Reservation.MaxAttendees} students.";

        return null;
    }

    private async Task<bool> HasConflictAsync(
        DateTime date, TimeSpan start, TimeSpan end, int? excludedId = null)
    {
        // Half-open interval comparison allows one booking to start exactly
        // when the previous booking ends (for example, 9:00-10:00 and 10:00-11:00).
        var candidates = await _context.Reservations
            .AsNoTracking()
            .Where(existing =>
                existing.ReservationDate == date.Date &&
                existing.Id != (excludedId ?? 0) &&
                existing.Status != ReservationStatus.Rejected)
            .ToListAsync();

        return candidates.Any(existing =>
            start < existing.EffectiveEndTime && end > existing.StartTime);
    }

    public async Task<string?> CreateAsync(
        int userId, ReservationFormModel form, byte[]? letterData, string? letterName)
    {
        if (letterData is null || string.IsNullOrWhiteSpace(letterName))
            return "Please attach your request letter.";

        var error = Validate(form);
        if (error is not null)
            return error;

        if (await HasConflictAsync(form.ReservationDate, form.StartTime, form.EndTime))
            return "That time overlaps another pending or approved reservation.";

        var reservation = new Reservation
        {
            UserId = userId,
            ReservedBy = form.ReservedBy.Trim(),
            Email = form.Email.Trim(),
            Department = form.Department.Trim(),
            Purpose = form.Purpose.Trim(),
            EquipmentNeeded = form.EquipmentNeeded.Trim(),
            ReservationDate = form.ReservationDate.Date,
            StartTime = form.StartTime,
            EndTime = form.EndTime,
            NumberOfAttendees = form.NumberOfAttendees,
            LetterFileName = letterName,
            Status = ReservationStatus.Pending,
            CreatedAt = AppClock.Now,
            Attachment = new ReservationAttachment { Data = letterData }
        };

        _context.Reservations.Add(reservation);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> UpdateAsync(
        int userId, ReservationFormModel form, byte[]? letterData, string? letterName)
    {
        var existing = await _context.Reservations
            .Include(r => r.Attachment)
            .FirstOrDefaultAsync(r => r.Id == form.Id && r.UserId == userId);

        if (existing is null)
            return "Reservation was not found.";

        if (existing.Status != ReservationStatus.Pending)
            return "Only pending reservations can be edited.";

        var error = Validate(form);
        if (error is not null)
            return error;

        if (await HasConflictAsync(form.ReservationDate, form.StartTime, form.EndTime, existing.Id))
            return "That time overlaps another pending or approved reservation.";

        existing.ReservedBy = form.ReservedBy.Trim();
        existing.Email = form.Email.Trim();
        existing.Department = form.Department.Trim();
        existing.Purpose = form.Purpose.Trim();
        existing.EquipmentNeeded = form.EquipmentNeeded.Trim();
        existing.ReservationDate = form.ReservationDate.Date;
        existing.StartTime = form.StartTime;
        existing.EndTime = form.EndTime;
        existing.NumberOfAttendees = form.NumberOfAttendees;

        // A new letter is optional when editing; keep the old one otherwise.
        if (letterData is not null && !string.IsNullOrWhiteSpace(letterName))
        {
            existing.LetterFileName = letterName;
            if (existing.Attachment is null)
                existing.Attachment = new ReservationAttachment { Data = letterData };
            else
                existing.Attachment.Data = letterData;
        }

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> CancelAsync(int id, int userId)
    {
        var reservation = await _context.Reservations
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation is null)
            return "Reservation was not found.";

        if (reservation.Status != ReservationStatus.Pending)
            return "Only pending reservations can be cancelled. Please contact the administrator.";

        _context.Reservations.Remove(reservation);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ApproveAsync(
        int id, string adminName, string? comment, TimeSpan? approvedEndTime)
    {
        var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
            return "Reservation was not found.";

        if (reservation.Status != ReservationStatus.Pending)
            return "Only pending reservations can be approved.";

        // The admin may shorten or extend the time the room can be used.
        var end = approvedEndTime ?? reservation.EndTime;
        if (end <= reservation.StartTime)
            return "The 'use until' time must be later than the start time.";

        // Re-check immediately before approval.
        var approvedCandidates = await _context.Reservations
            .AsNoTracking()
            .Where(other =>
                other.Id != reservation.Id &&
                other.ReservationDate == reservation.ReservationDate &&
                other.Status == ReservationStatus.Approved)
            .ToListAsync();

        var conflict = approvedCandidates.Any(other =>
            reservation.StartTime < other.EffectiveEndTime && end > other.StartTime);

        if (conflict)
            return "This request conflicts with an already approved reservation.";

        reservation.Status = ReservationStatus.Approved;
        reservation.ApprovedEndTime = end;
        reservation.AdminComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        reservation.ReviewedBy = adminName;
        reservation.ReviewedAt = AppClock.Now;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> RejectAsync(int id, string adminName, string comment)
    {
        var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
            return "Reservation was not found.";

        if (reservation.Status != ReservationStatus.Pending)
            return "Only pending reservations can be disapproved.";

        reservation.Status = ReservationStatus.Rejected;
        reservation.ApprovedEndTime = null;
        reservation.AdminComment = comment.Trim();
        reservation.ReviewedBy = adminName;
        reservation.ReviewedAt = AppClock.Now;
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var reservation = await _context.Reservations.FindAsync(id);
        if (reservation is null)
            return false;

        _context.Reservations.Remove(reservation);
        await _context.SaveChangesAsync();
        return true;
    }
}
