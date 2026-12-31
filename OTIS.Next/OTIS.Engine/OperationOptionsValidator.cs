using System.Text.Json;

namespace OTIS.Engine;

/// <summary>
/// Validates operation options before reading source files. Shared by Desktop and CLI.
/// </summary>
public static class OperationOptionsValidator
{
    public static void Validate(string operation, IReadOnlyDictionary<string, JsonElement> options)
    {
        switch (operation)
        {
            case "global_search":
                _ = RequiredString(options, "query");
                Range(options, "limit", 1000, 1, 10000);
                break;

            case "compare_files":
                _ = RequiredString(options, "second_path");
                break;

            case "compare_locations":
                _ = RequiredString(options, "number_a");
                _ = RequiredString(options, "number_b");
                Range(options, "window_minutes", 60, 0, 1440);
                break;

            case "separate_communications":
                AtLeastTwo(options, "selected_numbers", 2, int.MaxValue);
                break;

            case "common_contacts":
                AtLeastTwo(options, "subject_numbers", 2, 20);
                break;

            case "relationship_graph":
                AtLeastTwo(options, "subject_numbers", 2, 20);
                Range(options, "max_levels", 3, 1, 3);
                Range(options, "max_routes", 5000, 1, 50000);
                Range(options, "max_edge_visits", 200000, 1, 10000000);
                break;

            case "normalize_phones":
                if (options.ContainsKey("fields"))
                    _ = StringArray(options, "fields", required: false, maximum: 100);
                var nationalCountry = OptionalString(options, "national_country");
                var assumeNational = OptionalBoolean(options, "assume_national", false);
                if (!string.IsNullOrWhiteSpace(nationalCountry) &&
                    (nationalCountry.Length != 2 || !nationalCountry.All(char.IsAsciiLetter)))
                    throw new ArgumentException("«national_country» debe ser un código ISO de país de dos letras (por ejemplo, CU o MX).");
                if (assumeNational && string.IsNullOrWhiteSpace(nationalCountry))
                    throw new ArgumentException("«national_country» es obligatorio cuando «assume_national» está activado.");
                break;

            case "merge_files":
                _ = StringArray(options, "paths", required: false, maximum: 99);
                break;
        }
    }

    private static string RequiredString(IReadOnlyDictionary<string, JsonElement> options, string name)
    {
        if (!options.TryGetValue(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
            throw new ArgumentException($"El parámetro «{name}» es obligatorio y debe contener texto.");
        return value.GetString()!.Trim();
    }

    private static void AtLeastTwo(IReadOnlyDictionary<string, JsonElement> options, string name, int minimum, int maximum)
    {
        var values = StringArray(options, name, required: true, maximum);
        if (values.Count < minimum)
            throw new ArgumentException($"«{name}» debe contener al menos {minimum} valores distintos.");
    }

    private static List<string> StringArray(IReadOnlyDictionary<string, JsonElement> options, string name, bool required, int maximum)
    {
        if (!options.TryGetValue(name, out var value))
        {
            if (required) throw new ArgumentException($"El parámetro «{name}» es obligatorio.");
            return [];
        }
        if (value.ValueKind != JsonValueKind.Array)
            throw new ArgumentException($"«{name}» debe ser una lista de textos.");
        var values = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
                throw new ArgumentException($"Todos los elementos de «{name}» deben ser textos.");
            var text = item.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(text) && !values.Contains(text, StringComparer.Ordinal))
                values.Add(text);
        }
        if (values.Count > maximum)
            throw new ArgumentException($"«{name}» admite como máximo {maximum} valores.");
        return values;
    }

    private static string? OptionalString(IReadOnlyDictionary<string, JsonElement> options, string name)
    {
        if (!options.TryGetValue(name, out var value)) return null;
        if (value.ValueKind != JsonValueKind.String)
            throw new ArgumentException($"«{name}» debe ser texto.");
        return value.GetString()?.Trim();
    }

    private static bool OptionalBoolean(IReadOnlyDictionary<string, JsonElement> options, string name, bool fallback)
    {
        if (!options.TryGetValue(name, out var value)) return fallback;
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new ArgumentException($"«{name}» debe ser verdadero o falso.");
        return value.GetBoolean();
    }

    private static void Range(IReadOnlyDictionary<string, JsonElement> options, string name, int fallback, int minimum, int maximum)
    {
        if (!options.TryGetValue(name, out var value)) return;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < minimum || number > maximum)
            throw new ArgumentOutOfRangeException(name, $"{name} debe ser un entero entre {minimum} y {maximum}.");
    }
}
