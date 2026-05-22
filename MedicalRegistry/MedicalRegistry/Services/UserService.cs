using MedicalRegistry.Data;
using MedicalRegistry.Models;

namespace MedicalRegistry.Services;

public class UserService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public UserService(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public List<User> GetAll() =>
        _db.Users.Where(u => !false).OrderBy(u => u.FullName).ToList();

    public List<User> GetByRole(UserRole role) =>
        _db.Users.Where(u => u.Role == role && u.IsActive).OrderBy(u => u.FullName).ToList();

    public User? GetById(int id) =>
        _db.Users.FirstOrDefault(u => u.Id == id);

    public (bool success, string error) CreateUser(
        string username, string password, string fullName,
        string email, UserRole role, UserSession createdBy)
    {
        if (_db.Users.Any(u => u.Username == username.Trim().ToLowerInvariant()))
            return (false, "Користувач із таким логіном вже існує.");

        if (password.Length < 8)
            return (false, "Пароль має бути не менше 8 символів.");

        var user = new User
        {
            Username = username.Trim().ToLowerInvariant(),
            PasswordHash = CryptoService.HashPassword(password),
            FullName = fullName.Trim(),
            Email = email.Trim(),
            Role = role,
            IsActive = true
        };

        _db.Users.Add(user);
        _db.SaveChanges();

        _audit.Log(AuditAction.CreateUser, true,
            $"Created user '{user.Username}' role={role}", $"User#{user.Id}", createdBy);

        return (true, string.Empty);
    }

    public (bool success, string error) UpdateUser(
        int userId, string fullName, string email,
        bool isActive, UserSession updatedBy)
    {
        var user = _db.Users.Find(userId);
        if (user == null) return (false, "Користувача не знайдено.");

        user.FullName = fullName.Trim();
        user.Email = email.Trim();
        user.IsActive = isActive;
        _db.SaveChanges();

        _audit.Log(isActive ? AuditAction.UpdateUser : AuditAction.DeactivateUser,
            true, $"Updated user '{user.Username}'", $"User#{userId}", updatedBy);

        return (true, string.Empty);
    }

    public (bool success, string error) ChangePassword(
        int userId, string newPassword, UserSession changedBy)
    {
        var user = _db.Users.Find(userId);
        if (user == null) return (false, "Користувача не знайдено.");

        if (newPassword.Length < 8)
            return (false, "Пароль має бути не менше 8 символів.");

        user.PasswordHash = CryptoService.HashPassword(newPassword);
        _db.SaveChanges();

        _audit.Log(AuditAction.UpdateUser, true,
            $"Password changed for '{user.Username}'", $"User#{userId}", changedBy);

        return (true, string.Empty);
    }
}
