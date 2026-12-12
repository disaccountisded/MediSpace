using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Models;

namespace MediSpace.Tests;

[TestClass]
public sealed class ReservationSubmissionTests
{
    [TestMethod]
    public async Task TC11_ValidReservationRequestIsSavedAsPending()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));

        var error = await database.Reservations.CreateAsync(userId, form, [1, 2, 3], "request.pdf");
        var saved = (await database.Reservations.GetForUserAsync(userId)).Single();

        Assert.IsNull(error);
        Assert.AreEqual(ReservationStatus.Pending, saved.Status);
        Assert.AreEqual("Seminar", saved.Purpose);
    }

    [TestMethod]
    public async Task TC12_MissingRequiredTimeValidationPreventsSubmission()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), TimeSpan.Zero, TimeSpan.Zero);

        var error = await database.Reservations.CreateAsync(userId, form, [1], "request.pdf");

        Assert.AreEqual("The end time must be later than the start time.", error);
        Assert.AreEqual(0, await database.Context.Reservations.CountAsync());
    }

    [TestMethod]
    public async Task TC13_EventDescriptionAndPreparationRequirementsArePersisted()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));
        form.Purpose = "Seminar presentation";
        form.EquipmentNeeded = "Projector, microphone, and chairs";

        var error = await database.Reservations.CreateAsync(userId, form, [7], "request.pdf");
        var saved = (await database.Reservations.GetForUserAsync(userId)).Single();

        Assert.IsNull(error);
        Assert.AreEqual("Seminar presentation", saved.Purpose);
        Assert.AreEqual("Projector, microphone, and chairs", saved.EquipmentNeeded);
    }

    [TestMethod]
    public async Task TC14_SupportingLetterIsAttachedToItsReservation()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));
        var bytes = new byte[] { 10, 20, 30, 40 };

        var error = await database.Reservations.CreateAsync(userId, form, bytes, "seminar-letter.pdf");
        var saved = (await database.Reservations.GetForUserAsync(userId)).Single();
        var attachment = await database.Reservations.GetAttachmentAsync(saved.Id);

        Assert.IsNull(error);
        Assert.AreEqual("seminar-letter.pdf", saved.LetterFileName);
        Assert.IsNotNull(attachment);
        CollectionAssert.AreEqual(bytes, attachment.Data);
        Assert.AreEqual(saved.Id, attachment.ReservationId);
    }

    [TestMethod]
    public async Task TC15_SubmittedReservationDetailsMatchSavedValues()
    {
        await using var database = await TestDatabase.CreateAsync();
        var userId = await database.AddUserAsync();
        var form = TestForm.Create(new DateTime(2099, 11, 18), new(9, 0, 0), new(10, 0, 0));
        form.Purpose = "Research seminar";
        form.EquipmentNeeded = "Projector and chairs";

        var error = await database.Reservations.CreateAsync(userId, form, [9], "request.pdf");
        var saved = (await database.Reservations.GetForUserAsync(userId)).Single();
        var retrieved = await database.Reservations.GetByIdAsync(saved.Id);

        Assert.IsNull(error);
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("Research seminar", retrieved.Purpose);
        Assert.AreEqual("Projector and chairs", retrieved.EquipmentNeeded);
        Assert.AreEqual(new TimeSpan(9, 0, 0), retrieved.StartTime);
        Assert.AreEqual(new TimeSpan(10, 0, 0), retrieved.EndTime);
    }
}
