using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameDiscLauncher;

internal sealed class LauncherConfiguration
{
    [JsonPropertyName("displayName")]
    public string DisplayName { get; init; } = "Juego";

    [JsonPropertyName("applicationGuid")]
    public string ApplicationGuid { get; init; } = "";

    [JsonPropertyName("installerPath")]
    public string InstallerPath { get; init; } = "setup.exe";

    [JsonPropertyName("installerArguments")]
    public string InstallerArguments { get; init; } = "";

    [JsonPropertyName("extrasDirectory")]
    public string ExtrasDirectory { get; init; } = "Extra";

    [JsonPropertyName("simulateInstalled")]
    public bool SimulateInstalled { get; init; }

    [JsonPropertyName("backgroundColor")]
    public string BackgroundColor { get; init; } = "#191C24";

    [JsonPropertyName("backgroundImage")]
    public string BackgroundImage { get; init; } = "";

    [JsonPropertyName("titleEnabled")]
    public bool TitleEnabled { get; init; } = true;

    [JsonPropertyName("titleBackgroundColor")]
    public string TitleBackgroundColor { get; init; } = "#191C24";

    [JsonPropertyName("titleBackgroundOpacity")]
    public int TitleBackgroundOpacity { get; init; }

    [JsonPropertyName("titleFont")]
    public string TitleFont { get; init; } = "Segoe UI";

    [JsonPropertyName("titleFontSize")]
    public float TitleFontSize { get; init; } = 22;

    [JsonPropertyName("buttonsColor")]
    public string ButtonsColor { get; init; } = "#345EA8";

    [JsonPropertyName("buttonsOpacity")]
    public int ButtonsOpacity { get; init; } = 100;

    [JsonPropertyName("buttonsFont")]
    public string ButtonsFont { get; init; } = "Segoe UI";

    [JsonPropertyName("buttonsFontSize")]
    public float ButtonsFontSize { get; init; } = 10;

    [JsonPropertyName("buttonsBorderSize")]
    public int ButtonsBorderSize { get; init; }

    [JsonPropertyName("buttonsBorderColor")]
    public string ButtonsBorderColor { get; init; } = "#FFFFFF";

    [JsonPropertyName("buttonsVPos")]
    public int ButtonsVPos { get; init; } = 50;

    [JsonPropertyName("buttonsHPos")]
    public int ButtonsHPos { get; init; } = 50;

    [JsonPropertyName("buttonsOrder")]
    public string ButtonsOrder { get; init; } = "vertical";

    [JsonPropertyName("games")]
    public List<LauncherGame> Games { get; init; } = new();

    public static LauncherConfiguration Load(string rootDirectory)
    {
        var path = Path.Combine(rootDirectory, "launcher.json");
        var json = File.Exists(path) ? File.ReadAllText(path) : ReadEmbeddedConfiguration();
        return JsonSerializer.Deserialize<LauncherConfiguration>(
                   json,
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidDataException("launcher.json está vacío o no es válido.");
    }

    private static string ReadEmbeddedConfiguration()
    {
        using var stream = typeof(LauncherConfiguration).Assembly.GetManifestResourceStream(
                               "GameDiscLauncher.launcher.json")
                           ?? throw new InvalidOperationException(
                               "No se encontró la configuración integrada en el launcher.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public string ResolveDiscPath(string rootDirectory, string relativePath)
    {
        return ResolveRelativePath(rootDirectory, relativePath, "al disco");
    }

    public string ResolveInstalledGamePath(string installLocation, string relativePath)
    {
        return ResolveRelativePath(installLocation, relativePath, "a la carpeta de instalación");
    }

    private static string ResolveRelativePath(string rootDirectory, string relativePath, string description)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new InvalidDataException($"No se encontró la ruta de instalación {description} en el registro.");
        }

        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
        {
            throw new InvalidDataException($"Las rutas configuradas deben ser relativas {description}.");
        }

        var root = Path.GetFullPath(rootDirectory);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        var rootWithSeparator = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"La ruta configurada debe permanecer dentro de la ruta relativa {description}.");
        }

        return fullPath;
    }
}

internal sealed class LauncherGame
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = "Juego";

    [JsonPropertyName("executablePath")]
    public string ExecutablePath { get; init; } = "";

    [JsonPropertyName("gameArguments")]
    public string GameArguments { get; init; } = "";
}
