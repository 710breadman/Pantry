namespace DevToolsCurator.Core;

public static class WebAppShortcut
{
    public static string GetPath(ToolDefinition tool, string? programsFolder = null)
    {
        programsFolder ??= Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (string.IsNullOrWhiteSpace(programsFolder))
        {
            return "";
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var name = string.Concat(tool.DisplayName.Where(character => !invalidChars.Contains(character))).Trim(' ', '.');
        return Path.Combine(programsFolder, "The Pantry Web Apps", $"{(name.Length == 0 ? tool.ToolId : name)}.lnk");
    }

    public static string Install(ToolDefinition tool, string? programsFolder = null)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("App shortcuts require Windows.");
        }

        var path = GetPath(tool, programsFolder);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new IOException("The Windows Start menu folder is unavailable.");
        }

        if (!Uri.TryCreate(tool.FallbackUrls.FirstOrDefault(), UriKind.Absolute, out var url) ||
            url.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("An HTTPS website is required.");
        }

        var edge = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData }
            .Select(Environment.GetFolderPath)
            .Where(folder => !string.IsNullOrWhiteSpace(folder))
            .Select(folder => Path.Combine(folder, @"Microsoft\Edge\Application\msedge.exe"))
            .FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("Microsoft Edge is required to create this app shortcut.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var shellType = Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!;
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = edge;
        shortcut.Arguments = $"--app=\"{url.AbsoluteUri.Replace("\"", "%22", StringComparison.Ordinal)}\"";
        shortcut.Description = $"Open {tool.DisplayName} in an app window";
        shortcut.Save();
        return path;
    }
}
