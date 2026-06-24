using System.IO;
using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace EchoCL.Helpers;

public static class CompressionHelper
{
    public static async Task ExtractZipAsync(string zipPath, string extractDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        FileHelper.EnsureDirectoryExists(extractDir);

        await Task.Run(() =>
        {
            using var archive = SharpCompress.Archives.Zip.ZipArchive.Open(zipPath);
            var totalEntries = archive.Entries.Count;
            var processed = 0;

            foreach (var entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (entry.IsDirectory)
                {
                    processed++;
                    continue;
                }

                var outputPath = Path.Combine(extractDir, entry.Key);
                var outputDir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(outputDir))
                    Directory.CreateDirectory(outputDir);

                entry.WriteToFile(outputPath, new ExtractionOptions
                {
                    ExtractFullPath = true,
                    Overwrite = true
                });

                processed++;
                progress?.Report((double)processed / totalEntries);
            }
        }, cancellationToken);
    }

    public static void ExtractZip(string zipPath, string extractDir, bool overwrite = true)
    {
        FileHelper.EnsureDirectoryExists(extractDir);

        using var archive = ArchiveFactory.Open(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (!entry.IsDirectory)
            {
                entry.WriteToDirectory(extractDir, new ExtractionOptions
                {
                    ExtractFullPath = true,
                    Overwrite = overwrite
                });
            }
        }
    }

    public static async Task CreateZipAsync(string sourceDir, string zipPath, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        await Task.Run(() =>
        {
            var files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories).ToList();
            var totalFiles = files.Count;
            var processed = 0;

            using var archive = SharpCompress.Archives.Zip.ZipArchive.Create();

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var relativePath = Path.GetRelativePath(sourceDir, file);
                archive.AddEntry(relativePath, file);

                processed++;
                progress?.Report((double)processed / totalFiles);
            }

            var dir = Path.GetDirectoryName(zipPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            archive.SaveTo(zipPath, CompressionType.Deflate);
        }, cancellationToken);
    }

    public static List<string> ListZipEntries(string zipPath)
    {
        var entries = new List<string>();
        using var archive = ArchiveFactory.Open(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (!entry.IsDirectory)
                entries.Add(entry.Key);
        }
        return entries;
    }

    public static bool IsZipFile(string path)
    {
        try
        {
            using var archive = ArchiveFactory.Open(path);
            return archive != null;
        }
        catch
        {
            return false;
        }
    }
}
