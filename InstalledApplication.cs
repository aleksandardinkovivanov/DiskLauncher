using Microsoft.Win32;

namespace GameDiscLauncher;

internal sealed record InstalledApplication(string InstallLocation, string UninstallString);

internal static class InstalledApplicationFinder
{
    private const string UninstallRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    public static InstalledApplication? Find(string applicationGuid)
    {
        if (!Guid.TryParse(applicationGuid, out var guid))
        {
            return null;
        }

        var keyNames = new[]
        {
            $"{{{guid:D}}}",
            $"{{{guid:D}}}_is1"
        };
        var views = new[] { RegistryView.Registry64, RegistryView.Registry32 };
        var hives = new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser };

        foreach (var hive in hives)
        {
            foreach (var view in views)
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                foreach (var keyName in keyNames)
                {
                    using var appKey = baseKey.OpenSubKey($@"{UninstallRegistryPath}\{keyName}");
                    if (appKey is null)
                    {
                        continue;
                    }

                    var installLocation = appKey.GetValue("InstallLocation") as string;
                    var uninstallString = appKey.GetValue("UninstallString") as string;
                    return new InstalledApplication(
                        Environment.ExpandEnvironmentVariables(installLocation ?? "").Trim(),
                        Environment.ExpandEnvironmentVariables(uninstallString ?? "").Trim());
                }
            }
        }

        return null;
    }
}
