using MedicalRegistry.Data;
using MedicalRegistry.Models;

namespace MedicalRegistry.Services;

public class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db) => _db = db;

    public void Log(
        AuditAction action,
        bool success,
        string details = "",
        string targetEntity = "",
        UserSession? session = null)
    {
        var entry = new AuditLog
        {
            Action = action,
            Success = success,
            Details = details,
            TargetEntity = targetEntity,
            Timestamp = DateTime.UtcNow,
            MachineName = Environment.MachineName
        };

        if (session != null)
        {
            entry.UserId = session.UserId;
            entry.Username = session.Username;
            entry.UserRole = session.Role.ToString();
        }
        else
        {
            entry.Username = "anonymous";
            entry.UserRole = "none";
        }

        _db.AuditLogs.Add(entry);
        _db.SaveChanges();
    }

    public List<AuditLog> GetAll(int page = 1, int pageSize = 100)
    {
        return _db.AuditLogs
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    public List<AuditLog> GetByUser(int userId)
    {
        return _db.AuditLogs
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .ToList();
    }

    public List<AuditLog> Search(string? username, AuditAction? action, DateTime? from, DateTime? to)
    {
        var query = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(username))
            query = query.Where(a => a.Username.Contains(username));

        if (action.HasValue)
            query = query.Where(a => a.Action == action.Value);

        if (from.HasValue)
            query = query.Where(a => a.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(a => a.Timestamp <= to.Value);

        return query.OrderByDescending(a => a.Timestamp).Take(500).ToList();
    }
}
