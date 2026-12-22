using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Passway.Api.Auth;

internal static class LoginToken
{
    private const int SizeInBytes = 32;

    public static (string Token, byte[] Hash) Create()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SizeInBytes));
        return (token, Hash(token));
    }

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
