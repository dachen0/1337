using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sim;

public static class Json
{
    /// <summary>
    /// Options for moddable content files: snake_case keys, comments and trailing commas allowed,
    /// and unknown keys are an error so that typos in mods fail loudly instead of being ignored.
    /// </summary>
    public static readonly JsonSerializerOptions Data = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        IncludeFields = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Same naming as <see cref="Data"/>, for writing generated content files.</summary>
    public static readonly JsonSerializerOptions DataWrite = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        IncludeFields = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Save games: compact, all public fields.</summary>
    public static readonly JsonSerializerOptions Save = new()
    {
        IncludeFields = true,
    };

    public static readonly JsonDocumentOptions Doc = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static uint ParseColor(string hex)
    {
        var s = hex.Trim().TrimStart('#');
        if (s.Length != 6) throw new FormatException($"Colour '{hex}' must look like #rrggbb");
        return Convert.ToUInt32(s, 16);
    }

    public static string ColorHex(uint rgb) => "#" + rgb.ToString("x6");
}
