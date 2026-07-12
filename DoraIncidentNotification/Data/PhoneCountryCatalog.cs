namespace DoraIncidentNotification.Data;

public sealed record PhoneCountry(string Iso2, string Name, string DialCode, int MinDigits, int MaxDigits)
{
    public string DisplayLabel => $"{Name} (+{DialCode})";
    public string ShortLabel => $"+{DialCode}";
}

/// <summary>
/// EU/EEA member states with their ITU-T calling code and the expected local subscriber number
/// digit count (after removing the country code). Used to validate fields 1.9 and 1.12.
/// Digit counts are based on ITU-T E.164 national numbering plans.
/// </summary>
public static class PhoneCountryCatalog
{
    public static readonly IReadOnlyList<PhoneCountry> All = new[]
    {
        new PhoneCountry("AT", "Autriche",    "43",  4, 13),
        new PhoneCountry("BE", "Belgique",    "32",  8,  9),
        new PhoneCountry("BG", "Bulgarie",    "359", 8,  9),
        new PhoneCountry("CY", "Chypre",      "357", 8,  8),
        new PhoneCountry("CZ", "Tchéquie",    "420", 9,  9),
        new PhoneCountry("DE", "Allemagne",   "49",  3, 12),
        new PhoneCountry("DK", "Danemark",    "45",  8,  8),
        new PhoneCountry("EE", "Estonie",     "372", 7,  8),
        new PhoneCountry("ES", "Espagne",     "34",  9,  9),
        new PhoneCountry("FI", "Finlande",    "358", 5, 12),
        new PhoneCountry("FR", "France",      "33",  9,  9),
        new PhoneCountry("GR", "Grèce",       "30",  10, 10),
        new PhoneCountry("HR", "Croatie",     "385", 8,  9),
        new PhoneCountry("HU", "Hongrie",     "36",  8,  9),
        new PhoneCountry("IE", "Irlande",     "353", 7,  9),
        new PhoneCountry("IT", "Italie",      "39",  6, 12),
        new PhoneCountry("LT", "Lituanie",    "370", 8,  8),
        new PhoneCountry("LU", "Luxembourg",  "352", 6,  9),
        new PhoneCountry("LV", "Lettonie",    "371", 8,  8),
        new PhoneCountry("MT", "Malte",       "356", 8,  8),
        new PhoneCountry("NL", "Pays-Bas",    "31",  9,  9),
        new PhoneCountry("PL", "Pologne",     "48",  9,  9),
        new PhoneCountry("PT", "Portugal",    "351", 9,  9),
        new PhoneCountry("RO", "Roumanie",    "40",  9,  9),
        new PhoneCountry("SE", "Suède",       "46",  6, 10),
        new PhoneCountry("SI", "Slovénie",    "386", 8,  8),
        new PhoneCountry("SK", "Slovaquie",   "421", 9,  9),
    };

    public static readonly PhoneCountry France = All.First(c => c.Iso2 == "FR");

    /// <summary>Returns null when dial code not recognized (not in the EU catalog).</summary>
    public static PhoneCountry? FindByDialCode(string dialCode) =>
        All.OrderByDescending(c => c.DialCode.Length).FirstOrDefault(c => c.DialCode == dialCode);

    /// <summary>
    /// Tries to extract dial code + local number from a "+CCNNNNNNN" string.
    /// Tries the longest matching prefix first to distinguish e.g. +39 (IT) from +359 (BG).
    /// Returns null when no matching dial code is found.
    /// </summary>
    public static (PhoneCountry Country, string LocalNumber)? Parse(string internationalNumber)
    {
        if (!internationalNumber.StartsWith('+'))
        {
            return null;
        }

        var rest = internationalNumber[1..];
        var match = All
            .OrderByDescending(c => c.DialCode.Length)
            .FirstOrDefault(c => rest.StartsWith(c.DialCode, StringComparison.Ordinal));

        if (match is null)
        {
            return null;
        }

        return (match, rest[match.DialCode.Length..]);
    }
}
