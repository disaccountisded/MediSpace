using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MultiMediaRoomReservationSystem.Data;
using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly PasswordHasher<User> _hasher = new();

    public UserService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public async Task<User?> ValidateCredentialsAsync(string email, string password)
    {
        var normalized = Normalize(email);
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalized);
        if (user is null)
            return null;

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    public async Task<(User? User, string? Error)> RegisterAsync(RegisterViewModel model)
    {
        var email = Normalize(model.Email);
        if (await _context.Users.AnyAsync(u => u.Email == email))
            return (null, "An account with that email already exists.");

        var user = new User
        {
            FullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}",
            Email = email,
            Department = string.IsNullOrWhiteSpace(model.Department) ? null : model.Department.Trim(),
            Role = Roles.User,   // public sign-up can never create an admin
            CreatedAt = AppClock.Now
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return (user, null);
    }

    public Task<User?> GetByIdAsync(int id) =>
        _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public async Task EnsureAdminAsync(string name, string email, string password)
    {
        var normalized = Normalize(email);
        var existing = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalized);
        if (existing is not null)
        {
            // Make sure the configured admin e-mail really is an admin; keep its password.
            if (existing.Role != Roles.Admin)
            {
                existing.Role = Roles.Admin;
                await _context.SaveChangesAsync();
            }
            return;
        }

        var admin = new User
        {
            FullName = name,
            Email = normalized,
            Role = Roles.Admin,
            CreatedAt = AppClock.Now
        };
        admin.PasswordHash = _hasher.HashPassword(admin, password);
        _context.Users.Add(admin);
        await _context.SaveChangesAsync();
    }
}
