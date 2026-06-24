using System.Diagnostics;
using System.IO;

namespace EchoCL.Helpers;

public static class JavaDetector
{
    public class JavaInfo
    {
        public string Path { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Architecture { get; set; } = string.Empty;
        public bool Is64Bit { get; set; }
        public string Vendor { get; set; } = string.Empty;
    }

    public static List<JavaInfo> ScanJavaInstallations()
    {
        var javaList = new List<JavaInfo>();
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var commonLocations = new[]
        {
            @"C:\Program Files\Java",
            @"C:\Program Files (x86)\Java",
            @"C:\Program Files\Eclipse Adoptium",
            @"C:\Program Files\Eclipse Foundation",
            @"C:\Program Files\Microsoft\jdk",
            @"C:\Program Files\Azul\Zulu",
            @"C:\Program Files\BellSoft\LibericaJDK",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Eclipse Adoptium"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft", "runtime"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EchoCL", "jre"),
        };

        foreach (var location in commonLocations)
        {
            if (!Directory.Exists(location)) continue;

            try
            {
                foreach (var dir in Directory.GetDirectories(location))
                {
                    var javaExe = FindJavaExe(dir);
                    if (javaExe != null && seenPaths.Add(javaExe))
                    {
                        var info = GetJavaInfo(javaExe);
                        if (info != null)
                            javaList.Add(info);
                    }
                }
            }
            catch { }
        }

        var pathJava = FindJavaInPath();
        if (pathJava != null && seenPaths.Add(pathJava))
        {
            var info = GetJavaInfo(pathJava);
            if (info != null)
                javaList.Add(info);
        }

        return javaList
            .OrderByDescending(j => j.Version)
            .ThenByDescending(j => j.Is64Bit)
            .ToList();
    }

    private static string? FindJavaExe(string rootDir)
    {
        var candidates = new[]
        {
            Path.Combine(rootDir, "bin", "javaw.exe"),
            Path.Combine(rootDir, "bin", "java.exe"),
            Path.Combine(rootDir, "javaw.exe"),
            Path.Combine(rootDir, "java.exe"),
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? FindJavaInPath()
    {
        try
        {
            var psi = new ProcessStartInfo("where", "java")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
            var output = process?.StandardOutput.ReadToEnd();

            if (!string.IsNullOrEmpty(output))
            {
                var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    var path = line.Trim();
                    if (File.Exists(path))
                        return path;
                }
            }
        }
        catch { }

        return null;
    }

    public static JavaInfo? GetJavaInfo(string javaPath)
    {
        try
        {
            var psi = new ProcessStartInfo(javaPath, "-version")
            {
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return null;

            process.WaitForExit(5000);
            var output = process.StandardError.ReadToEnd() + process.StandardOutput.ReadToEnd();

            var versionMatch = System.Text.RegularExpressions.Regex.Match(
                output, @"version\s+""([^""]+)""");
            var bitMatch = System.Text.RegularExpressions.Regex.Match(
                output, @"(64-Bit|64-bit|amd64|x86_64)");
            var vendorMatch = System.Text.RegularExpressions.Regex.Match(
                output, @"\(([^)]+)\)");

            var is64Bit = bitMatch.Success || javaPath.Contains("64", StringComparison.OrdinalIgnoreCase);

            return new JavaInfo
            {
                Path = javaPath,
                Version = versionMatch.Success ? versionMatch.Groups[1].Value : "未知",
                Architecture = is64Bit ? "x64" : "x86",
                Is64Bit = is64Bit,
                Vendor = vendorMatch.Success ? vendorMatch.Groups[1].Value : "未知"
            };
        }
        catch
        {
            return null;
        }
    }

    public static JavaInfo? GetBestJavaForMcVersion(string mcVersion)
    {
        var javas = ScanJavaInstallations();
        if (javas.Count == 0) return null;

        var versionNum = ParseMcMajorVersion(mcVersion);

        Func<JavaInfo, bool> predicate = versionNum switch
        {
            >= 17 => j => j.Is64Bit && ParseJavaMajorVersion(j.Version) >= 21,
            >= 12 => j => j.Is64Bit && ParseJavaMajorVersion(j.Version) >= 16,
            _ => j => j.Is64Bit && ParseJavaMajorVersion(j.Version) >= 8 && ParseJavaMajorVersion(j.Version) < 17
        };

        var best = javas.FirstOrDefault(predicate);
        return best ?? javas.FirstOrDefault(j => j.Is64Bit) ?? javas.First();
    }

    private static int ParseMcMajorVersion(string mcVersion)
    {
        var match = System.Text.RegularExpressions.Regex.Match(mcVersion, @"1\.(\d+)");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var major))
            return major;
        return 999;
    }

    public static int ParseJavaMajorVersion(string javaVersion)
    {
        if (javaVersion.StartsWith("1."))
        {
            var parts = javaVersion.Split('.');
            if (parts.Length >= 2 && int.TryParse(parts[1], out var v2))
                return v2;
        }
        else
        {
            var parts = javaVersion.Split('.');
            if (parts.Length >= 1 && int.TryParse(parts[0], out var v1))
                return v1;
        }
        return 0;
    }

    public static List<JavaInfo> ScanJavaVersions()
    {
        return ScanJavaInstallations();
    }

    public static string FindJava()
    {
        var java = GetBestJavaForMcVersion("1.21");
        return java?.Path ?? string.Empty;
    }
}
