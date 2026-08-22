using System.Globalization;
using System.Text;

namespace Blog.Domain.Common;

/// <summary>
/// Basliktan URL'e uygun slug uretir. Slug'in istemciden alinmasi yerine
/// sunucuda uretilmesi tercih edildi: istemci gonderirse bosluk, Turkce
/// karakter veya cakisan bir deger gelebilir.
/// </summary>
public static class SlugGenerator
{
    private static readonly Dictionary<char, string> TurkishMap = new()
    {
        ['ç'] = "c", ['Ç'] = "c",
        ['ğ'] = "g", ['Ğ'] = "g",
        ['ı'] = "i", ['I'] = "i", ['İ'] = "i",
        ['ö'] = "o", ['Ö'] = "o",
        ['ş'] = "s", ['Ş'] = "s",
        ['ü'] = "u", ['Ü'] = "u"
    };

    public static string Generate(string input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);

        var builder = new StringBuilder(input.Length);

        foreach (var character in input.Trim())
        {
            if (TurkishMap.TryGetValue(character, out var replacement))
            {
                builder.Append(replacement);
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                continue;
            }

            // Bosluk ve noktalama tek bir tireye indirgenir.
            if (builder.Length > 0 && builder[^1] != '-')
                builder.Append('-');
        }

        // Aksanli latin harfleri (é, ñ ...) sade karsiliklarina indirilir.
        var normalized = builder.ToString().Trim('-').Normalize(NormalizationForm.FormD);

        var result = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                result.Append(character);
        }

        var slug = result.ToString().Normalize(NormalizationForm.FormC);

        return string.IsNullOrEmpty(slug) ? "post" : slug;
    }
}
