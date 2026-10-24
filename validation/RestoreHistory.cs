// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Security.Cryptography;

// Run from the repository root: dotnet run validation/RestoreHistory.cs -- [cohort]
var root = Path.GetFullPath("validation");

if (!File.Exists(Path.Combine(root, "history.zip")))
{
    throw new InvalidOperationException("Run from the repository root containing validation/history.zip.");
}

var prefix = args.Length == 0 ? string.Empty : $"{args[0].TrimEnd('/')}/";

var manifest = new Dictionary<string, string[]>(StringComparer.Ordinal);

foreach (var line in File.ReadLines(Path.Combine(root, "history-manifest.tsv")))
{
    var row = line.Split('\t');
    if (row[0] != "path")
    {
        manifest.Add(row[0], row);
    }
}

using var archive = ZipFile.OpenRead(Path.Combine(root, "history.zip"));

var restored = 0;

var matched = false;

foreach (var entry in archive.Entries)
{
    if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal))
    {
        continue;
    }

    matched = true;

    if (!manifest.TryGetValue(entry.FullName, out var record) ||
        entry.FullName.Contains('\\') || HasUnsafePart(entry.FullName) ||
        Path.IsPathRooted(entry.FullName) || entry.FullName.Contains(':') ||
        ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
    {
        throw new InvalidDataException($"Unsafe or unmanifested entry: {entry.FullName}");
    }

    var target = Path.GetFullPath(Path.Combine(root, entry.FullName));
    if (!target.StartsWith($"{root}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidDataException($"Entry escapes validation: {entry.FullName}");
    }

    for (var directory = new DirectoryInfo(Path.GetDirectoryName(target)!); directory is not null; directory = directory.Parent)
    {
        if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException($"Refusing linked directory: {directory.FullName}");
        }
    }

    using var stream = entry.Open();
    var bytes = new byte[checked((int)entry.Length)];
    stream.ReadExactly(bytes);
    if (bytes.LongLength != long.Parse(record[1], System.Globalization.CultureInfo.InvariantCulture) ||
        !Convert.ToHexString(SHA256.HashData(bytes)).Equals(record[2], StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidDataException($"Archive checksum mismatch: {entry.FullName}");
    }

    if (File.Exists(target))
    {
        if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0 ||
            !CryptographicOperations.FixedTimeEquals(SHA256.HashData(File.ReadAllBytes(target)), SHA256.HashData(bytes)))
        {
            throw new IOException($"Existing file differs; left untouched: {target}");
        }

        continue;
    }

    _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write))
    {
        output.Write(bytes);
    }

    restored++;
}

if (prefix.Length > 0 && !matched)
{
    throw new ArgumentException($"Unknown archived cohort: {args[0]}");
}

using var report = new StreamWriter(Console.OpenStandardOutput());

report.WriteLine($"Verified archive entries; restored {restored} files.");

static bool HasUnsafePart(string name)
{
    foreach (var part in name.Split('/'))
    {
        if (part is "" or "." or "..")
        {
            return true;
        }
    }

    return false;
}
