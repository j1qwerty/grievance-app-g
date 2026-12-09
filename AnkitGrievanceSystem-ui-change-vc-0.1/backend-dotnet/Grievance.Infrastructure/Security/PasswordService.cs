using Isopoh.Cryptography.Argon2;

namespace Grievance.Infrastructure.Security;

public sealed class PasswordService : IPasswordService
{
    public string Hash(string password) => Argon2.Hash(password);
    public bool Verify(string encodedHash, string password)
    {
        try { return Argon2.Verify(encodedHash, password); }
        catch { return false; }
    }
}
