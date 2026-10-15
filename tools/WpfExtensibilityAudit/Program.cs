using System.Text.Json;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length is < 3 or > 4) throw new ArgumentException("Usage: WpfExtensibilityAudit candidate-paths.txt reference-paths.txt NEW-output-directory [final-gate-baseline.json]");
        var output = Path.GetFullPath(args[2]);
        if (Directory.Exists(output)) throw new IOException("Output directory must be new.");
        Directory.CreateDirectory(output);
        var reader = new AssemblyDeclarations();
        var candidate = AuditFiles.Paths(args[0]).Select(path => reader.Read(path, null)).ToArray();
        var names = candidate.SelectMany(a => a.Types).Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var reference = AuditFiles.Paths(args[1]).Select(path => reader.Read(path, names)).ToArray();
        if (reference.Any(a => a.PublicKeyToken.Length == 0)) throw new InvalidDataException("A reference input lacks an assembly public key.");
        var comparison = new Comparison(candidate.SelectMany(a => a.Types), reference.SelectMany(a => a.Types));
        comparison.Run();
        Report(output, candidate, reference, names, comparison);
        return args.Length == 4 ? Gate(output, args[3], reference, comparison) : 0;
    }

    private static void Report(string output, AssemblyShape[] candidate, AssemblyShape[] reference, HashSet<string> names, Comparison comparison)
    {
        AuditFiles.Write(output, "assembly-inputs.json", new { scope = "Public/protected PE declaration metadata only. No method bodies, target assembly loading, private API inspection, or behavioral parity claim.", candidate = candidate.Select(a => a.Input()), reference = reference.Select(a => a.Input()) });
        AuditFiles.Lines(output, "candidate-classes.jsonl", candidate.SelectMany(a => a.Types));
        AuditFiles.Lines(output, "reference-intersection-classes.jsonl", reference.SelectMany(a => a.Types).Where(t => names.Contains(t.Name)));
        AuditFiles.Lines(output, "matched-classes.jsonl", comparison.Matched);
        AuditFiles.Lines(output, "rpf-only-classes.jsonl", comparison.Extensions);
        AuditFiles.Lines(output, "ambiguities.jsonl", comparison.Ambiguities);
        AuditFiles.Lines(output, "member-contract-mismatches.jsonl", comparison.MethodDifferences);
        AuditFiles.Lines(output, "missing-declarations.jsonl", comparison.MissingDeclarations);
        AuditFiles.Lines(output, "candidate-only-member-declarations.jsonl", comparison.CandidateOnlyMemberDeclarations);
        AuditFiles.Lines(output, "missing-protected-hook-declarations.jsonl", comparison.MissingHooks);
        AuditFiles.Lines(output, "candidate-forwarders.jsonl", comparison.ResolveForwarders(candidate));
        AuditFiles.Lines(output, "reference-forwarders.jsonl", comparison.ResolveForwarders(reference));
        AuditFiles.Lines(output, "public-idisposable-mappings.jsonl", candidate.Concat(reference).SelectMany(a => a.PublicDisposableMappings));
        AuditFiles.Write(output, "restrictive-sealing.json", comparison.RestrictiveSealing);
        AuditFiles.Write(output, "findings.json", comparison.Findings.OrderBy(f => f.Id, StringComparer.Ordinal));
        var baseline = new GateBaseline(2, comparison.MatchedNames.Order(StringComparer.Ordinal).ToArray(), reference.Select(a => a.Sha256).Order(StringComparer.Ordinal).ToArray(), comparison.Findings.Select(f => f.Id).Order(StringComparer.Ordinal).ToArray());
        AuditFiles.Write(output, "gate-baseline.json", baseline);
        var summary = new { candidateAssemblies = candidate.Length, referenceAssemblies = reference.Length, candidateAccessibleClasses = candidate.Sum(a => a.Types.Count), matchedClassNames = comparison.Matched.Count, rpfOnlyClasses = comparison.Extensions.Count, ambiguities = comparison.Ambiguities.Count, restrictiveSealing = comparison.RestrictiveSealing.Count, memberContractMismatches = comparison.MethodDifferences.Count, missingDeclaredProtectedHooks = comparison.MissingHooks.Count, findings = comparison.Findings.Count };
        AuditFiles.Write(output, "summary.json", summary);
        Console.WriteLine(JsonSerializer.Serialize(summary));
    }

    private static int Gate(string output, string baselinePath, AssemblyShape[] reference, Comparison comparison)
    {
        var baseline = JsonSerializer.Deserialize<GateBaseline>(File.ReadAllText(baselinePath)) ?? throw new InvalidDataException("Missing gate baseline.");
        if (baseline.FormatVersion != 2) throw new InvalidDataException("Unknown baseline format.");
        var known = baseline.FindingIds.ToHashSet(StringComparer.Ordinal);
        var added = comparison.Findings.Where(f => !known.Contains(f.Id)).ToArray();
        var lost = baseline.MatchedTypes.Except(comparison.MatchedNames, StringComparer.Ordinal).ToArray();
        var changedReference = !baseline.ReferenceHashes.SequenceEqual(reference.Select(a => a.Sha256).Order(StringComparer.Ordinal));
        // Sealing regressions cannot be accepted as baseline debt, including DrawingContext.
        var passed = comparison.RestrictiveSealing.Count == 0 && added.Length == 0 && lost.Length == 0 && !changedReference;
        AuditFiles.Write(output, "regression-gate.json", new { passed, baseline = Path.GetFullPath(baselinePath), baselineSha256 = AuditFiles.Hash(baselinePath), referenceIdentityChanged = changedReference, restrictiveSealingCount = comparison.RestrictiveSealing.Count, lostMatchedTypes = lost, newOrChangedFindings = added });
        return passed ? 0 : 1;
    }
}
