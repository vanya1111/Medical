namespace MedicalRegistry.Models;

/// <summary>In-memory session after successful login</summary>
public class UserSession
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string SessionToken { get; set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsDoctor => Role == UserRole.Doctor;
    public bool IsPatient => Role == UserRole.Patient;
}
