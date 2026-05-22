using MedicalRegistry.Data;
using MedicalRegistry.Models;

namespace MedicalRegistry.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    // Simple in-memory lockout tracker
    private static readonly Dictionary<string, (int Count, DateTime Until)> _lockouts = new();

    public AuthService(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>Attempts login. Returns session on success, null on failure.</summary>
    public UserSession? Login(string username, string password)
    {
        username = username.Trim().ToLowerInvariant();

        // Check lockout
        if (_lockouts.TryGetValue(username, out var lockout) &&
            lockout.Until > DateTime.UtcNow)
        {
            _audit.Log(AuditAction.LoginFailed, false,
                $"Account locked until {lockout.Until:HH:mm:ss}", username);
            return null;
        }

        var user = _db.Users.FirstOrDefault(u =>
            u.Username == username && u.IsActive);

        if (user == null || !CryptoService.VerifyPassword(password, user.PasswordHash))
        {
            // Increment lockout counter
            if (!_lockouts.TryGetValue(username, out var lk))
                lk = (0, DateTime.MinValue);

            int newCount = lk.Count + 1;
            var until = newCount >= AppConfig.MaxLoginAttempts
                ? DateTime.UtcNow.AddMinutes(AppConfig.LockoutMinutes)
                : DateTime.MinValue;

            _lockouts[username] = (newCount, until);

            _audit.Log(AuditAction.LoginFailed, false,
                $"Invalid credentials (attempt {newCount})", username);
            return null;
        }

        // Success — reset lockout
        _lockouts.Remove(username);

        user.LastLoginAt = DateTime.UtcNow;
        _db.SaveChanges();

        var session = new UserSession
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Role = user.Role
        };

        _audit.Log(AuditAction.Login, true,
            $"Login successful from {Environment.MachineName}", "Session", session);

        return session;
    }

    public void Logout(UserSession session)
    {
        _audit.Log(AuditAction.Logout, true, "User logged out", "Session", session);
    }

    public bool IsLockedOut(string username)
    {
        username = username.Trim().ToLowerInvariant();
        return _lockouts.TryGetValue(username, out var lk) &&
               lk.Until > DateTime.UtcNow;
    }

    public string GetLockoutMessage(string username)
    {
        username = username.Trim().ToLowerInvariant();
        if (_lockouts.TryGetValue(username, out var lk) && lk.Until > DateTime.UtcNow)
        {
            var remaining = (lk.Until - DateTime.UtcNow).Minutes + 1;
            return $"Аккаунт заблоковано. Спробуйте через {remaining} хв.";
        }
        return string.Empty;
    }
}
