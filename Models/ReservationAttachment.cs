namespace MultiMediaRoomReservationSystem.Models;

// The request letter is stored in the database (not on disk) so it survives
// redeploys on hosts with temporary file systems such as Railway.
public class ReservationAttachment : BaseEntity
{
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }

    public byte[] Data { get; set; } = Array.Empty<byte>();
}
