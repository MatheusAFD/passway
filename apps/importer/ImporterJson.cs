using System.Text.Encodings.Web;
using System.Text.Json;

namespace Passway.Importer;

internal static class ImporterJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        // Safe only because these files never go into HTML; it keeps the accents readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
    };
}
