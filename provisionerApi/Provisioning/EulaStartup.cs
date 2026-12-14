using System.Text.RegularExpressions;

namespace ProvisionerApi.Provisioning;

/// <summary>
/// Tells a Minecraft server its renter accepted the EULA, so it starts instead of stopping at eula.txt. The flag is a
/// JVM property, so it goes right after the java command (Paper and the other Bukkit-family servers honor it).
/// </summary>
public static partial class EulaStartup
{
    const string Flag = "-Dcom.mojang.eula.agree=true";

    public static string Agree(string startup)
    {
        if (startup.Contains(Flag)) return startup;
        var java = JavaCommand().Match(startup);
        if (!java.Success)
            throw new InvalidOperationException($"can't accept the EULA: the startup command doesn't run java: {startup}");
        return startup.Insert(java.Index + java.Length, $" {Flag}");
    }

    [GeneratedRegex(@"\bjava(?=\s)")]
    private static partial Regex JavaCommand();
}
