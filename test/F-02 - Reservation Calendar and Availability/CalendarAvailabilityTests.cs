using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Controllers;
using MultiMediaRoomReservationSystem.Models;

namespace MediSpace.Tests;

[TestClass]
public sealed class CalendarAvailabilityTests
{
    [TestMethod]
    public async Task TC06_CalendarShowsApprovedReservationSchedules()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var date = new DateTime(2099, 11, 18);
        var reservationId = await database.AddReservationAsync(userId, date, new(9, 0, 0), new(11, 0, 0), ReservationStatus.Approved);

        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Name, "Test User"), new Claim(ClaimTypes.Role, Roles.User)], "Test"));
        var controller = new ReservationsController(database.Reservations, new StubUserService())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        var result = await controller.Index(2099, 11);

        var model = (result as ViewResult)?.Model as CalendarViewModel;
        Assert.IsNotNull(model);
        Assert.AreEqual(reservationId, model.Events.Single().Id);
        Assert.AreEqual(date, model.Events[0].ReservationDate);
    }

    [TestMethod]
    public async Task TC07_UnreservedTimeCanBeRequested()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));

        var error = await database.Reservations.CreateAsync(userId, form, [1, 2], "request.pdf");

        Assert.IsNull(error);
        Assert.AreEqual(1, await database.Context.Reservations.CountAsync());
    }

    [TestMethod]
    public async Task TC08_ExistingReservationCanBeRetrievedWithCorrectSchedule()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var date = new DateTime(2099, 11, 18);
        var id = await database.AddReservationAsync(userId, date, new(9, 0, 0), new(11, 0, 0), ReservationStatus.Approved);

        var reservation = await database.Reservations.GetByIdAsync(id);

        Assert.IsNotNull(reservation);
        Assert.AreEqual(date, reservation.ReservationDate);
        Assert.AreEqual(new TimeSpan(9, 0, 0), reservation.StartTime);
        Assert.AreEqual(new TimeSpan(11, 0, 0), reservation.EndTime);
    }

    [TestMethod]
    public async Task TC09_OverlappingRequestedScheduleIsRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(9, 0, 0), new(11, 0, 0));
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(10, 0, 0), new(12, 0, 0));

        var error = await database.Reservations.CreateAsync(userId, form, [4], "overlap.pdf");

        Assert.AreEqual("That time overlaps another pending or approved reservation.", error);
        Assert.AreEqual(1, await database.Context.Reservations.CountAsync());
    }

    [TestMethod]
    public async Task TC10_HistoricalAndUpcomingApprovedSchedulesAreReturned()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var historicalId = await database.AddReservationAsync(userId, new DateTime(2020, 11, 18), new(9, 0, 0), new(10, 0, 0), ReservationStatus.Approved);
        var upcomingId = await database.AddReservationAsync(userId, new DateTime(2099, 11, 18), new(10, 0, 0), new(11, 0, 0), ReservationStatus.Approved);

        var schedules = await database.Reservations.GetApprovedAsync();

        CollectionAssert.AreEquivalent(new[] { historicalId, upcomingId }, schedules.Select(r => r.Id).ToArray());
    }
}
