using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DevToolsCurator.Core;

public sealed record SetupProfile(
    [property: JsonPropertyName("format_version"), JsonRequired] int FormatVersion,
    [property: JsonPropertyName("app_ids"), JsonRequired] string[] AppIds,
    [property: JsonPropertyName("tool_ids")] string[]? ToolIds = null);

public static partial class SetupProfileFile
{
    private const int Version = 2;
    private const int MaxEntries = 2000;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static SetupProfile Load(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 256 * 1024)
        {
            throw new InvalidDataException("This file is too large to be a Pantry setup profile.");
        }

        var profile = JsonSerializer.Deserialize<SetupProfile>(stream);
        return profile?.FormatVersion switch
        {
            1 => Validate(profile with { ToolIds = null }),
            Version when profile.ToolIds is not null => Validate(profile),
            Version => throw new InvalidDataException("The profile is missing its developer tool list."),
            _ => throw new InvalidDataException("This Pantry setup profile version is unsupported.")
        };
    }

    public static void Save(string path, IEnumerable<string> appIds, IEnumerable<string> toolIds)
    {
        var profile = Validate(new SetupProfile(Version, appIds.ToArray(), toolIds.ToArray()));
        var temporaryPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $"{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew))
            {
                JsonSerializer.Serialize(stream, profile, JsonOptions);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    public static bool IsDetectedInstallation(ToolScanResult result) => result.Tool is not null &&
        (result.Status is ToolStatus.Installed_Current or ToolStatus.Installed_Outdated or ToolStatus.Installed_NotOnPath
            || (result.Status is ToolStatus.AuthNeeded or ToolStatus.Broken && result.DetectionHits.Count > 0));

    private static SetupProfile Validate(SetupProfile profile)
    {
        var apps = ValidateIds(profile.AppIds);
        var tools = profile.ToolIds is null ? null : ValidateIds(profile.ToolIds);
        if (apps.Length + (tools?.Length ?? 0) is 0 or > MaxEntries)
        {
            throw new InvalidDataException("The profile must contain between 1 and 2000 app and tool IDs.");
        }

        return profile with { AppIds = apps, ToolIds = tools };
    }

    private static string[] ValidateIds(string[]? ids)
    {
        if (ids is null || ids.Length > MaxEntries ||
            ids.Any(id => id is null || id.Length > 96 || !AppIdPattern().IsMatch(id)))
        {
            throw new InvalidDataException("The profile must contain lists of valid Pantry catalog IDs.");
        }

        return ids.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToArray();
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex AppIdPattern();
}
