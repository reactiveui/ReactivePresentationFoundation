using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

return Policy.Run(args);

internal static class Policy
{
    const string PolicyName = "ambient-access-official-net10-getter-compiler-generated-v218";
    const string CanonicalHash = "7c477cf9fc045388bd25232c6352ecfa2fad931e49df68db6912584054960ef9";
    const string ScopeHash = "858934a6230d96a17e05a3d8467cebd6746242bac0a4ad64ff4e9bf5a60fe408";
    const string EngineHash = "281d9f7dee5e916c6de2d533c61a222ba1e0747856ce84f6c1c60462745be49b";
    const string RuntimeHash = "54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9";
    const string RuntimeIdentity = "System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51";
    const string ReceiptHash = "5502ae021437dc2a3bdf7bf0660a9665873411cd524fba390884f67487f168da";
    const string RuntimeMvid = "3715c380-7019-49f0-9ea5-9d5f13dd2b79";
    const string OfficialAsset = "/workspace/toolchains/nuget/system.windows.extensions/10.0.13/runtimes/win/lib/net10.0/System.Windows.Extensions.dll";
    const string Engine = "validation/XamlAmbientAccessParity/Metadata/bin/Release/net10.0/XamlAmbientAccessParity.MetadataV188.dll";
    const string Scope = "validation/XamlAmbientAccessParity/profiles/ambient-access.scope.json";
    const string CopiedScope = "validation/XamlAmbientAccessParity/records/profiles/ambient-access.scope.json";
    const string OwnerType = "System.Xaml.Permissions.XamlAccessLevel";
    const string GetterName = "get_PrivateAccessToTypeName";
    const string AttributeName = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static void Check(bool ok, string reason) { if (!ok) throw new InvalidDataException(reason); }
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
    static void Write(string path, JsonNode value) => File.WriteAllText(path, value.ToJsonString(Json) + "\n");
    static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value)!;
    internal static int Run(string[] args)
    {
        try
        {
            if (args.Length == 3 && args[0] == "--write-receipt") { Write(args[2], RuntimeReceipt(args[1])); Console.WriteLine(Hash(args[2])); return 0; }
            if (args.Length == 7 && args[0] == "--controls") return Controls(args[1..]);
            Check(args.Length == 5, "Usage: canonical.json candidate.json pinned-runtime-receipt.json runtime.dll fresh-output-dir; --controls additionally takes wrong-net8-candidate.json after output-dir.");
            return Compare(args);
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 2; }
    }
    // Independent public PE evidence. Reads metadata/signature blobs, never method bodies or Microsoft code.
    static JsonNode RuntimeReceipt(string path)
    {
        Check(Hash(path) == RuntimeHash, "Official runtime SHA256 pin mismatch.");
        var identity = AssemblyName.GetAssemblyName(path).FullName;
        Check(identity == RuntimeIdentity, "Official runtime full assembly identity mismatch.");
        using var pe = new PEReader(File.OpenRead(path), PEStreamOptions.PrefetchMetadata);
        var reader = pe.GetMetadataReader();
        var type = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(t => reader.GetString(t.Namespace) + "." + reader.GetString(t.Name) == OwnerType);
        Check((type.Attributes & TypeAttributes.Public) != 0, "Official scoped type is not public.");
        var methodHandle = type.GetMethods().Single(h => reader.GetString(reader.GetMethodDefinition(h).Name) == GetterName);
        var method = reader.GetMethodDefinition(methodHandle);
        Check((method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public, "Official getter is not public.");
        var property = type.GetProperties().Select(reader.GetPropertyDefinition).Single(p => reader.GetString(p.Name) == "PrivateAccessToTypeName");
        Check(property.GetAccessors().Getter == methodHandle && property.GetAccessors().Setter.IsNil, "Official property/getter association mismatch.");
        var attrs = method.GetCustomAttributes().Select(h =>
        {
            var attr = reader.GetCustomAttribute(h);
            Check(attr.Constructor.Kind == HandleKind.MemberReference, "Expected external attribute constructor.");
            var ctor = reader.GetMemberReference((MemberReferenceHandle)attr.Constructor);
            Check(ctor.Parent.Kind == HandleKind.TypeReference, "Expected external attribute type reference.");
            var attrType = reader.GetTypeReference((TypeReferenceHandle)ctor.Parent);
            Check(attrType.ResolutionScope.Kind == HandleKind.AssemblyReference, "Expected raw attribute AssemblyRef.");
            var ar = reader.GetAssemblyReference((AssemblyReferenceHandle)attrType.ResolutionScope);
            return new { type = reader.GetString(attrType.Namespace) + "." + reader.GetString(attrType.Name), constructor = reader.GetString(ctor.Name), signatureHex = Convert.ToHexStringLower(reader.GetBlobBytes(ctor.Signature)), valueHex = Convert.ToHexStringLower(reader.GetBlobBytes(attr.Value)), reference = new { name = reader.GetString(ar.Name), version = ar.Version.ToString(), culture = reader.GetString(ar.Culture), publicKeyToken = Convert.ToHexStringLower(reader.GetBlobBytes(ar.PublicKeyOrToken)), flags = (int)ar.Flags } };
        }).ToArray();
        var generated = attrs.Single(a => a.type == AttributeName);
        Check(generated.constructor == ".ctor" && generated.signatureHex == "200001" && generated.valueHex == "01000000" && generated.reference.name == "System.Runtime" && generated.reference.version == "10.0.0.0" && generated.reference.publicKeyToken == "b03f5f7f11d50a3a" && generated.reference.flags == 0 && generated.reference.culture == "", "Official CompilerGenerated zero-argument constructor/blob/reference mismatch.");
        return Node(new { policy = PolicyName, evidence = "Independent public PE metadata only; no IL/body reads or Microsoft execution.", package = "System.Windows.Extensions", packageVersion = "10.0.13", asset = "runtimes/win/lib/net10.0/System.Windows.Extensions.dll", sourceAssetPath = OfficialAsset, sha256 = Hash(path), fullIdentity = identity, mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid).ToString(), type = OwnerType, typeAttributes = (int)type.Attributes, getter = GetterName, methodAttributes = (int)method.Attributes, implementationAttributes = (int)method.ImplAttributes, signatureHex = Convert.ToHexStringLower(reader.GetBlobBytes(method.Signature)), property = "PrivateAccessToTypeName", propertySignatureHex = Convert.ToHexStringLower(reader.GetBlobBytes(property.Signature)), attributes = attrs });
    }
    static JsonNode Row(JsonNode document) => document["rows"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == OwnerType)!;
    static JsonNode Getter(JsonNode document) => Row(document)["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == GetterName)!;
    static JsonNode Property(JsonNode document) => Row(document)["properties"]!.AsArray().Single(p => p!["Name"]!.GetValue<string>() == "PrivateAccessToTypeName")!;
    static JsonNode RawGetter(JsonNode document) => Row(document)["metadataSignatures"]!["methods"]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == GetterName)!;
    static JsonArray[] AttributeArrays(JsonNode document) => [Getter(document)["attributes"]!.AsArray(), Property(document)["getter"]!["method"]!["attributes"]!.AsArray(), RawGetter(document)["attributeConstructors"]!.AsArray()];
    static JsonNode AssemblyId(int flags) => Node(new { name = "System.Runtime", version = "10.0.0.0", culture = "", publicKeyToken = "b03f5f7f11d50a3a", flags, contentType = 0 });
    static JsonNode Named(string name) => Node(new { kind = "named", name, assembly = AssemblyId(1) });
    static JsonNode ReflectionAttribute() => Node(new { type = Named(AttributeName), signature = "System.Void .ctor()", constructor = Array.Empty<object>(), named = Array.Empty<object>() });
    static JsonNode RawAttribute()
    {
        var type = Named(AttributeName); type["referenceAssembly"] = AssemblyId(0); type["referenceName"] = AttributeName;
        return Node(new { name = ".ctor", declaringType = type, signature = new { header = 32, GenericParameterCount = 0, RequiredParameterCount = 0, returns = Named("System.Void"), parameters = Array.Empty<object>() } });
    }
    static int Strong(string canonical, string candidate, string output)
    {
        Check(Hash(Engine) == EngineHash, "Unchanged strict engine SHA256 mismatch.");
        var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var arg in new[] { Engine, "--compare", canonical, candidate }) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit(); File.WriteAllText(output, stdout.Result); File.WriteAllText(output + ".stderr", stderr.Result);
        return process.ExitCode;
    }
    static int Compare(string[] args)
    {
        var canonical = args[0]; var candidate = args[1]; var receiptPath = args[2]; var runtime = args[3]; var output = args[4];
        Check(!Directory.Exists(output), "Fresh output directory required."); Directory.CreateDirectory(output);
        Check(Hash(canonical) == CanonicalHash, "Immutable canonical byte hash mismatch.");
        Check(Hash(Scope) == ScopeHash && Hash(CopiedScope) == ScopeHash, "Immutable authoritative/copied scope hash mismatch.");
        Check(Hash(receiptPath) == ReceiptHash, "Immutable official-runtime receipt byte hash mismatch.");
        var receipt = RuntimeReceipt(runtime);
        Check(receipt["mvid"]!.GetValue<string>() == RuntimeMvid, "Official runtime MVID mismatch.");
        Check(JsonNode.DeepEquals(receipt, Read(receiptPath)), "Independent runtime public PE metadata differs from pinned receipt.");
        var expected = Read(canonical); var actual = Read(candidate);
        Check(JsonNode.DeepEquals(expected["declaredAssembly"], actual["declaredAssembly"]), "Declared own assembly full identity mismatch; no owner exemption.");
        Check(expected["scopeSha256"]!.GetValue<string>() == ScopeHash && actual["scopeSha256"]!.GetValue<string>() == ScopeHash, "Metadata scope mismatch.");
        Check(JsonNode.DeepEquals(Row(expected)["owner"], Row(actual)["owner"]), "Foreign owner full identity mismatch.");
        Check(Property(actual)["getter"]!["method"]!["Name"]!.GetValue<string>() == GetterName && JsonNode.DeepEquals(Property(actual)["getter"]!["declaringType"], Row(expected)["identity"]), "Exact property/getter owner association required.");
        // Compute semantic paths using precisely the strict engine's array normalization, not source indices.
        var normalized = actual.DeepClone(); Normalize(normalized["rows"]!);
        var allowedPaths = AttributeArrays(normalized).Select(a => PathOf(normalized, a)).Order(StringComparer.Ordinal).ToArray();
        var rawExit = Strong(canonical, candidate, Path.Combine(output, "strict-original-comparison.json"));
        Check(rawExit == 1, "Expected retained strict raw reference FAIL.");
        var diffs = Read(Path.Combine(output, "strict-original-comparison.json"))["differences"]!.AsArray();
        Check(diffs.Count == 3 && diffs.Select(d => d!["path"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(allowedPaths) && diffs.All(d => d!["expectedCount"]?.GetValue<int>() == 1 && d["actualCount"]?.GetValue<int>() == 2), "Raw FAIL must contain only the three exact getter attribute representation differences.");
        var arrays = AttributeArrays(actual); var expectedArrays = AttributeArrays(expected);
        var removals = new List<object>();
        for (var i = 0; i < arrays.Length; i++)
        {
            var extra = i == 2 ? RawAttribute() : ReflectionAttribute();
            Check(arrays[i].Count == 2 && expectedArrays[i].Count == 1, "Exact single-extra-attribute boundary required.");
            var extraNodes = arrays[i].Where(n => JsonNode.DeepEquals(n, extra)).ToArray();
            Check(extraNodes.Length == 1, "Only the exact pinned zero-argument CompilerGenerated attribute is admitted.");
            removals.Add(new { sourcePath = PathOf(actual, arrays[i]), exactRemovedAttribute = extra.DeepClone() });
            arrays[i].Remove(extraNodes[0]);
            Check(JsonNode.DeepEquals(arrays[i], expectedArrays[i]), "Remaining getter attributes must be byte-for-byte JSON contract equivalent; no nullable exemption.");
        }
        var expectedCopy = Path.Combine(output, "canonical-copy.json"); var actualCopy = Path.Combine(output, "policy-candidate-copy.json");
        File.Copy(canonical, expectedCopy); Write(actualCopy, actual);
        var adjustedExit = Strong(expectedCopy, actualCopy, Path.Combine(output, "policy-comparison.json"));
        Check(adjustedExit == 0, "Unchanged strict engine rejects unrelated public metadata after exact getter adjustment.");
        Write(Path.Combine(output, "receipt.json"), Node(new { result = "PASS", policy = PolicyName, canonicalSha256 = Hash(canonical), candidateMetadataSha256 = Hash(candidate), officialRuntimeSha256 = Hash(runtime), officialRuntimeMvid = RuntimeMvid, officialRuntimeReceiptSha256 = Hash(receiptPath), strictEngineSha256 = Hash(Engine), scopeSha256 = ScopeHash, originalStrictReferenceResult = "FAIL (three exact paths retained)", adjustedStrictResult = "PASS", sourceDeclaredOwnerExempt = false, removals, limitation = "Explicit official net10 public getter attribute equivalence only. Raw SDK metadata remains FAIL; no behavior, IL, execution, layout, assembly-reference, nullable or owner exemption." }));
        Console.WriteLine("PASS explicit official-net10 getter attribute policy; strict raw SDK metadata remains FAIL."); return 0;
    }
    static void Normalize(JsonNode node)
    {
        if (node is JsonObject obj) foreach (var pair in obj.ToArray()) { if (pair.Value is null) continue; Normalize(pair.Value); if (pair.Key is "rows" or "methods" or "constructors" or "properties" or "fields" or "explicitMethods" or "events" or "interfaceMappings" or "interfaces" or "constraints" or "other") obj[pair.Key] = new JsonArray(pair.Value.AsArray().Select(v => v?.DeepClone()).OrderBy(v => v?.ToJsonString() ?? "null", StringComparer.Ordinal).ToArray()); }
        else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
    }
    static string PathOf(JsonNode root, JsonNode target)
    {
        string? Find(JsonNode? node, string path)
        {
            if (ReferenceEquals(node, target)) return path;
            if (node is JsonObject obj) foreach (var pair in obj) { var found = Find(pair.Value, path + "." + pair.Key); if (found is not null) return found; }
            if (node is JsonArray array) for (int i = 0; i < array.Count; i++) { var found = Find(array[i], path + "[" + i + "]"); if (found is not null) return found; }
            return null;
        }
        return Find(root, "$") ?? throw new InvalidDataException("Semantic target not found.");
    }
    static int Controls(string[] args)
    {
        var output = args[4]; Check(!Directory.Exists(output), "Fresh controls directory required."); Directory.CreateDirectory(output);
        var controls = new List<object>(); var baseline = Read(args[1]);
        foreach (var name in new[] { "wrong-net8-raw-assemblyrefs", "wrong-getter-name", "wrong-signature", "wrong-method-flags", "wrong-field", "extra-attribute", "attribute-argument", "nullable-attribute", "nullable-return", "wrong-property-association", "wrong-own-owner", "wrong-foreign-owner", "wrong-raw-assemblyref", "attribute-on-other-method", "attribute-on-property", "runtime-byte", "runtime-mvid-byte", "runtime-net8", "receipt-mvid", "receipt-byte", "canonical-byte" })
        {
            var actual = baseline.DeepClone(); var canonical = File.ReadAllText(args[0]); var receipt = File.ReadAllText(args[2]); var runtime = args[3];
            var prefix = Path.Combine(output, name);
            switch (name)
            {
                case "wrong-net8-raw-assemblyrefs": actual = Read(args[5]); break;
                case "wrong-getter-name": Getter(actual)["Name"] = "get_WRONG"; break;
                case "wrong-signature": RawGetter(actual)["signature"]!["header"] = 0; break;
                case "wrong-method-flags": Getter(actual)["Attributes"] = 0; break;
                case "wrong-field": Row(actual)["fields"]!.AsArray().Add(Node(new { Name = "WrongField" })); break;
                case "extra-attribute": Getter(actual)["attributes"]!.AsArray().Add(ReflectionAttribute()); break;
                case "attribute-argument": Getter(actual)["attributes"]!.AsArray().Single(a => a!["type"]!["name"]!.GetValue<string>() == AttributeName)!["constructor"]!.AsArray().Add(1); break;
                case "nullable-attribute": Getter(actual)["attributes"]![0]!["constructor"]![0]!["value"] = 1; break;
                case "nullable-return": Getter(actual)["returns"]!["nullable"]!["read"] = "NotNull"; break;
                case "wrong-property-association": Property(actual)["getter"]!["method"]!["Name"] = "get_WRONG"; break;
                case "wrong-own-owner": actual["rows"]!.AsArray().Single(r => r!["type"]!.GetValue<string>() == "System.Xaml.AmbientPropertyValue")!["owner"]!["version"] = "9.9.9.9"; break;
                case "wrong-foreign-owner": Row(actual)["owner"]!["version"] = "9.9.9.9"; break;
                case "wrong-raw-assemblyref": RawGetter(actual)["attributeConstructors"]![1]!["declaringType"]!["referenceAssembly"]!["version"] = "8.0.0.0"; break;
                case "attribute-on-other-method": Row(actual)["methods"]!.AsArray().First(m => m!["Name"]!.GetValue<string>() != GetterName)!["attributes"]!.AsArray().Add(ReflectionAttribute()); break;
                case "attribute-on-property": Property(actual)["attributes"]!.AsArray().Add(ReflectionAttribute()); break;
                case "runtime-byte": var bytes = File.ReadAllBytes(runtime); bytes[^1] ^= 1; runtime = prefix + "-runtime.dll"; File.WriteAllBytes(runtime, bytes); break;
                case "runtime-mvid-byte":
                    var mvidBytes = File.ReadAllBytes(runtime); var needle = Guid.Parse(RuntimeMvid).ToByteArray();
                    var offset = mvidBytes.AsSpan().IndexOf(needle); Check(offset >= 0, "Runtime MVID control target missing.");
                    mvidBytes[offset] ^= 1; runtime = prefix + "-runtime.dll"; File.WriteAllBytes(runtime, mvidBytes); break;
                case "runtime-net8": runtime = "/workspace/toolchains/nuget/system.windows.extensions/10.0.13/runtimes/win/lib/net8.0/System.Windows.Extensions.dll"; break;
                case "receipt-mvid": var changedReceipt = JsonNode.Parse(receipt)!; changedReceipt["mvid"] = Guid.Empty.ToString(); receipt = changedReceipt.ToJsonString(Json); break;
                case "receipt-byte": receipt += "\n"; break;
                case "canonical-byte": canonical += "\n"; break;
            }
            var candidateFile = prefix + "-candidate.json"; var canonicalFile = prefix + "-canonical.json"; var receiptFile = prefix + "-official-receipt.json";
            Write(candidateFile, actual); File.WriteAllText(canonicalFile, canonical); File.WriteAllText(receiptFile, receipt);
            var rejected = false; var reason = "";
            try { Compare([canonicalFile, candidateFile, receiptFile, runtime, prefix + "-comparison"]); }
            catch (Exception e) when (e is InvalidDataException or InvalidOperationException) { rejected = true; reason = e.Message; }
            Check(rejected, "Negative control escaped: " + name);
            controls.Add(new { name, result = "EXPECTED_REJECTION_PASS", reason });
        }
        Write(Path.Combine(output, "control-receipt.json"), Node(new { result = "PASS", policy = PolicyName, count = controls.Count, controls }));
        Console.WriteLine($"PASS {controls.Count} narrow negative controls."); return 0;
    }
}
