using System.ComponentModel.DataAnnotations;
using MultiMediaRoomReservationSystem.Services;

namespace MultiMediaRoomReservationSystem.Models;

// Rejects reservation dates that are before today (Philippine time).
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotInPastAttribute : ValidationAttribute
{
    public NotInPastAttribute() : base("You cannot reserve a date that has already passed.") { }

    public override bool IsValid(object? value) =>
        value is not DateTime date || date.Date >= AppClock.Today;
}
