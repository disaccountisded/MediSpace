using System.ComponentModel.DataAnnotations;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Models;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public class User : BaseEntity
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Department { get; set; }

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    // "Admin" or "User". Only the seeded administrator account is an Admin;
    // everyone who registers through the website is a User.
    [Required, StringLength(20)]
    public string Role { get; set; } = Roles.User;

    public DateTime CreatedAt { get; set; } = AppClock.Now;

    public List<Reservation> Reservations { get; set; } = new();
}
