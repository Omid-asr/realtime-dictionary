using System.Security.Cryptography;
using System.Text;

namespace RealtimeDictionary;

/// <summary>
/// Keeps the Anthropic API key in one file in the app's data folder, encrypted with
/// Windows' data protection for the current Windows user. Another user, or another PC,
/// can't decrypt the file. The key is kept apart from the Notebook, so a backup never holds it.
/// </summary>
public sealed class ApiKeyStore(string dataFolder)
{
    private readonly string _file = Path.Combine(dataFolder, "api-key.bin");

    /// <summary>Whether a key is stored that this Windows user can read.</summary>
    public bool HasKey => Read() is { Length: > 0 };

    public void Save(string apiKey)
    {
        Directory.CreateDirectory(dataFolder);
        var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(apiKey.Trim()), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_file, encrypted);
    }

    /// <summary>The key, or null when none is stored or the file can't be decrypted by this user.</summary>
    public string? Read()
    {
        if (!File.Exists(_file)) return null;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(_file), null, DataProtectionScope.CurrentUser));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
