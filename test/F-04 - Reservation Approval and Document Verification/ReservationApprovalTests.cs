using Microsoft.AspNetCore.Mvc;
using MultiMediaRoomReservationSystem.Controllers;
using MultiMediaRoomReservationSystem.Models;

namespace MediSpace.Tests;

[TestClass]
public sealed class ReservationApprovalTests
{
    [TestMethod]
    public async Task TC16_AdministratorCanListPendingRequests()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var pendingId = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));
        await database.AddReservationAsync(userId, new DateTime(2099, 11, 19), new(9, 0, 0), new(10, 0, 0), ReservationStatus.Approved);
        var controller = new AdminController(database.Reservations, database.Context);

        var result = await controller.Reservations(nameof(ReservationStatus.Pending));

        var reservations = (result as ViewResult)?.Model as List<Reservation>;
        Assert.IsNotNull(reservations);
        Assert.AreEqual(1, reservations.Count);
        Assert.AreEqual(pendingId, reservations[0].Id);
        Assert.AreEqual(ReservationStatus.Pending, reservations[0].Status);
    }

    [TestMethod]
    public async Task TC17_ReservationDocumentCanBeRetrievedWithCorrectReservationId()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var reservationId = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));

        var attachment = await database.Reservations.GetAttachmentAsync(reservationId);

        Assert.IsNotNull(attachment);
        Assert.AreEqual(reservationId, attachment.ReservationId);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, attachment.Data);
    }

    [TestMethod]
    public async Task TC18_ValidPendingReservationCanBeApproved()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var id = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));

        var error = await database.Reservations.ApproveAsync(id, "Site Admin", "Reviewed", null);
        var reservation = await database.Reservations.GetByIdAsync(id);

        Assert.IsNull(error);
        Assert.IsNotNull(reservation);
        Assert.AreEqual(ReservationStatus.Approved, reservation.Status);
        Assert.AreEqual("Site Admin", reservation.ReviewedBy);
        Assert.AreEqual("Reviewed", reservation.AdminComment);
    }

    [TestMethod]
    public async Task TC19_PendingReservationCanBeRejectedWithReason()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var id = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));

        var error = await database.Reservations.RejectAsync(id, "Site Admin", "Room is unavailable.");
        var reservation = await database.Reservations.GetByIdAsync(id);

        Assert.IsNull(error);
        Assert.IsNotNull(reservation);
        Assert.AreEqual(ReservationStatus.Rejected, reservation.Status);
        Assert.AreEqual("Room is unavailable.", reservation.AdminComment);
    }

    [TestMethod]
    public async Task TC20_ProcessedReservationDisplaysPersistedDecision()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var id = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));
        await database.Reservations.RejectAsync(id, "Site Admin", "Incomplete request.");

        var reservation = await database.Reservations.GetByIdAsync(id);

        Assert.IsNotNull(reservation);
        Assert.AreEqual(ReservationStatus.Rejected, reservation.Status);
        Assert.AreEqual("Incomplete request.", reservation.AdminComment);
        Assert.IsNotNull(reservation.ReviewedAt);
    }
}
