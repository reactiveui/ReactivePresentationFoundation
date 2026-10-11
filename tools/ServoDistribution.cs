// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace RPF.Tools;

/// <summary>Stages an explicitly reviewed native file inventory for the RPF SDK.</summary>
internal static partial class ServoDistribution
{
    /// <summary>The input prefix that identifies notice files.</summary>
    private const string NoticesPrefix = "notices/";

    /// <summary>The required configuration and source record.</summary>
    private const string Provenance = "notices/PROVENANCE.md";

    /// <summary>The required license index.</summary>
    private const string License = "notices/LICENSES.md";

    /// <summary>Verifies and copies a single RID into a previously unused distribution directory.</summary>
    /// <param name="rid">The runtime identifier.</param>
    /// <param name="inputDirectory">The prepared source directory.</param>
    /// <param name="manifest">The reviewed inventory path.</param>
    /// <param name="outputDirectory">The new distribution directory.</param>
    internal static void Stage(string rid, string inputDirectory, string manifest, string outputDirectory)
    {
        var engine = rid switch
        {
            "win-x64" => "servo_capi.dll",
            "linux-x64" or "linux-arm64" => "libservo_capi.so",
            _ => throw new ArgumentException($"Unsupported Servo distribution RID '{rid}'."),
        };

        var inputRoot = Path.GetFullPath(inputDirectory);
        var output = Path.GetFullPath(outputDirectory);
        var outputParent = Path.GetDirectoryName(output) ?? throw new ArgumentException("The output must have a parent directory.");
        CheckDirectoryChain(inputRoot);
        CheckDirectoryChain(outputParent);
        if (Path.Exists(output))
        {
            throw new IOException($"The distribution output already exists: {output}");
        }

        var files = ReadInventory(manifest);
        RequireFile(files, engine);
        RequireFile(files, Provenance);
        RequireFile(files, License);

        var staging = Path.Combine(outputParent, $".servo-distribution-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(staging);
        try
        {
            foreach (var (path, hash) in files)
            {
                var packagedPath = IsNotice(path) ? path : $"assets/{rid}/{path}";
                CopyVerified(Path.Combine(inputRoot, path), Path.Combine(staging, packagedPath), hash);
            }

            foreach (var notice in new[] { Provenance, License })
            {
                if (string.IsNullOrWhiteSpace(File.ReadAllText(Path.Combine(staging, notice))))
                {
                    throw new InvalidDataException($"The required notice '{notice}' is empty.");
                }
            }

            WriteImport(rid, engine, files.Keys, staging);
            WriteInventory(files, staging);
            Directory.Move(staging, output);
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    /// <summary>Checks for the case-sensitive spelling of a required file.</summary>
    /// <param name="files">The inventory.</param>
    /// <param name="required">The required relative path.</param>
    private static void RequireFile(Dictionary<string, string> files, string required)
    {
        var lookup = files.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(required, out var actualKey, out _) && actualKey == required)
        {
            return;
        }

        throw new InvalidDataException($"The inventory must list '{required}' with its exact spelling.");
    }

    /// <summary>Reads, validates, and deduplicates inventory entries.</summary>
    /// <param name="manifest">The manifest filename.</param>
    /// <returns>The reviewed paths and hashes.</returns>
    private static Dictionary<string, string> ReadInventory(string manifest)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(manifest))
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var columns = line.Split('\t');
            ValidateColumns(columns);
            var path = columns[1];
            ValidatePath(path);
            if (!files.TryAdd(path, columns[0]))
            {
                throw new InvalidDataException($"Duplicate inventory path '{path}'.");
            }

            AddDirectories(directories, path);
        }

        foreach (var path in files.Keys)
        {
            if (directories.ContainsKey(path))
            {
                throw new InvalidDataException($"The inventory uses '{path}' for a file and a directory.");
            }
        }

        return files;
    }

    /// <summary>Validates the digest and the number of inventory fields.</summary>
    /// <param name="columns">The tab-separated fields.</param>
    private static void ValidateColumns(string[] columns)
    {
        const int Sha256HexLength = 64;
        if (columns.Length != 2 || columns[0].Length != Sha256HexLength)
        {
            throw new InvalidDataException("Each inventory row must contain a SHA-256 hash, a tab, and a relative path.");
        }

        foreach (var digit in columns[0])
        {
            if (!char.IsAsciiHexDigit(digit))
            {
                throw new InvalidDataException("Each SHA-256 digest must be hexadecimal.");
            }
        }
    }

    /// <summary>Rejects unsupported paths and destinations reserved by the SDK.</summary>
    /// <param name="path">The manifest path.</param>
    private static void ValidatePath(string path)
    {
        const string SdkNoticesDirectory = "licenses/optional-native";
        if (!InventoryPathRegex().IsMatch(path)
            || path.Equals("licenses", StringComparison.OrdinalIgnoreCase)
            || path.Equals(SdkNoticesDirectory, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"{SdkNoticesDirectory}/", StringComparison.OrdinalIgnoreCase)
            || (path.StartsWith(NoticesPrefix, StringComparison.OrdinalIgnoreCase) && !IsNotice(path)))
        {
            throw new InvalidDataException($"Invalid inventory path '{path}'.");
        }

        foreach (var segment in path.Split('/'))
        {
            if (IsReservedName(segment))
            {
                throw new InvalidDataException($"Invalid inventory path '{path}'.");
            }
        }
    }

    /// <summary>Matches the relative path grammar accepted by the SDK.</summary>
    [GeneratedRegex(@"\A[a-zA-Z0-9_-]+(?:[./][a-zA-Z0-9_-]+)*\z", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex InventoryPathRegex();

    /// <summary>Checks for inconsistent casing of shared ancestor directories.</summary>
    /// <param name="directories">The previously encountered directory spellings.</param>
    /// <param name="path">The manifest path.</param>
    private static void AddDirectories(Dictionary<string, string> directories, string path)
    {
        for (var slash = path.IndexOf('/'); slash >= 0; slash = path.IndexOf('/', slash + 1))
        {
            var prefix = path[..slash];
            if (directories.TryGetValue(prefix, out var existing) && existing != prefix)
            {
                throw new InvalidDataException($"Conflicting directory casing for '{prefix}'.");
            }

            directories[prefix] = prefix;
        }
    }

    /// <summary>Identifies Windows device names in portable paths.</summary>
    /// <param name="segment">A path segment.</param>
    /// <returns>Whether the segment is a Windows device name.</returns>
    private static bool IsReservedName(string segment)
    {
        var stem = segment.Split('.')[0].ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL"
            || (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal))
                && char.IsAsciiDigit(stem[3]));
    }

    /// <summary>Identifies files that will be copied to the SDK notice directory.</summary>
    /// <param name="path">The manifest path.</param>
    /// <returns>Whether the path identifies a notice.</returns>
    private static bool IsNotice(string path) => path.StartsWith(NoticesPrefix, StringComparison.Ordinal);

    /// <summary>Rejects linked directories anywhere in the specified path.</summary>
    /// <param name="path">The directory to validate.</param>
    private static void CheckDirectoryChain(string path)
    {
        for (DirectoryInfo? directory = new(path); directory is not null; directory = directory.Parent)
        {
            var attributes = File.GetAttributes(directory.FullName);
            if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != FileAttributes.Directory)
            {
                throw new InvalidDataException($"Expected a directory without links at '{directory.FullName}'.");
            }
        }
    }

    /// <summary>Copies a regular file and verifies the bytes in the staged copy.</summary>
    /// <param name="source">The source file.</param>
    /// <param name="destination">The staged file.</param>
    /// <param name="expectedHash">The reviewed SHA-256 digest.</param>
    private static void CopyVerified(string source, string destination, string expectedHash)
    {
        CheckDirectoryChain(Path.GetDirectoryName(source)!);
        var attributes = File.GetAttributes(source);
        if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory | FileAttributes.Device)) != 0)
        {
            throw new InvalidDataException($"Expected a regular file at '{source}'.");
        }

        _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using (var input = File.OpenRead(source))
        using (var output = File.Create(destination))
        {
            input.CopyTo(output);
        }

        if (!OperatingSystem.IsWindows())
        {
            const UnixFileMode ExecutableBits = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
            File.SetUnixFileMode(destination, File.GetUnixFileMode(destination) | (File.GetUnixFileMode(source) & ExecutableBits));
        }

        using var stream = File.OpenRead(destination);
        var actualHash = SHA256.HashData(stream);
        if (CryptographicOperations.FixedTimeEquals(actualHash, Convert.FromHexString(expectedHash)))
        {
            return;
        }

        throw new InvalidDataException($"SHA-256 mismatch for '{source}'.");
    }

    /// <summary>Writes an import consumable by the RPF SDK.</summary>
    /// <param name="rid">The runtime identifier.</param>
    /// <param name="engine">The primary engine filename.</param>
    /// <param name="paths">The manifest paths.</param>
    /// <param name="staging">The temporary staging directory.</param>
    private static void WriteImport(string rid, string engine, IEnumerable<string> paths, string staging)
    {
        const string DirectoryProperty = "$(MSBuildThisFileDirectory)";
        const string Condition = "Condition";
        var ridCondition = $"'$(RuntimeIdentifier)' == '{rid}'";
        var properties = new XElement(
            "PropertyGroup",
            new XAttribute(Condition, ridCondition),
            new XElement("RPFEnableWebBrowser", "true"),
            new XElement("RPFStageServoEngine", "true"),
            new XElement("RPFOptionalNativeAssetsRoot", $"{DirectoryProperty}assets"),
            new XElement("RPFOptionalNativeNoticesRoot", $"{DirectoryProperty}notices"));
        var items = new XElement("ItemGroup", new XAttribute(Condition, ridCondition));
        foreach (var path in paths.Order(StringComparer.Ordinal))
        {
            if (path == engine || IsNotice(path))
            {
                continue;
            }

            items.Add(new XElement(
                "RPFOptionalNativeTreeFile",
                new XAttribute("Include", $"{DirectoryProperty}assets/{rid}/{path}"),
                new XElement("DestinationPath", path)));
        }

        var validate = new XElement(
            "Target",
            new XAttribute("Name", "RPFValidateServoDistributionRid"),
            new XAttribute("BeforeTargets", "PrepareForBuild;ComputeFilesToPublish"),
            new XAttribute(Condition, $"'$(DesignTimeBuild)' != 'true' and '$(RuntimeIdentifier)' != '{rid}'"),
            new XElement("Error", new XAttribute("Text", $"This Servo distribution requires RuntimeIdentifier '{rid}' before importing ServoDistribution.props.")));
        var project = new XElement("Project", properties, items, validate);
        project.Save(Path.Combine(staging, "ServoDistribution.props"));
    }

    /// <summary>Records the reviewed byte hashes beside the staged distribution.</summary>
    /// <param name="files">The reviewed paths and hashes.</param>
    /// <param name="staging">The temporary staging directory.</param>
    private static void WriteInventory(Dictionary<string, string> files, string staging)
    {
        using var writer = File.CreateText(Path.Combine(staging, "inventory.tsv"));
        foreach (var path in files.Keys.Order(StringComparer.Ordinal))
        {
            writer.WriteLine($"{files[path]}\t{path}");
        }
    }
}
