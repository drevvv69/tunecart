namespace TuneCartASP.Models;

public static class InstrumentCategories
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        "Guitars",
        "Keyboards & Pianos",
        "Drums & Percussion",
        "Strings",
        "Brass & Wind",
        "Amps & Speakers",
        "Studio & Accessories"
    });

    private static readonly IReadOnlyDictionary<string, string> NormalizedCategories =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Guitars"] = "Guitars",
            ["Guitar"] = "Guitars",
            ["Electric Guitars"] = "Guitars",
            ["Keyboards & Pianos"] = "Keyboards & Pianos",
            ["Keyboards"] = "Keyboards & Pianos",
            ["Keyboard"] = "Keyboards & Pianos",
            ["Pianos"] = "Keyboards & Pianos",
            ["Piano"] = "Keyboards & Pianos",
            ["Drums & Percussion"] = "Drums & Percussion",
            ["Drums"] = "Drums & Percussion",
            ["Drum"] = "Drums & Percussion",
            ["Percussion"] = "Drums & Percussion",
            ["Strings"] = "Strings",
            ["String"] = "Strings",
            ["Brass & Wind"] = "Brass & Wind",
            ["Brass"] = "Brass & Wind",
            ["Wind"] = "Brass & Wind",
            ["Winds"] = "Brass & Wind",
            ["Amps & Speakers"] = "Amps & Speakers",
            ["Amplifiers"] = "Amps & Speakers",
            ["Amplifier"] = "Amps & Speakers",
            ["Amps"] = "Amps & Speakers",
            ["Speakers"] = "Amps & Speakers",
            ["Studio & Accessories"] = "Studio & Accessories",
            ["Accessories"] = "Studio & Accessories",
            ["Accessory"] = "Studio & Accessories",
            ["Studio"] = "Studio & Accessories"
        };

    public static bool TryNormalize(string? value, out string category)
    {
        var key = string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (NormalizedCategories.TryGetValue(key, out var normalized))
        {
            category = normalized;
            return true;
        }

        category = string.Empty;
        return false;
    }

    public static bool TryNormalizeStored(string? value, out string category)
    {
        if (TryNormalize(value, out category))
        {
            return true;
        }

        var valueToClassify = value?.Trim();
        if (string.IsNullOrEmpty(valueToClassify))
        {
            category = string.Empty;
            return false;
        }

        var normalizedValue = valueToClassify.ToLowerInvariant();
        if (normalizedValue.Contains("guitar", StringComparison.Ordinal))
        {
            category = "Guitars";
        }
        else if (ContainsAny(normalizedValue, "keyboard", "piano", "synth", "organ", "keytar"))
        {
            category = "Keyboards & Pianos";
        }
        else if (ContainsAny(normalizedValue, "drum", "percussion", "cymbal"))
        {
            category = "Drums & Percussion";
        }
        else if (ContainsAny(normalizedValue, "brass", "wind", "sax", "trumpet", "trombone", "horn", "clarinet", "flute", "oboe", "bassoon", "harmonica"))
        {
            category = "Brass & Wind";
        }
        else if (ContainsAny(normalizedValue, "string", "violin", "cello", "viola", "banjo", "harp", "ukulele", "lute"))
        {
            category = "Strings";
        }
        else if (ContainsAny(normalizedValue, "amp", "speaker"))
        {
            category = "Amps & Speakers";
        }
        else if (ContainsAny(normalizedValue, "accessor", "studio", "mic", "headphone", "earphone", "stand", "cable", "case", "bag", "pedal", "tuner"))
        {
            category = "Studio & Accessories";
        }
        else
        {
            category = string.Empty;
            return false;
        }

        return true;
    }

    public static string NormalizeForEdit(string? value) =>
        TryNormalizeStored(value, out var category) ? category : string.Empty;

    private static bool ContainsAny(string value, params string[] terms) =>
        terms.Any(term => value.Contains(term, StringComparison.Ordinal));
}
