using MedicalRegistry.Data;
using MedicalRegistry.Models;

namespace MedicalRegistry.Services;

public class MedicalRecordService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public MedicalRecordService(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    // ─── CREATE ────────────────────────────────────────────────────────

    public (bool success, string error, int id) CreateRecord(
        int patientId, int doctorId, string recordType,
        string diagnosis, string treatment, string medications, string notes,
        DateTime recordDate, UserSession session)
    {
        if (session.IsPatient)
        {
            _audit.Log(AuditAction.AccessDenied, false, "Patient tried to create record", "MedicalRecord", session);
            return (false, "Недостатньо прав для створення запису.", 0);
        }

        var encrypted = EncryptRecord(diagnosis, treatment, medications, notes);
        var hmac = ComputeHmac(encrypted);

        var record = new MedicalRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            RecordType = recordType,
            RecordDate = recordDate,
            Status = RecordStatus.Active,
            EncryptedDiagnosis = encrypted.Diagnosis,
            EncryptedTreatment = encrypted.Treatment,
            EncryptedMedications = encrypted.Medications,
            EncryptedNotes = encrypted.Notes,
            HmacSignature = hmac
        };

        _db.MedicalRecords.Add(record);
        _db.SaveChanges();

        _audit.Log(AuditAction.CreateRecord, true,
            $"Created record type={recordType} patientId={patientId}",
            $"MedicalRecord#{record.Id}", session);

        return (true, string.Empty, record.Id);
    }

    // ─── READ ──────────────────────────────────────────────────────────

    public List<MedicalRecordDecrypted> GetRecordsForPatient(int patientId, UserSession session)
    {
        if (session.IsPatient && session.UserId != patientId)
        {
            _audit.Log(AuditAction.AccessDenied, false,
                $"Patient {session.UserId} tried to access records of patient {patientId}",
                $"Patient#{patientId}", session);
            return new List<MedicalRecordDecrypted>();
        }

        var records = _db.MedicalRecords
            .Where(r => r.PatientId == patientId && !r.IsDeleted)
            .Join(_db.Users, r => r.PatientId, u => u.Id,
                (r, u) => new { Record = r, PatientName = u.FullName })
            .Join(_db.Users, x => x.Record.DoctorId, u => u.Id,
                (x, u) => new { x.Record, x.PatientName, DoctorName = u.FullName })
            .OrderByDescending(x => x.Record.RecordDate)
            .ToList();

        _audit.Log(AuditAction.ViewRecord, true,
            $"Viewed {records.Count} records for patient#{patientId}",
            $"Patient#{patientId}", session);

        return records.Select(x => DecryptRecord(x.Record, x.PatientName, x.DoctorName)).ToList();
    }

    public List<MedicalRecordDecrypted> GetAllRecords(UserSession session)
    {
        if (session.IsPatient)
        {
            _audit.Log(AuditAction.AccessDenied, false, "Patient tried to get all records", "MedicalRecord", session);
            return new List<MedicalRecordDecrypted>();
        }

        var records = _db.MedicalRecords
            .Where(r => !r.IsDeleted)
            .Join(_db.Users, r => r.PatientId, u => u.Id,
                (r, u) => new { Record = r, PatientName = u.FullName })
            .Join(_db.Users, x => x.Record.DoctorId, u => u.Id,
                (x, u) => new { x.Record, x.PatientName, DoctorName = u.FullName })
            .OrderByDescending(x => x.Record.RecordDate)
            .ToList();

        _audit.Log(AuditAction.ViewPatientList, true, $"Viewed all {records.Count} records", "MedicalRecord", session);

        return records.Select(x => DecryptRecord(x.Record, x.PatientName, x.DoctorName)).ToList();
    }

    public MedicalRecordDecrypted? GetById(int id, UserSession session)
    {
        var r = _db.MedicalRecords.Find(id);
        if (r == null || r.IsDeleted) return null;

        if (session.IsPatient && r.PatientId != session.UserId)
        {
            _audit.Log(AuditAction.AccessDenied, false,
                $"Unauthorized access attempt to MedicalRecord#{id}", $"MedicalRecord#{id}", session);
            return null;
        }

        var patientName = _db.Users.Find(r.PatientId)?.FullName ?? "Unknown";
        var doctorName = _db.Users.Find(r.DoctorId)?.FullName ?? "Unknown";

        _audit.Log(AuditAction.ViewRecord, true,
            $"Viewed MedicalRecord#{id}", $"MedicalRecord#{id}", session);

        return DecryptRecord(r, patientName, doctorName);
    }

    // ─── UPDATE ────────────────────────────────────────────────────────

    public (bool success, string error) UpdateRecord(
        int id, string diagnosis, string treatment,
        string medications, string notes, UserSession session)
    {
        if (session.IsPatient)
        {
            _audit.Log(AuditAction.AccessDenied, false, "Patient tried to update record",
                $"MedicalRecord#{id}", session);
            return (false, "Недостатньо прав.");
        }

        var record = _db.MedicalRecords.Find(id);
        if (record == null || record.IsDeleted)
            return (false, "Запис не знайдено.");

        var encrypted = EncryptRecord(diagnosis, treatment, medications, notes);
        var hmac = ComputeHmac(encrypted);

        record.EncryptedDiagnosis = encrypted.Diagnosis;
        record.EncryptedTreatment = encrypted.Treatment;
        record.EncryptedMedications = encrypted.Medications;
        record.EncryptedNotes = encrypted.Notes;
        record.HmacSignature = hmac;
        record.UpdatedAt = DateTime.UtcNow;

        _db.SaveChanges();

        _audit.Log(AuditAction.UpdateRecord, true,
            "Record updated", $"MedicalRecord#{id}", session);

        return (true, string.Empty);
    }

    // ─── CHANGE STATUS ─────────────────────────────────────────────────

    public (bool success, string error) ChangeStatus(int id, RecordStatus newStatus, UserSession session)
    {
        if (session.IsPatient)
            return (false, "Недостатньо прав.");

        var record = _db.MedicalRecords.Find(id);
        if (record == null || record.IsDeleted)
            return (false, "Запис не знайдено.");

        record.Status = newStatus;
        record.UpdatedAt = DateTime.UtcNow;
        _db.SaveChanges();

        _audit.Log(AuditAction.UpdateRecord, true,
            $"Status changed to {newStatus}", $"MedicalRecord#{id}", session);

        return (true, string.Empty);
    }

    // ─── DELETE ────────────────────────────────────────────────────────

    public (bool success, string error) DeleteRecord(int id, UserSession session)
    {
        if (!session.IsAdmin)
        {
            _audit.Log(AuditAction.AccessDenied, false, "Non-admin tried to delete record",
                $"MedicalRecord#{id}", session);
            return (false, "Видалення доступне тільки адміністратору.");
        }

        var record = _db.MedicalRecords.Find(id);
        if (record == null) return (false, "Запис не знайдено.");

        record.IsDeleted = true;
        _db.SaveChanges();

        _audit.Log(AuditAction.DeleteRecord, true,
            "Record soft-deleted", $"MedicalRecord#{id}", session);

        return (true, string.Empty);
    }

    // ─── PRIVATE HELPERS ───────────────────────────────────────────────

    private record EncryptedFields(string Diagnosis, string Treatment, string Medications, string Notes);

    private static EncryptedFields EncryptRecord(
        string diagnosis, string treatment, string medications, string notes)
    {
        return new EncryptedFields(
            CryptoService.Encrypt(diagnosis),
            CryptoService.Encrypt(treatment),
            CryptoService.Encrypt(medications),
            CryptoService.Encrypt(notes));
    }

    // HMAC тільки по зашифрованих полях — без дати, щоб уникнути проблем з форматом DateTime
    private static string ComputeHmac(EncryptedFields e)
    {
        var payload = $"{e.Diagnosis}|{e.Treatment}|{e.Medications}|{e.Notes}";
        return CryptoService.ComputeHmac(payload);
    }

    private static MedicalRecordDecrypted DecryptRecord(
        MedicalRecord r, string patientName, string doctorName)
    {
        bool integrityOk;
        try
        {
            var payload = $"{r.EncryptedDiagnosis}|{r.EncryptedTreatment}|{r.EncryptedMedications}|{r.EncryptedNotes}";
            integrityOk = CryptoService.VerifyHmac(payload, r.HmacSignature);
        }
        catch { integrityOk = false; }

        return new MedicalRecordDecrypted
        {
            Id = r.Id,
            PatientId = r.PatientId,
            PatientName = patientName,
            DoctorId = r.DoctorId,
            DoctorName = doctorName,
            RecordType = r.RecordType,
            Status = r.Status,
            RecordDate = r.RecordDate,
            Diagnosis = CryptoService.Decrypt(r.EncryptedDiagnosis),
            Treatment = CryptoService.Decrypt(r.EncryptedTreatment),
            Medications = CryptoService.Decrypt(r.EncryptedMedications),
            Notes = CryptoService.Decrypt(r.EncryptedNotes),
            IntegrityValid = integrityOk,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        };
    }
}
