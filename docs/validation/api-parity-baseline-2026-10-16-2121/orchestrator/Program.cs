using static CaptureSupport;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

const string root = "/workspace/ReactivePresentationFoundation";
const string output = root + "/artifacts/api-baseline-v37";
const string capture = output + "/capture";
const string core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
const string desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var json = new JsonSerializerOptions { WriteIndented = true };
var tools = new[] {
    root + "/validation/ApiBaseline/bin/Release/net11.0/ApiBaseline.dll",
    root + "/tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll",
    root + "/docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll"
};
if (args.Length == 1 && args[0] == "--publish") { Publisher.Publish(); return; }
if (args.Length == 1 && args[0] == "--verify") { RootReview.Verify(); return; }
if (args.Length == 0 || args[0] != "--released-by-root")
    throw new ArgumentException("Run only after root release: --released-by-root [BUILD_RECEIPTS...]");
var receipts = args.Skip(1).Select(Path.GetFullPath).ToArray();
if (Directory.Exists(capture)) throw new IOException("Capture output must be fresh.");
var historicalInputs = Read(root + "/docs/validation/api-parity-baseline-2026-10-16-1851/original-inputs-before.json").AsArray().Select(n => n!.Deserialize<FileGuard>()!).ToArray();
var originalPaths = historicalInputs.Select(n => n.path).ToArray();
if (originalPaths.Length != 28) throw new IOException("Expected 22 references and six own-project products.");
var before = originalPaths.Select(Guard).ToArray();
var beforePe = originalPaths.Select(PeIdentity).ToArray();
var historicalPaths = new[] { root + "/docs/api-parity-baseline-2026-10-16-1851.json", root + "/docs/api-parity-baseline-2026-10-16-1851.md", root + "/docs/api-parity-worklist-2026-10-16-1851.json" };
var beforeHistorical = historicalPaths.Select(Guard).ToArray();
var beforeSources = Sources();
var beforeTools = ToolPaths().Select(Guard).ToArray();
var beforeFramework = Framework();
var evidencePaths = new[] { root + "/docs/wpf-control-compatibility.json" }.Concat(receipts).ToArray();
var beforeEvidence = evidencePaths.Select(Guard).ToArray();
Write(output + "/original-inputs-before.json", before);
Write(output + "/assembly-identities-before.json", beforePe);
Write(output + "/historical-documents-before.json", beforeHistorical);
Write(output + "/source-identities-before.json", beforeSources);
Write(output + "/tool-identities-before.json", beforeTools);
Write(output + "/framework-resolver-identities-before.json", beforeFramework);
Write(output + "/evidence-identities-before.json", beforeEvidence);
var commitBefore = Git("rev-parse", "HEAD").Trim();
Write(output + "/git-before.json", new { commit = commitBefore, tree = Git("rev-parse", "HEAD^{tree}").Trim(), status = Git("status", "--porcelain=v1"), sourceScopeStatus = Git("status", "--porcelain=v1", "--", "src", "native", "build", "schema", "tools", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json") });
Run("capture", new[] { tools[0], "capture", root, core, capture }.Concat(receipts).ToArray());
var after = originalPaths.Select(Guard).ToArray();
var afterPe = originalPaths.Select(PeIdentity).ToArray();
var afterSources = Sources();
var pinnedHead = Git("rev-parse", "HEAD").Trim();
if (!before.SequenceEqual(after) || !beforeSources.SequenceEqual(afterSources) || pinnedHead != commitBefore)
    throw new IOException("Live producer/source/HEAD changed during initial capture.");
Write(output + "/initial-capture-pinned.json", new { pinnedUtc = DateTimeOffset.UtcNow, commit = pinnedHead, sourceAndProducerInputsUnchangedDuringInitialCopy = true, laterAuditUsesFrozenProducts = true });
Console.WriteLine("INITIAL_CAPTURE_PINNED");
var captureStarted = DateTimeOffset.Parse(Read(capture + "/source-provenance.json")["capturedUtc"]!.GetValue<string>());
var stamp = captureStarted.UtcDateTime.ToString("yyyy-MM-dd-HHmm");
var basename = "api-parity-baseline-" + stamp;
var worklist = root + "/docs/api-parity-worklist-" + stamp + ".json";
var summaryPath = root + "/docs/" + basename + ".json";
if (File.Exists(worklist) || File.Exists(summaryPath)) throw new IOException("Dated outputs must be fresh.");
Run("manifest", tools[1], "manifest", capture + "/core-inputs.json", desktop, capture + "/expanded-inputs.json");
Run("audit", tools[2], capture + "/expanded-inputs.json", capture + "/audit");
Run("plan", tools[1], "plan", capture + "/audit", capture + "/expanded-inputs.json", worklist);
Run("summary", tools[0], "summarize", capture + "/audit", capture + "/summary.json");
var afterTools = ToolPaths().Select(Guard).ToArray();
var afterFramework = Framework();
var afterEvidence = evidencePaths.Select(Guard).ToArray();
Write(output + "/original-inputs-after.json", after);
Write(output + "/assembly-identities-after.json", afterPe);
Write(output + "/historical-documents-after.json", historicalPaths.Select(Guard).ToArray());
Write(output + "/source-identities-after.json", afterSources);
Write(output + "/tool-identities-after.json", afterTools);
Write(output + "/framework-resolver-identities-after.json", afterFramework);
Write(output + "/evidence-identities-after.json", afterEvidence);
var provenance = Read(capture + "/source-provenance.json");
var manifest = Read(capture + "/expanded-inputs.json");
var sourceCapture = provenance["sources"]!.AsArray().Select(n => n!.Deserialize<FileGuard>()!).OrderBy(g => g.path, StringComparer.Ordinal).ToArray();
var checks = new Dictionary<string, bool> {
    ["originalInputsUnchanged"] = before.SequenceEqual(after),
    ["assemblyIdentitiesUnchanged"] = beforePe.SequenceEqual(afterPe),
    ["canonicalReferencesMatch1851"] = before.Take(22).SequenceEqual(historicalInputs.Take(22)),
    ["historical1851DocumentsUnchanged"] = beforeHistorical.SequenceEqual(historicalPaths.Select(Guard)),
    ["allSourceFingerprintsUnchanged"] = beforeSources.SequenceEqual(afterSources),
    ["toolsUnchanged"] = beforeTools.SequenceEqual(afterTools),
    ["frameworkResolverUnchanged"] = beforeFramework.SequenceEqual(afterFramework),
    ["evidenceInputsUnchanged"] = beforeEvidence.SequenceEqual(afterEvidence),
    ["sourceCaptureMatchesFrozenBefore"] = beforeSources.SequenceEqual(sourceCapture),
    ["headUnchangedDuringInitialCopy"] = pinnedHead == commitBefore,
    ["frozenProductsMatchOriginals"] = provenance["producers"]!.AsArray().All(n => n!["original"]!["sha256"]!.GetValue<string>() == n["frozen"]!["sha256"]!.GetValue<string>() && n["original"]!["sha256"]!.GetValue<string>() == Guard(n["frozen"]!["path"]!.GetValue<string>()).sha256),
    ["referenceCountIs22"] = manifest["reference"]!.AsArray().Count == 22,
    ["candidateCountIs6"] = manifest["candidate"]!.AsArray().Count == 6
};
Write(output + "/input-stability-result.json", new { checks, referenceCount = 22, producerCount = 6, sourceFingerprintCount = beforeSources.Length, toolIdentityCount = beforeTools.Length });
if (checks.Values.Any(passed => !passed)) throw new IOException("Input stability failed; do not publish.");
Write(output + "/raw-artifact-hashes.json", Directory.GetFiles(capture, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(Guard).ToArray());
File.Copy(capture + "/summary.json", summaryPath);
var summary = Read(summaryPath);
var plan = Read(worklist);
var items = plan["workItems"]!.AsArray().Select(n => n!).ToArray();
var ranks = items.ToDictionary(n => n["id"]!.GetValue<string>(), n => Int(n, "rank"));
var rows = File.ReadLines(capture + "/audit/type-comparisons.jsonl").Select(line => JsonNode.Parse(line)!).ToArray();
var counts = new Dictionary<string, int> {
    ["referenceTypes"] = rows.Length,
    ["presentTypes"] = rows.Count(n => !n["missingType"]!.GetValue<bool>()),
    ["allReferenceRows"] = rows.Sum(n => Int(n, "referenceDeclarationRows")),
    ["sdkMatchedRows"] = rows.Sum(n => Int(n, "referenceDeclarationRows") - Int(n, "missingSdkSignatureRows")),
    ["strictMatchedRows"] = rows.Sum(n => Int(n, "referenceDeclarationRows") - Int(n, "missingExactDeclarationRows")),
    ["workItems"] = items.Length,
    ["dependencyEdges"] = items.Sum(n => n["prerequisites"]!.AsArray().Count)
};
var topologicalOrderVerified = items.All(n => n["prerequisites"]!.AsArray().All(q => ranks[q!.GetValue<string>()] < Int(n, "rank")));
foreach (var key in new[] { "referenceTypes", "presentTypes", "allReferenceRows", "sdkMatchedRows", "strictMatchedRows" })
    if (Int(summary, key) != counts[key]) throw new IOException("Recomputed count mismatch: " + key);
if (!topologicalOrderVerified || Int(plan["totals"]!, "dependencyEdges") != counts["dependencyEdges"]) throw new IOException("DAG count/order mismatch.");
Write(output + "/independent-counts.json", new { counts, topologicalOrderVerified });
Write(output + "/publication.json", new { basename, stamp, summary = summaryPath, worklist, capturedUtc = provenance["capturedUtc"]!.GetValue<string>(), counts, topologicalOrderVerified });
Console.WriteLine(JsonSerializer.Serialize(new { basename, counts, topologicalOrderVerified }, json));

