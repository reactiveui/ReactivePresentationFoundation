using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal sealed record MapRow(string Order, string Phase, string Operation, string Role, string Source, string Destination, string SourceSha256, string Preimage, string Postimage);
internal sealed record DirtyEntry(string Status, string Path, string Kind, string Identity);

internal static class Program
{
    private const string RequiredHead = "101a6779421b6f2a785809a47fc0b2271b42883e";
    private static readonly UnixFileMode OrdinaryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length is < 5 or > 6 || args[0] is not ("check-a" or "apply-a" or "check-b" or "apply-b"))
            {
                throw new ArgumentException("Usage: PacketIntegrator (check-a|apply-a|check-b|apply-b) PACKET REPOSITORY RECEIPT STAGING-OR-DASH [EXPECTED-STATUS-SHA256]");
            }

            var mode = args[0];
            var packet = FullDirectory(args[1]);
            var repository = FullDirectory(args[2]);
            var receipt = Path.GetFullPath(args[3]);
            var staging = args[4] == "-" ? null : FullDirectory(args[4]);
            var expectedStatusHash = args.Length == 6 ? args[5].ToLowerInvariant() : null;
            var phase = mode.EndsWith('a') ? "phase-a" : "phase-b";
            var apply = mode.StartsWith("apply", StringComparison.Ordinal);
            if ((phase == "phase-b") != (staging is not null))
            {
                throw new ArgumentException("Phase B requires a staging directory; phase A requires '-'.");
            }

            RequireRepository(repository);
            var head = GitText(repository, "rev-parse", "HEAD").Trim();
            if (head != RequiredHead)
            {
                throw new InvalidDataException($"Repository HEAD must remain {RequiredHead}; actual {head}.");
            }

            VerifyStatePins(packet, repository, phase);
            var rows = ReadMap(packet).Where(row => row.Phase == phase).ToArray();
            if (rows.Length == 0)
            {
                throw new InvalidDataException("The selected integration phase has no rows.");
            }

            var destinations = rows.Select(row => SafePath(repository, row.Destination)).ToHashSet(StringComparer.Ordinal);
            var statusBytes = GitBytes(repository, "status", "--porcelain=v1", "-z", "--untracked-files=all");
            var statusHash = Hash(statusBytes);
            if (expectedStatusHash is not null && statusHash != expectedStatusHash)
            {
                throw new InvalidDataException($"User-dirty status guard changed: expected {expectedStatusHash}, actual {statusHash}.");
            }

            var protectedBefore = DirtySnapshot(repository, statusBytes, destinations);
            var prepared = new List<(MapRow Row, string Source, string Destination, string? Temporary)>();
            foreach (var row in rows)
            {
                var destination = SafePath(repository, row.Destination);
                RequireNoSymlinkParents(repository, destination);
                VerifyPreimage(row, destination);
                var source = row.Source == "STAGED" ? SafePath(staging!, row.Destination) : SafePath(packet, row.Source);
                if (!File.Exists(source) || new FileInfo(source).LinkTarget is not null)
                {
                    throw new InvalidDataException("A regular source file is required: " + source);
                }

                if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(source) != OrdinaryMode)
                {
                    throw new InvalidDataException("Source mode must be 0644: " + source);
                }

                var sourceHash = Hash(source);
                if (row.SourceSha256 != "DYNAMIC" && sourceHash != row.SourceSha256)
                {
                    throw new InvalidDataException($"Source hash mismatch for {row.Order}: expected {row.SourceSha256}, actual {sourceHash}.");
                }

                if (row.Postimage != "DYNAMIC" && sourceHash != row.Postimage)
                {
                    throw new InvalidDataException($"Postimage does not equal source for {row.Order}.");
                }

                if (phase == "phase-b")
                {
                    VerifyFinalized(row.Destination, source);
                }

                prepared.Add((row, source, destination, null));
            }

            if (apply)
            {
                for (var index = 0; index < prepared.Count; index++)
                {
                    var item = prepared[index];
                    Directory.CreateDirectory(Path.GetDirectoryName(item.Destination)!);
                    var temporary = item.Destination + ".page-media-v3893-" + Guid.NewGuid().ToString("N") + ".tmp";
                    File.Copy(item.Source, temporary, false);
                    if (!OperatingSystem.IsWindows())
                    {
                        File.SetUnixFileMode(temporary, OrdinaryMode);
                    }

                    if (Hash(temporary) != Hash(item.Source))
                    {
                        throw new IOException("Prepared copy changed bytes: " + item.Destination);
                    }

                    prepared[index] = (item.Row, item.Source, item.Destination, temporary);
                }

                foreach (var item in prepared)
                {
                    if (item.Row.Operation == "ADD")
                    {
                        File.Move(item.Temporary!, item.Destination, false);
                    }
                    else if (item.Row.Operation == "REPLACE")
                    {
                        File.Move(item.Temporary!, item.Destination, true);
                    }
                    else
                    {
                        throw new InvalidDataException("Unsupported operation: " + item.Row.Operation);
                    }
                }

                foreach (var item in prepared)
                {
                    var expected = Hash(item.Source);
                    if (!File.Exists(item.Destination) || Hash(item.Destination) != expected || (!OperatingSystem.IsWindows() && File.GetUnixFileMode(item.Destination) != OrdinaryMode))
                    {
                        throw new IOException("Integrated destination differs from its prepared source: " + item.Destination);
                    }
                }
            }

            var afterBytes = GitBytes(repository, "status", "--porcelain=v1", "-z", "--untracked-files=all");
            var protectedAfter = DirtySnapshot(repository, afterBytes, destinations);
            if (!protectedBefore.SequenceEqual(protectedAfter))
            {
                throw new InvalidDataException("A pre-existing or unrelated dirty path changed during integration.");
            }

            var result = new
            {
                passed = true,
                mode,
                packet,
                repository,
                head,
                statusBeforeSha256 = statusHash,
                statusAfterSha256 = Hash(afterBytes),
                expectedStatusGuard = expectedStatusHash,
                protectedDirty = protectedAfter,
                operations = prepared.Select(item => new
                {
                    item.Row.Order,
                    item.Row.Operation,
                    item.Row.Role,
                    item.Row.Destination,
                    source = item.Source,
                    sourceSha256 = Hash(item.Source),
                    destinationSha256 = apply ? Hash(item.Destination) : (string?)null,
                }).ToArray(),
            };
            Directory.CreateDirectory(Path.GetDirectoryName(receipt)!);
            File.WriteAllText(receipt, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return 0;
        }
        catch (Exception error) when (error is ArgumentException or InvalidDataException or IOException or UnauthorizedAccessException or CryptographicException)
        {
            Console.Error.WriteLine(error);
            return 2;
        }
    }

    private static MapRow[] ReadMap(string packet)
    {
        var lines = File.ReadAllLines(Path.Combine(packet, "INTEGRATION-MAP.tsv"));
        if (lines.Length < 2 || lines[0] != "order\tphase\toperation\trole\tsource\tdestination\tsource_sha256\tpreimage\tpostimage")
        {
            throw new InvalidDataException("Unexpected integration-map header.");
        }

        var rows = lines.Skip(1).Where(line => line.Length != 0).Select(line => line.Split('\t')).Select(parts =>
        {
            if (parts.Length != 9)
            {
                throw new InvalidDataException("Every integration-map row must have nine columns.");
            }

            return new MapRow(parts[0], parts[1], parts[2], parts[3], parts[4], parts[5], parts[6], parts[7], parts[8]);
        }).ToArray();
        if (rows.Select(row => row.Order).Distinct(StringComparer.Ordinal).Count() != rows.Length || !rows.Select(row => row.Order).SequenceEqual(rows.Select(row => row.Order).Order(StringComparer.Ordinal)))
        {
            throw new InvalidDataException("Integration-map order keys must be unique and ordinally sorted.");
        }

        return rows;
    }

    private static void VerifyStatePins(string packet, string repository, string phase)
    {
        var lines = File.ReadAllLines(Path.Combine(packet, "STATE-PINS.tsv"));
        if (lines.Length < 2 || lines[0] != "phase\tkind\tpath\tsha256_or_state\tnote")
        {
            throw new InvalidDataException("Unexpected state-pin header.");
        }

        foreach (var line in lines.Skip(1).Where(line => line.Length != 0))
        {
            var parts = line.Split('\t');
            if (parts.Length != 5 || parts[0] != phase && parts[0] != "both")
            {
                if (parts.Length != 5)
                {
                    throw new InvalidDataException("Every state-pin row must have five columns.");
                }

                continue;
            }

            var path = SafePath(repository, parts[2]);
            if (parts[1] == "file")
            {
                if (!File.Exists(path) || Hash(path) != parts[3])
                {
                    throw new InvalidDataException("State pin mismatch: " + parts[2]);
                }
            }
            else if (parts[1] == "absent")
            {
                if (File.Exists(path) || Directory.Exists(path))
                {
                    throw new InvalidDataException("State pin requires absence: " + parts[2]);
                }
            }
            else
            {
                throw new InvalidDataException("Unknown state-pin kind: " + parts[1]);
            }
        }
    }

    private static void VerifyPreimage(MapRow row, string destination)
    {
        if (row.Operation == "ADD")
        {
            if (row.Preimage != "ABSENT" || File.Exists(destination) || Directory.Exists(destination))
            {
                throw new InvalidDataException("ADD requires an absent destination: " + row.Destination);
            }
        }
        else if (row.Operation == "REPLACE")
        {
            if (!File.Exists(destination) || Hash(destination) != row.Preimage)
            {
                throw new InvalidDataException("REPLACE preimage mismatch: " + row.Destination);
            }
        }
        else
        {
            throw new InvalidDataException("Unsupported operation: " + row.Operation);
        }
    }

    private static void VerifyFinalized(string destination, string source)
    {
        var text = File.ReadAllText(source);
        var lower = text.ToLowerInvariant();
        var isNavigation = destination is "README.md" or "docs/consumer/README.md" or "docs/consumer/compatibility-evidence.md" or "docs/api-parity-worklist.md";
        string[] forbidden = ["@@", "**pending", "root-pending", "root-results-pending", "accepted-for-root", "root must populate", "absent from the live working tree", "remain pending root"];
        if (!isNavigation && (forbidden.Any(lower.Contains) || lower.Contains("pending", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Phase-B page-media document still contains a pending/control placeholder: " + source);
        }

        if (isNavigation)
        {
            foreach (var line in File.ReadLines(source).Where(line => line.Contains("PageMedia", StringComparison.OrdinalIgnoreCase) || line.Contains("page media", StringComparison.OrdinalIgnoreCase)))
            {
                var loweredLine = line.ToLowerInvariant();
                if (forbidden.Any(loweredLine.Contains) || loweredLine.Contains("pending", StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Page-media navigation still contains a pending/control placeholder: " + source);
                }
            }
        }

        if (destination.EndsWith("/ROOT-RESULTS.md", StringComparison.Ordinal) && !text.Contains("Bounded disposition", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Final ROOT-RESULTS.md must contain an explicit Bounded disposition field.");
        }
    }

    private static DirtyEntry[] DirtySnapshot(string repository, byte[] statusBytes, HashSet<string> managed)
    {
        var fields = Encoding.UTF8.GetString(statusBytes).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var entries = new List<DirtyEntry>();
        for (var index = 0; index < fields.Length; index++)
        {
            var field = fields[index];
            if (field.Length < 4 || field[2] != ' ')
            {
                throw new InvalidDataException("Unexpected Git porcelain entry.");
            }

            var status = field[..2];
            if (status.Contains('R') || status.Contains('C'))
            {
                throw new InvalidDataException("Rename/copy dirty entries require a fresh merge review before this packet can run.");
            }

            var relative = field[3..].Replace('\\', '/');
            var full = SafePath(repository, relative);
            if (managed.Contains(full))
            {
                continue;
            }

            string kind;
            string identity;
            if (File.Exists(full))
            {
                var info = new FileInfo(full);
                if (info.LinkTarget is not null)
                {
                    kind = "symlink";
                    identity = info.LinkTarget;
                }
                else
                {
                    kind = "file";
                    identity = Hash(full);
                }
            }
            else if (Directory.Exists(full))
            {
                kind = "directory";
                identity = "present";
            }
            else
            {
                kind = "absent";
                identity = "absent";
            }

            entries.Add(new DirtyEntry(status, relative, kind, identity));
        }

        return entries.OrderBy(entry => entry.Path, StringComparer.Ordinal).ThenBy(entry => entry.Status, StringComparer.Ordinal).ToArray();
    }

    private static void RequireRepository(string repository)
    {
        if (!Directory.Exists(Path.Combine(repository, ".git")) && !File.Exists(Path.Combine(repository, ".git")))
        {
            throw new InvalidDataException("Repository path has no .git entry.");
        }
    }

    private static void RequireNoSymlinkParents(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        var cursor = root;
        foreach (var part in relative.Split(Path.DirectorySeparatorChar)[..^1])
        {
            cursor = Path.Combine(cursor, part);
            if (Directory.Exists(cursor) && new DirectoryInfo(cursor).LinkTarget is not null)
            {
                throw new InvalidDataException("Destination parent is a symlink: " + cursor);
            }
        }

        if (File.Exists(path) && new FileInfo(path).LinkTarget is not null)
        {
            throw new InvalidDataException("Destination is a symlink: " + path);
        }
    }

    private static string FullDirectory(string path)
    {
        var full = Path.GetFullPath(path);
        if (!Directory.Exists(full))
        {
            throw new DirectoryNotFoundException(full);
        }

        return full.TrimEnd(Path.DirectorySeparatorChar);
    }

    private static string SafePath(string root, string relative)
    {
        if (Path.IsPathFullyQualified(relative))
        {
            throw new InvalidDataException("Map paths must be relative: " + relative);
        }

        var full = Path.GetFullPath(relative, root);
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidDataException("Path escapes its assigned root: " + relative);
        }

        return full;
    }

    private static string Hash(string path) => Hash(File.ReadAllBytes(path));
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string GitText(string repository, params string[] arguments) => Encoding.UTF8.GetString(GitBytes(repository, arguments));

    private static byte[] GitBytes(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = repository,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new IOException("Unable to start Git.");
        using var output = new MemoryStream();
        process.StandardOutput.BaseStream.CopyTo(output);
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidDataException("Git command failed: " + error);
        }

        return output.ToArray();
    }
}
