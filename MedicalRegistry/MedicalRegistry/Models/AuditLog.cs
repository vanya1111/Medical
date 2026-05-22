namespace MedicalRegistry.Models;

public enum AuditAction
{
    Login,
    Logout,
    LoginFailed,
    ViewRecord,
    CreateRecord,
    UpdateRecord,
    DeleteRecord,
    ViewPatientList,
    CreateUser,
    UpdateUser,
    DeactivateUser,
    ViewAuditLog,
    IntegrityViolation,
    AccessDenied
}

public class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string TargetEntity { get; set; } = string.Empty; // e.g. "MedicalRecord#42"
    public string Details { get; set; } = string.Empty;
    public bool Success { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string MachineName { get; set; } = Environment.MachineName;

    // Navigation
    public User? User { get; set; }
}
