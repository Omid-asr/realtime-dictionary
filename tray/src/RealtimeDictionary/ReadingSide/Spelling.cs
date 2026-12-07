using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Windows' own spell checker, in English: which words it knows. The reading side asks it
/// whether a word read off the screen is a word at all, to mend what text recognition misread.
/// </summary>
public sealed class Spelling
{
    private readonly ISpellChecker _checker;
    private readonly Lock _oneAtATime = new();

    private Spelling(ISpellChecker checker) => _checker = checker;

    /// <summary>
    /// The spell checker in English: British first, then American. Null when Windows has
    /// neither, or no spell checker at all; the words read are then taken as they are.
    /// </summary>
    public static Spelling? InEnglish()
    {
        try
        {
            if (Type.GetTypeFromCLSID(new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")) is not { } type
                || Activator.CreateInstance(type) is not ISpellCheckerFactory factory) return null;
            foreach (var tag in new[] { "en-GB", "en-US" })
            {
                factory.IsSupported(tag, out var supported);
                if (!supported) continue;
                factory.CreateSpellChecker(tag, out var checker);
                return new Spelling(checker);
            }
            return null;
        }
        catch (Exception e) when (e is COMException or InvalidCastException)
        {
            return null;
        }
    }

    /// <summary>Whether the spell checker knows a word: a word of English, a name it has, or a compound of such words.</summary>
    public bool Knows(string word)
    {
        lock (_oneAtATime)
        {
            // The spell checker may not take a typographic apostrophe: it is asked with a plain one.
            _checker.Check(word.Replace('’', '\''), out var errors);
            var misspelt = errors.Next(out var error) == 0;
            if (error != 0) Marshal.Release(error);
            return !misspelt;
        }
    }

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellCheckerFactory
    {
        void get_SupportedLanguages(out nint value);
        void IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag, [MarshalAs(UnmanagedType.Bool)] out bool value);
        void CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag, out ISpellChecker value);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellChecker
    {
        void get_LanguageTag(out nint value);
        void Check([MarshalAs(UnmanagedType.LPWStr)] string text, out IEnumSpellingError value);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumSpellingError
    {
        /// <summary>The next misspelling; S_FALSE (1) when there is none.</summary>
        [PreserveSig] int Next(out nint value);
    }
}
