using System.Security.Cryptography;

namespace Grievance.Domain.Identifiers;

public static class Ids
{
    public static string New(string prefix)
        => $"{prefix}_{Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant()}";
}
