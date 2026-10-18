using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class Program
{
    private const string Profile = "actual-abstract-contracts-v3340";
    private const string Owner = "UIAutomationClient.dll";
    private const string Target = "System.Windows.Automation.ClientSideProviderFactoryCallback";
    private static readonly UTF8Encoding Utf8 = new(false);
    private static readonly string[] Cases = ["real-baseline", "generated-baseline", "extra-runtime-method", "renamed-runtime-method", "il-zero-rva", "runtime-unmanaged", "pinvoke-flag"];
    private static readonly string[] MethodNames = [".ctor", "Invoke", "BeginInvoke", "EndInvoke"];
    private const MethodAttributes DelegateMethod = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.Virtual | MethodAttributes.NewSlot;

    private static int Main(string[] args)
    {
        if (args.Length == 4 && args[0] == "produce") { Produce(args[1], args[2], args[3]); return 0; }
        if (args.Length == 3 && args[0] == "verify") { Verify(args[1], args[2]); return 0; }
        throw new ArgumentException("Use produce <source-manifest.tsv> <source-manifest-sha256> <fresh-output-root>, or verify <actual-tool.dll> <fixture-output-root>.");
    }

    private static void Produce(string manifestPath, string expectedHash, string outputPath)
    {
        byte[] manifestBytes = File.ReadAllBytes(Path.GetFullPath(manifestPath));
        Require(Hash(manifestBytes) == expectedHash && expectedHash.Length == 64, "Source manifest hash mismatch.");
        string[][] rows = Rows(manifestBytes);
        Require(rows.Length == 181 && rows[0].SequenceEqual(new[] { "profile", Profile }) && rows[1].Length == 2 && rows[1][0] == "primary" && rows[2].Length == 2 && rows[2][0] == "core", "Expected root's exact 11-primary/167-core owner manifest.");
        var inventory = rows.Skip(3).ToArray();
        Require(inventory.All(r => r.Length == 3 && r[0] is "primary" or "core"), "Malformed inventory row.");
        var primary = inventory.Where(r => r[0] == "primary").ToArray();
        var core = inventory.Where(r => r[0] == "core").ToArray();
        Require(primary.Length == 11 && core.Length == 167 && inventory.Select(r => r[2]).Distinct(StringComparer.Ordinal).Count() == 178, "Inventory count or duplicates.");
        foreach (var row in inventory)
        {
            Require(Path.GetFullPath(row[2]) == row[2] && Path.GetDirectoryName(row[2]) == (row[0] == "primary" ? rows[1][1] : rows[2][1]), "Noncanonical inventory path.");
            Require(Hash(File.ReadAllBytes(row[2])) == row[1], "Input DLL hash mismatch: " + row[2]);
        }
        byte[] original = File.ReadAllBytes(primary.Single(r => Path.GetFileName(r[2]) == Owner)[2]);
        string output = Path.GetFullPath(outputPath);
        Require(!Directory.Exists(output) && !File.Exists(output), "Output must be fresh.");
        Directory.CreateDirectory(output);
        File.WriteAllBytes(Path.Combine(output, "source-manifest.tsv"), manifestBytes);
        var cases = new StringBuilder();
        foreach (string name in Cases)
        {
            string directory = Path.Combine(output, name);
            string owners = Path.Combine(directory, "primary");
            Directory.CreateDirectory(owners);
            foreach (var row in primary) File.Copy(row[2], Path.Combine(owners, Path.GetFileName(row[2])));
            string owner = Path.Combine(owners, Owner);
            byte[] image = name == "real-baseline" ? original : Emit(original, name);
            File.WriteAllBytes(owner, image);
            Require(Identity(original) == Identity(image), "Assembly identity/full-key/module MVID changed: " + name);
            InspectShape(image, name);
            var content = new StringBuilder().Append("profile\t").Append(Profile).Append('\n').Append("primary\t").Append(owners).Append('\n').Append("core\t").Append(rows[2][1]).Append('\n');
            foreach (var row in primary)
            {
                string path = Path.Combine(owners, Path.GetFileName(row[2]));
                content.Append("primary\t").Append(Hash(File.ReadAllBytes(path))).Append('\t').Append(path).Append('\n');
            }
            // All 167 official core paths and SHA-256 fields remain verbatim.
            foreach (var row in core) content.AppendJoin('\t', row).Append('\n');
            string manifest = Path.Combine(directory, "candidate.tsv");
            File.WriteAllText(manifest, content.ToString(), Utf8);
            string targets = Path.Combine(directory, "targets.tsv");
            File.WriteAllText(targets, "delegate\t" + owner + "\t" + Target + "\n", Utf8);
            cases.Append(name).Append('\t').Append(manifest).Append('\t').Append(Hash(File.ReadAllBytes(manifest))).Append('\t').Append(targets).Append('\t').Append(Hash(File.ReadAllBytes(targets))).Append('\t').Append(name.EndsWith("baseline", StringComparison.Ordinal) ? '0' : '1').Append('\n');
        }
        File.WriteAllText(Path.Combine(output, "cases.tsv"), cases.ToString(), Utf8);
        Console.WriteLine(JsonSerializer.Serialize(new { output, sourceManifestSha256 = expectedHash, cases = Cases.Length, mutants = 5, baselines = 2, clonedOwnersPerCase = 11, retainedCore = 167, execution = "Producer only; body-proof tool results pending verify." }));
    }

    private static byte[] Emit(byte[] original, string mode)
    {
        using var stream = new MemoryStream(original, false);
        using var sourcePe = new PEReader(stream);
        var source = sourcePe.GetMetadataReader();
        var assembly = source.GetAssemblyDefinition();
        var module = source.GetModuleDefinition();
        var md = new MetadataBuilder();
        md.AddModule(0, md.GetOrAddString(source.GetString(module.Name)), md.GetOrAddGuid(source.GetGuid(module.Mvid)), default, default);
        md.AddAssembly(md.GetOrAddString(source.GetString(assembly.Name)), assembly.Version, md.GetOrAddString(source.GetString(assembly.Culture)), md.GetOrAddBlob(source.GetBlobBytes(assembly.PublicKey)), assembly.Flags, assembly.HashAlgorithm);
        var runtime = source.AssemblyReferences.Select(source.GetAssemblyReference).Single(r => source.GetString(r.Name) == "System.Runtime");
        var runtimeHandle = md.AddAssemblyReference(md.GetOrAddString(source.GetString(runtime.Name)), runtime.Version, md.GetOrAddString(source.GetString(runtime.Culture)), md.GetOrAddBlob(source.GetBlobBytes(runtime.PublicKeyOrToken)), runtime.Flags, md.GetOrAddBlob(source.GetBlobBytes(runtime.HashValue)));
        var delegateRef = md.AddTypeReference(runtimeHandle, md.GetOrAddString("System"), md.GetOrAddString("MulticastDelegate"));
        md.AddTypeDefinition(0, default, md.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        md.AddTypeDefinition(TypeAttributes.Public | TypeAttributes.Sealed, md.GetOrAddString("System.Windows.Automation"), md.GetOrAddString("ClientSideProviderFactoryCallback"), delegateRef, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        // Synthetic methods deliberately have a simple valid void() signature. The
        // fixture tests the body gate, never full API/signature/attribute parity.
        BlobHandle instanceSignature = md.GetOrAddBlob(new byte[] { 0x20, 0x00, 0x01 });
        var il = new BlobBuilder();
        foreach (string name in MethodNames)
        {
            MethodAttributes flags = name == ".ctor"
                ? MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName
                : DelegateMethod;
            MethodImplAttributes implementation = MethodImplAttributes.Runtime | MethodImplAttributes.Managed;
            if (name == "Invoke")
            {
                if (mode == "il-zero-rva") implementation = MethodImplAttributes.IL | MethodImplAttributes.Managed;
                if (mode == "runtime-unmanaged") implementation = MethodImplAttributes.Runtime | MethodImplAttributes.Unmanaged;
                if (mode == "pinvoke-flag") flags |= MethodAttributes.PinvokeImpl;
            }
            string emittedName = name == "Invoke" && mode == "renamed-runtime-method" ? "RenamedInvoke" : name;
            // -1 is MetadataBuilder's no-body sentinel, resulting in RVA zero.
            md.AddMethodDefinition(flags, implementation, md.GetOrAddString(emittedName), instanceSignature, -1, MetadataTokens.ParameterHandle(1));
        }
        if (mode == "extra-runtime-method")
            md.AddMethodDefinition(DelegateMethod, MethodImplAttributes.Runtime | MethodImplAttributes.Managed, md.GetOrAddString("ExtraMethod"), instanceSignature, -1, MetadataTokens.ParameterHandle(1));
        var builder = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics: Characteristics.ExecutableImage | Characteristics.Dll), new MetadataRootBuilder(md), il, flags: CorFlags.ILOnly);
        var image = new BlobBuilder();
        builder.Serialize(image);
        return image.ToArray();
    }

    private static string Identity(byte[] image)
    {
        using var stream = new MemoryStream(image, false);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var a = reader.GetAssemblyDefinition();
        return string.Join("|", reader.GetString(a.Name), a.Version.ToString(), reader.GetString(a.Culture), (int)a.Flags, (int)a.HashAlgorithm, Convert.ToHexString(reader.GetBlobBytes(a.PublicKey)), reader.GetGuid(reader.GetModuleDefinition().Mvid));
    }

    private static void InspectShape(byte[] image, string mode)
    {
        using var stream = new MemoryStream(image, false);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var type = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(t => reader.GetString(t.Namespace) + "." + reader.GetString(t.Name) == Target);
        var methods = type.GetMethods().Select(reader.GetMethodDefinition).ToArray();
        if (mode == "real-baseline") return;
        Require(methods.Length == (mode == "extra-runtime-method" ? 5 : 4), "Unexpected method count.");
        Require((type.Attributes & (TypeAttributes.Interface | TypeAttributes.Sealed)) == TypeAttributes.Sealed, "Delegate flags mismatch.");
        Require(type.BaseType.Kind == HandleKind.TypeReference, "Delegate base must be a TypeRef.");
        var baseType = reader.GetTypeReference((TypeReferenceHandle)type.BaseType);
        Require(reader.GetString(baseType.Namespace) == "System" && reader.GetString(baseType.Name) == "MulticastDelegate", "Delegate base mismatch.");
        var expectedNames = MethodNames.Select(n => n == "Invoke" && mode == "renamed-runtime-method" ? "RenamedInvoke" : n).ToList();
        if (mode == "extra-runtime-method") expectedNames.Add("ExtraMethod");
        Require(methods.Select(m => reader.GetString(m.Name)).SequenceEqual(expectedNames), "Name mutation mismatch.");
        foreach (var method in methods)
        {
            string name = reader.GetString(method.Name);
            bool invoke = name == "Invoke";
            Require(method.RelativeVirtualAddress == 0, "Every generated method must retain RVA zero.");
            MethodImplAttributes expected = invoke && mode == "il-zero-rva" ? MethodImplAttributes.IL : MethodImplAttributes.Runtime;
            if (invoke && mode == "runtime-unmanaged") expected |= MethodImplAttributes.Unmanaged;
            Require(method.ImplAttributes == expected, "Implementation mutation mismatch.");
            Require(((method.Attributes & MethodAttributes.PinvokeImpl) != 0) == (invoke && mode == "pinvoke-flag"), "Pinvoke mutation mismatch.");
        }
    }

    private static void Verify(string toolPath, string outputPath)
    {
        string tool = Path.GetFullPath(toolPath);
        string output = Path.GetFullPath(outputPath);
        var rows = Rows(File.ReadAllBytes(Path.Combine(output, "cases.tsv")));
        Require(rows.Length == Cases.Length && rows.Select(r => r[0]).SequenceEqual(Cases), "Case inventory changed.");
        var summary = new List<object>();
        foreach (var row in rows)
        {
            Require(row.Length == 6 && Hash(File.ReadAllBytes(row[1])) == row[2] && Hash(File.ReadAllBytes(row[3])) == row[4], "Case manifest/targets hash mismatch.");
            var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string arg in new[] { tool, "body-proof-profile", Profile, row[1], row[2], row[3], row[4] }) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Unable to start actual metadata tool.");
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60_000)) { process.Kill(entireProcessTree: true); throw new TimeoutException("Actual body-proof tool timed out."); }
            string text = stdout.GetAwaiter().GetResult();
            string error = stderr.GetAwaiter().GetResult();
            File.WriteAllText(Path.Combine(output, row[0], "actual-body-proof.json"), text, Utf8);
            File.WriteAllText(Path.Combine(output, row[0], "actual-body-proof.stderr.txt"), error, Utf8);
            bool baseline = row[5] == "0";
            Require(process.ExitCode == (baseline ? 0 : 1), "Unexpected actual tool exit for " + row[0] + ": " + process.ExitCode + "; " + error);
            // Parsing JSON and requiring a result proves rejection came after the
            // real manifest/hash/identity/core closure checks, not from an exception.
            using var json = JsonDocument.Parse(text);
            var root = json.RootElement;
            Require(root.GetProperty("accepted").GetBoolean() == baseline && root.GetProperty("manifestSha256").GetString() == row[2] && root.GetProperty("targetsSha256").GetString() == row[4], "Incorrect actual body-proof result.");
            var result = root.GetProperty("results").EnumerateArray().Single();
            Require(result.GetProperty("accepted").GetBoolean() == baseline && result.GetProperty("kind").GetString() == "delegate" && result.GetProperty("type").GetString() == Target && result.GetProperty("source").GetString() == Path.Combine(Path.GetDirectoryName(row[1])!, "primary", Owner), "Wrong selected target result.");
            var target = Rows(File.ReadAllBytes(row[3])).Single();
            InspectShape(File.ReadAllBytes(target[1]), row[0]);
            Require(result.GetProperty("sha256").GetString() == Hash(File.ReadAllBytes(target[1])), "Selected-byte hash mismatch.");
            summary.Add(new { name = row[0], exitCode = process.ExitCode, accepted = baseline, manifestSha256 = row[2], targetsSha256 = row[4], toolSha256 = Hash(File.ReadAllBytes(tool)) });
        }
        File.WriteAllText(Path.Combine(output, "actual-verification.json"), JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }), Utf8);
        Console.WriteLine(JsonSerializer.Serialize(new { verified = true, baselines = 2, rejectedMutants = 5, output }));
    }

    private static string[][] Rows(byte[] bytes) => Utf8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r').Split('\t')).ToArray();
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }
}
