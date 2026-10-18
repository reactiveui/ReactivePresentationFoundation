// SPDX-License-Identifier: MIT
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal sealed record Pin(string Path, string Sha256);
internal sealed record OwnerInput(string Name, Pin GenuineReference, Pin Candidate);
internal sealed record Inputs(OwnerInput[] Owners, Pin Caller, Pin[] SourcePins);
internal sealed record Physical(string Path, string Sha256, string Identity, Guid Mvid);

internal static class Program
{
    internal const string CallerName = "UiaGenuineInterfaceCaller";
    internal static readonly IReadOnlyDictionary<string, string> ReferenceHashes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["WindowsBase"] = "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c",
        ["UIAutomationTypes"] = "a57e6ec661984668630c3727c008802c454c79b72dec230ce6b9a6958c9d21a8",
        ["UIAutomationProvider"] = "cc0b214735435898e5da44dc994f32ce87b081cefc309542dbb20a717011be9c",
    };
    internal static int NativeDenied;
    internal static readonly List<Physical> Delegated = [];
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static Guid Mvid(string path)
    {
        using var stream = File.OpenRead(path); using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid);
    }
    internal static Physical Capture(string path) =>
        new(Path.GetFullPath(path), Hash(path), AssemblyName.GetAssemblyName(path).FullName!, Mvid(path));
    internal static void Verify(Physical pin, Assembly? assembly = null, AssemblyLoadContext? context = null)
    {
        if (Capture(pin.Path) != pin || assembly is not null &&
            (AssemblyLoadContext.GetLoadContext(assembly) != context || assembly.FullName != pin.Identity ||
             Path.GetFullPath(assembly.Location) != pin.Path || assembly.ManifestModule.ModuleVersionId != pin.Mvid))
            throw new FileLoadException("Physical identity/hash/MVID/path/context mismatch: " + pin.Path);
    }
    private static void CheckPin(Pin pin)
    {
        if (!Path.IsPathFullyQualified(pin.Path) || pin.Sha256.Length != 64 || pin.Sha256.Any(c => !Uri.IsHexDigit(c)) ||
            Hash(pin.Path) != pin.Sha256.ToLowerInvariant())
            throw new InvalidDataException("Pin mismatch: " + pin.Path);
    }
    private static void ExactDirectory(IEnumerable<string> files)
    {
        var expected = files.Select(Path.GetFullPath).Order(StringComparer.Ordinal).ToArray();
        var directories = expected.Select(Path.GetDirectoryName).Distinct(StringComparer.Ordinal).ToArray();
        if (expected.Length == 0 || directories.Length != 1 ||
            !Directory.EnumerateFileSystemEntries(directories[0]!).Select(Path.GetFullPath).Order(StringComparer.Ordinal).SequenceEqual(expected))
            throw new InvalidDataException("Isolated directory must contain exactly its pinned DLLs.");
    }
    private static bool WpfName(string? name) => name is not null &&
        (ReferenceHashes.ContainsKey(name) || name.StartsWith("UIAutomation", StringComparison.Ordinal) ||
         name.StartsWith("Presentation", StringComparison.Ordinal) || name is "ReachFramework" or "System.Printing" or "DirectWriteForwarder" or "PenImc" or "wpfgfx_cor3");
    internal static Assembly Bcl(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.IndexOfAny(['/', '\\']) >= 0 || WpfName(name.Name) || name.Name == CallerName)
            throw new FileLoadException("Default WPF/caller delegation forbidden: " + name);
        var path = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), name.Name + ".dll"));
        if (!File.Exists(path) || AssemblyName.GetAssemblyName(path).FullName != name.FullName)
            throw new FileLoadException("Dependency outside exact active-runtime identities: " + name);
        var pin = Capture(path);
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Verify(pin, assembly, AssemblyLoadContext.Default); Delegated.Add(pin); return assembly;
    }
    private static void CheckNoDefaultWpf()
    {
        if (AssemblyLoadContext.Default.Assemblies.Any(a => WpfName(a.GetName().Name) || a.GetName().Name == CallerName))
            throw new InvalidDataException("Default context contains a WPF/caller assembly.");
    }
    private static int Main(string[] args)
    {
        var opened = new List<Metadata>();
        try
        {
            if (args.Length != 3) throw new ArgumentException("Use Host.dll ROOT_INPUTS_JSON ROOT_INPUTS_SHA256 NEW_OUTPUT_DIRECTORY");
            if (Environment.Version.ToString() != "10.0.13" || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
                throw new InvalidOperationException("Requires runtime exactly 10.0.13 and COMPlus_ReadyToRun=0.");
            var inputPin = new Pin(Path.GetFullPath(args[0]), args[1]); CheckPin(inputPin);
            var inputs = JsonSerializer.Deserialize<Inputs>(File.ReadAllBytes(inputPin.Path),
                new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
                ?? throw new InvalidDataException("Missing inputs.");
            if (inputs.Owners.Length != 3 || !inputs.Owners.Select(o => o.Name).Order(StringComparer.Ordinal).SequenceEqual(ReferenceHashes.Keys.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exactly three distinct known owner inputs required.");
            var pins = inputs.SourcePins.Concat(inputs.Owners.SelectMany(o => new[] { o.GenuineReference, o.Candidate })).Concat([inputs.Caller, inputPin]).ToArray();
            foreach (var pin in pins) CheckPin(pin);
            string[] sourceNames = ["caller/Caller.cs", "caller/Caller.csproj", "host/Host.csproj", "host/Metadata.cs", "host/Program.cs"];
            if (inputs.SourcePins.Length != sourceNames.Length || sourceNames.Any(n => inputs.SourcePins.Count(p => p.Path.EndsWith("/" + n, StringComparison.Ordinal)) != 1))
                throw new InvalidDataException("Pin the exact five compiled source/project files.");
            foreach (var owner in inputs.Owners)
                if (owner.GenuineReference.Sha256.ToLowerInvariant() != ReferenceHashes[owner.Name] || Path.GetFileName(owner.GenuineReference.Path) != owner.Name + ".dll" ||
                    Path.GetFileName(owner.Candidate.Path) != owner.Name + ".dll" || Path.GetFullPath(owner.Candidate.Path) == Path.GetFullPath(owner.GenuineReference.Path))
                    throw new InvalidDataException("Wrong genuine authority or candidate filename/path: " + owner.Name);
            if (Path.GetFileName(inputs.Caller.Path) != CallerName + ".dll") throw new InvalidDataException("Wrong caller filename.");
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(inputs.Owners.Select(o => o.Candidate.Path));
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => WpfName(a.GetName().Name) || a.GetName().Name == CallerName))
                throw new InvalidDataException("A caller or WPF assembly was loaded before the guarded ALC.");
            var output = Path.GetFullPath(args[2]);
            if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Fresh output directory required.");
            Directory.CreateDirectory(output);
            var candidates = inputs.Owners.ToDictionary(o => o.Name, o => Capture(o.Candidate.Path), StringComparer.Ordinal);
            var callerPin = Capture(inputs.Caller.Path);
            var references = new Dictionary<string, Metadata>(StringComparer.Ordinal);
            var comparisons = new List<object>(); var mismatches = new List<string>();
            foreach (var owner in inputs.Owners)
            {
                var reference = new Metadata(owner.GenuineReference.Path); opened.Add(reference);
                var candidate = new Metadata(owner.Candidate.Path); opened.Add(candidate); references.Add(owner.Name, reference);
                var expectedIdentity = owner.Name + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
                if (reference.Identity != expectedIdentity || candidate.Identity != reference.Identity || reference.PublicKey.Length == 0 || candidate.PublicKey != reference.PublicKey)
                    throw new InvalidDataException("Exact identity and genuine full public key required: " + owner.Name);
                if (owner.Name == "WindowsBase") { reference.RequirePhysicalGeometry(); candidate.RequirePhysicalGeometry(); continue; }
                var referenceRaw = reference.RawContract(); var candidateRaw = candidate.RawContract();
                File.WriteAllText(Path.Combine(output, owner.Name + ".genuine-reference.raw.json"), referenceRaw);
                File.WriteAllText(Path.Combine(output, owner.Name + ".candidate.raw.json"), candidateRaw);
                var expected = JsonNode.Parse(referenceRaw)!.AsArray(); var actual = JsonNode.Parse(candidateRaw)!.AsArray();
                foreach (var type in expected)
                {
                    var name = type!["name"]!.GetValue<string>(); var other = actual.Single(t => t!["name"]!.GetValue<string>() == name);
                    if (type.ToJsonString() != other!.ToJsonString()) mismatches.Add(name);
                }
                var abiMatches = reference.AbiContract() == candidate.AbiContract();
                comparisons.Add(new { owner = owner.Name, interfaceAbiMatches = abiMatches, rawReferenceMetadataMatches = referenceRaw == candidateRaw });
                if (!abiMatches) throw new InvalidDataException("Exact genuine interface callable ABI mismatch: " + owner.Name);
            }
            var callerMetadata = new Metadata(inputs.Caller.Path); opened.Add(callerMetadata);
            File.WriteAllText(Path.Combine(output, "caller.assemblyref-signatures-callsites.json"), callerMetadata.CallerContract(references));
            File.WriteAllText(Path.Combine(output, "raw-reference-comparison.json"), JsonSerializer.Serialize(new
            {
                passed = mismatches.Count == 0, mismatchedTypes = mismatches,
                comparison = "Selected exact raw REF/candidate contracts, including method order, parameters, attributes and explicit marshaling; no normalization",
                runtimeMetadataParityEvaluated = false,
                boundary = "Callable ABI admission is separate from exact REF and genuine runtime metadata parity."
            }, new JsonSerializerOptions { WriteIndented = true }));
            var context = new GuardedContext(candidates, callerPin);
            foreach (var pair in candidates)
            { var assembly = context.LoadFromAssemblyPath(pair.Value.Path); Verify(pair.Value, assembly, context); }
            var caller = context.LoadFromAssemblyPath(callerPin.Path); Verify(callerPin, caller, context);
            // Resolve every genuine-compiled callvirt MemberRef against the physical candidates without dispatching it.
            var bindings = callerMetadata.BindingTargets.Select(target =>
            {
                var method = caller.ManifestModule.ResolveMethod(target.Token) as MethodInfo
                    ?? throw new InvalidDataException("MemberRef did not resolve to MethodInfo.");
                if (method.DeclaringType?.AssemblyQualifiedName != target.DeclaringType || method.Name != target.Name || !method.IsAbstract || !method.IsVirtual || method.IsStatic)
                    throw new InvalidDataException("Resolved interface member differs from genuine caller token.");
                var assembly = method.DeclaringType.Assembly;
                Verify(candidates[assembly.GetName().Name!], assembly, context);
                return new { token = target.Token, declaringType = method.DeclaringType.AssemblyQualifiedName, method.Name, owner = assembly.FullName,
                    path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId };
            }).ToArray();
            if (bindings.Length != 110) throw new InvalidDataException("All 110 genuine callvirt MemberRefs must resolve.");
            File.WriteAllText(Path.Combine(output, "runtime.member-bindings.json"), JsonSerializer.Serialize(bindings, new JsonSerializerOptions { WriteIndented = true }));
            var run = caller.GetType("InterfaceExercise", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
            var raw = (string)run.Invoke(null, null)!; File.WriteAllText(Path.Combine(output, "runtime.observations.json"), raw);
            var observations = JsonNode.Parse(raw)!;
            var seenOwners = observations["owners"]!.AsArray(); var seenTypes = observations["observations"]!.AsArray();
            if (seenOwners.Count != 2 || seenTypes.Count != 27 || context.Assemblies.Count() != 4 || NativeDenied != 0)
                throw new InvalidDataException("Runtime owner/interface/closure/native postcondition failed.");
            foreach (var pair in candidates)
            {
                var assembly = context.Assemblies.Single(a => a.GetName().Name == pair.Key); Verify(pair.Value, assembly, context);
                if (pair.Key != "WindowsBase")
                {
                    var seen = seenOwners.Single(o => o!["identity"]!.GetValue<string>() == pair.Value.Identity)!;
                    if (Path.GetFullPath(seen["path"]!.GetValue<string>()) != pair.Value.Path || seen["mvid"]!.GetValue<Guid>() != pair.Value.Mvid)
                        throw new InvalidDataException("Runtime physical owner observation mismatch: " + pair.Key);
                    if (!seenTypes.Where(t => t!["owner"]!.GetValue<string>() == pair.Value.Identity).Select(t => t!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal)
                        .SequenceEqual(Metadata.Types[pair.Key].Order(StringComparer.Ordinal)))
                        throw new InvalidDataException("Runtime physical interface ownership differs: " + pair.Key);
                }
                if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == pair.Key && a != assembly))
                    throw new InvalidDataException("Duplicate owned assembly: " + pair.Key);
            }
            Verify(callerPin, caller, context);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == CallerName && a != caller)) throw new InvalidDataException("Duplicate caller.");
            foreach (var pin in Delegated) Verify(pin, AssemblyLoadContext.Default.Assemblies.Single(a => a.FullName == pin.Identity), AssemblyLoadContext.Default);
            foreach (var pin in pins) CheckPin(pin);
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(inputs.Owners.Select(o => o.Candidate.Path)); CheckNoDefaultWpf();
            var report = new
            {
                callableInterfaceAbiPassed = true, runtime = Environment.Version.ToString(), readyToRun = "0",
                interfaceCount = 27, interfaceOwnerCount = 2, physicalCandidateCount = 3, abstractClrMethods = 110, ordinaryMethods = 65, getters = 45,
                resolvedMemberRefs = bindings.Length, nativeDenied = NativeDenied, defaultWpfAssemblyCount = 0,
                ownerComparisons = comparisons, rawReferenceMetadataMatches = mismatches.Count == 0, rawReferenceMismatchedTypes = mismatches,
                runtimeMetadataParityEvaluated = false,
                backendBoundary = "No provider methods/getters are dispatched; no implementation, COM activation, accessibility tree, Windows or native backend behavior is exercised or claimed.",
                caller = callerPin, candidates, genuineReferences = inputs.Owners.Select(o => new { o.Name, o.GenuineReference }).ToArray(), delegatedBcl = Delegated,
                loaded = context.Assemblies.Select(a => new { a.FullName, a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray()
            };
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(output, "report.json"), json); Console.WriteLine(json); return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new { callableInterfaceAbiPassed = false, error = ex.ToString() })); return 2;
        }
        finally { foreach (var metadata in opened) metadata.Dispose(); }
    }
}

internal sealed class GuardedContext(IReadOnlyDictionary<string, Physical> owners, Physical caller) : AssemblyLoadContext(isCollectible: false)
{
    protected override Assembly Load(AssemblyName name)
    {
        var pin = name.Name == Program.CallerName ? caller : name.Name is not null && owners.TryGetValue(name.Name, out var owner) ? owner : null;
        if (pin is null) return Program.Bcl(name);
        if (name.FullName != pin.Identity) throw new FileLoadException("Requested owner identity differs: " + name);
        Program.Verify(pin); var assembly = LoadFromAssemblyPath(pin.Path); Program.Verify(pin, assembly, this); return assembly;
    }
    protected override IntPtr LoadUnmanagedDll(string name)
    {
        Interlocked.Increment(ref Program.NativeDenied); throw new DllNotFoundException("Native calls forbidden: " + name);
    }
}
