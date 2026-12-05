namespace RealtimeDictionary.MeaningEngine;

/// <summary>
/// The fixed table that shows an Expression's kind in the Explanation Language. The model
/// always writes KIND in English ("phrasal verb, informal"), and that is what is saved;
/// this table is only for showing it.
/// </summary>
public static class KindLabels
{
    private static readonly Dictionary<string, string> Persian = new(StringComparer.OrdinalIgnoreCase)
    {
        // What the Expression is.
        ["phrasal verb"] = "فعل عبارتی",
        ["idiom"] = "اصطلاح",
        ["proverb"] = "ضرب‌المثل",
        ["fixed phrase"] = "عبارت ثابت",
        ["compound word"] = "کلمه‌ی مرکب",
        ["slang"] = "عامیانه",
        ["sarcasm"] = "طعنه",
        ["understatement"] = "کم‌گویی",
        ["word"] = "کلمه",
        ["literal"] = "معنای واقعی",
        ["name"] = "نام",
        ["abbreviation"] = "مخفف",

        // Where and how it is used.
        ["informal"] = "محاوره‌ای",
        ["formal"] = "رسمی",
        ["British"] = "بریتانیایی",
        ["American"] = "آمریکایی",

        // The language of a foreign word.
        ["Arabic"] = "عربی",
        ["Chinese"] = "چینی",
        ["Dutch"] = "هلندی",
        ["French"] = "فرانسوی",
        ["German"] = "آلمانی",
        ["Greek"] = "یونانی",
        ["Hebrew"] = "عبری",
        ["Hindi"] = "هندی",
        ["Italian"] = "ایتالیایی",
        ["Japanese"] = "ژاپنی",
        ["Korean"] = "کره‌ای",
        ["Latin"] = "لاتین",
        ["Persian"] = "فارسی",
        ["Portuguese"] = "پرتغالی",
        ["Russian"] = "روسی",
        ["Sanskrit"] = "سانسکریت",
        ["Spanish"] = "اسپانیایی",
        ["Turkish"] = "ترکی",
        ["Yiddish"] = "ییدیش",
    };

    /// <summary>
    /// A KIND line in the Explanation Language. A label the table doesn't know stays as
    /// the model wrote it, so nothing the model said is lost.
    /// </summary>
    public static string In(string explanationLanguage, string kind) => explanationLanguage == "Persian"
        ? string.Join("، ", kind.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(label => Persian.GetValueOrDefault(label, label)))
        : kind;
}
