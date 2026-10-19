// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using DataFormatParity;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace DataFormatValidatorSelfTests;

/// <summary>Exercises every public validator command and its fail-closed archive policy.</summary>
public sealed class ValidatorSelfTests
{
    private readonly List<string> _rows = ["case\texpected_exit\tactual_exit\tdiagnostic"];
    private string _root = string.Empty;
    private string _candidate = string.Empty;
    private string _reference = string.Empty;
    private string _runtime = string.Empty;
    private string _package = string.Empty;
    private string _version = string.Empty;
    private string _raw = string.Empty;
    private string _il = string.Empty;
    private string _values = string.Empty;

    /// <summary>Runs the complete positive and loss-detecting negative suite.</summary>
    [Test]
    public async Task CompletePositiveAndNegativeSuite()
    {
        var repository = RequiredEnvironment("DATAFORMAT_REPO");
        _root = RequiredEnvironment("DATAFORMAT_SELFTEST_TEMP");
        _candidate = RequiredEnvironment("DATAFORMAT_CANDIDATE");
        _reference = RequiredEnvironment("DATAFORMAT_REFERENCE");
        _runtime = RequiredEnvironment("DATAFORMAT_RUNTIME");
        _package = RequiredEnvironment("DATAFORMAT_PACKAGE");
        _version = RequiredEnvironment("DATAFORMAT_VERSION");
        _raw = Path.Combine(repository, "validation/DataFormatParityV3881/metadata/expected-raw-metadata.tsv");
        _il = Path.Combine(repository, "validation/DataFormatParityV3881/metadata/expected-symbolic-il.md");
        _values = Path.Combine(repository, "validation/DataFormatParityV3881/authority/RESOURCE-VALUES.tsv");
        Directory.CreateDirectory(_root);

        Expect("usage-empty", 2, [] , "Usage:");
        Expect("usage-unknown", 2, ["unknown"], "Usage:");
        if (Program.Main([]) != 2)
        {
            throw new InvalidOperationException("Main wrapper did not preserve the usage exit class.");
        }

        var candidateReceipt = PathFor("candidate.json");
        var referenceReceipt = PathFor("reference.json");
        var runtimeReceipt = PathFor("runtime.json");
        Expect("metadata-candidate", 0, Metadata("candidate", _candidate, candidateReceipt), "PASS metadata");
        Expect("metadata-ref", 0, Metadata("ref", _reference, referenceReceipt), "PASS metadata");
        Expect("metadata-runtime", 0, Metadata("runtime", _runtime, runtimeReceipt), "PASS metadata");
        Expect("metadata-unknown-profile", 1, Metadata("other", _candidate, PathFor("unknown.json")), "Unknown metadata profile");
        Expect("metadata-malformed-pe", 2, Metadata("candidate", _raw, PathFor("malformed.json")), "INPUT:");
        Expect("metadata-missing-type", 1, Metadata("candidate", typeof(object).Assembly.Location, PathFor("missing-type.json")), "observed 0");
        Expect("metadata-candidate-as-runtime", 1, Metadata("runtime", _candidate, PathFor("candidate-as-runtime.json")), "method count");
        Expect("metadata-runtime-as-candidate", 1, Metadata("candidate", _runtime, PathFor("runtime-as-candidate.json")), "method count");
        Expect("metadata-ref-as-candidate", 1, Metadata("candidate", _reference, PathFor("ref-as-candidate.json")), "field count");
        Expect("metadata-receipt-collision", 2, Metadata("candidate", _candidate, candidateReceipt), "collision");
        var nativePe = Path.Combine(RequiredEnvironment("NUGET_PACKAGES"), "microsoft.testing.extensions.codecoverage/18.12.0/runtimes/win-x64/native/covrun64.dll");
        Expect("metadata-native-pe", 2, Metadata("candidate", nativePe, PathFor("native-pe.json")), "No managed metadata");

        RunPeMutation("metadata-duplicate-type", "observed 2", (module, _) => module.Types.Add(new TypeDefinition("System.Windows", "DataFormat", Mono.Cecil.TypeAttributes.Public, module.TypeSystem.Object)));
        RunPeMutation("metadata-unsealed-type", "owner/base/flags", (_, type) => type.Attributes &= ~Mono.Cecil.TypeAttributes.Sealed);
        RunPeMutation("metadata-wrong-base", "owner/base/flags", (module, type) => type.BaseType = module.ImportReference(typeof(Exception)));
        RunPeMutation("metadata-public-member", "field count", (module, type) => type.Fields.Add(new FieldDefinition("Extra", Mono.Cecil.FieldAttributes.Public, module.TypeSystem.Int32)));
        RunPeMutation("metadata-interface", "interface count", (module, type) => type.Interfaces.Add(new InterfaceImplementation(module.ImportReference(typeof(IDisposable)))));
        RunPeMutation("metadata-create", "method count", (module, type) => AddCreate(module, type));
        RunPeMutation("metadata-getter-flags", "getter flags", (_, type) => type.Methods.Single(method => method.Name == "get_Name").Attributes |= Mono.Cecil.MethodAttributes.Virtual);
        RunPeMutation("metadata-parameter-name", "parameter names/order/defaults", (_, type) => Constructor(type).Parameters[0].Name = "value");
        RunPeMutation("metadata-parameter-order", "Constructor signature", (module, type) => Constructor(type).Parameters[0].ParameterType = module.TypeSystem.Int32);
        RunPeMutation("metadata-parameter-default", "default value", (_, type) => Constructor(type).Parameters[0].Constant = "value");
        RunPeMutation("metadata-guard-order", "symbolic IL order", (_, type) => RemoveCall(Constructor(type), "System.ArgumentNullException::ThrowIfNull"));
        RunPeMutation("metadata-trim", "forbidden normalization", (module, type) => InsertCallBefore(Constructor(type), module.ImportReference(typeof(string).GetMethod(nameof(string.Trim), Type.EmptyTypes)!), "System.String::get_Length"));
        RunPeMutation("metadata-intern", "exact name argument", (module, type) => InsertNameTransform(Constructor(type), type, module.ImportReference(typeof(string).GetMethod(nameof(string.Intern), [typeof(string)])!)));
        RunPeMutation("metadata-id-normalized", "exact id argument", (_, type) => NormalizeIdStore(Constructor(type), type));
        RunPeMutation("metadata-early-store", "stores a field before", (_, type) => InsertEarlyStore(Constructor(type), type));
        RunPeMutation("metadata-exception-overload", "symbolic IL order", (module, type) => ChangeArgumentExceptionConstructor(module, Constructor(type)));
        RunPeMutation("metadata-hardcoded-message", "symbolic IL order", (_, type) => HardCodeExceptionMessage(Constructor(type)));
        RunPeMutation("metadata-getter-body", "symbolic IL length", (_, type) => ReplaceGetter(type));
        RunPeMutation("metadata-to-string", "method count", (module, type) => AddToString(module, type));
        RunPeMutation("metadata-helper-flags", "Resource helper flags", (module, _) => module.Types.Single(type => type.FullName == "System.Windows.DataFormatResources").Attributes &= ~Mono.Cecil.TypeAttributes.BeforeFieldInit);
        RunPeMutation("metadata-helper-public-member", "Resource helper method count", (module, _) => AddHelperMethod(module));
        RunPeMutation("metadata-field-readonly", "backing-field profile", (_, type) => type.Fields.Single(field => field.Name == "<Name>k__BackingField").Attributes &= ~Mono.Cecil.FieldAttributes.InitOnly);
        RunPeMutation("metadata-owner", "Assembly identity", (module, _) => module.Assembly.Name.Name = "WrongOwner");

        var changedRaw = CopyWithSuffix(_raw, "changed-raw.tsv", "# drift");
        var changedIl = CopyWithSuffix(_il, "changed-il.md", "drift");
        Expect("metadata-contract-drift", 1, ["metadata", "candidate", _candidate, changedRaw, _il, PathFor("raw-drift.json")], "metadata contract hash mismatch");
        Expect("symbolic-il-contract-drift", 1, ["metadata", "candidate", _candidate, _raw, changedIl, PathFor("il-drift.json")], "symbolic IL contract hash mismatch");

        var resourceReceipt = PathFor("resources.json");
        var candidateRoot = Path.GetDirectoryName(_candidate)!;
        Expect("resources-candidate", 0, ["resources", _candidate, candidateRoot, _values, resourceReceipt], "PASS resources");
        Expect("resources-receipt-collision", 2, ["resources", _candidate, candidateRoot, _values, resourceReceipt], "collision");
        var changedValues = CopyWithSuffix(_values, "changed-values.tsv", "neutral\tWrong\tWrong");
        Expect("resources-contract-drift", 1, ["resources", _candidate, candidateRoot, changedValues, PathFor("values-drift.json")], "resource values contract hash mismatch");
        Expect("resources-malformed-main", 2, ["resources", _raw, candidateRoot, _values, PathFor("bad-resource.json")], "INPUT:");
        Expect("resources-native-pe", 2, ["resources", nativePe, candidateRoot, _values, PathFor("native-resource.json")], "No managed metadata/resources");

        var packageOutput = PathFor("package-ok");
        Expect("package-baseline", 0, Package(_package, _version, packageOutput), "PASS package");
        Expect("package-output-collision", 2, Package(_package, _version, packageOutput), "Output collision");
        Expect("package-wrong-version-argument", 1, Package(_package, "0.0.0-wrong", PathFor("wrong-version-output")), "Nuspec version mismatch");

        RunArchiveMutation("archive-missing-entry", Mutation.MissingEntry, "primary assembly count mismatch");
        RunArchiveMutation("archive-extra-entry", Mutation.ExtraEntry, "Unexpected package entry");
        RunArchiveMutation("archive-duplicate-entry", Mutation.DuplicateEntry, "Duplicate archive entry");
        RunArchiveMutation("archive-case-collision", Mutation.CaseCollision, "Case-colliding archive entry");
        RunArchiveMutation("archive-absolute-entry", Mutation.AbsoluteEntry, "Absolute archive entry");
        RunArchiveMutation("archive-traversal-entry", Mutation.TraversalEntry, "Traversal or empty archive component");
        RunArchiveMutation("archive-backslash-entry", Mutation.BackslashEntry, "Backslash archive entry");
        RunArchiveMutation("archive-drive-entry", Mutation.DriveEntry, "Drive-qualified archive entry");
        RunArchiveMutation("archive-directory-entry", Mutation.DirectoryEntry, "Directory archive entry");
        RunArchiveMutation("package-wrong-tfm", Mutation.WrongTfm, "net8.0 primary assembly count mismatch");
        RunArchiveMutation("package-wrong-culture", Mutation.WrongCulture, "net8.0/cs satellite count mismatch");
        RunArchiveMutation("package-wrong-resource", Mutation.WrongResource, "Resource culture mismatch");
        RunArchiveMutation("package-wrong-id", Mutation.WrongId, "package ID mismatch");
        RunArchiveMutation("package-wrong-version", Mutation.WrongVersion, "version mismatch");
        RunArchiveMutation("package-wrong-dependency", Mutation.WrongDependency, "dependency policy mismatch");
        RunArchiveMutation("package-wrong-readme", Mutation.WrongReadme, "readme mismatch");
        RunArchiveMutation("package-wrong-license", Mutation.WrongLicense, "license mismatch");
        RunArchiveMutation("package-wrong-icon", Mutation.WrongIcon, "icon mismatch");
        RunArchiveMutation("package-missing-metadata", Mutation.MissingMetadata, "metadata element count mismatch");
        RunArchiveMutation("package-missing-id", Mutation.MissingId, "id count mismatch");
        RunArchiveMutation("package-duplicate-id", Mutation.DuplicateId, "id count mismatch");
        RunArchiveMutation("package-wrong-license-type", Mutation.WrongLicenseType, "license mismatch");
        RunArchiveMutation("package-missing-group-tfm", Mutation.MissingGroupTfm, "dependency TFM groups mismatch");
        RunArchiveMutation("package-missing-dependency-id", Mutation.MissingDependencyId, "Unexpected nuspec dependency");
        RunArchiveMutation("package-wrong-dependency-id", Mutation.WrongDependencyId, "Unexpected nuspec dependency");
        RunArchiveMutation("package-missing-dependency-exclude", Mutation.MissingDependencyExclude, "dependency attributes missing");
        RunArchiveMutation("package-symbol-entry", Mutation.SymbolEntry, "symbol/source policy mismatch");
        RunArchiveMutation("package-source-profile-drift", Mutation.SourceProfileDrift, "field count");

        var sameComparison = PathFor("same-comparison.json");
        Expect("compare-same", 0, ["compare", candidateReceipt, candidateReceipt, sameComparison], "PASS compare");
        Expect("compare-receipt-collision", 2, ["compare", candidateReceipt, candidateReceipt, sameComparison], "collision");
        var driftReceipt = MutateReceipt(candidateReceipt, "drift.json", "contract", "forced-drift");
        Expect("compare-source-package-drift", 1, ["compare", candidateReceipt, driftReceipt, PathFor("drift-compare.json")], "contract mismatch");
        var wrongKind = MutateReceipt(candidateReceipt, "wrong-kind.json", "kind", "resources");
        Expect("compare-wrong-kind", 1, ["compare", candidateReceipt, wrongKind, PathFor("wrong-kind-compare.json")], "Expected metadata receipt");
        Expect("compare-malformed-json", 2, ["compare", _raw, candidateReceipt, PathFor("malformed-compare.json")], "INPUT:");
        var nullReceipt = PathFor("null.json");
        File.WriteAllText(nullReceipt, "null\n", new UTF8Encoding(false));
        Expect("compare-null-json", 2, ["compare", nullReceipt, candidateReceipt, PathFor("null-compare.json")], "Receipt is null");

        var receiptPath = RequiredEnvironment("DATAFORMAT_SELFTEST_RECEIPT");
        await File.WriteAllLinesAsync(receiptPath, _rows, new UTF8Encoding(false));
    }

    private string[] Metadata(string profile, string assembly, string output) => ["metadata", profile, assembly, _raw, _il, output];
    private string[] Package(string package, string version, string output) => ["package", package, version, _raw, _values, output];
    private string PathFor(string name) => Path.Combine(_root, name);

    private void RunArchiveMutation(string name, Mutation mutation, string diagnostic)
    {
        var package = PathFor($"{name}.nupkg");
        MutatePackage(_package, package, mutation);
        Expect(name, 1, Package(package, _version, PathFor($"{name}-output")), diagnostic);
        File.Delete(package);
    }

    private void RunPeMutation(string name, string diagnostic, Action<ModuleDefinition, TypeDefinition> mutation)
    {
        var path = PathFor($"{name}.dll");
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(_candidate)!);
        using (var assembly = AssemblyDefinition.ReadAssembly(_candidate, new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
        {
            var type = assembly.MainModule.Types.Single(value => value.FullName == "System.Windows.DataFormat");
            mutation(assembly.MainModule, type);
            assembly.Write(path);
        }

        Expect(name, 1, Metadata("candidate", path, PathFor($"{name}.json")), diagnostic);
    }

    private void Expect(string name, int expectedExit, string[] args, string diagnostic)
    {
        using var stdout = new StringWriter(CultureInfo.InvariantCulture);
        using var stderr = new StringWriter(CultureInfo.InvariantCulture);
        var actual = Program.Run(args, stdout, stderr);
        var text = stdout.ToString() + stderr.ToString();
        if (actual != expectedExit || !text.Contains(diagnostic, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{name}: expected exit {expectedExit} and '{diagnostic}', observed exit {actual}: {text}");
        }

        _rows.Add($"{name}\t{expectedExit}\t{actual}\t{Escape(text.Trim())}");
    }

    private static string RequiredEnvironment(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException($"Missing environment variable {name}.");

    private string CopyWithSuffix(string source, string name, string suffix)
    {
        var destination = PathFor(name);
        File.WriteAllText(destination, File.ReadAllText(source, Encoding.UTF8) + Environment.NewLine + suffix + Environment.NewLine, new UTF8Encoding(false));
        return destination;
    }

    private string MutateReceipt(string source, string name, string property, string value)
    {
        var destination = PathFor(name);
        var root = JsonNode.Parse(File.ReadAllText(source, Encoding.UTF8))!.AsObject();
        root[property] = value;
        File.WriteAllText(destination, root.ToJsonString(new() { WriteIndented = true }) + Environment.NewLine, new UTF8Encoding(false));
        return destination;
    }

    private void MutatePackage(string source, string destination, Mutation mutation)
    {
        using var input = ZipFile.OpenRead(source);
        using var output = ZipFile.Open(destination, ZipArchiveMode.Create);
        var all = input.Entries.Select(entry => new Entry(entry.FullName, ReadAll(entry))).ToList();
        var missing = "lib/net8.0/PresentationCore.dll";
        if (mutation is Mutation.MissingEntry or Mutation.ExtraEntry)
        {
            all.RemoveAll(entry => entry.Name == missing);
        }

        if (mutation == Mutation.WrongTfm)
        {
            Rename(all, missing, "lib/net7.0/PresentationCore.dll");
        }
        else if (mutation == Mutation.WrongCulture)
        {
            Rename(all, "lib/net8.0/cs/PresentationCore.resources.dll", "lib/net8.0/xx/PresentationCore.resources.dll");
        }
        else if (mutation == Mutation.WrongResource)
        {
            Replace(all, "lib/net8.0/cs/PresentationCore.resources.dll", all.Single(entry => entry.Name == "lib/net8.0/de/PresentationCore.resources.dll").Bytes);
        }
        else if (mutation == Mutation.SourceProfileDrift)
        {
            Replace(all, missing, File.ReadAllBytes(_reference));
        }
        else if (mutation is Mutation.WrongId or Mutation.WrongVersion or Mutation.WrongDependency or Mutation.WrongReadme or Mutation.WrongLicense or Mutation.WrongIcon or Mutation.MissingMetadata or Mutation.MissingId or Mutation.DuplicateId or Mutation.WrongLicenseType or Mutation.MissingGroupTfm or Mutation.MissingDependencyId or Mutation.WrongDependencyId or Mutation.MissingDependencyExclude)
        {
            MutateNuspec(all, mutation);
        }
        else if (mutation == Mutation.SymbolEntry)
        {
            all.RemoveAll(entry => entry.Name == "lib/net8.0/cs/PresentationCore.resources.dll");
            all.Add(new Entry("lib/net8.0/PresentationCore.pdb", [1, 2, 3]));
        }

        foreach (var entry in all)
        {
            WriteEntry(output, entry.Name, entry.Bytes);
        }

        switch (mutation)
        {
            case Mutation.ExtraEntry:
                WriteEntry(output, "extra.bin", [1]);
                WriteEntry(output, missing, File.ReadAllBytes(_candidate));
                break;
            case Mutation.DuplicateEntry:
                WriteEntry(output, "README.md", [1]);
                break;
            case Mutation.CaseCollision:
                WriteEntry(output, "readme.md", [1]);
                break;
            case Mutation.AbsoluteEntry:
                WriteEntry(output, "/absolute.bin", [1]);
                break;
            case Mutation.TraversalEntry:
                WriteEntry(output, "../traversal.bin", [1]);
                break;
            case Mutation.BackslashEntry:
                WriteEntry(output, "bad\\entry.bin", [1]);
                break;
            case Mutation.DriveEntry:
                WriteEntry(output, "C:drive.bin", [1]);
                break;
            case Mutation.DirectoryEntry:
                WriteEntry(output, "directory/", []);
                break;
        }
    }

    private static void MutateNuspec(List<Entry> entries, Mutation mutation)
    {
        var entry = entries.Single(value => value.Name.EndsWith(".nuspec", StringComparison.Ordinal));
        var document = XDocument.Parse(Encoding.UTF8.GetString(entry.Bytes).TrimStart('\uFEFF'));
        var metadata = document.Root!.Elements().Single(element => element.Name.LocalName == "metadata");
        XElement Element(string name) => metadata.Elements().Single(element => element.Name.LocalName == name);
        if (mutation == Mutation.WrongId) Element("id").Value = "Wrong.Id";
        if (mutation == Mutation.WrongVersion) Element("version").Value = "0.0.0-wrong";
        if (mutation == Mutation.WrongReadme) Element("readme").Value = "wrong.md";
        if (mutation == Mutation.WrongLicense) Element("license").Value = "wrong.txt";
        if (mutation == Mutation.WrongIcon) Element("icon").Value = "wrong.png";
        if (mutation == Mutation.WrongDependency)
        {
            metadata.Descendants().First(element => element.Name.LocalName == "dependency").SetAttributeValue("version", "0.0.0-wrong");
        }
        if (mutation == Mutation.MissingMetadata) document.Root!.Elements().Single(element => element.Name.LocalName == "metadata").Remove();
        if (mutation == Mutation.MissingId) Element("id").Remove();
        if (mutation == Mutation.DuplicateId) metadata.Add(new XElement(metadata.Name.Namespace + "id", "RPF.PresentationCore"));
        if (mutation == Mutation.WrongLicenseType) Element("license").SetAttributeValue("type", "expression");
        if (mutation == Mutation.MissingGroupTfm) metadata.Descendants().First(element => element.Name.LocalName == "group").Attribute("targetFramework")!.Remove();
        if (mutation == Mutation.MissingDependencyId) metadata.Descendants().First(element => element.Name.LocalName == "dependency").Attribute("id")!.Remove();
        if (mutation == Mutation.WrongDependencyId) metadata.Descendants().First(element => element.Name.LocalName == "dependency").SetAttributeValue("id", "Wrong.Dependency");
        if (mutation == Mutation.MissingDependencyExclude) metadata.Descendants().First(element => element.Name.LocalName == "dependency").Attribute("exclude")!.Remove();

        entry.Bytes = Encoding.UTF8.GetBytes(document.ToString(SaveOptions.DisableFormatting));
    }

    private static byte[] ReadAll(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string name, byte[] bytes)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.NoCompression);
        entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var stream = entry.Open();
        stream.Write(bytes);
    }

    private static void Rename(List<Entry> entries, string oldName, string newName) => entries.Single(entry => entry.Name == oldName).Name = newName;
    private static void Replace(List<Entry> entries, string name, byte[] bytes) => entries.Single(entry => entry.Name == name).Bytes = bytes;
    private static string Escape(string value) => value.Replace("\t", "\\t", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    private static MethodDefinition Constructor(TypeDefinition type) => type.Methods.Single(method => method.Name == ".ctor");

    private static void AddCreate(ModuleDefinition module, TypeDefinition type)
    {
        var method = new MethodDefinition("Create", Mono.Cecil.MethodAttributes.Private | Mono.Cecil.MethodAttributes.Static, module.TypeSystem.Void);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        type.Methods.Add(method);
    }

    private static void RemoveCall(MethodDefinition method, string fragment)
    {
        var instruction = method.Body.Instructions.Single(value => value.Operand?.ToString()?.Contains(fragment, StringComparison.Ordinal) == true);
        method.Body.GetILProcessor().Remove(instruction);
    }

    private static void InsertCallBefore(MethodDefinition method, MethodReference call, string fragment)
    {
        var target = method.Body.Instructions.Single(value => value.Operand?.ToString()?.Contains(fragment, StringComparison.Ordinal) == true);
        method.Body.GetILProcessor().InsertBefore(target, Instruction.Create(OpCodes.Call, call));
    }

    private static void InsertEarlyStore(MethodDefinition constructor, TypeDefinition type)
    {
        var target = constructor.Body.Instructions.First(instruction => instruction.OpCode == OpCodes.Brtrue_S);
        var processor = constructor.Body.GetILProcessor();
        processor.InsertBefore(target, Instruction.Create(OpCodes.Ldarg_0));
        processor.InsertBefore(target, Instruction.Create(OpCodes.Ldarg_1));
        processor.InsertBefore(target, Instruction.Create(OpCodes.Stfld, type.Fields.Single(field => field.Name == "<Name>k__BackingField")));
    }

    private static void InsertNameTransform(MethodDefinition constructor, TypeDefinition type, MethodReference transform)
    {
        var store = constructor.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Stfld && ReferenceEquals(instruction.Operand, type.Fields.Single(field => field.Name == "<Name>k__BackingField")));
        constructor.Body.GetILProcessor().InsertBefore(store, Instruction.Create(OpCodes.Call, transform));
    }

    private static void NormalizeIdStore(MethodDefinition constructor, TypeDefinition type)
    {
        var store = constructor.Body.Instructions.Single(instruction => instruction.OpCode == OpCodes.Stfld && ReferenceEquals(instruction.Operand, type.Fields.Single(field => field.Name == "<Id>k__BackingField")));
        var value = store.Previous;
        value.OpCode = OpCodes.Ldc_I4_0;
        value.Operand = null;
    }

    private static void ChangeArgumentExceptionConstructor(ModuleDefinition module, MethodDefinition constructor)
    {
        var instruction = constructor.Body.Instructions.Single(value => value.OpCode == OpCodes.Newobj && value.Operand?.ToString()?.Contains("System.ArgumentException::.ctor", StringComparison.Ordinal) == true);
        instruction.Operand = module.ImportReference(typeof(ArgumentException).GetConstructor([typeof(string), typeof(string)])!);
        constructor.Body.GetILProcessor().InsertBefore(instruction, Instruction.Create(OpCodes.Ldnull));
    }

    private static void HardCodeExceptionMessage(MethodDefinition constructor)
    {
        var instruction = constructor.Body.Instructions.Single(value => value.Operand?.ToString()?.Contains("DataFormatResources::get_DataObject_EmptyFormatNotAllowed", StringComparison.Ordinal) == true);
        instruction.OpCode = OpCodes.Ldstr;
        instruction.Operand = "wrong";
    }

    private static void ReplaceGetter(TypeDefinition type)
    {
        var getter = type.Methods.Single(method => method.Name == "get_Name");
        getter.Body.Instructions.Clear();
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ldnull));
        getter.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
    }

    private static void AddHelperMethod(ModuleDefinition module)
    {
        var helper = module.Types.Single(type => type.FullName == "System.Windows.DataFormatResources");
        var method = new MethodDefinition("Extra", Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.Static, module.TypeSystem.Void);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        helper.Methods.Add(method);
    }

    private static void AddToString(ModuleDefinition module, TypeDefinition type)
    {
        var method = new MethodDefinition(nameof(ToString), Mono.Cecil.MethodAttributes.Public | Mono.Cecil.MethodAttributes.HideBySig | Mono.Cecil.MethodAttributes.Virtual, module.TypeSystem.String);
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldstr, "wrong"));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        type.Methods.Add(method);
    }

    private sealed class Entry(string name, byte[] bytes)
    {
        public string Name { get; set; } = name;
        public byte[] Bytes { get; set; } = bytes;
    }

    private enum Mutation
    {
        MissingEntry,
        ExtraEntry,
        DuplicateEntry,
        CaseCollision,
        AbsoluteEntry,
        TraversalEntry,
        BackslashEntry,
        DriveEntry,
        DirectoryEntry,
        WrongTfm,
        WrongCulture,
        WrongResource,
        WrongId,
        WrongVersion,
        WrongDependency,
        WrongReadme,
        WrongLicense,
        WrongIcon,
        MissingMetadata,
        MissingId,
        DuplicateId,
        WrongLicenseType,
        MissingGroupTfm,
        MissingDependencyId,
        WrongDependencyId,
        MissingDependencyExclude,
        SymbolEntry,
        SourceProfileDrift,
    }
}
