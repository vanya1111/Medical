namespace MedicalRegistry.Models;

public enum RecordStatus
{
    Active,      // Активний
    Completed,   // Завершений
    Archived     // Архівний
}

public class MedicalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }

    // Encrypted fields
    public string EncryptedDiagnosis { get; set; } = string.Empty;
    public string EncryptedTreatment { get; set; } = string.Empty;
    public string EncryptedNotes { get; set; } = string.Empty;
    public string EncryptedMedications { get; set; } = string.Empty;

    // Integrity
    public string HmacSignature { get; set; } = string.Empty;

    // Metadata
    public string RecordType { get; set; } = string.Empty;
    public RecordStatus Status { get; set; } = RecordStatus.Active;
    public DateTime RecordDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;

    // Navigation
    public User? Patient { get; set; }
    public User? Doctor { get; set; }
}

/// <summary>Decrypted view — NOT persisted to DB</summary>
public class MedicalRecordDecrypted
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string RecordType { get; set; } = string.Empty;
    public RecordStatus Status { get; set; }
    public DateTime RecordDate { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string Treatment { get; set; } = string.Empty;
    public string Medications { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool IntegrityValid { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
