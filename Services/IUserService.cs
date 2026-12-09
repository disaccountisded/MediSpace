using MultiMediaRoomReservationSystem.Models;

namespace MultiMediaRoomReservationSystem.Services;

public interface IUserService
{
    Task<User?> ValidateCredentialsAsync(string email, string password);
    Task<(User? User, string? Error)> RegisterAsync(RegisterViewModel model);
    Task<User?> GetByIdAsync(int id);
    Task EnsureAdminAsync(string name, string email, string password);
}
