namespace MedicalRegistry.Models;

public enum UserRole
{
    Admin,
    Doctor,
    Patient
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    // Navigation
    public ICollection<MedicalRecord> MedicalRecordsAsPatient { get; set; } = new List<MedicalRecord>();
    public ICollection<MedicalRecord> MedicalRecordsAsDoctor { get; set; } = new List<MedicalRecord>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
