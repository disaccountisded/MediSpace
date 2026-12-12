using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Models;

namespace MediSpace.Tests;

[TestClass]
public sealed class ScheduleCoordinationTests
{
    [TestMethod]
    public async Task TC21_ConflictingReservationRequestIsDetected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(11, 0, 0), ReservationStatus.Approved);
        var request = TestForm.Create(new DateTime(2099, 11, 18), new(10, 30, 0), new(12, 0, 0));

        var error = await database.Reservations.CreateAsync(userId, request, [1], "conflict.pdf");

        Assert.AreEqual("That time overlaps another pending or approved reservation.", error);
        Assert.AreEqual(1, await database.Context.Reservations.CountAsync());
    }

    [TestMethod]
    public async Task TC22_ConflictDoesNotChangeOriginalOrCreateAnotherReservation()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var originalId = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(11, 0, 0), ReservationStatus.Approved);
        var request = TestForm.Create(new DateTime(2099, 11, 18), new(10, 0, 0), new(12, 0, 0));

        var error = await database.Reservations.CreateAsync(userId, request, [2], "conflict.pdf");
        var original = await database.Reservations.GetByIdAsync(originalId);

        Assert.IsNotNull(error);
        Assert.IsNotNull(original);
        Assert.AreEqual(new TimeSpan(9, 0, 0), original.StartTime);
        Assert.AreEqual(new TimeSpan(11, 0, 0), original.EndTime);
        Assert.AreEqual(1, await database.Context.Reservations.CountAsync());
    }

    [TestMethod]
    public async Task TC23_AdministratorCanRecordAgreedEarlierEndTimeDuringApproval()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var originalId = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(11, 0, 0));

        var error = await database.Reservations.ApproveAsync(originalId, "Site Admin", "Holder agreed to use until 10:00 AM.", new(10, 0, 0));
        var original = await database.Reservations.GetByIdAsync(originalId);

        Assert.IsNull(error);
        Assert.IsNotNull(original);
        Assert.AreEqual(ReservationStatus.Approved, original.Status);
        Assert.AreEqual(new TimeSpan(10, 0, 0), original.ApprovedEndTime);
        Assert.AreEqual(new TimeSpan(10, 0, 0), original.EffectiveEndTime);
        Assert.AreEqual("Holder agreed to use until 10:00 AM.", original.AdminComment);
    }

    [TestMethod]
    public async Task TC24_AdjacentReservationsCanBothBeApprovedAfterAdjustment()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var date = new DateTime(2099, 11, 18);
        var originalId = await database.AddReservationAsync(userId, date, new(9, 0, 0), new(11, 0, 0));
        var secondId = await database.AddReservationAsync(userId, date, new(10, 0, 0), new(12, 0, 0));

        var adjustmentError = await database.Reservations.ApproveAsync(originalId, "Site Admin", "Agreed adjustment", new(10, 0, 0));
        var secondApprovalError = await database.Reservations.ApproveAsync(secondId, "Site Admin", null, null);
        var original = await database.Reservations.GetByIdAsync(originalId);
        var second = await database.Reservations.GetByIdAsync(secondId);

        Assert.IsNull(adjustmentError);
        Assert.IsNull(secondApprovalError);
        Assert.IsNotNull(original);
        Assert.IsNotNull(second);
        Assert.AreEqual(new TimeSpan(10, 0, 0), original.EffectiveEndTime);
        Assert.AreEqual(new TimeSpan(10, 0, 0), second.StartTime);
        Assert.AreEqual(ReservationStatus.Approved, original.Status);
        Assert.AreEqual(ReservationStatus.Approved, second.Status);
    }

    [TestMethod]
    public async Task TC25_UpdatedReservationRecordsRetainTheirSchedulesAndDetails()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var date = new DateTime(2099, 11, 18);
        var originalId = await database.AddReservationAsync(userId, date, new(9, 0, 0), new(11, 0, 0), ReservationStatus.Pending, "Original seminar", "Projector");
        var secondId = await database.AddReservationAsync(userId, date, new(10, 0, 0), new(12, 0, 0), ReservationStatus.Pending, "Second seminar", "Microphone");

        await database.Reservations.ApproveAsync(originalId, "Site Admin", "Adjusted by agreement", new(10, 0, 0));
        await database.Reservations.ApproveAsync(secondId, "Site Admin", null, null);

        var schedules = await database.Reservations.GetApprovedAsync();
        var original = schedules.Single(r => r.Id == originalId);
        var second = schedules.Single(r => r.Id == secondId);

        Assert.AreEqual(new TimeSpan(9, 0, 0), original.StartTime);
        Assert.AreEqual(new TimeSpan(10, 0, 0), original.EffectiveEndTime);
        Assert.AreEqual("Original seminar", original.Purpose);
        Assert.AreEqual(new TimeSpan(10, 0, 0), second.StartTime);
        Assert.AreEqual(new TimeSpan(12, 0, 0), second.EffectiveEndTime);
        Assert.AreEqual("Second seminar", second.Purpose);
        Assert.IsFalse(original.StartTime < second.EffectiveEndTime && original.EffectiveEndTime > second.StartTime);
    }
}
