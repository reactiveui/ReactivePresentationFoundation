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
    internal const string CallerName = "ThemeGenuineCaller";
    internal static readonly IReadOnlyDictionary<string, string> ReferenceHashes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["PresentationFramework.Aero"] = "8335f332ce0c245563f5f4beebf612d7f8211b9ffaff5747b04b4d8af1e9a438",
        ["PresentationFramework.Aero2"] = "836569514b1761dd558f3f69642f4012af3ff045bec73f59f9883402e7975330",
        ["PresentationFramework.AeroLite"] = "932537ea5ab262230110ae00b7a4fe7839eace8f60ac1712441f5fdac01b7c8d",
        ["PresentationFramework.Classic"] = "76ff0e920e7339f39f8a7920b2058722db414677d9ba921805e53a258d009b82",
        ["PresentationFramework.Luna"] = "8e2529f6638459944bdd4809aafa826aeb79c8ab36cf0e583208f6700bf78973",
        ["PresentationFramework.Royale"] = "a537046ac2e3004fbbd67346de671d6c44de167bff5e8a4e2d236a1e87a24e62",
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
            !Directory.EnumerateFileSystemEntries(directories[0]!).Select(Path.GetFullPath)
                .Order(StringComparer.Ordinal).SequenceEqual(expected))
            throw new InvalidDataException("Isolated directory must contain exactly its pinned DLLs.");
    }
    internal static Assembly Bcl(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.IndexOfAny(['/', '\\']) >= 0)
            throw new FileLoadException("Invalid dependency name.");
        if (WpfName(name.Name))
            throw new FileLoadException("WPF dependencies cannot be delegated to Default: " + name);
        var path = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), name.Name + ".dll"));
        if (!File.Exists(path) || AssemblyName.GetAssemblyName(path).FullName != name.FullName)
            throw new FileLoadException("Dependency outside exact active-runtime identities: " + name);
        var pin = Capture(path);
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Verify(pin, assembly, AssemblyLoadContext.Default); Delegated.Add(pin); return assembly;
    }
    private static bool WpfName(string? name) => name is not null &&
        (name == "WindowsBase" || name == "PresentationCore" ||
         name.StartsWith("PresentationFramework", StringComparison.Ordinal) ||
         name.StartsWith("UIAutomation", StringComparison.Ordinal) ||
         name == "ReachFramework" || name == "System.Printing" || name == "System.Xaml");
    private static bool OwnedName(string? name) => name == CallerName || name is not null && ReferenceHashes.ContainsKey(name);

    private static int Main(string[] args)
    {
        var opened = new List<Metadata>();
        try
        {
            if (args.Length != 3)
                throw new ArgumentException("Use Host.dll ROOT_INPUTS_JSON ROOT_INPUTS_SHA256 NEW_OUTPUT_DIRECTORY");
            if (Environment.Version.ToString() != "10.0.13" || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
                throw new InvalidOperationException("Requires runtime exactly 10.0.13 and COMPlus_ReadyToRun=0.");
            var inputPin = new Pin(Path.GetFullPath(args[0]), args[1]); CheckPin(inputPin);
            var inputs = JsonSerializer.Deserialize<Inputs>(File.ReadAllBytes(inputPin.Path),
                new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
                ?? throw new InvalidDataException("Missing inputs.");
            if (inputs.Owners.Length != 6 ||
                !inputs.Owners.Select(o => o.Name).Order(StringComparer.Ordinal)
                    .SequenceEqual(ReferenceHashes.Keys.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exactly six distinct known owner inputs required.");
            var pins = inputs.SourcePins.Concat(inputs.Owners.SelectMany(o => new[] { o.GenuineReference, o.Candidate }))
                .Concat([inputs.Caller, inputPin]).ToArray();
            foreach (var pin in pins) CheckPin(pin);
            string[] sourceNames = ["caller/Caller.cs", "caller/Caller.csproj", "host/Host.csproj", "host/Metadata.cs", "host/Program.cs"];
            if (inputs.SourcePins.Length != sourceNames.Length ||
                sourceNames.Any(n => inputs.SourcePins.Count(p => p.Path.EndsWith("/" + n, StringComparison.Ordinal)) != 1))
                throw new InvalidDataException("Pin the exact five compiled source/project files.");
            foreach (var owner in inputs.Owners)
            {
                if (owner.GenuineReference.Sha256.ToLowerInvariant() != ReferenceHashes[owner.Name] ||
                    Path.GetFileName(owner.GenuineReference.Path) != owner.Name + ".dll" ||
                    Path.GetFileName(owner.Candidate.Path) != owner.Name + ".dll")
                    throw new InvalidDataException("Wrong genuine authority or candidate filename: " + owner.Name);
            }
            if (Path.GetFileName(inputs.Caller.Path) != CallerName + ".dll")
                throw new InvalidDataException("Wrong caller filename.");
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(inputs.Owners.Select(o => o.Candidate.Path));
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => OwnedName(a.GetName().Name)))
                throw new InvalidDataException("A caller or owned assembly was loaded before the guarded ALC.");
            if (AssemblyLoadContext.Default.Assemblies.Any(a => WpfName(a.GetName().Name)))
                throw new InvalidDataException("A WPF assembly was already present in Default.");
            var output = Path.GetFullPath(args[2]);
            if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Fresh output directory required.");
            Directory.CreateDirectory(output);
            var candidates = inputs.Owners.ToDictionary(o => o.Name, o => Capture(o.Candidate.Path), StringComparer.Ordinal);
            var callerPin = Capture(inputs.Caller.Path);
            var references = new Dictionary<string, Metadata>(StringComparer.Ordinal);
            var comparisons = new List<object>();
            var mismatches = new List<string>();
            foreach (var owner in inputs.Owners)
            {
                var reference = new Metadata(owner.GenuineReference.Path); opened.Add(reference);
                var candidate = new Metadata(owner.Candidate.Path); opened.Add(candidate);
                references.Add(owner.Name, reference);
                var expectedIdentity = owner.Name + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
                if (reference.Identity != expectedIdentity || candidate.Identity != reference.Identity ||
                    reference.PublicKey.Length == 0 || candidate.PublicKey != reference.PublicKey)
                    throw new InvalidDataException("Exact owner identity and genuine full public key required: " + owner.Name);
                var referenceRaw = reference.Contracts(false); var candidateRaw = candidate.Contracts(true);
                File.WriteAllText(Path.Combine(output, owner.Name + ".genuine-reference.raw.json"), referenceRaw);
                File.WriteAllText(Path.Combine(output, owner.Name + ".candidate.raw.json"), candidateRaw);
                var referenceTypes = JsonNode.Parse(referenceRaw)!.AsArray();
                var candidateTypes = JsonNode.Parse(candidateRaw)!.AsArray();
                foreach (var type in referenceTypes)
                {
                    var name = type!["name"]!.GetValue<string>();
                    var other = candidateTypes.Single(t => t!["name"]!.GetValue<string>() == name);
                    if (type.ToJsonString() != other!.ToJsonString()) mismatches.Add(name);
                }
                var literalMatches = reference.LiteralContract() == candidate.LiteralContract();
                comparisons.Add(new { owner = owner.Name, literalAndBackingFieldContractPassed = literalMatches,
                    rawReferenceMetadataMatches = referenceRaw == candidateRaw });
                if (!literalMatches) throw new InvalidDataException("Genuine-reference literal/backing/field contract mismatch: " + owner.Name);
            }
            var callerMetadata = new Metadata(inputs.Caller.Path); opened.Add(callerMetadata);
            if (new AssemblyName(callerMetadata.Identity).Name != CallerName)
                throw new InvalidDataException("Wrong physical caller assembly name.");
            File.WriteAllText(Path.Combine(output, "caller.assemblyref-signatures.json"), callerMetadata.CallerContract(references));
            // Raw differences remain failures of exact REF parity, independently of the typed-binding gate.
            File.WriteAllText(Path.Combine(output, "raw-reference-comparison.json"), JsonSerializer.Serialize(new
            {
                passed = mismatches.Count == 0, mismatchedTypes = mismatches,
                comparison = "Exact selected raw REF/candidate contracts, including all attributes and type flags; no normalization",
                runtimeMetadataParityEvaluated = false,
                boundary = "Reference metadata is compilation authority. Exact genuine runtime metadata is a separate root-owned gate."
            }, new JsonSerializerOptions { WriteIndented = true }));
            if (mismatches.Count != 0)
                throw new InvalidDataException("Exact genuine REF metadata mismatch: " + string.Join("; ", mismatches));
            var context = new GuardedContext(candidates, callerPin);
            var caller = context.LoadFromAssemblyPath(callerPin.Path); Verify(callerPin, caller, context);
            var run = caller.GetType("EnumExercise", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
            var raw = (string)run.Invoke(null, null)!;
            File.WriteAllText(Path.Combine(output, "runtime.observations.json"), raw);
            var observations = JsonNode.Parse(raw)!;
            var seenOwners = observations["owners"]!.AsArray();
            var seenEnums = observations["observations"]!.AsArray();
            if (seenOwners.Count != 6 || seenEnums.Count != 7 ||
                seenEnums.Sum(t => t!["members"]!.AsArray().Count) != 51 ||
                context.Assemblies.Count() != 7 || NativeDenied != 0)
                throw new InvalidDataException("Runtime owner/enum/closure/native postcondition failed.");
            foreach (var pair in candidates)
            {
                var assembly = context.Assemblies.Single(a => a.GetName().Name == pair.Key);
                Verify(pair.Value, assembly, context);
                var seen = seenOwners.Single(o => o!["identity"]!.GetValue<string>() == pair.Value.Identity)!;
                if (Path.GetFullPath(seen["path"]!.GetValue<string>()) != pair.Value.Path ||
                    seen["mvid"]!.GetValue<Guid>() != pair.Value.Mvid)
                    throw new InvalidDataException("Runtime owner observation mismatch: " + pair.Key);
                var expectedEnums = Metadata.Types[pair.Key].Order(StringComparer.Ordinal);
                if (!seenEnums.Where(t => t!["owner"]!.GetValue<string>() == pair.Value.Identity)
                    .Select(t => t!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(expectedEnums))
                    throw new InvalidDataException("Runtime enum ownership mismatch: " + pair.Key);
                if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == pair.Key && a != assembly))
                    throw new InvalidDataException("Duplicate owned assembly: " + pair.Key);
            }
            Verify(callerPin, caller, context);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == CallerName && a != caller))
                throw new InvalidDataException("Duplicate caller assembly.");
            if (AssemblyLoadContext.Default.Assemblies.Any(a => WpfName(a.GetName().Name)))
                throw new InvalidDataException("WPF assembly escaped into Default.");
            foreach (var pin in Delegated)
                Verify(pin, AssemblyLoadContext.Default.Assemblies.Single(a => a.FullName == pin.Identity), AssemblyLoadContext.Default);
            foreach (var pin in pins) CheckPin(pin);
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(inputs.Owners.Select(o => o.Candidate.Path));
            var report = new
            {
                apiTypedBindingPassed = true,
                scope = "7 genuine-reference-compiled typed enum signatures, 51 literals, parsing and roundtrips across six physical owners; bounded managed-only evidence",
                runtime = Environment.Version.ToString(), readyToRun = "0", enumCount = 7, literalCount = 51, ownerCount = 6,
                nativeDenied = NativeDenied, ownerComparisons = comparisons,
                rawReferenceMetadataMatches = mismatches.Count == 0, rawReferenceMismatchedTypes = mismatches,
                runtimeMetadataParityEvaluated = false,
                runtimeMetadataBoundary = "Not evaluated here. Genuine runtime raw metadata parity remains the separate root-owned seven-theme-enum gate retained at v3410; this report neither reruns nor replaces it.",
                backendBoundary = "No Windows theme rendering, WPF native interop or native backend behavior is exercised or claimed.",
                caller = callerPin, candidates, genuineReferences = inputs.Owners.Select(o => new { o.Name, o.GenuineReference }).ToArray(),
                delegatedBcl = Delegated,
                loaded = context.Assemblies.Select(a => new { a.FullName, a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray()
            };
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(output, "report.json"), json); Console.WriteLine(json); return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new { apiTypedBindingPassed = false, error = ex.ToString() })); return 2;
        }
        finally { foreach (var metadata in opened) metadata.Dispose(); }
    }
}

internal sealed class GuardedContext(IReadOnlyDictionary<string, Physical> owners, Physical caller) : AssemblyLoadContext(isCollectible: false)
{
    protected override Assembly Load(AssemblyName name)
    {
        var pin = name.Name == Program.CallerName ? caller :
            name.Name is not null && owners.TryGetValue(name.Name, out var owner) ? owner : null;
        if (pin is null) return Program.Bcl(name);
        if (name.FullName != pin.Identity) throw new FileLoadException("Requested owner identity differs: " + name);
        Program.Verify(pin); var assembly = LoadFromAssemblyPath(pin.Path); Program.Verify(pin, assembly, this); return assembly;
    }
    protected override IntPtr LoadUnmanagedDll(string name)
    {
        Interlocked.Increment(ref Program.NativeDenied);
        throw new DllNotFoundException("Native calls forbidden: " + name);
    }
}

