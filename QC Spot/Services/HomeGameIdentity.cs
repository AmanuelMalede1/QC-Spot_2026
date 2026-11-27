using System.Security.Cryptography;
using System.Text;

namespace QC_Spot.Services;

public static class HomeGameIdentity
{
    public static Guid Create(string provider, string sourceGameId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{provider}:{sourceGameId}"));
        return new Guid(bytes[..16]);
    }
}
