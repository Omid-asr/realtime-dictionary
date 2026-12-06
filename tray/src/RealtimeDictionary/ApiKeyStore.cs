using System.Security.Cryptography;
using System.Text;

namespace RealtimeDictionary;

/// <summary>What the windows may know of the key: whether one is entered, how it ends, and whether Anthropic refused it.</summary>
/// <param name="EndsWith">The key's last four characters; null when none is entered.</param>
public sealed record KeyStatus(bool Entered, string? EndsWith, bool Rejected);

/// <summary>
/// Keeps the Anthropic API key in one file in the app's data folder, encrypted with
/// Windows' data protection for the current Windows user. Another user, or another PC,
/// can't decrypt the file. The key is kept apart from the Notebook, so a backup never holds it.
/// The key is write-only for the windows: they get only its <see cref="KeyStatus"/>.
/// </summary>
public sealed class ApiKeyStore(string dataFolder)
{
    private readonly string _file = Path.Combine(dataFolder, "api-key.bin");

    /// <summary>A mark beside the key: Anthropic refused the key stored now. It goes when another key is saved.</summary>
    private readonly string _rejectedMark = Path.Combine(dataFolder, "api-key.rejected");

    /// <summary>Lookups read the key while the main window may be saving a new one.</summary>
    private readonly Lock _oneAtATime = new();

    public KeyStatus Status()
    {
        lock (_oneAtATime)
        {
            return ReadFile() is { Length: > 0 } key
                ? new KeyStatus(true, key[^Math.Min(4, key.Length)..], File.Exists(_rejectedMark))
                : new KeyStatus(false, null, false);
        }
    }

    /// <summary>Saves a key in place of the one before. A key that is only spaces is no key: false, and nothing changes.</summary>
    public bool Save(string apiKey)
    {
        var key = apiKey.Trim();
        if (key.Length == 0) return false;
        var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser);
        lock (_oneAtATime)
        {
            Directory.CreateDirectory(dataFolder);
            File.WriteAllBytes(_file, encrypted);
            File.Delete(_rejectedMark);
        }
        return true;
    }

    /// <summary>The key, or null when none is stored or the file can't be decrypted by this user.</summary>
    public string? Read()
    {
        lock (_oneAtATime)
        {
            return ReadFile();
        }
    }

    /// <summary>Notes that Anthropic refused this key. A key saved while it was in use is not marked.</summary>
    public void MarkRejected(string apiKey)
    {
        lock (_oneAtATime)
        {
            if (ReadFile() == apiKey) File.WriteAllBytes(_rejectedMark, []);
        }
    }

    private string? ReadFile()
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
