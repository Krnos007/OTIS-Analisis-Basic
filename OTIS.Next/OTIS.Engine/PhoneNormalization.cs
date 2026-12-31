using System.Text.RegularExpressions;

namespace OTIS.Engine;

public sealed record PhoneResult(
    string Original, string? Normalized, string? ComparisonKey, string? Country,
    string? CountryCode, string NumberType, string Method, string Confidence,
    string ValidationStatus, IReadOnlyList<string> Warnings);

public static class PhoneNormalization
{
    private static readonly Dictionary<string, string> CountryCodes = new(StringComparer.Ordinal)
    {
        ["1"]="US/CA", ["7"]="RU/KZ", ["20"]="EG", ["27"]="ZA", ["30"]="GR", ["31"]="NL", ["32"]="BE", ["33"]="FR", ["34"]="ES", ["36"]="HU", ["39"]="IT", ["40"]="RO", ["41"]="CH", ["43"]="AT", ["44"]="GB", ["45"]="DK", ["46"]="SE", ["47"]="NO", ["48"]="PL", ["49"]="DE", ["51"]="PE", ["52"]="MX", ["53"]="CU", ["54"]="AR", ["55"]="BR", ["56"]="CL", ["57"]="CO", ["58"]="VE", ["60"]="MY", ["61"]="AU", ["62"]="ID", ["63"]="PH", ["64"]="NZ", ["65"]="SG", ["66"]="TH", ["81"]="JP", ["82"]="KR", ["84"]="VN", ["86"]="CN", ["90"]="TR", ["91"]="IN", ["92"]="PK", ["93"]="AF", ["94"]="LK", ["95"]="MM", ["98"]="IR", ["211"]="SS", ["212"]="MA", ["213"]="DZ", ["216"]="TN", ["218"]="LY", ["220"]="GM", ["221"]="SN", ["234"]="NG", ["254"]="KE", ["255"]="TZ", ["256"]="UG", ["351"]="PT", ["352"]="LU", ["353"]="IE", ["354"]="IS", ["358"]="FI", ["359"]="BG", ["370"]="LT", ["371"]="LV", ["372"]="EE", ["380"]="UA", ["420"]="CZ", ["421"]="SK", ["852"]="HK", ["853"]="MO", ["855"]="KH", ["856"]="LA", ["880"]="BD", ["886"]="TW", ["960"]="MV", ["961"]="LB", ["962"]="JO", ["963"]="SY", ["964"]="IQ", ["965"]="KW", ["966"]="SA", ["971"]="AE", ["972"]="IL", ["973"]="BH", ["974"]="QA", ["975"]="BT", ["976"]="MN", ["977"]="NP", ["992"]="TJ", ["993"]="TM", ["994"]="AZ", ["995"]="GE", ["996"]="KG", ["998"]="UZ"
    };

    public static PhoneResult Normalize(string? value, string? nationalCountry = null, bool assumeNational = false)
    {
        var original = value ?? string.Empty;
        var raw = original.Trim();
        var warnings = new List<string>();
        if (string.IsNullOrEmpty(raw)) return Result("empty", "none", "empty", warnings.Append("Número vacío."));
        if (Regex.IsMatch(raw, "[A-Za-z]")) return Result("rejected", "none", "ambiguous", warnings.Append("Contiene letras o una extensión no interpretada."));
        var compact = Regex.Replace(raw, @"[\s().\-/]", "");
        bool international;
        string method;
        string digits;
        if (compact.StartsWith("00", StringComparison.Ordinal)) { digits = compact[2..]; method = "international_prefix_00"; international = true; }
        else if (compact.StartsWith('+')) { digits = compact[1..]; method = "international_plus"; international = true; }
        else if (Regex.IsMatch(compact, @"^[0-9]+$")) { digits = compact; method = "digits_only"; international = false; }
        else return Result("rejected", "none", "invalid_characters", warnings.Append("Formato no reconocido."));

        if (!Regex.IsMatch(digits, @"^[0-9]{1,15}$") || (international && digits.StartsWith('0')))
            return new PhoneResult(original, null, null, null, null, "unknown", method, "none", "invalid_length", warnings.Append("Se requieren de 1 a 15 dígitos ASCII; el número internacional no puede comenzar por cero.").ToArray());

        if (international)
        {
            var code = CountryCodes.Keys.OrderByDescending(x => x.Length).FirstOrDefault(digits.StartsWith);
            var country = code is null ? null : CountryCodes[code];
            var normalized = "+" + digits;
            var status = code is null ? "unknown_country_code" : "syntax_only";
            var confidence = code is null ? "low" : "medium";
            if (country == "CU" && digits.Length - code!.Length != 8) { warnings.Add("Longitud nacional cubana distinta de 8 dígitos; requiere revisión."); status = "review"; confidence = "low"; }
            if (code is null) warnings.Add("No se pudo identificar el código de país.");
            return new PhoneResult(original, normalized, normalized[1..], country, code, "unknown", method, confidence, status, warnings);
        }

        if (assumeNational && !string.IsNullOrWhiteSpace(nationalCountry))
        {
            var requestedCountry = nationalCountry.Trim().ToUpperInvariant();
            // Shared calling codes (for example +1 and +7) are valid national contexts too.
            // Resolve the explicitly supplied ISO country inside the shared-code entry.
            var code = CountryCodes
                .Where(entry => entry.Value.Split('/', StringSplitOptions.TrimEntries)
                    .Contains(requestedCountry, StringComparer.Ordinal))
                .OrderByDescending(entry => entry.Key.Length)
                .Select(entry => entry.Key)
                .FirstOrDefault();
            if (code is null) return new PhoneResult(original, digits, digits, null, null, "unknown", "national_context_unresolved", "low", "review", warnings.Append("País nacional no reconocido por la tabla de códigos incluida.").ToArray());
            if (digits.Length + code.Length > 15) return new PhoneResult(original, digits, digits, nationalCountry.ToUpperInvariant(), code, "unknown", "national_context", "low", "invalid_length", warnings.Append("Longitud resultante superior a 15 dígitos.").ToArray());
            var normalized = "+" + code + digits;
            if (nationalCountry.Trim().Equals("CU", StringComparison.OrdinalIgnoreCase) && digits.Length != 8)
                return new PhoneResult(original, normalized, normalized[1..], "CU", code, "unknown", "national_context", "low", "review", warnings.Append("Longitud nacional cubana distinta de 8 dígitos; requiere revisión.").ToArray());
            return new PhoneResult(original, normalized, normalized[1..], requestedCountry, code, "unknown", "explicit_national_context", "medium", "syntax_only", warnings);
        }
        return new PhoneResult(original, digits, digits, null, null, "unknown", "digits_only_unassigned", "low", "unassigned_national", warnings.Append("Sin prefijo internacional; no se asignó país automáticamente.").ToArray());

        PhoneResult Result(string methodName, string confidenceName, string statusName, IEnumerable<string> notes) =>
            new(original, null, null, null, null, "unknown", methodName, confidenceName, statusName, notes.ToArray());
    }
}
