using System.Security.Cryptography;
using System.Text;
using VillaHub.Application.Interfaces;

namespace VillaHub.Infrastructure.Identity;

public class Sha256TokenHasher : ITokenHasher
{
    public string Hash(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
