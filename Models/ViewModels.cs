using System.ComponentModel.DataAnnotations;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Models;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Department / Course")]
    public string? Department { get; set; }

    [Required, StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

// Form model for creating/editing a request. Using a separate model (instead of
// binding Reservation directly) stops users from posting fields such as Status.
public class ReservationFormModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Reserved by")]
    public string ReservedBy { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Department")]
    public string Department { get; set; } = string.Empty;

    [Required, StringLength(500)]
    [Display(Name = "Purpose of the event")]
    public string Purpose { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    [Display(Name = "Things needed for the event")]
    public string EquipmentNeeded { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    [Display(Name = "Reservation date")]
    [NotInPast]
    public DateTime ReservationDate { get; set; } = AppClock.Today;

    [Required]
    [Display(Name = "Start time")]
    public TimeSpan StartTime { get; set; } = new(8, 0, 0);

    [Required]
    [Display(Name = "End time")]
    public TimeSpan EndTime { get; set; } = new(9, 0, 0);

    [Range(1, Reservation.MaxAttendees,
        ErrorMessage = "The Multi Media Room holds a maximum of 150 students.")]
    [Display(Name = "Number of attendees")]
    public int NumberOfAttendees { get; set; } = 1;

    [Display(Name = "Request letter")]
    public IFormFile? LetterFile { get; set; }

    // Shown on the edit page when a letter was already uploaded.
    public string? ExistingLetterName { get; set; }
}

public class ReviewViewModel
{
    public int Id { get; set; }

    [StringLength(1000)]
    [Display(Name = "Comment for the requester")]
    public string? Comment { get; set; }

    [Display(Name = "Room may be used until")]
    public TimeSpan? ApprovedEndTime { get; set; }
}

public class AdminDashboardViewModel
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int UserCount { get; set; }
    public List<Reservation> PendingList { get; set; } = new();
    public List<Reservation> UpcomingApproved { get; set; } = new();
}

// Month calendar shown on the user dashboard. Events = APPROVED reservations of ALL users.
public class CalendarViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int CurrentUserId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public List<Reservation> Events { get; set; } = new();
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
}

// "My requests" page with All / Pending / Approved / Disapproved tabs.
public class MyRequestsViewModel
{
    public string? Status { get; set; }
    public List<Reservation> Items { get; set; } = new();
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
}
