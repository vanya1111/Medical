using System.Security.Cryptography;
using System.Text;

namespace MedicalRegistry.Services;

/// <summary>
/// Provides AES-256-CBC encryption/decryption and HMAC-SHA256 integrity verification.
/// Keys are loaded from AppConfig; in production, store in a secure vault.
/// </summary>
public static class CryptoService
{
    // 32 bytes = 256-bit key for AES-256
    // In production: load from environment variable or Windows DPAPI / Azure Key Vault
    private static readonly byte[] EncryptionKey = DeriveKey(
        AppConfig.MasterPassword, AppConfig.EncryptionKeySalt, 32);

    // Separate key for HMAC
    private static readonly byte[] HmacKey = DeriveKey(
        AppConfig.MasterPassword, AppConfig.HmacKeySalt, 64);

    // ─────────────────────────────────────────────────────────────────
    // AES-256-CBC Encryption
    // ─────────────────────────────────────────────────────────────────

    /// <summary>Encrypts plaintext using AES-256-CBC. Returns Base64(IV + Ciphertext).</summary>
    public static string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext)) return string.Empty;

        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = EncryptionKey;
        aes.GenerateIV(); // fresh random IV each call

        using var encryptor = aes.CreateEncryptor();
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);

        // Prepend IV so decryption knows it
        var result = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(result);
    }

    /// <summary>Decrypts Base64(IV + Ciphertext) using AES-256-CBC.</summary>
    public static string Decrypt(string cipherBase64)
    {
        if (string.IsNullOrEmpty(cipherBase64)) return string.Empty;

        var fullBytes = Convert.FromBase64String(cipherBase64);

        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = EncryptionKey;

        // Extract IV (first 16 bytes)
        var iv = new byte[16];
        var cipherBytes = new byte[fullBytes.Length - 16];
        Buffer.BlockCopy(fullBytes, 0, iv, 0, 16);
        Buffer.BlockCopy(fullBytes, 16, cipherBytes, 0, cipherBytes.Length);

        aes.IV = iv;
        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }

    // ─────────────────────────────────────────────────────────────────
    // HMAC-SHA256 Integrity
    // ─────────────────────────────────────────────────────────────────

    /// <summary>Computes HMAC-SHA256 over the given data. Returns Base64.</summary>
    public static string ComputeHmac(string data)
    {
        using var hmac = new HMACSHA256(HmacKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToBase64String(hash);
    }

    /// <summary>Verifies HMAC-SHA256 using constant-time comparison to prevent timing attacks.</summary>
    public static bool VerifyHmac(string data, string expectedHmac)
    {
        var actualHmac = ComputeHmac(data);
        return CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(actualHmac),
            Convert.FromBase64String(expectedHmac));
    }

    // ─────────────────────────────────────────────────────────────────
    // Password Hashing (bcrypt)
    // ─────────────────────────────────────────────────────────────────

    /// <summary>Hashes a password with bcrypt (work factor 12).</summary>
    public static string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);

    /// <summary>Verifies a plaintext password against a bcrypt hash.</summary>
    public static bool VerifyPassword(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);

    // ─────────────────────────────────────────────────────────────────
    // Key Derivation (PBKDF2)
    // ─────────────────────────────────────────────────────────────────

    private static byte[] DeriveKey(string password, string salt, int keyLength)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            Encoding.UTF8.GetBytes(salt),
            iterations: 100_000,
            HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(keyLength);
    }
}
