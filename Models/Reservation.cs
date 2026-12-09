using System.ComponentModel.DataAnnotations;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Models;

public class Reservation : BaseEntity
{
    /// <summary>Maximum number of students the Multi Media Room can hold.</summary>
    public const int MaxAttendees = 150;

    // Owner of the request (null only for requests made before accounts existed).
    public int? UserId { get; set; }
    public User? User { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Reserved by")]
    public string ReservedBy { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Purpose { get; set; } = string.Empty;

    [Required]
    [StringLength(1000)]
    [Display(Name = "Things needed for the event")]
    public string EquipmentNeeded { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Reservation date")]
    public DateTime ReservationDate { get; set; } = AppClock.Today;

    [Required]
    [Display(Name = "Start time")]
    public TimeSpan StartTime { get; set; } = new(8, 0, 0);

    [Required]
    [Display(Name = "End time")]
    public TimeSpan EndTime { get; set; } = new(9, 0, 0);

    [Range(1, MaxAttendees)]
    [Display(Name = "Number of attendees")]
    public int NumberOfAttendees { get; set; } = 1;

    // Request letter (file itself lives in ReservationAttachment).
    [StringLength(260)]
    public string? LetterFileName { get; set; }
    public ReservationAttachment? Attachment { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    // Filled in by the administrator when reviewing.
    [StringLength(1000)]
    public string? AdminComment { get; set; }

    /// <summary>Time the administrator allows the room to be used until (approved requests).</summary>
    public TimeSpan? ApprovedEndTime { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [StringLength(100)]
    public string? ReviewedBy { get; set; }

    [Display(Name = "Date submitted")]
    public DateTime CreatedAt { get; set; } = AppClock.Now;

    /// <summary>The end time that actually counts: the admin's cut-off if one was set.</summary>
    public TimeSpan EffectiveEndTime => ApprovedEndTime ?? EndTime;
}
