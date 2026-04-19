using System;
using System.Security.Cryptography;
using System.Text;

namespace ekz.Helpers;

public static class PasswordHasher
{
    public static string hash(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }
}
