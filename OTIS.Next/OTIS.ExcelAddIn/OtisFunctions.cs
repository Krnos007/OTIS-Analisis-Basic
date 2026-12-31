using System.Globalization;
using ExcelDna.Integration;
using OTIS.Engine;

namespace OTIS.ExcelAddIn;

/// <summary>
/// Excel worksheet functions backed by the shared OTIS offline engine.
/// </summary>
public static class OtisFunctions
{
    [ExcelFunction(
        Name = "OTIS.NORMALIZARTELEFONO",
        Description = "Normaliza un teléfono sin asignar país a números nacionales ambiguos.",
        Category = "OTIS")]
    public static string NormalizePhone(
        [ExcelArgument(Name = "telefono", Description = "Número telefónico de origen.")] string? phone)
    {
        var result = PhoneNormalization.Normalize(phone);
        return result.Normalized ?? string.Empty;
    }

    [ExcelFunction(
        Name = "OTIS.ESTADOTELEFONO",
        Description = "Devuelve el estado de validación sintáctica del teléfono.",
        Category = "OTIS")]
    public static string PhoneStatus(
        [ExcelArgument(Name = "telefono", Description = "Número telefónico de origen.")] string? phone)
    {
        return PhoneNormalization.Normalize(phone).ValidationStatus;
    }

    [ExcelFunction(
        Name = "OTIS.PAISDETELEFONO",
        Description = "Identifica el país o región cuando el prefijo internacional es reconocible.",
        Category = "OTIS")]
    public static string PhoneCountry(
        [ExcelArgument(Name = "telefono", Description = "Número telefónico de origen.")] string? phone)
    {
        return PhoneNormalization.Normalize(phone).Country ?? string.Empty;
    }

    [ExcelFunction(
        Name = "OTIS.CLAVEDECOMPARACION",
        Description = "Devuelve la clave normalizada para comparar teléfonos sin modificar el dato original.",
        Category = "OTIS")]
    public static string PhoneComparisonKey(
        [ExcelArgument(Name = "telefono", Description = "Número telefónico de origen.")] string? phone)
    {
        return PhoneNormalization.Normalize(phone).ComparisonKey ?? string.Empty;
    }

    [ExcelFunction(
        Name = "OTIS.VERSION",
        Description = "Devuelve la versión del complemento OTIS.",
        Category = "OTIS",
        IsVolatile = false)]
    public static string Version() => "OTIS Excel Add-in 1.0.0";
}
