using MedicalRegistry.Data;
using MedicalRegistry.Models;
using MedicalRegistry.Services;
using Microsoft.EntityFrameworkCore;

namespace MedicalRegistry.Data;

/// <summary>Creates DB schema and seeds default users on first run.</summary>
public static class DatabaseInitializer
{
    public static void Initialize(AppDbContext db)
    {
        db.Database.EnsureCreated();
        db.Database.Migrate();

        if (db.Users.Any()) return; // Already seeded

        SeedUsers(db);
        SeedSampleRecords(db);
    }

    private static void SeedUsers(AppDbContext db)
    {
        var users = new[]
        {
            new User
            {
                Username = "admin",
                PasswordHash = CryptoService.HashPassword("Admin@123"),
                FullName = "Системний Адміністратор",
                Email = "admin@medregistry.local",
                Role = UserRole.Admin
            },
            new User
            {
                Username = "doctor1",
                PasswordHash = CryptoService.HashPassword("Doctor@123"),
                FullName = "Іваненко Петро Миколайович",
                Email = "doctor1@medregistry.local",
                Role = UserRole.Doctor
            },
            new User
            {
                Username = "doctor2",
                PasswordHash = CryptoService.HashPassword("Doctor@123"),
                FullName = "Коваленко Оксана Василівна",
                Email = "doctor2@medregistry.local",
                Role = UserRole.Doctor
            },
            new User
            {
                Username = "patient1",
                PasswordHash = CryptoService.HashPassword("Patient@123"),
                FullName = "Мельник Андрій Степанович",
                Email = "patient1@medregistry.local",
                Role = UserRole.Patient
            },
            new User
            {
                Username = "patient2",
                PasswordHash = CryptoService.HashPassword("Patient@123"),
                FullName = "Бойко Наталія Олексіївна",
                Email = "patient2@medregistry.local",
                Role = UserRole.Patient
            },
        };

        db.Users.AddRange(users);
        db.SaveChanges();
    }

    private static void SeedSampleRecords(AppDbContext db)
    {
        var doctor1 = db.Users.First(u => u.Username == "doctor1");
        var patient1 = db.Users.First(u => u.Username == "patient1");
        var patient2 = db.Users.First(u => u.Username == "patient2");

        var crypto = typeof(Services.CryptoService);

        var records = new[]
        {
            CreateRecord(patient1.Id, doctor1.Id, "Consultation", DateTime.Now.AddDays(-30),
                "Гостре респіраторне захворювання (ГРЗ). Код МКХ: J06.9",
                "Постільний режим 5 днів. Рясне пиття. Симптоматична терапія.",
                "Парацетамол 500мг 3 рази/день; Амброксол 30мг 2 рази/день",
                "Пацієнт скаржиться на кашель, нежить, підвищення температури до 38.2°C"),
            CreateRecord(patient1.Id, doctor1.Id, "Lab", DateTime.Now.AddDays(-15),
                "Нормальний загальний аналіз крові. Ознаки одужання.",
                "Повторна консультація через 2 тижні за потреби.",
                "Вітамін C 1000мг 1 раз/день",
                "Загальний аналіз крові: лейкоцити 6.2, еритроцити 4.8, гемоглобін 138"),
            CreateRecord(patient2.Id, doctor1.Id, "Prescription", DateTime.Now.AddDays(-7),
                "Артеріальна гіпертензія 1 ступеня. Код МКХ: I10",
                "Зміна способу життя. Обмеження солі до 5г/добу. Фізичні вправи.",
                "Лізиноприл 5мг 1 раз/день вранці; Аторвастатин 10мг 1 раз/день ввечері",
                "АТ при вимірюванні: 155/95 мм рт.ст. Рекомендовано щоденний моніторинг"),
        };

        db.MedicalRecords.AddRange(records);
        db.SaveChanges();
    }

    private static MedicalRecord CreateRecord(
        int patientId, int doctorId, string type, DateTime date,
        string diagnosis, string treatment, string meds, string notes)
    {
        var encDiag = Services.CryptoService.Encrypt(diagnosis);
        var encTreat = Services.CryptoService.Encrypt(treatment);
        var encMeds = Services.CryptoService.Encrypt(meds);
        var encNotes = Services.CryptoService.Encrypt(notes);
        var hmacPayload = $"{encDiag}|{encTreat}|{encMeds}|{encNotes}|{patientId}|{doctorId}|{date:O}";

        return new MedicalRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            RecordType = type,
            RecordDate = date,
            EncryptedDiagnosis = encDiag,
            EncryptedTreatment = encTreat,
            EncryptedMedications = encMeds,
            EncryptedNotes = encNotes,
            HmacSignature = Services.CryptoService.ComputeHmac(hmacPayload)
        };
    }
}
