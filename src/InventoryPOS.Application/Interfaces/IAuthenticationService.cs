using InventoryPOS.Domain.Entities;

namespace InventoryPOS.Application.Interfaces;

public interface IAuthenticationService
{
    Task<(bool Success, string Message, User? User)> LoginAsync(string username, string password);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}
