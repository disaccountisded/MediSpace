using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Services;

public interface IReservationService
{
    Task<List<Reservation>> GetAllAsync();
    Task<List<Reservation>> GetForUserAsync(int userId);
    Task<List<Reservation>> GetApprovedAsync();
    Task<Reservation?> GetByIdAsync(int id);
    Task<ReservationAttachment?> GetAttachmentAsync(int reservationId);

    // Requester actions. Every one of them checks that the request belongs to userId.
    Task<string?> CreateAsync(int userId, ReservationFormModel form, byte[]? letterData, string? letterName);
    Task<string?> UpdateAsync(int userId, ReservationFormModel form, byte[]? letterData, string? letterName);
    Task<string?> CancelAsync(int id, int userId);

    // Administrator actions.
    Task<string?> ApproveAsync(int id, string adminName, string? comment, TimeSpan? approvedEndTime);
    Task<string?> RejectAsync(int id, string adminName, string comment);
    Task<bool> DeleteAsync(int id);
}
