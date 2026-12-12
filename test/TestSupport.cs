using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using MultiMediaRoomReservationSystem.Data;
using MultiMediaRoomReservationSystem.Models;
using MultiMediaRoomReservationSystem.Services;

namespace MediSpace.Tests;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private TestDatabase(SqliteConnection connection, ApplicationDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public ApplicationDbContext Context { get; }
    public ReservationService Reservations => new(Context);

    public static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return new TestDatabase(connection, context);
    }

    public async Task<int> AddUserAsync(string email = "user@example.test", string role = Roles.User)
    {
        var user = new User
        {
            FullName = "Test User",
            Email = email,
            Department = "Testing",
            PasswordHash = "not-used",
            Role = role,
            CreatedAt = new DateTime(2026, 1, 1)
        };
        Context.Users.Add(user);
        await Context.SaveChangesAsync();
        return user.Id;
    }

    public async Task<int> AddReservationAsync(
        int userId,
        DateTime date,
        TimeSpan start,
        TimeSpan end,
        ReservationStatus status = ReservationStatus.Pending,
        string purpose = "Seminar",
        string equipment = "Projector")
    {
        var reservation = new Reservation
        {
            UserId = userId,
            ReservedBy = "Test User",
            Email = "user@example.test",
            Department = "Testing",
            Purpose = purpose,
            EquipmentNeeded = equipment,
            ReservationDate = date.Date,
            StartTime = start,
            EndTime = end,
            NumberOfAttendees = 10,
            LetterFileName = "request.pdf",
            Attachment = new ReservationAttachment { Data = [1, 2, 3] },
            Status = status,
            CreatedAt = new DateTime(2026, 1, 1)
        };
        Context.Reservations.Add(reservation);
        await Context.SaveChangesAsync();
        return reservation.Id;
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal static class TestForm
{
    public static ReservationFormModel Create(DateTime date, TimeSpan start, TimeSpan end) => new()
    {
        ReservedBy = "Test User",
        Email = "user@example.test",
        Department = "Testing",
        Purpose = "Seminar",
        EquipmentNeeded = "Projector",
        ReservationDate = date,
        StartTime = start,
        EndTime = end,
        NumberOfAttendees = 10
    };
}

internal sealed class StubUserService : IUserService
{
    public Task<User?> ValidateCredentialsAsync(string email, string password) => Task.FromResult<User?>(null);
    public Task<(User? User, string? Error)> RegisterAsync(RegisterViewModel model) => Task.FromResult<(User?, string?)>((null, null));
    public Task<User?> GetByIdAsync(int id) => Task.FromResult<User?>(null);
    public Task EnsureAdminAsync(string name, string email, string password) => Task.CompletedTask;
}
