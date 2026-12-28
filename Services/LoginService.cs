using biblioteca;
using biblioteca.Model;
using biblioteca.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Cryptography;

public class LoginService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    private readonly ConnectionDatabaseService _cndb;

    public LoginService()
    {
        _cndb = App.ServiceProvider.GetRequiredService<ConnectionDatabaseService>();
    }

    public static (byte[] Hash, byte[] Salt) CriarHash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, HashSize);
        return (hash, salt);
    }

    public async Task<User?> Login(string email, string pass)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass)) {
            return null;
        }

        var credenciais = await _cndb.ObterCredenciais(email);
        if (credenciais is null) {
            return null;
        }

        var (user, hash, salt) = credenciais.Value;

        byte[] calculado = Rfc2898DeriveBytes.Pbkdf2(pass, salt, Iterations, Algorithm, HashSize);
        return CryptographicOperations.FixedTimeEquals(calculado, hash) ? user : null;
    }
}