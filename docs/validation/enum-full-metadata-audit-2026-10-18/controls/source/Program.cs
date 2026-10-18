using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Controls
{
    private const string Owner = "WindowsBase";
    private const string Target = "System.Windows.Threading.DispatcherPriority";
    private const string TargetHash = "4fced4d51e324e134c7e86385ad2c7dcb322a16aeeac98c0f65454f137e1751d";
    private const string AuthorityHash = "74a8b86dea27e199b0a5b8785c82eb269821cba5c5efb25bf560b3e87bc3cae3";
    private static readonly UTF8Encoding Utf8 = new(false);
    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };
    private static readonly string[] Modes = ["real-baseline", "generated-baseline", "literal-value", "storage-code", "underlying-type", "extra-field", "missing-field", "type-flags", "field-flags", "type-attribute", "private-flags", "private-attribute", "private-type", "reduced-core", "reference-authority", "targets-authority"];
    private sealed record Case(string Name, string Tool, string ToolSha256, string[] Inputs, string BaselineManifest, string Directory, string? ExpectedException);
    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "worker") { Worker(JsonSerializer.Deserialize<Case>(File.ReadAllText(args[1]))!); return 0; }
        if (args.Length != 11 || args[0] != "verify") throw new ArgumentException("verify <actual-tool.dll> <targets.tsv> SHA <candidate.tsv> SHA <reference.tsv> SHA <runtime.tsv> SHA <fresh-output>; worker is internal.");
        Verify(args[1], args[2..10], args[10]);
        return 0;
    }

    private static void Verify(string toolPath, string[] sourceInputs, string outputPath)
    {
        string tool = Path.GetFullPath(toolPath), output = Path.GetFullPath(outputPath);
        string toolHash = Hash(tool);
        Require(!Directory.Exists(output) && !File.Exists(output), "Fresh output required");
        for (int i = 0; i < 8; i += 2) Require(Hash(sourceInputs[i]) == sourceInputs[i + 1], "Source input hash mismatch");
        Require(sourceInputs[1] == TargetHash, "Exact 310 targets required");
        Require(Hash(Path.Combine(AppContext.BaseDirectory, "authority", "genuine-reference.tsv")) == AuthorityHash, "Harness authority copy changed");
        var original = Rows(sourceInputs[2]);
        Require(original.Count(r => r[0] == "primary") == 17 && original.Count(r => r[0] == "core") == 167 && original.Count(r => r[0] == "absent") == 2 && original.Count(r => r[0] == "dependency") == 5, "Candidate inventory");
        string sourceOwner = original.Single(r => r[0] == "primary" && r[1] == Owner)[3];
        byte[] source = File.ReadAllBytes(sourceOwner);
        Directory.CreateDirectory(output);
        string baseline = Path.Combine(output, "baseline");
        Directory.CreateDirectory(baseline);
        string baselineOwner = Path.Combine(baseline, Owner + ".dll");
        byte[] baseImage = Emit(source, "generated-baseline");
        Require(Identity(source) == Identity(baseImage), "Generated baseline changed full assembly identity/key/MVID");
        InspectFixture(baseImage, "generated-baseline");
        File.WriteAllBytes(baselineOwner, baseImage);
        string baseManifest = WriteCandidate(original, baselineOwner, Path.Combine(baseline, "candidate.tsv"));
        var summaries = new List<JsonNode>();
        foreach (string mode in Modes)
        {
            string dir = Path.Combine(output, mode);
            Directory.CreateDirectory(dir);
            string[] inputs = sourceInputs.ToArray();
            string? rejection = null;
            string expectedManifest = mode == "real-baseline" ? sourceInputs[2] : baseManifest;
            if (mode == "reduced-core")
            {
                var removed = original.First(r => r[0] == "core");
                inputs[2] = WriteRows(original.Where(r => !ReferenceEquals(r, removed)), Path.Combine(dir, "candidate.tsv"));
                rejection = "Exact retained 167-file official core authority required";
            }
            else if (mode == "reference-authority")
            {
                var reference = Rows(sourceInputs[4]);
                var row = reference.First(r => r[0] == "primary");
                string clone = Path.Combine(dir, row[1] + ".dll");
                File.Copy(row[3], clone);
                inputs[4] = WriteRows(reference.Select(r => ReferenceEquals(r, row) ? new[] { r[0], r[1], Hash(clone), clone } : r), Path.Combine(dir, "reference.tsv"));
                rejection = "Reference authority membership: " + row[1];
            }
            else if (mode == "targets-authority")
            {
                inputs[0] = Path.Combine(dir, "targets.tsv");
                File.WriteAllText(inputs[0], Owner + "\t" + Target + "\n", Utf8);
                rejection = "Exact retained v3446 owner-qualified 310-target authority required";
            }
            else if (mode != "real-baseline")
            {
                string imagePath = Path.Combine(dir, Owner + ".dll");
                byte[] image = Emit(source, mode);
                Require(Identity(source) == Identity(image), "Mutation changed full identity/key/MVID: " + mode);
                InspectFixture(image, mode);
                File.WriteAllBytes(imagePath, image);
                inputs[2] = WriteCandidate(original, imagePath, Path.Combine(dir, "candidate.tsv"));
            }
            // Every changed manifest/target uses its newly computed CLI hash.
            for (int i = 0; i < 8; i += 2) inputs[i + 1] = Hash(inputs[i]);
            var config = new Case(mode, tool, toolHash, inputs, expectedManifest, dir, rejection);
            string configPath = Path.Combine(dir, "case.json");
            File.WriteAllText(configPath, JsonSerializer.Serialize(config, Pretty), Utf8);
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
            start.ArgumentList.Add("worker"); start.ArgumentList.Add(configPath);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot launch isolated control");
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60_000)) { process.Kill(entireProcessTree: true); throw new TimeoutException(mode); }
            string rawOut = stdout.GetAwaiter().GetResult(), rawErr = stderr.GetAwaiter().GetResult();
            File.WriteAllText(Path.Combine(dir, "worker.stdout.txt"), rawOut, Utf8);
            File.WriteAllText(Path.Combine(dir, "worker.stderr.txt"), rawErr, Utf8);
            Require(process.ExitCode == 0, "Control failed: " + mode + "; " + rawErr);
            summaries.Add(JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "result.json")))!);
        }
        Require(Hash(tool) == toolHash, "Actual tool changed during control run");
        File.WriteAllText(Path.Combine(output, "summary.json"), JsonSerializer.Serialize(new { tool, toolSha256 = toolHash, harnessSha256 = Hash(Assembly.GetExecutingAssembly().Location), sourceInputs, authoritySha256 = AuthorityHash, results = summaries, scope = "Isolated one-target actual compiled helpers; no full310 batch acceptance claim" }, Pretty), Utf8);
        Console.WriteLine(JsonSerializer.Serialize(new { verified = true, narrowBaselines = 2, metadataMutants = 11, preflightExceptions = 3, output }));
    }

    private static void Worker(Case test)
    {
        Require(Hash(test.Tool) == test.ToolSha256, "Actual tool hash changed before worker");
        Assembly actual = Assembly.LoadFrom(test.Tool);
        Type profile = actual.GetType("PinnedMetadataProfile", true)!, full = actual.GetType("FullMetadata", true)!, program = actual.GetType("Program", true)!;
        if (test.ExpectedException is not null)
        {
            try { Call(program, "Main", new object?[] { test.Inputs.Concat(new[] { Path.Combine(test.Directory, "batch-output-must-not-exist"), "v3497" }).ToArray() }); }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(test.Directory, "preflight-raw-error.txt"), error.ToString(), Utf8);
                Require(error is InvalidDataException && error.Message == test.ExpectedException, "Wrong preflight exception: " + error);
                Require(!Directory.Exists(Path.Combine(test.Directory, "batch-output-must-not-exist")), "Rejection occurred after batch directory creation");
                SaveResult(test, new { name = test.Name, category = "preflight-exception", expected = test.ExpectedException, actualType = error.GetType().FullName, error.Message, manifestHashes = test.Inputs, metadataDifferenceClaim = false });
                return;
            }
            throw new InvalidDataException("Expected actual Main preflight rejection");
        }
        object Read(string path, string hash) => Call(profile, "Read", path, hash)!;
        var candidate = Read(test.Inputs[2], test.Inputs[3]);
        var reference = Read(test.Inputs[4], test.Inputs[5]);
        var runtime = Read(test.Inputs[6], test.Inputs[7]);
        Call(profile, "ValidateActors", candidate, reference, runtime);
        var baselineRows = Read(test.BaselineManifest, Hash(test.BaselineManifest));
        Call(profile, "ValidateActors", baselineRows, reference, runtime);
        string expectedPath = Rows(test.BaselineManifest).Single(r => r[0] == "primary" && r[1] == Owner)[3];
        string candidatePath = Rows(test.Inputs[2]).Single(r => r[0] == "primary" && r[1] == Owner)[3];
        JsonNode Extract(string manifest, string path, string label)
        {
            string raw = Capture(() => Call(full, "Run", new object?[] { new[] { "extract-profile", "enum-batch-v3497", manifest, Hash(manifest), path, Target } }));
            File.WriteAllText(Path.Combine(test.Directory, label + ".json"), raw, Utf8);
            var node = JsonNode.Parse(raw)!;
            Require(node["contract"]!["baseType"]!.GetValue<string>() == "System.Enum", "Extracted target must remain enum");
            Require(node["sha256"]!.GetValue<string>() == Hash(path), "Frozen hash provenance mismatch");
            using var pe = new PEReader(new MemoryStream(File.ReadAllBytes(path), false));
            var reader = pe.GetMetadataReader();
            Require(node["mvid"]!.GetValue<Guid>() == reader.GetGuid(reader.GetModuleDefinition().Mvid), "MVID provenance mismatch");
            var constants = (JsonNode)Call(program, "Constants", path, Target)!;
            File.WriteAllText(Path.Combine(test.Directory, label + "-constants.json"), constants.ToJsonString(Pretty), Utf8);
            return new JsonObject { ["contract"] = node["contract"]!.DeepClone(), ["literalStorage"] = constants };
        }
        var expected = Extract(test.BaselineManifest, expectedPath, "expected");
        var candidateContract = Extract(test.Inputs[2], candidatePath, "candidate");
        object[] differences = ((IEnumerable)Call(program, "Differences", expected, candidateContract, "")!).Cast<object>().ToArray();
        string compare = Capture(() => Call(full, "Run", new object?[] { new[] { "compare", Path.Combine(test.Directory, "expected.json"), Path.Combine(test.Directory, "candidate.json") } }));
        File.WriteAllText(Path.Combine(test.Directory, "actual-compare.json"), compare, Utf8);
        using var compareJson = JsonDocument.Parse(compare);
        bool baseline = test.Name.EndsWith("baseline", StringComparison.Ordinal);
        Require((differences.Length == 0) == baseline, "Actual Constants+Differences failed expected equality/rejection");
        bool semanticEqual = compareJson.RootElement.GetProperty("rawEqual").GetBoolean();
        Require(semanticEqual == (baseline || test.Name == "storage-code"), "Unexpected actual FullMetadata comparator result");
        if (test.Name == "storage-code") Require(JsonSerializer.Serialize(differences).Contains("/literalStorage/", StringComparison.Ordinal), "Storage mutation must reach actual raw Constant supplement");
        // Re-run physical pre/postflight on both manifests. Never substitute caught errors for differences.
        Read(test.Inputs[2], test.Inputs[3]); Read(test.BaselineManifest, Hash(test.BaselineManifest));
        SaveResult(test, new { name = test.Name, category = baseline ? "narrow-baseline" : "metadata-difference", accepted = baseline, semanticEqual, differences, actualComparator = compareJson.RootElement.Clone(), manifestHashes = test.Inputs });
    }

    private static object? Call(Type type, string name, params object?[] args)
    {
        try { return type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(null, args); }
        catch (TargetInvocationException error) when (error.InnerException is not null) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
    }
    private static string Capture(Action action)
    {
        var previous = Console.Out;
        using var writer = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        try { Console.SetOut(writer); action(); return writer.ToString(); }
        finally { Console.SetOut(previous); Environment.ExitCode = 0; }
    }
    private static void SaveResult(Case test, object value) => File.WriteAllText(Path.Combine(test.Directory, "result.json"), JsonSerializer.Serialize(value, Pretty), Utf8);
    private static string[][] Rows(string path) => File.ReadAllLines(path).Where(l => l.Length != 0).Select(l => l.Split('\t')).ToArray();
    private static string WriteRows(IEnumerable<string[]> rows, string path) { File.WriteAllText(path, string.Join('\n', rows.Select(r => string.Join('\t', r))) + "\n", Utf8); return path; }
    private static string WriteCandidate(string[][] rows, string ownerPath, string path) => WriteRows(rows.Select(r => r[0] == "primary" && r[1] == Owner ? new[] { "primary", Owner, Hash(ownerPath), ownerPath } : r), path);
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }

    private static string Identity(byte[] image)
    {
        using var pe = new PEReader(new MemoryStream(image, false));
        var r = pe.GetMetadataReader(); var a = r.GetAssemblyDefinition();
        return string.Join("|", r.GetString(a.Name), a.Version.ToString(), r.GetString(a.Culture), (int)a.Flags, (int)a.HashAlgorithm, Convert.ToHexString(r.GetBlobBytes(a.PublicKey)), r.GetGuid(r.GetModuleDefinition().Mvid));
    }

    private static void InspectFixture(byte[] image, string mode)
    {
        using var pe = new PEReader(new MemoryStream(image, false));
        var r = pe.GetMetadataReader();
        var type = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(t => r.GetString(t.Namespace) + "." + r.GetString(t.Name) == Target);
        var fields = type.GetFields().Select(r.GetFieldDefinition).ToDictionary(f => r.GetString(f.Name), StringComparer.Ordinal);
        Require(fields.Keys.Order(StringComparer.Ordinal).SequenceEqual((mode == "missing-field" ? new[] { "Hidden", "Zero", "value__" } : mode == "extra-field" ? new[] { "Extra", "Hidden", "One", "Zero", "value__" } : new[] { "Hidden", "One", "Zero", "value__" }).Order(StringComparer.Ordinal)), "Fixture field set");
        Require(r.GetBlobBytes(fields["value__"].Signature).SequenceEqual(new byte[] { 6, mode == "underlying-type" ? (byte)10 : (byte)8 }), "Fixture backing type");
        Require(((type.Attributes & TypeAttributes.BeforeFieldInit) != 0) == (mode == "type-flags"), "Fixture type flags");
        Require(type.GetCustomAttributes().Count == (mode == "type-attribute" ? 0 : 1), "Fixture type attributes");
        Require(fields["Hidden"].GetCustomAttributes().Count == (mode == "private-attribute" ? 0 : 1), "Fixture private attribute");
        Require((fields["Hidden"].Attributes & FieldAttributes.FieldAccessMask) == (mode == "private-flags" ? FieldAttributes.Public : FieldAttributes.Private), "Fixture private flags");
        Require(r.GetBlobBytes(fields["Hidden"].Signature).SequenceEqual(mode == "private-type" ? new byte[] { 6, 8 } : new byte[] { 6, 17, 8 }), "Fixture private type");
        if (fields.TryGetValue("One", out var one))
        {
            var c = r.GetConstant(one.GetDefaultValue());
            Require(c.TypeCode == (mode is "storage-code" or "underlying-type" ? ConstantTypeCode.Int64 : ConstantTypeCode.Int32), "Fixture Constant storage code");
            byte[] bytes = r.GetBlobBytes(c.Value);
            Require(Convert.ToHexStringLower(bytes) == (mode is "storage-code" or "underlying-type" ? "0100000000000000" : mode == "literal-value" ? "63000000" : "01000000"), "Fixture Constant blob");
            Require((one.Attributes & FieldAttributes.FieldAccessMask) == (mode == "field-flags" ? FieldAttributes.Family : FieldAttributes.Public), "Fixture field flags");
        }
    }

    private static byte[] Emit(byte[] original, string mode)
    {
        using var pe = new PEReader(new MemoryStream(original, false));
        var source = pe.GetMetadataReader(); var a = source.GetAssemblyDefinition(); var module = source.GetModuleDefinition();
        var md = new MetadataBuilder();
        md.AddModule(0, md.GetOrAddString(source.GetString(module.Name)), md.GetOrAddGuid(source.GetGuid(module.Mvid)), default, default);
        md.AddAssembly(md.GetOrAddString(source.GetString(a.Name)), a.Version, md.GetOrAddString(source.GetString(a.Culture)), md.GetOrAddBlob(source.GetBlobBytes(a.PublicKey)), a.Flags, a.HashAlgorithm);
        var runtime = source.AssemblyReferences.Select(source.GetAssemblyReference).Single(r => source.GetString(r.Name) == "System.Runtime");
        var runtimeHandle = md.AddAssemblyReference(md.GetOrAddString(source.GetString(runtime.Name)), runtime.Version, md.GetOrAddString(source.GetString(runtime.Culture)), md.GetOrAddBlob(source.GetBlobBytes(runtime.PublicKeyOrToken)), runtime.Flags, md.GetOrAddBlob(source.GetBlobBytes(runtime.HashValue)));
        var enumRef = md.AddTypeReference(runtimeHandle, md.GetOrAddString("System"), md.GetOrAddString("Enum"));
        var flagsRef = md.AddTypeReference(runtimeHandle, md.GetOrAddString("System"), md.GetOrAddString("FlagsAttribute"));
        var obsoleteRef = md.AddTypeReference(runtimeHandle, md.GetOrAddString("System"), md.GetOrAddString("ObsoleteAttribute"));
        var ctor = md.GetOrAddBlob(new byte[] { 0x20, 0x00, 0x01 });
        var flagsCtor = md.AddMemberReference(flagsRef, md.GetOrAddString(".ctor"), ctor);
        var obsoleteCtor = md.AddMemberReference(obsoleteRef, md.GetOrAddString(".ctor"), ctor);
        md.AddTypeDefinition(0, default, md.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        var type = md.AddTypeDefinition(TypeAttributes.Public | TypeAttributes.Sealed | (mode == "type-flags" ? TypeAttributes.BeforeFieldInit : 0), md.GetOrAddString("System.Windows.Threading"), md.GetOrAddString("DispatcherPriority"), enumRef, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName, md.GetOrAddString("value__"), md.GetOrAddBlob(new byte[] { 0x06, mode == "underlying-type" ? (byte)0x0a : (byte)0x08 }));
        var enumSignature = md.GetOrAddBlob(new byte[] { 0x06, 0x11, 0x08 });
        foreach (string name in new[] { "Zero", "One", "Hidden", "Extra" })
        {
            if (name == "One" && mode == "missing-field" || name == "Extra" && mode != "extra-field") continue;
            bool hidden = name == "Hidden";
            FieldAttributes visibility = hidden ? FieldAttributes.Private : FieldAttributes.Public;
            if (hidden && mode == "private-flags") visibility = FieldAttributes.Public;
            if (name == "One" && mode == "field-flags") visibility = FieldAttributes.Family;
            var field = md.AddFieldDefinition(visibility | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault, md.GetOrAddString(name), hidden && mode == "private-type" ? md.GetOrAddBlob(new byte[] { 0x06, 0x08 }) : enumSignature);
            int value = name == "Zero" ? 0 : name == "One" ? (mode == "literal-value" ? 99 : 1) : 2;
            if (mode == "underlying-type" || name == "One" && mode == "storage-code") md.AddConstant(field, (long)value); else md.AddConstant(field, value);
            if (hidden && mode != "private-attribute") md.AddCustomAttribute(field, obsoleteCtor, md.GetOrAddBlob(new byte[] { 1, 0, 0, 0 }));
        }
        if (mode != "type-attribute") md.AddCustomAttribute(type, flagsCtor, md.GetOrAddBlob(new byte[] { 1, 0, 0, 0 }));
        var builder = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.ExecutableImage | Characteristics.Dll), new MetadataRootBuilder(md), new BlobBuilder(), flags: CorFlags.ILOnly);
        var bytes = new BlobBuilder(); builder.Serialize(bytes); return bytes.ToArray();
    }
}
