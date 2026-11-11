using System.Globalization;
using System.Text;

namespace Sendify.Domain.Services;

public static class CityNameNormalizer
{
    private static readonly CultureInfo Azerbaijani = CultureInfo.GetCultureInfo("az-AZ");

    public static string Normalize(string input)
    {
        var collapsed = string.Join(' ', input.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var lower = Azerbaijani.TextInfo.ToLower(collapsed);
        return Azerbaijani.TextInfo.ToTitleCase(lower);
    }

    public static string ToSearchKey(string normalised)
    {
        var decomposed = normalised.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
