using System.IO;
using System.Windows;

namespace DevToolsCurator.App;

public partial class App
{
    private ResourceDictionary? _theme;
    private string ThemePreferencePath { get; set; } = "";
    internal bool IsLightTheme { get; private set; }

    internal void ToggleTheme()
    {
        ApplyTheme(!IsLightTheme);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ThemePreferencePath)!);
            File.WriteAllText(ThemePreferencePath, IsLightTheme ? "light" : "dark");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(MainWindow, "The theme changed for this session. The preference could not be saved.",
                "The Pantry", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private bool ReadLightTheme()
    {
        try
        {
            return File.Exists(ThemePreferencePath) && File.ReadAllText(ThemePreferencePath).Trim() == "light";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void ApplyTheme(bool light)
    {
        var name = light ? "Light" : "Dark";
        var next = new ResourceDictionary { Source = new Uri($"{name}.xaml", UriKind.Relative) };
        var dictionaries = Resources.MergedDictionaries;
        if (_theme is null)
        {
            dictionaries.Add(next);
        }
        else
        {
            dictionaries[dictionaries.IndexOf(_theme)] = next;
        }

        _theme = next;
        IsLightTheme = light;
    }
}
