using System.IO;
using System.Security.Cryptography;

namespace PokemonAnilTracker.Services;

public static class FileHash
{
    public static async Task<string> ComputeSha256Async(string path)
    {
        await using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

