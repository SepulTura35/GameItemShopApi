using System.Security.Cryptography;

namespace GameItemShopApi.Services;

public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 600_000;

    // Her kullanıcı için rastgele salt üretir, şifreyi bu salt ile hash'ler.
    public static (byte[] Hash, byte[] Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        return (Compute(password, salt), salt);
    }

    // Girilen şifreyi kayıtlı salt ile yeniden hash'leyip kayıtlı hash ile karşılaştırır.
    public static bool Verify(string password, byte[] hash, byte[] salt) =>
        CryptographicOperations.FixedTimeEquals(Compute(password, salt), hash);

    private static byte[] Compute(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
}
