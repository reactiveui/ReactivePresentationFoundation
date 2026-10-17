// Independently authored file capture. No assembly loading, method-body reading,
// build execution, audit execution or inventory publication occurs here.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class DeclarationInputCapture
{
    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly string[] WpfFiles =
        ["PresentationCore.dll", "PresentationFramework.dll", "WindowsBase.dll", "System.Xaml.dll"];

    private static readonly string[] MediaSources =
    [
        "src/RPF.PresentationFramework/MediaElement.cs",
        "src/RPF.PresentationCore/MediaPlayer.cs",
        "src/RPF.PresentationCore/MediaTimeline.cs",
        "src/RPF.PresentationCore/MediaClock.cs",
    ];

    private static readonly string[] ViewportPatterns =
    [
        "src/RPF.PresentationFramework/HeaderedItemsControl.cs",
        "src/RPF.PresentationCore/Viewport3D/*.cs",
        "src/RPF.PresentationCore/Viewport*.cs",
        "src/RPF.PresentationCore/Media3D/*Visual3D*.cs",
        "src/RPF.PresentationCore/Media3D/*Camera*.cs",
    ];

    internal static int Run(string[] args, string[] targets, bool viewport, [CallerFilePath] string frontendSource = "")
    {
        try
        {
            Capture(args, targets, viewport, frontendSource);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Snapshot generation failed: {exception.Message}");
            return 1;
        }
    }

    private static void Capture(string[] args, string[] targets, bool viewport, string frontendSource)
    {
        var options = ParseArguments(args);
        var repository = DirectoryPath(options.Required("--repository-root"));
        var sources = DirectoryPath(options.Required("--rpf-source-root"));
        var wpf = DirectoryPath(options.Required("--wpf-ref-directory"));
        var framework = DirectoryPath(options.Required("--framework-ref-directory"));
        var portable = DirectoryPath(options.Required("--rpf-framework-output-directory"));
        var reason = options.Required("--review-reason");
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("A nonempty review reason is required.");
        }

        if (PathComparer.Equals(wpf, framework) || PathComparer.Equals(portable, wpf) || PathComparer.Equals(portable, framework))
        {
            throw new ArgumentException("WPF, framework and RPF metadata directories must be distinct.");
        }

        var output = OutputPath(options.Required("--output"));
        var reviewOutput = output + ".review.json";
        RefuseExisting(output, reviewOutput);
        var assemblies = CaptureAssemblies(wpf, framework, portable);
        var helper = Fingerprint(SharedSourcePath());
        var evidence = CaptureSources(repository, sources, viewport, frontendSource, helper.Path, options.Evidence);
        var inventory = Fingerprint(Path.Combine(repository, "docs/wpf-control-compatibility.json"));
        var baseline = ReadBaseline(options.Optional("--baseline-manifest"), targets);
        var changes = CompareAssemblies(assemblies, baseline.Document);
        var manifest = new
        {
            SchemaVersion = 1,
            TargetTypes = targets,
            Assemblies = assemblies,
            SourceEvidence = evidence,
            Inventory = inventory,
            FrameworkReferenceDirectory = framework,
            SnapshotReview = new
            {
                Kind = "New candidate snapshot; existing guards were not refreshed or overwritten",
                ReviewReason = reason,
                BaselineManifestSha256 = baseline.Guard?.Sha256,
                GeneratedBySha256 = helper.Sha256,
                AuditExecuted = false,
                SourceBuildCorrespondence = "Caller must verify that selected RPF output was built from the supplied source root and evidence. Hash capture alone cannot establish that correspondence.",
            },
        };
        var manifestBytes = JsonBytes(manifest);
        var roleCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var assembly in assemblies)
        {
            roleCounts[assembly.Role] = roleCounts.GetValueOrDefault(assembly.Role) + 1;
        }

        var review = new
        {
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            ReviewReason = reason,
            BaselineManifest = baseline.Guard?.Path,
            BaselineManifestSha256 = baseline.Guard?.Sha256,
            CandidateManifest = output,
            AssemblyRoleCounts = roleCounts,
            ChangedOrNewAssemblyFingerprints = changes.Changed,
            RemovedAssemblyFingerprints = changes.Removed,
            CapturedSourceEvidence = evidence,
            CapturedInventory = inventory,
            AuditExecuted = false,
            ExistingManifestModified = false,
            NextStep = "Review source/build correspondence and every changed assembly fingerprint, then explicitly run the C# audit using this new manifest. Do not replace a rejected old guard manifest to hide drift.",
            CandidateManifestSha256 = Convert.ToHexStringLower(SHA256.HashData(manifestBytes)),
        };
        // Recheck the original inputs, not old baseline assembly paths. Historical
        // paths may no longer exist and their recorded guards are never refreshed.
        foreach (var assembly in assemblies)
        {
            Verify(assembly.File);
        }

        foreach (var source in evidence)
        {
            Verify(source);
        }

        Verify(inventory);
        if (baseline.Guard is not null)
        {
            Verify(baseline.Guard);
        }

        WritePair(output, manifestBytes, reviewOutput, JsonBytes(review));
        Console.WriteLine($"New guard snapshot: {output}");
        Console.WriteLine($"Review record: {reviewOutput}");
        Console.WriteLine(FormattableString.Invariant($"Changed/new assemblies versus baseline: {changes.Changed.Count}; removed: {changes.Removed.Count}"));
        Console.WriteLine("No audit was executed and no existing guard manifest was changed.");
    }

    private static List<AssemblyGuard> CaptureAssemblies(string wpf, string framework, string portable)
    {
        var result = new List<AssemblyGuard>();
        foreach (var path in SortedFiles(framework, "*.dll"))
        {
            if (Path.GetFileName(path) != "WindowsBase.dll")
            {
                result.Add(new("framework", true, Fingerprint(path)));
            }
        }

        if (result.Count == 0)
        {
            throw new InvalidDataException("No framework reference assemblies were found.");
        }

        foreach (var name in WpfFiles)
        {
            result.Add(new("wpf", true, Fingerprint(Path.Combine(wpf, name))));
        }

        var rpfFiles = SortedFiles(portable, "*.dll");
        foreach (var required in new[] { "PresentationFramework.dll", "PresentationCore.dll", "RPF.WindowsBase.dll", "System.Xaml.dll" })
        {
            if (!rpfFiles.Any(path => Path.GetFileName(path) == required))
            {
                throw new InvalidDataException($"RPF Framework output is missing required dependency: {required}");
            }
        }

        foreach (var path in rpfFiles)
        {
            result.Add(new("rpf", false, Fingerprint(path)));
        }

        foreach (var assembly in result)
        {
            // Reuse the unchanged audit's CLR/reference/facade admission guard.
            // This does not resolve targets, read method bodies or execute an audit.
            using var image = new MetadataImage(assembly, framework);
        }

        return result;
    }

    private static List<FileGuard> CaptureSources(string repository, string sources, bool viewport,
        string frontendSource, string helperSource, IReadOnlyList<string> extras)
    {
        var frontend = CanonicalExisting(frontendSource);
        var tool = Path.GetDirectoryName(frontend) ?? throw new InvalidDataException("Tool source directory is required.");
        var project = viewport ? "HeaderedDeclaredMemberAudit.csproj" : "MediaDeclaredMemberAudit.csproj";
        var paths = new List<string> { frontend, Path.Combine(tool, project), helperSource };
        if (viewport)
        {
            if (!File.Exists(Path.Combine(sources, ViewportPatterns[0])))
            {
                throw new InvalidDataException("No actual Viewport3D source exists in the selected build source root.");
            }

            foreach (var pattern in ViewportPatterns)
            {
                paths.AddRange(MatchingSources(sources, pattern));
                paths.AddRange(MatchingSources(repository, pattern));
            }
        }
        else
        {
            foreach (var source in MediaSources)
            {
                paths.Add(Path.Combine(repository, source));
            }

            foreach (var source in MediaSources)
            {
                paths.Add(Path.Combine(sources, source));
            }

            paths.Add(Path.Combine(repository, "docs/validation/media-controls.json"));
        }

        paths.Add(Path.Combine(repository, "schema/wpf-events.json"));
        paths.AddRange(extras);
        var result = new List<FileGuard>();
        var seen = new HashSet<string>(PathComparer);
        foreach (var path in paths)
        {
            var guard = Fingerprint(path);
            if (seen.Add(guard.Path))
            {
                result.Add(guard);
            }
        }

        return result;
    }

    private static string[] MatchingSources(string root, string pattern)
    {
        var directory = Path.GetDirectoryName(Path.Combine(root, pattern))!;
        return Directory.Exists(directory) ? SortedFiles(directory, Path.GetFileName(pattern)) : [];
    }

    private static string[] SortedFiles(string directory, string pattern) =>
        Directory.GetFiles(directory, pattern).Order(StringComparer.Ordinal).ToArray();

    private static (FileGuard? Guard, JsonObject? Document) ReadBaseline(string? path, string[] targets)
    {
        if (path is null)
        {
            return (null, null);
        }

        var guard = Fingerprint(path);
        var document = JsonNode.Parse(File.ReadAllText(guard.Path)) as JsonObject
            ?? throw new InvalidDataException("Baseline must be a JSON object.");
        var previousTargets = document["targetTypes"]?.Deserialize<string[]>() ?? [];
        if (document["schemaVersion"]?.GetValue<int>() != 1 || !previousTargets.SequenceEqual(targets, StringComparer.Ordinal))
        {
            throw new InvalidDataException("Baseline must be an existing manifest with exactly this audit's fixed target scope.");
        }

        Verify(guard);
        return (guard, document);
    }

    private static (List<JsonObject> Changed, List<JsonObject> Removed) CompareAssemblies(
        IReadOnlyList<AssemblyGuard> assemblies, JsonObject? baseline)
    {
        var old = new Dictionary<(string Role, string Name), JsonObject>();
        if (baseline is not null)
        {
            var entries = baseline["assemblies"] as JsonArray ?? throw new InvalidDataException("Baseline assemblies are required.");
            foreach (var entry in entries)
            {
                var role = entry?["role"]?.GetValue<string>() ?? throw new InvalidDataException("Baseline role is required.");
                var file = entry?["file"] as JsonObject ?? throw new InvalidDataException("Baseline file guard is required.");
                var path = file["path"]?.GetValue<string>() ?? throw new InvalidDataException("Baseline file path is required.");
                old[(role, HistoricalFileName(path))] = file;
            }
        }

        var changed = new List<JsonObject>();
        var keys = new HashSet<(string Role, string Name)>();
        foreach (var assembly in assemblies)
        {
            var key = (assembly.Role, Path.GetFileName(assembly.File.Path));
            keys.Add(key);
            old.TryGetValue(key, out var previous);
            if (previous is null || previous["sha256"]?.GetValue<string>() != assembly.File.Sha256
                || previous["bytes"]?.GetValue<long>() != assembly.File.Bytes)
            {
                changed.Add(new()
                {
                    ["role"] = key.Role,
                    ["name"] = key.Item2,
                    ["previous"] = previous?.DeepClone(),
                    ["captured"] = JsonSerializer.SerializeToNode(assembly.File, JsonOptions),
                });
            }
        }

        var removed = new List<JsonObject>();
        foreach (var entry in old)
        {
            if (!keys.Contains(entry.Key))
            {
                removed.Add(new()
                {
                    ["role"] = entry.Key.Role,
                    ["name"] = entry.Key.Name,
                    ["previous"] = entry.Value.DeepClone(),
                });
            }
        }

        return (changed, removed);
    }

    private static string HistoricalFileName(string path) => Path.GetFileName(path.Replace('\\', '/'));

    private static FileGuard Fingerprint(string path)
    {
        var canonical = CanonicalExisting(path);
        var before = new FileInfo(canonical);
        if (!before.Exists || (before.Attributes & FileAttributes.Directory) != 0)
        {
            throw new InvalidDataException($"A regular input file is required: {canonical}");
        }

        var length = before.Length;
        var timestamp = before.LastWriteTimeUtc;
        using var stream = new FileStream(canonical, FileMode.Open, FileAccess.Read, FileShare.Read);
        var hash = Convert.ToHexStringLower(SHA256.HashData(stream));
        var after = new FileInfo(canonical);
        if (after.Length != length || after.LastWriteTimeUtc != timestamp)
        {
            throw new InvalidDataException($"Input changed while hashing; finish builds before snapshotting: {canonical}");
        }

        return new(canonical, hash, length);
    }

    private static void Verify(FileGuard original)
    {
        if (Fingerprint(original.Path) != original)
        {
            throw new InvalidDataException($"Guarded input changed during capture: {original.Path}");
        }
    }

    private static string DirectoryPath(string path)
    {
        var canonical = CanonicalExisting(path);
        if (!Directory.Exists(canonical))
        {
            throw new DirectoryNotFoundException($"An actual input directory is required: {canonical}");
        }

        return canonical;
    }

    private static string CanonicalExisting(string path)
    {
        var full = Path.IsPathFullyQualified(path) ? path : Path.Combine(Environment.CurrentDirectory, path);
        if (!Path.IsPathFullyQualified(full))
        {
            throw new ArgumentException("Use a fully qualified or ordinary relative input path.");
        }

        var root = Path.GetPathRoot(full) ?? throw new InvalidDataException("An absolute path is required.");
        var current = root;
        foreach (var part in full[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                current = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(current)) ?? root;
                continue;
            }

            current = Path.Combine(current, part);
            FileSystemInfo info = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (!info.Exists)
            {
                throw new FileNotFoundException("An actual input path is required.", current);
            }

            if (info.LinkTarget is not null)
            {
                current = info.ResolveLinkTarget(true)?.FullName ?? throw new IOException($"Unresolved symbolic link: {current}");
            }
        }

        return Path.TrimEndingDirectorySeparator(current);
    }

    private static string OutputPath(string path)
    {
        var full = Path.IsPathFullyQualified(path) ? path : Path.Combine(Environment.CurrentDirectory, path);
        if (!Path.IsPathFullyQualified(full))
        {
            throw new ArgumentException("Use a fully qualified or ordinary relative output path.");
        }

        var parent = Path.GetDirectoryName(full) ?? throw new ArgumentException("Output must have a parent directory.");
        // Resolve existing ancestors before creating new directories, so aliases
        // cannot disguise an existing output or overlap a guarded input path.
        var missing = new Stack<string>();
        while (!Directory.Exists(parent))
        {
            missing.Push(Path.GetFileName(parent));
            parent = Path.GetDirectoryName(parent) ?? throw new DirectoryNotFoundException("Output root does not exist.");
        }

        parent = CanonicalExisting(parent);
        while (missing.Count > 0)
        {
            parent = Path.Combine(parent, missing.Pop());
        }

        return Path.Combine(parent, Path.GetFileName(full));
    }

    private static string SharedSourcePath([CallerFilePath] string path = "") => path;

    private static byte[] JsonBytes<T>(T value) => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, JsonOptions) + "\n");

    private static void RefuseExisting(string output, string review)
    {
        if (File.Exists(output) || Directory.Exists(output) || File.Exists(review) || Directory.Exists(review)
            || new FileInfo(output).LinkTarget is not null || new FileInfo(review).LinkTarget is not null)
        {
            throw new IOException("Snapshot outputs already exist. Choose new paths; existing guards are never overwritten.");
        }
    }

    private static void WritePair(string output, byte[] manifest, string review, byte[] reviewBytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        var outputCreated = false;
        var reviewCreated = false;
        try
        {
            // Reserve both names exclusively before writing. If the second name
            // races us, remove only our own first reservation and leave it intact.
            using var outputStream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            outputCreated = true;
            using var reviewStream = new FileStream(review, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            reviewCreated = true;
            outputStream.Write(manifest);
            outputStream.Flush(true);
            reviewStream.Write(reviewBytes);
            reviewStream.Flush(true);
        }
        catch
        {
            if (reviewCreated)
            {
                File.Delete(review);
            }

            if (outputCreated)
            {
                File.Delete(output);
            }

            throw;
        }
    }

    private static CaptureOptions ParseArguments(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var evidence = new List<string>();
        string[] flags =
        [
            "--wpf-ref-directory", "--framework-ref-directory", "--rpf-framework-output-directory",
            "--rpf-source-root", "--repository-root", "--baseline-manifest", "--review-reason", "--output",
        ];
        for (var index = 0; index < args.Length; index++)
        {
            var flag = args[index];
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"A value is required for capture flag: {flag}");
            }

            var value = args[++index];
            if (flag == "--source-evidence")
            {
                evidence.Add(value);
            }
            else if (!flags.Contains(flag, StringComparer.Ordinal) || !values.TryAdd(flag, value))
            {
                throw new ArgumentException($"Unknown or repeated capture flag: {flag}");
            }
        }

        if (evidence.Count == 0)
        {
            throw new ArgumentException("At least one --source-evidence file is required.");
        }

        return new(values, evidence);
    }

    private sealed record CaptureOptions(Dictionary<string, string> Values, List<string> Evidence)
    {
        internal string Required(string flag) => Optional(flag) ?? throw new ArgumentException($"{flag} is required.");

        internal string? Optional(string flag) => Values.GetValueOrDefault(flag);
    }
}
