namespace MedicalRegistry.Services;

/// <summary>
/// Application configuration.
/// In production: load MasterPassword from environment variable or Windows DPAPI.
/// Never hard-code secrets in source code for production systems.
/// </summary>
public static class AppConfig
{
    // ⚠️  DEMO ONLY — replace with secure key management in production
    public const string MasterPassword = "MedReg$2025#SecureKey!ChangeMeInProd";
    public const string EncryptionKeySalt = "MedReg-AES-Salt-v1";
    public const string HmacKeySalt = "MedReg-HMAC-Salt-v1";

    public const int MaxLoginAttempts = 5;
    public const int LockoutMinutes = 15;
}
