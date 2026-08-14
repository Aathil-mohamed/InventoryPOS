using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using BCrypt.Net;

namespace InventoryPOS.Infrastructure.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuthenticationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }

    public async Task<(bool Success, string Message, User? User)> LoginAsync(string username, string password)
    {
        var users = await _unitOfWork.Users.FindAsync(u => u.Username == username);
        var user = users.FirstOrDefault();

        if (user == null)
        {
            return (false, "Invalid username or password.", null);
        }

        if (!user.IsActive)
        {
            return (false, "Account is disabled. Contact system administrator.", null);
        }

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
        {
            return (false, $"Account is locked. Try again after {user.LockoutEnd.Value.ToLocalTime():HH:mm:ss}.", null);
        }

        if (!VerifyPassword(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
            }
            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return (false, "Invalid username or password.", null);
        }

        // Successful Login
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = DateTime.UtcNow;
        _unitOfWork.Users.Update(user);

        // Audit Log
        await _unitOfWork.AuditLogs.AddAsync(new AuditLog
        {
            Username = user.Username,
            Action = AuditAction.Login,
            ModuleName = "Authentication",
            Details = $"User {user.Username} logged in successfully as {user.Role}."
        });

        await _unitOfWork.SaveChangesAsync();

        return (true, "Login successful.", user);
    }
}
