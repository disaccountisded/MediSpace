using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiMediaRoomReservationSystem.Models;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Controllers;

// Download of the request letter. Only the owner of the reservation or an admin may open it.
[Authorize]
public class LettersController : AppController
{
    private readonly IReservationService _reservations;

    public LettersController(IReservationService reservations)
    {
        _reservations = reservations;
    }

    // Save the letter to the computer.
    [HttpGet]
    public Task<IActionResult> Download(int id) => Serve(id, inline: false);

    // Show the letter inside the page (used by the admin's Preview window).
    // Only the file bytes are sent; the browser (PDF/image) or the page script (.docx) draws them.
    [HttpGet]
    public Task<IActionResult> Preview(int id) => Serve(id, inline: true);

    private async Task<IActionResult> Serve(int id, bool inline)
    {
        var reservation = await _reservations.GetByIdAsync(id);
        if (reservation is null || string.IsNullOrEmpty(reservation.LetterFileName))
            return NotFound();

        if (!User.IsInRole(Roles.Admin) && reservation.UserId != CurrentUserId)
            return NotFound();

        var attachment = await _reservations.GetAttachmentAsync(id);
        if (attachment is null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        // Content type comes from our own allow-list, never from what the browser claimed.
        var contentType = LetterUpload.ContentTypeFor(reservation.LetterFileName);

        // No file name => the browser shows it inline instead of downloading it.
        return inline
            ? File(attachment.Data, contentType)
            : File(attachment.Data, contentType, reservation.LetterFileName);
    }
}
