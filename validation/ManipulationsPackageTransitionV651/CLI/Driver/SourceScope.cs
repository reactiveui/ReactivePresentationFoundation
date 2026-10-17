using System.Reflection.Metadata;
using System.Xml.Linq;

internal sealed record ScopeRange(int Start, int End);
internal sealed record ScopeFile(string Path, ScopeRange[] Ranges);
internal sealed record ScopeSelection(ScopeFile[] Files);
internal sealed record ScopePins(Dictionary<string, string> Sources, string ManifestSha256, string Scope);

internal static class SourceScope
{
    private const string Harness = "validation/ManipulationsPackageTransitionV651/CLI";
    private static readonly System.Text.Json.JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase, WriteIndented = true };

    // Run only after the integration patches are applied and the final source is frozen.
    // No draft line numbers or successful coverage result are invented in this preparation.
    internal static void Pin(string repository)
    {
        var path = Path.Combine(repository, Harness, "scope-pins.json");
        InputsGuard.Require(!File.Exists(path), "Scope pins already exist; review source changes explicitly before replacing them.");
        var inspect = File.ReadAllLines(Path.Combine(repository, "tools/InspectPackages.cs"));
        var release = File.ReadAllLines(Path.Combine(repository, "tools/Release.cs"));
        var inspectRanges = new List<ScopeRange>
        {
            One(inspect, "\"RPF.Input.Manipulations\","),
            One(inspect, "ManipulationsPackageInspector.Validate(archive, id);"),
            Block(inspect, "internal static class ManipulationsPackageInspector"),
            Block(inspect, "if (packageId == \"RPF.Input.Manipulations\")"),
            Block(inspect, "if (IsSupportedAssemblyName(assembly))"),
            Statement(inspect, "private static bool IsSupportedAssemblyName(string assembly)"),
            Block(inspect, "private static void ValidateManipulations(")
        };
        var releaseRanges = new List<ScopeRange>
        {
            One(release, "\"RPF.Input.Manipulations\","),
            One(release, "Release requires exactly twenty-one first-party NuGet packages."),
            // Whole changed predicate, including all previous owned-name alternatives.
            Block(release, "private static bool OwnedPayload(string path)"),
            Statement(release, "private static bool IsCanonicalManagedPayload(string name)")
        };
        var selection = new ScopeSelection([new("tools/InspectPackages.cs", inspectRanges.ToArray()), new("tools/Release.cs", releaseRanges.ToArray())]);
        var manifest = Path.Combine(repository, Harness, "changed-lines.json");
        File.WriteAllText(manifest, System.Text.Json.JsonSerializer.Serialize(selection, Json) + "\n");
        var pins = new ScopePins(selection.Files.ToDictionary(file => file.Path, file => InputsGuard.Hash(Path.Combine(repository, file.Path)), StringComparer.Ordinal), InputsGuard.Hash(manifest), "Whole ManipulationsPackageInspector.Validate, whole ManagedAssemblyInspector.ValidateManipulations and IsSupportedAssemblyName, inserted managed-owner and supported-name branches and call, all package-set edits and whole Release.OwnedPayload and IsCanonicalManagedPayload. Root must independently reconcile with the final baseline diff before collection.");
        InputsGuard.Save(path, pins);
        Console.WriteLine("Pinned final-source ranges. HOLD until root reconciles every changed executable line against the final diff and builds paired actors.");
    }

    internal static void ValidatePinned(string repository)
    {
        var manifest = Path.Combine(repository, Harness, "changed-lines.json");
        var pins = System.Text.Json.JsonSerializer.Deserialize<ScopePins>(File.ReadAllText(Path.Combine(repository, Harness, "scope-pins.json")), Json) ?? throw new InvalidDataException("Final-source scope pins required.");
        InputsGuard.Require(pins.ManifestSha256 == InputsGuard.Hash(manifest), "Coverage scope changed after pinning.");
        foreach (var row in pins.Sources) InputsGuard.Require(InputsGuard.Hash(Path.Combine(repository, row.Key)) == row.Value, "Pinned product source changed: " + row.Key);
        var selection = System.Text.Json.JsonSerializer.Deserialize<ScopeSelection>(File.ReadAllText(manifest), Json)!;
        InputsGuard.Require(selection.Files.Length == 2 && selection.Files.All(file => file.Ranges.Length > 0), "Nonempty final-source scope required.");
    }

    internal static void CoverageProof(FrozenInputs inputs, string report, string receipt)
    {
        InputsGuard.OutsideCollection(inputs);
        ValidatePinned(inputs.Repository);
        var selection = System.Text.Json.JsonSerializer.Deserialize<ScopeSelection>(File.ReadAllText(Path.Combine(inputs.Repository, Harness, "changed-lines.json")), Json)!;
        var xml = XDocument.Load(report);
        var evidence = new List<object>();
        foreach (var actor in inputs.Actors)
        {
            var scope = selection.Files.Single(file => file.Path == actor.Source);
            using var stream = File.OpenRead(actor.Pdb);
            using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
            var pdb = provider.GetMetadataReader();
            var document = pdb.Documents.Single(handle => pdb.GetString(pdb.GetDocument(handle).Name).Replace('\\', '/').EndsWith("/" + actor.Source, StringComparison.Ordinal));
            var visible = new HashSet<int>();
            foreach (var methodHandle in pdb.MethodDebugInformation)
            {
                var method = pdb.GetMethodDebugInformation(methodHandle);
                foreach (var point in method.GetSequencePoints())
                {
                    var sourceDocument = point.Document.IsNil ? method.Document : point.Document;
                    if (!point.IsHidden && sourceDocument == document && scope.Ranges.Any(range => point.StartLine >= range.Start && point.StartLine <= range.End)) visible.Add(point.StartLine);
                }
            }
            InputsGuard.Require(visible.Count > 0, "No visible selected actor PDB sequence points: " + actor.Source);
            var classes = xml.Descendants("class").Where(element =>
            {
                var name = ((string?)element.Attribute("filename") ?? "").Replace('\\', '/');
                return name == actor.Source || name == Path.Combine(inputs.Repository, actor.Source).Replace('\\', '/');
            }).ToArray();
            var reported = classes.SelectMany(element => element.Elements("lines").Elements("line")).Select(element => (int)element.Attribute("number")!).ToHashSet();
            var missing = visible.Except(reported).Order().ToArray();
            InputsGuard.Require(missing.Length == 0, "Collector omitted visible PDB start lines in selected scope for " + actor.Source + ": " + string.Join(",", missing));
            evidence.Add(new { source = actor.Source, actor = actor.Path, actor.Mvid, pdbSha256 = actor.PdbSha256, selectedVisiblePdbStartLines = visible.Order().ToArray(), omitted = missing });
        }
        InputsGuard.Save(receipt, new { report, sha256 = InputsGuard.Hash(report), allVisibleSelectedPdbStartLinesReported = true, actors = evidence, limitation = "Sequence-point completeness supplements the separate 98% line AND branch gate; it is not itself a coverage threshold result." });
    }

    private static ScopeRange One(string[] lines, string marker)
    {
        var matches = lines.Select((line, index) => (line, index)).Where(row => row.line.Contains(marker, StringComparison.Ordinal)).ToArray();
        InputsGuard.Require(matches.Length == 1, "Unique final-source marker required: " + marker);
        return new(matches[0].index + 1, matches[0].index + 1);
    }

    private static ScopeRange Statement(string[] lines, string marker)
    {
        var start = One(lines, marker).Start - 1;
        for (var index = start; index < lines.Length; index++)
        {
            if (lines[index].TrimEnd().EndsWith(';')) return new(start + 1, index + 1);
        }
        throw new InvalidDataException("Unterminated final-source statement: " + marker);
    }

    private static ScopeRange Block(string[] lines, string marker)
    {
        var start = One(lines, marker).Start - 1;
        var depth = 0; var opened = false;
        for (var index = start; index < lines.Length; index++)
        {
            foreach (var character in lines[index])
            {
                if (character == '{') { opened = true; depth++; }
                else if (character == '}') depth--;
            }
            if (opened && depth == 0) return new(start + 1, index + 1);
        }
        throw new InvalidDataException("Unterminated final-source block: " + marker);
    }
}
