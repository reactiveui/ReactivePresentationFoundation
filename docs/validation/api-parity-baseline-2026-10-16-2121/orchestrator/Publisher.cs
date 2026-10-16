using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.IO.Compression;

static class Publisher
{
    const string root = "/workspace/ReactivePresentationFoundation";
    const string output = root + "/artifacts/api-baseline-v37";
    const string capture = output + "/capture";
    static readonly JsonSerializerOptions json = new() { WriteIndented = true };
    static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
    static void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, json) + "\n");
    static int Int(JsonNode node, string key) => node[key]!.GetValue<int>();
    static FileGuard Guard(string path) {
        path = Path.GetFullPath(path);
        using var stream = File.OpenRead(path);
        return new(path, Convert.ToHexStringLower(SHA256.HashData(stream)), new FileInfo(path).Length);
    }
    public static void Publish() {
    var publication = Read(output + "/publication.json");
    var name = publication["basename"]!.GetValue<string>();
    var datedStamp = publication["stamp"]!.GetValue<string>();
    var retained = root + "/docs/validation/" + name;
    Directory.CreateDirectory(retained);
    foreach (var filename in new[] {
        "original-inputs-before.json", "original-inputs-after.json", "assembly-identities-before.json", "assembly-identities-after.json", "source-identities-before.json", "source-identities-after.json",
        "tool-identities-before.json", "tool-identities-after.json", "framework-resolver-identities-before.json", "framework-resolver-identities-after.json",
        "evidence-identities-before.json", "evidence-identities-after.json", "input-stability-result.json", "raw-artifact-hashes.json",
        "capture-commands.json", "independent-counts.json", "git-before.json", "publication.json", "initial-capture-pinned.json"
        , "historical-documents-before.json", "historical-documents-after.json"
    }) File.Copy(output + "/" + filename, retained + "/" + filename, true);
    foreach (var filename in new[] { "core-inputs.json", "expanded-inputs.json" }) File.Copy(capture + "/" + filename, retained + "/" + filename, true);
    File.Copy(capture + "/audit/execution.json", retained + "/execution.json", true);
    Directory.CreateDirectory(retained + "/orchestrator");
    foreach (var path in Directory.GetFiles(output + "/runner").Where(p => p.EndsWith(".cs", StringComparison.Ordinal) || p.EndsWith(".csproj", StringComparison.Ordinal) || p.EndsWith(".props", StringComparison.Ordinal) || p.EndsWith(".targets", StringComparison.Ordinal)))
        File.Copy(path, retained + "/orchestrator/" + Path.GetFileName(path), true);
    File.Copy(output + "/runner-build.log", retained + "/orchestrator-build.log", true);
    var compact = retained + "/compact-raw";
    Directory.CreateDirectory(compact);
    foreach (var path in Directory.GetFiles(capture + "/audit").Concat(new[] { capture + "/source-provenance.json" }).Concat(Directory.GetFiles(capture, "build-receipt-*"))) {
        using var input = File.OpenRead(path);
        using var target = File.Create(compact + "/" + Path.GetFileName(path) + ".gz");
        using var compressor = new GZipStream(target, CompressionLevel.SmallestSize);
        input.CopyTo(compressor);
    }
    foreach (var path in Directory.GetFiles(output, "*.log")) File.Copy(path, retained + "/" + Path.GetFileName(path), true);
    var source = Read(capture + "/source-provenance.json");
    var fullSourceCount = source["sources"]!.AsArray().Count;
    source.AsObject().Remove("sources");
    source["sourceFingerprintCount"] = fullSourceCount;
    source["fullSourceFingerprintReceipt"] = "artifacts/api-baseline-v37/capture/source-provenance.json";
    Write(retained + "/source-provenance-summary.json", source);
    var observed = Read(publication["summary"]!.GetValue<string>());
    var plan = Read(publication["worklist"]!.GetValue<string>());
    var old = Read(root + "/docs/api-parity-baseline-2026-10-16-1851.json");
    var present = Int(observed, "presentTypes");
    var total = Int(observed, "referenceTypes");
    var sdk = Int(observed, "sdkMatchedRows");
    var strict = Int(observed, "strictMatchedRows");
    var rows = Int(observed, "allReferenceRows");
    var presentRows = Int(observed, "presentTypeReferenceRows");
    var edges = Int(plan["totals"]!, "dependencyEdges");
    var capturedUtc = publication["capturedUtc"]!.GetValue<string>();
    var commit = source["commit"]!.GetValue<string>();
    var text = new System.Text.StringBuilder();
    text.AppendLine($"# WPF API declaration baseline — {datedStamp} UTC\n");
    text.AppendLine($"Frozen public metadata inspection of six RPF core/facade own-project Release .NET 10 products, captured at `{capturedUtc}`. The reference scope remains 22 genuine Microsoft Windows Desktop 10.0.13 assemblies. This measures declarations and does not measure functional WPF parity.\n");
    text.AppendLine("| Measure | Matched/present | Reference denominator | Remaining |\n| --- | ---: | ---: | ---: |");
    text.AppendLine($"| Accessible type names | {present:N0} | {total:N0} | {total-present:N0} absent |");
    text.AppendLine($"| Declared SDK-key rows | {sdk:N0} | {rows:N0} | {rows-sdk:N0} unmatched |");
    text.AppendLine($"| Strict declaration rows | {strict:N0} | {rows:N0} | {rows-strict:N0} unmatched |\n");
    text.AppendLine($"The {present:N0} present types account for {presentRows:N0} reference rows: {Int(observed, "missingSdkRowsOnPresentTypes"):N0} SDK-key and {Int(observed, "missingStrictRowsOnPresentTypes"):N0} strict rows remain unmatched within those types. Rows include methods and property/event accessors, so they are not unique APIs. The candidate scope does not inventory every RPF platform package.\n");
    text.AppendLine($"Compared with the preserved [18:51 snapshot](api-parity-baseline-2026-10-16-1851.md), this observation changes present names by {present-Int(old, "presentTypes"):+#;-#;0}, SDK-key matches by {sdk-Int(old, "sdkMatchedRows"):+#;-#;0} and strict matches by {strict-Int(old, "strictMatchedRows"):+#;-#;0}. Reference guards remain identical. Historical snapshots and counts remain unchanged; these differences are not attributed to one implementation batch.\n");
    text.AppendLine("The largest declared gaps on present types are:\n\n| Type | Missing SDK rows | Missing strict rows |\n| --- | ---: | ---: |");
    foreach (var gap in observed["largestPresentTypeSdkGaps"]!.AsArray().Take(8))
        text.AppendLine($"| `{gap!["type"]!.GetValue<string>()}` | {Int(gap, "missingSdkSignatureRows"):N0} | {Int(gap, "missingExactDeclarationRows"):N0} |");
    text.AppendLine($"\nThese differences require inheritance and genuine-caller triage before implementation. The [dated dependency worklist](api-parity-worklist-{datedStamp}.json) contains {total:N0} nodes and {edges:N0} recomputed edges with verified topological order. It certifies zero types complete. WebBrowser and BrowserInteropHelper remain user-owned excluded work.\n");
    text.AppendLine("SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, parameter names, flags and constants. Neither key covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Inherited placement and private-accessor artifacts can affect gaps. Logical assembly-owner matches do not prove every physical candidate facade forwarder. The System.Printing reference input retains the existing SHA-pinned ReferenceAssemblyAttribute exception. No functional parity percentage follows from these counts.\n");
    text.AppendLine($"Capture HEAD was `{commit}`; the full working-tree status is recorded in the provenance. Before the first consumer ran, all 22 canonical reference DLLs, six own-project producer DLLs, {fullSourceCount:N0} source fingerprints, tool source/runtime files, framework resolver reference DLLs and attached evidence were hashed. All identities remained unchanged after capture, scan, plan and summary, and frozen product copies match the originals. Source fingerprints and assembly hashes identify inputs; they do not independently establish source-to-binary correspondence.\n");
    text.AppendLine($"No product build or functional tests were performed by this metadata task. Attached root producer-build receipts, if present, remain separate compilation context. The [compact provenance receipts](validation/{name}/README.md) retain guards, source identities and execution records. The [machine-readable summary]({name}.json) is copied directly from the frozen tool summary. The [raw capture](../artifacts/api-baseline-v37/capture/) retains frozen binaries, full source provenance and metadata audit rows; these ignored files require separate preservation when sharing. See the [reproduction instructions](../validation/ApiBaseline/README.md).\n");
    File.WriteAllText(root + "/docs/" + name + ".md", text.ToString());
    var rootVerification = root + "/artifacts/root-api-baseline-review-v37/root-verification.json";
    if (File.Exists(rootVerification)) File.Copy(rootVerification, retained + "/root-verification.json", true);
    var proof = File.Exists(rootVerification) ? "[Root verification](root-verification.json) records the independent review results." : "Independent root verification is pending; no independent-root claim is made by this capture.";
    File.WriteAllText(retained + "/README.md", $"# API baseline provenance — {datedStamp} UTC\n\nCaptured `{capturedUtc}` at HEAD `{commit}`. This selected-binary metadata observation contains {present:N0}/{total:N0} accessible type names, {sdk:N0} SDK-key matches and {strict:N0} strict matches out of {rows:N0} reference rows. It is not a functional parity percentage.\n\nThe raw capture is [artifacts/api-baseline-v37/capture](../../../artifacts/api-baseline-v37/capture/). The [published summary](../../{name}.json) and [worklist](../../api-parity-worklist-{datedStamp}.json) are fresh dated files; historical 18:51 data is preserved. The worklist has {total:N0} nodes, {edges:N0} independently recomputed edges and zero certified complete types. WebBrowser and BrowserInteropHelper remain excluded from implementation authorization.\n\n`original-inputs-before.json`/`after.json` guard the 22 canonical references and six actual own-project products. `source-identities-before.json`/`after.json` retain all {fullSourceCount:N0} capture-scope source fingerprints. `tool-identities-before.json`/`after.json` cover tool sources, executable assemblies and their output-directory dependencies; the runtime host is also hashed. `framework-resolver-identities-before.json`/`after.json` guard the .NET core reference resolver scope. Evidence guards include the control inventory and attached build receipts. Every pre/post comparison passed in [input-stability-result.json](input-stability-result.json).\n\n`core-inputs.json` and `expanded-inputs.json` retain the execution manifests. [Source provenance summary](source-provenance-summary.json) records producer mappings, timestamps, HEAD, dirty status and receipt guards. [Capture commands](capture-commands.json), [execution](execution.json), [recomputed counts](independent-counts.json) and [raw hashes](raw-artifact-hashes.json) establish the metadata execution scope. {proof}\n\nNo product build or functional test was run for this metadata task. Source fingerprints and assembly hashes do not independently prove source-to-binary correspondence. Microsoft reference assemblies were inspected as metadata only; no Microsoft implementation bodies were read or executed. Strict keys do not cover all custom attributes, nullable annotations or behavior.\n");
    File.WriteAllLines(retained + "/retained-metadata.sha256", Directory.GetFiles(retained, "*", SearchOption.AllDirectories).Where(p => !p.EndsWith("retained-metadata.sha256", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(p => Guard(p).sha256 + "  " + Path.GetRelativePath(retained, p)));
    Console.WriteLine(root + "/docs/" + name + ".md");
    Console.WriteLine(retained);
}
}
