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
internal sealed record Physical(string Path, string Sha256, string Identity, Guid Mvid);
internal sealed record OwnerInput(string Name, Physical GenuineReference, Physical Candidate);
internal sealed record SupportInput(Physical Candidate, Physical? GenuineReference);
internal sealed record Inputs(OwnerInput[] Owners, SupportInput[] SupportClosure, Physical Caller, Physical Host, Pin[] SourcePins);

internal static class Program
{
    internal const string CallerName = "BclEventPayloadReferenceCaller";
    internal static readonly IReadOnlyDictionary<string, string> ReferenceHashes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["PresentationFramework"] = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8",
        ["ReachFramework"] = "e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482",
    };
    internal static int GuardedAlcNativeRequestsObserved;
    private static readonly IReadOnlyDictionary<string, string> SupportReferenceHashes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["WindowsBase"] = "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c",
        ["PresentationCore"] = "bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5",
        ["System.Xaml"] = "84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f",
        ["System.Windows.Input.Manipulations"] = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55",
    };
    internal static readonly List<Physical> Delegated = [];
    internal static readonly Dictionary<string, Physical> RuntimePins = new(StringComparer.Ordinal);
    private static readonly HashSet<string> ProtectedNames = new(StringComparer.Ordinal) { CallerName };
    private static readonly Dictionary<string, Snapshot> Snapshots = new(StringComparer.Ordinal);
    internal sealed class Snapshot
    {
        private readonly byte[] bytes;
        internal readonly Pin Pin;
        internal Snapshot(Pin pin)
        {
            CanonicalPath(pin.Path);
            bytes = File.ReadAllBytes(pin.Path);
            if (pin.Sha256.Length != 64 || pin.Sha256.Any(c => c is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')) ||
                Convert.ToHexStringLower(SHA256.HashData(bytes)) != pin.Sha256)
                throw new InvalidDataException("Canonical lowercase SHA-256 file pin mismatch: " + pin.Path);
            Pin = pin;
        }
        internal Snapshot(string path)
        {
            CanonicalPath(path); bytes = File.ReadAllBytes(path);
            Pin = new(path, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
        // No writable buffer is exposed; metadata and execution consume this exact capture.
        internal Stream Open() => new MemoryStream(bytes, writable: false);
        internal Physical Physical()
        {
            using var stream = Open(); using var pe = new PEReader(stream); var reader = pe.GetMetadataReader();
            return new(Pin.Path, Pin.Sha256, Metadata.AssemblyIdentity(reader), reader.GetGuid(reader.GetModuleDefinition().Mvid));
        }
        internal string PublicKey()
        {
            using var stream = Open(); using var pe = new PEReader(stream); var reader = pe.GetMetadataReader();
            return Convert.ToHexString(reader.GetBlobBytes(reader.GetAssemblyDefinition().PublicKey));
        }
    }
    private static void CanonicalPath(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFullPath(path) != path)
            throw new InvalidDataException("Canonical absolute path required: " + path);
        for (string? part = path; part is not null; part = Path.GetDirectoryName(part))
            if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Reparse point in input path: " + part);
    }
    internal static Snapshot Captured(Pin pin)
    {
        if (!Snapshots.TryGetValue(pin.Path, out var snapshot)) Snapshots.Add(pin.Path, snapshot = new Snapshot(pin));
        if (snapshot.Pin != pin) throw new InvalidDataException("Conflicting pins for one input path: " + pin.Path);
        return snapshot;
    }
    internal static Snapshot Captured(Physical pin) => Captured(new Pin(pin.Path, pin.Sha256));
    private static void CheckPin(Pin pin) => _ = Captured(pin);
    // Retained-path postchecks are evidence only; executed bytes never reopen these paths.
    internal static void CheckRetained(Pin pin)
    {
        CanonicalPath(pin.Path);
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pin.Path))) != pin.Sha256)
            throw new InvalidDataException("Retained input changed: " + pin.Path);
    }
    internal static void Verify(Physical pin, Assembly? assembly = null, AssemblyLoadContext? context = null, bool streamLoaded = true)
    {
        var snapshot = Captured(pin);
        if (assembly is not null && !streamLoaded) CheckRetained(new(pin.Path, pin.Sha256));
        if (pin.Mvid == Guid.Empty || snapshot.Physical() != pin || assembly is not null &&
            (AssemblyLoadContext.GetLoadContext(assembly) != context || assembly.FullName != pin.Identity ||
             (streamLoaded ? assembly.Location != "" : Path.GetFullPath(assembly.Location) != pin.Path) ||
             assembly.ManifestModule.ModuleVersionId != pin.Mvid || Convert.ToHexString(assembly.GetName().GetPublicKey() ?? []) != snapshot.PublicKey()))
            throw new FileLoadException("Captured bytes/full identity/MVID/full key/runtime location/context mismatch: " + pin.Path);
    }
    private static void ExactDirectory(IEnumerable<string> files)
    {
        var expected = files.Select(Path.GetFullPath).Order(StringComparer.Ordinal).ToArray();
        var directories = expected.Select(Path.GetDirectoryName).Distinct(StringComparer.Ordinal).ToArray();
        if (expected.Length == 0 || directories.Length != 1 || expected.Distinct(StringComparer.Ordinal).Count() != expected.Length ||
            !Directory.EnumerateFileSystemEntries(directories[0]!).Select(Path.GetFullPath).Order(StringComparer.Ordinal).SequenceEqual(expected))
            throw new InvalidDataException("Isolated directory must contain exactly its pinned DLLs.");
    }
    internal static bool WpfName(string? name) => name is not null &&
        (ReferenceHashes.ContainsKey(name) || name.StartsWith("UIAutomation", StringComparison.Ordinal) ||
         name.StartsWith("Presentation", StringComparison.Ordinal) || name is "WindowsBase" or "ReachFramework" or "System.Xaml" or "System.Printing" or "System.Windows.Input.Manipulations" or "WindowsFormsIntegration" or "DirectWriteForwarder" or "PenImc" or "wpfgfx_cor3");
    internal static Assembly Bcl(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.IndexOfAny(['/', '\\']) >= 0 || WpfName(name.Name) || ProtectedNames.Contains(name.Name))
            throw new FileLoadException("Default WPF/caller/support delegation forbidden: " + name);
        var path = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), name.Name + ".dll"));
        if (!RuntimePins.TryGetValue(path, out var pin) || pin.Identity != name.FullName)
            throw new FileLoadException("Dependency outside exact active-runtime identities: " + name);
        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Verify(pin, assembly, AssemblyLoadContext.Default, streamLoaded: false); lock (Delegated) Delegated.Add(pin); return assembly;
    }
    private static void CheckNoDefaultOwned()
    {
        if (AssemblyLoadContext.Default.Assemblies.Any(a => WpfName(a.GetName().Name) || ProtectedNames.Contains(a.GetName().Name!)))
            throw new InvalidDataException("Default context contains a WPF/caller/support assembly.");
    }
    private static int Main(string[] args)
    {
        var opened = new List<Metadata>(); string? output = null; LoadAudit? audit = null;
        try
        {
            if (args.Length != 3) throw new ArgumentException("Use Host.dll ROOT_INPUTS_JSON ROOT_INPUTS_SHA256 NEW_OUTPUT_DIRECTORY");
            if (Environment.Version.ToString() != "10.0.13" || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
                throw new InvalidOperationException("Requires runtime exactly 10.0.13 and COMPlus_ReadyToRun=0.");
            var inputPin = new Pin(Path.GetFullPath(args[0]), args[1]); CheckPin(inputPin);
            using var manifestStream = Captured(inputPin).Open();
            var inputs = JsonSerializer.Deserialize<Inputs>(manifestStream,
                new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
                ?? throw new InvalidDataException("Missing inputs.");
            if (inputs.Owners.Length != 2 || !inputs.Owners.Select(o => o.Name).Order(StringComparer.Ordinal).SequenceEqual(ReferenceHashes.Keys.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exactly two distinct PF/Reach owner inputs required.");
            string[] sourceNames = ["caller/Caller.cs", "caller/Caller.csproj", "host/Host.csproj", "host/Metadata.cs", "host/Program.cs", "prepare/Prepare.csproj", "prepare/Program.cs"];
            if (inputs.SourcePins.Length != sourceNames.Length || sourceNames.Any(n => inputs.SourcePins.Count(p => p.Path.EndsWith("/" + n, StringComparison.Ordinal)) != 1))
                throw new InvalidDataException("Pin the exact seven source/project files including preparer provenance.");
            var sourcePins = inputs.SourcePins.Concat([inputPin]).ToArray();
            foreach (var pin in sourcePins) CheckPin(pin);
            var binaryPins = inputs.Owners.SelectMany(o => new[] { o.GenuineReference, o.Candidate })
                .Concat(inputs.SupportClosure.SelectMany(s => s.GenuineReference is null ? new[] { s.Candidate } : new[] { s.Candidate, s.GenuineReference! }))
                .Concat([inputs.Caller, inputs.Host]).ToArray();
            foreach (var pin in binaryPins) Verify(pin);
            Verify(inputs.Host, Assembly.GetExecutingAssembly(), AssemblyLoadContext.Default, streamLoaded: false);
            foreach (var owner in inputs.Owners)
                if (owner.GenuineReference.Sha256 != ReferenceHashes[owner.Name] || Path.GetFileName(owner.GenuineReference.Path) != owner.Name + ".dll" ||
                    Path.GetFileName(owner.Candidate.Path) != owner.Name + ".dll" || owner.Candidate.Path == owner.GenuineReference.Path)
                    throw new InvalidDataException("Wrong genuine authority or candidate filename/path: " + owner.Name);
            if (new AssemblyName(inputs.Caller.Identity).Name != CallerName || Path.GetFileName(inputs.Caller.Path) != CallerName + ".dll")
                throw new InvalidDataException("Wrong caller identity/filename.");
            var candidates = inputs.Owners.Select(o => o.Candidate).Concat(inputs.SupportClosure.Select(s => s.Candidate))
                .ToDictionary(p => new AssemblyName(p.Identity).Name!, StringComparer.Ordinal);
            if (candidates.Keys.Any(n => n == CallerName || n == new AssemblyName(inputs.Host.Identity).Name) ||
                candidates.Any(p => Path.GetFileName(p.Value.Path) != p.Key + ".dll"))
                throw new InvalidDataException("Duplicate/reserved candidate names or wrong filenames.");
            foreach (var name in candidates.Keys) ProtectedNames.Add(name);
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(candidates.Values.Select(p => p.Path));
            if (Path.GetDirectoryName(inputs.Caller.Path) == Path.GetDirectoryName(candidates.Values.First().Path))
                throw new InvalidDataException("Separate caller/candidate directories required.");
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => WpfName(a.GetName().Name) || ProtectedNames.Contains(a.GetName().Name!)))
                throw new InvalidDataException("A caller/WPF/support assembly was loaded before the guarded ALC.");
            var requestedOutput = Path.GetFullPath(args[2]);
            if (Directory.Exists(requestedOutput) || File.Exists(requestedOutput)) throw new IOException("Fresh output directory required.");
            Directory.CreateDirectory(requestedOutput); output = requestedOutput;
            var references = new Dictionary<string, Metadata>(StringComparer.Ordinal); var comparisons = new List<object>();
            foreach (var owner in inputs.Owners)
            {
                var reference = new Metadata(Captured(owner.GenuineReference).Open()); opened.Add(reference);
                var candidate = new Metadata(Captured(owner.Candidate).Open()); opened.Add(candidate); references.Add(owner.Name, reference);
                var expectedIdentity = owner.Name + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
                if (reference.Identity != expectedIdentity || candidate.Identity != reference.Identity || reference.PublicKey.Length == 0 || candidate.PublicKey != reference.PublicKey)
                    throw new InvalidDataException("Exact genuine identity and full public key required: " + owner.Name);
                var abiMatches = reference.AbiContract() == candidate.AbiContract();
                comparisons.Add(new { owner = owner.Name, selectedCallableAbiMatches = abiMatches });
                File.WriteAllText(Path.Combine(output, owner.Name + ".genuine-reference.callable.json"), reference.AbiContract());
                File.WriteAllText(Path.Combine(output, owner.Name + ".candidate.callable.json"), candidate.AbiContract());
                if (!abiMatches) throw new InvalidDataException("Exact genuine selected callable ABI mismatch: " + owner.Name);
            }
            // Real optional WPF support owners retain the canonical genuine full identity/key.
            foreach (var support in inputs.SupportClosure)
            {
                var name = new AssemblyName(support.Candidate.Identity).Name!;
                if (!WpfName(name))
                {
                    if (support.GenuineReference is not null) throw new InvalidDataException("Real non-WPF support must use its manifest identity, without a WPF authority substitution.");
                    continue;
                }
                if (support.GenuineReference is null || !SupportReferenceHashes.TryGetValue(name, out var authorityHash) || support.GenuineReference.Sha256 != authorityHash || Path.GetFileName(support.GenuineReference.Path) != name + ".dll" || support.GenuineReference.Path == support.Candidate.Path)
                    throw new InvalidDataException("Explicit pinned genuine authority required for an admitted WPF support owner.");
                var metadata = new Metadata(Captured(support.Candidate).Open()); opened.Add(metadata);
                var authority = new Metadata(Captured(support.GenuineReference).Open()); opened.Add(authority);
                if (metadata.Identity != authority.Identity || authority.PublicKey.Length == 0 || metadata.PublicKey != authority.PublicKey)
                    throw new InvalidDataException("Physical WPF support identity/key differs from its genuine owner.");
            }
            var callerMetadata = new Metadata(Captured(inputs.Caller).Open()); opened.Add(callerMetadata);
            File.WriteAllText(Path.Combine(output, "caller.assemblyref-signatures-callsites.json"), callerMetadata.CallerContract(references));
            var context = new GuardedContext(candidates, inputs.Caller);
            // Pin the complete active-runtime DLL catalog before any candidate execution.
            foreach (var path in Directory.EnumerateFiles(Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory()), "*.dll"))
            {
                var snapshot = new Snapshot(Path.GetFullPath(path));
                Snapshots.Add(snapshot.Pin.Path, snapshot); RuntimePins.Add(snapshot.Pin.Path, snapshot.Physical());
            }
            audit = new LoadAudit(inputs.Host, candidates, inputs.Caller, context); audit.Check();
            foreach (var owner in inputs.Owners)
            { var assembly = context.LoadPinned(owner.Candidate); Verify(owner.Candidate, assembly, context); audit.Check(); }
            var caller = context.LoadPinned(inputs.Caller); Verify(inputs.Caller, caller, context); audit.Check();
            var bindings = callerMetadata.BindingTargets.DistinctBy(t => t.Token).Select(target =>
            {
                var method = caller.ManifestModule.ResolveMethod(target.Token) ?? throw new InvalidDataException("MemberRef did not resolve.");
                if (method.DeclaringType?.AssemblyQualifiedName != target.DeclaringType || method.Name != target.Name || !method.IsPublic || method.IsStatic || method.IsAbstract || (target.Name == ".ctor") != (method is ConstructorInfo))
                    throw new InvalidDataException("Resolved selected member differs from genuine caller token.");
                var assembly = method.DeclaringType.Assembly;
                if (!ReferenceHashes.ContainsKey(assembly.GetName().Name!)) throw new InvalidDataException("Selected member forwarded outside its PF/Reach owner.");
                Verify(candidates[assembly.GetName().Name!], assembly, context);
                return new { token = target.Token, declaringType = method.DeclaringType.AssemblyQualifiedName, method.Name, target.Signature, target.Opcode, owner = assembly.FullName, pinnedSourcePath = candidates[assembly.GetName().Name!].Path, runtimeLocation = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(assembly.GetName().GetPublicKey() ?? []) };
            }).ToArray();
            if (bindings.Length != 11) throw new InvalidDataException("All 11 genuine selected MemberRefs must resolve.");
            File.WriteAllText(Path.Combine(output, "runtime.member-bindings.json"), JsonSerializer.Serialize(bindings, new JsonSerializerOptions { WriteIndented = true }));
            var bclBindings = callerMetadata.BclBindingTargets.DistinctBy(t => t.Token).Select(target =>
            {
                var method = caller.ManifestModule.ResolveMethod(target.Token) ?? throw new InvalidDataException("BCL inherited getter did not resolve.");
                var assembly = method.DeclaringType!.Assembly;
                var returnType = target.Name switch { "get_Cancelled" => typeof(bool), "get_ProgressPercentage" => typeof(int), "get_Error" => typeof(Exception), "get_UserState" => typeof(object), _ => throw new InvalidDataException("Unknown BCL getter.") };
                if (method is not MethodInfo getter || getter.ReturnType != returnType || getter.GetParameters().Length != 0 || getter.IsGenericMethod ||
                    method.DeclaringType.AssemblyQualifiedName != target.DeclaringType || method.Name != target.Name || !method.IsPublic || method.IsStatic || method.IsAbstract ||
                    !RuntimePins.TryGetValue(assembly.Location, out var pin))
                    throw new InvalidDataException("Inherited getter must resolve to its exact pinned active-runtime BCL owner.");
                Verify(pin, assembly, AssemblyLoadContext.Default, streamLoaded: false);
                return new { token = target.Token, target.DeclaringType, target.Name, target.Signature, target.Opcode, pin.Path, pin.Sha256, owner = assembly.FullName, runtimeLocation = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(assembly.GetName().GetPublicKey() ?? []) };
            }).ToArray();
            if (bclBindings.Length != 5) throw new InvalidDataException("Exactly five separate inherited BCL getter bindings required.");
            File.WriteAllText(Path.Combine(output, "runtime.bcl-inherited-bindings.json"), JsonSerializer.Serialize(bclBindings, new JsonSerializerOptions { WriteIndented = true }));
            var run = caller.GetType(CallerName, true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
            var raw = (string)run.Invoke(null, null)!; File.WriteAllText(Path.Combine(output, "runtime.observations.json"), raw);
            var observations = JsonNode.Parse(raw)!;
            var seenOwners = observations["owners"]!.AsArray(); var seenTypes = observations["observations"]!.AsArray();
            audit.Check();
            if (!observations["passed"]!.GetValue<bool>() || observations["caseCount"]!.GetValue<int>() != 22 || observations["completionMatrixCases"]!.GetValue<int>() != 12 || observations["rawProgressCases"]!.GetValue<int>() != 7 || observations["nullArgsCases"]!.GetValue<int>() != 2 || observations["shortCircuitCases"]!.GetValue<int>() != 1 || observations["callbackCalls"]!.GetValue<int>() != 129 || seenOwners.Count != 2 || seenTypes.Count != 6 || GuardedAlcNativeRequestsObserved != 0)
                throw new InvalidDataException("Runtime typed callback/ref/identity/owner/guarded-native postcondition failed.");
            foreach (var owner in inputs.Owners)
            {
                var pin = owner.Candidate;
                var seen = seenOwners.Single(o => o!["identity"]!.GetValue<string>() == pin.Identity)!;
                if (seen["runtimeLocation"]!.GetValue<string>() != "" || seen["mvid"]!.GetValue<Guid>() != pin.Mvid ||
                    seen["fullPublicKey"]!.GetValue<string>() != Captured(pin).PublicKey() ||
                    !seenTypes.Where(t => t!["owner"]!.GetValue<string>() == pin.Identity).Select(t => t!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(Metadata.Types[owner.Name].Order(StringComparer.Ordinal)))
                    throw new InvalidDataException("Runtime physical selected type/owner observation mismatch.");
            }
            var seenBcl = observations["bclBases"]!.AsArray();
            string[] expectedBclNames = ["System.ComponentModel.AsyncCompletedEventArgs", "System.ComponentModel.ProgressChangedEventArgs"];
            if (seenBcl.Count != 2 || !seenBcl.Select(t => t!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(expectedBclNames.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exact two inherited BCL base type observations required.");
            foreach (var seen in seenBcl)
            {
                var path = seen!["runtimeLocation"]!.GetValue<string>();
                if (!RuntimePins.TryGetValue(path, out var pin) || seen["owner"]!.GetValue<string>() != pin.Identity || seen["mvid"]!.GetValue<Guid>() != pin.Mvid ||
                    seen["fullPublicKey"]!.GetValue<string>() != Captured(pin).PublicKey() ||
                    !bclBindings.Any(b => b.DeclaringType == seen["name"]!.GetValue<string>() + ", " + pin.Identity))
                    throw new InvalidDataException("BCL base observation differs from exact active-runtime pinned physical getter owner.");
            }
            // No surplus support admission: every explicitly pinned real support DLL must be demanded by this run.
            if (context.Assemblies.Count() != candidates.Count + 1) throw new InvalidDataException("Exact actual support closure differs; remove unused admissions or supply missing real dependencies.");
            foreach (var pair in candidates)
            {
                var assembly = context.Assemblies.Single(a => a.GetName().Name == pair.Key); Verify(pair.Value, assembly, context);
                if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == pair.Key && a != assembly)) throw new InvalidDataException("Duplicate physical candidate: " + pair.Key);
            }
            Verify(inputs.Caller, caller, context);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == CallerName && a != caller)) throw new InvalidDataException("Duplicate caller.");
            foreach (var pin in Delegated) Verify(pin, AssemblyLoadContext.Default.Assemblies.Single(a => a.FullName == pin.Identity), AssemblyLoadContext.Default, streamLoaded: false);
            foreach (var pin in binaryPins) CheckRetained(new(pin.Path, pin.Sha256));
            foreach (var pin in sourcePins) CheckRetained(pin);
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(candidates.Values.Select(p => p.Path)); CheckNoDefaultOwned(); audit.Check();
            var report = new
            {
                selectedCallableAbiPassed = true, runtime = Environment.Version.ToString(), readyToRun = "0", physicalOwnerCount = 2,
                physicalCandidateCount = candidates.Count, actualSupportCount = inputs.SupportClosure.Length,
                selectedTypes = 6, delegateTypes = 3, selectedMemberRefs = bindings.Length, selectedCallsites = callerMetadata.BindingTargets.Count,
                bclInheritedMemberRefs = bclBindings.Length, bclInheritedCallsites = callerMetadata.BclBindingTargets.Count,
                callbackCalls = 129, caseCount = 22, completionMatrixCases = 12, rawProgressCases = 7, nullArgsCases = 2, shortCircuitCases = 1, guardedAlcNativeRequestsObserved = GuardedAlcNativeRequestsObserved, defaultWpfAssemblyCount = 0,
                nativeObservationScope = "Only requests reaching GuardedContext.LoadUnmanagedDll. Direct P/Invoke, NativeLibrary.Load, other ALCs and runtime/native activity require independent root observation.",
                ownerComparisons = comparisons, fullMetadataParityEvaluated = false, productBodyProofEvaluated = false,
                fieldMetadataScope = "Selected callable ABI comparison does not evaluate declared/private storage fields. Field names/types/attributes, complete public metadata and product-body proof are separate root gates.",
                productNativeSourcePeGuardEvaluated = false, processNativeObservationEvaluated = false,
                backendBoundary = "Passive managed payloads and synchronous typed delegate callbacks only. No Windows execution, native backend, serializer/writer event production or BeginInvoke/EndInvoke support is exercised or claimed.",
                manifest = inputPin, host = inputs.Host, caller = inputs.Caller, candidates, genuineReferences = inputs.Owners.Select(o => new { o.Name, o.GenuineReference }).ToArray(), sourcePins = inputs.SourcePins, delegatedBcl = Delegated,
                loaded = context.Assemblies.Select(a => new { a.FullName, runtimeLocation = a.Location, pinnedSourcePath = a == caller ? inputs.Caller.Path : candidates[a.GetName().Name!].Path, mvid = a.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(a.GetName().GetPublicKey() ?? []) }).ToArray(),
                globalLoads = audit.Evidence(), runtimePins = RuntimePins.Values,
                immutableInputScope = "Manifest, sources, host metadata, genuine authorities, caller, candidates and support captured once; caller/candidates/support loaded from those read-only byte snapshots. Running host and runtime bootstrap require root provenance. Path postchecks do not identify executed bytes."
            };
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            audit.Check(); File.WriteAllText(Path.Combine(output, "report.json"), json); Console.WriteLine(json);
            var finalLoads = JsonSerializer.Serialize(audit.Evidence(), new JsonSerializerOptions { WriteIndented = true });
            audit.Check(); File.WriteAllText(Path.Combine(output, "global.loads.json"), finalLoads); audit.Check(); return 0;
        }
        catch (Exception ex)
        {
            var failure = JsonSerializer.Serialize(new { selectedCallableAbiPassed = false, guardedAlcNativeRequestsObserved = GuardedAlcNativeRequestsObserved, error = ex.ToString(), globalLoads = audit?.Evidence(), loaded = LoadAudit.Inventory(), boundary = "Failure retained; no Windows/backend claim. Native counter covers guarded requests only." }, new JsonSerializerOptions { WriteIndented = true });
            if (output is not null && Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "failure.json"), failure);
            Console.Error.WriteLine(failure); return 2;
        }
        finally { try { audit?.Dispose(); } finally { foreach (var metadata in opened) metadata.Dispose(); } }
    }
}

internal sealed class GuardedContext(IReadOnlyDictionary<string, Physical> candidates, Physical caller) : AssemblyLoadContext("BclEventPayloadGuarded", isCollectible: false)
{
    private readonly Dictionary<Assembly, Physical> admitted = [];
    private readonly ThreadLocal<Stack<Physical>> pending = new(() => new());
    internal bool IsSnapshotLoad(Assembly assembly)
    {
        lock (admitted)
        {
            if (admitted.ContainsKey(assembly)) return true;
            if (!pending.Value!.TryPeek(out var pin) || assembly.FullName != pin.Identity) return false;
            Program.Verify(pin, assembly, this); admitted.Add(assembly, pin); return true;
        }
    }
    internal Assembly LoadPinned(Physical pin)
    {
        Program.Verify(pin); using var stream = Program.Captured(pin).Open();
        var loads = pending.Value!;
        try
        {
            loads.Push(pin);
            var assembly = LoadFromStream(stream); Program.Verify(pin, assembly, this);
            lock (admitted) admitted.TryAdd(assembly, pin);
            return assembly;
        }
        finally { loads.Pop(); }
    }
    protected override Assembly Load(AssemblyName name)
    {
        var pin = name.Name == Program.CallerName ? caller : name.Name is not null && candidates.TryGetValue(name.Name, out var candidate) ? candidate : null;
        if (pin is null) return Program.Bcl(name);
        if (name.FullName != pin.Identity) throw new FileLoadException("Requested manifest candidate identity differs: " + name);
        return LoadPinned(pin);
    }
    protected override IntPtr LoadUnmanagedDll(string name)
    {
        Interlocked.Increment(ref Program.GuardedAlcNativeRequestsObserved); throw new DllNotFoundException("Guarded ALC native request denied: " + name);
    }
}

// Records unknown loads even when another context is subsequently unloaded. This is
// a fail-closed observation gate, not a security sandbox against arbitrary host mutation.
internal sealed class LoadAudit : IDisposable
{
    private readonly object gate = new();
    private readonly Physical host;
    private readonly IReadOnlyDictionary<string, Physical> candidates;
    private readonly Physical caller;
    private readonly GuardedContext context;
    private readonly List<Assembly> baseline = [];
    private readonly List<Assembly> events = [];
    private readonly List<string> violations = [];
    private bool subscribed;
    internal LoadAudit(Physical host, IReadOnlyDictionary<string, Physical> candidates, Physical caller, GuardedContext context)
    {
        this.host = host; this.candidates = candidates; this.caller = caller; this.context = context;
        // Subscribe first, so loads between subscription and baseline cannot disappear.
        AppDomain.CurrentDomain.AssemblyLoad += OnLoad; subscribed = true;
        try
        {
            lock (gate)
            {
                baseline.AddRange(AppDomain.CurrentDomain.GetAssemblies());
                foreach (var assembly in baseline) Observe(assembly);
            }
        }
        catch { Dispose(); throw; }
    }
    private void OnLoad(object? sender, AssemblyLoadEventArgs args)
    {
        lock (gate) { events.Add(args.LoadedAssembly); Observe(args.LoadedAssembly); }
    }
    private void Observe(Assembly assembly)
    {
        // Event handlers retain failures rather than throwing into the runtime loader.
        try { Validate(assembly); }
        catch (Exception ex) { violations.Add(assembly.FullName + ": " + ex.Message); }
    }
    private void Validate(Assembly assembly)
    {
        if (assembly.IsDynamic) throw new FileLoadException("Dynamic assembly outside pinned inventory.");
        var actualContext = AssemblyLoadContext.GetLoadContext(assembly);
        if (actualContext == context)
        {
            var name = assembly.GetName().Name!;
            var pin = name == Program.CallerName ? caller : candidates.TryGetValue(name, out var candidate) ? candidate : null;
            if (pin is null || !context.IsSnapshotLoad(assembly)) throw new FileLoadException("Unknown or non-snapshot load in guarded ALC.");
            Program.Verify(pin, assembly, context); return;
        }
        if (actualContext != AssemblyLoadContext.Default || Program.WpfName(assembly.GetName().Name))
            throw new FileLoadException("Assembly outside guarded ALC/exact Default runtime inventory.");
        if (ReferenceEquals(assembly, Assembly.GetExecutingAssembly()))
        { Program.Verify(host, assembly, actualContext, streamLoaded: false); return; }
        if (!Program.RuntimePins.TryGetValue(assembly.Location, out var runtime))
            throw new FileLoadException("Unknown Default assembly (host tools are limited to the pinned host).");
        Program.Verify(runtime, assembly, actualContext, streamLoaded: false);
    }
    internal void Check()
    {
        lock (gate)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) Observe(assembly);
            if (violations.Count != 0) throw new InvalidDataException("Global assembly load audit rejected: " + string.Join(" | ", violations.Distinct(StringComparer.Ordinal)));
        }
    }
    private static object Describe(Assembly a) => new { a.FullName, runtimeLocation = a.IsDynamic ? "<dynamic>" : a.Location,
        mvid = a.IsDynamic ? Guid.Empty : a.ManifestModule.ModuleVersionId,
        fullPublicKey = Convert.ToHexString(a.GetName().GetPublicKey() ?? []),
        context = AssemblyLoadContext.GetLoadContext(a)?.ToString(), isDefault = AssemblyLoadContext.GetLoadContext(a) == AssemblyLoadContext.Default };
    internal static object[] Inventory() => AppDomain.CurrentDomain.GetAssemblies().Select(Describe).ToArray();
    internal object Evidence()
    {
        lock (gate) return new { baseline = baseline.ToArray().Select(Describe).ToArray(), assemblyLoadEvents = events.ToArray().Select(Describe).ToArray(),
            finalInventory = Inventory(), violations = violations.ToArray(),
            boundary = "All observed loads must be captured caller/candidate/support in guarded ALC, pinned host in Default, or exact pinned active-runtime DLL in Default. Running runtime/host bootstrap provenance and process-level native observation are separate root gates." };
    }
    public void Dispose()
    {
        if (subscribed) { AppDomain.CurrentDomain.AssemblyLoad -= OnLoad; subscribed = false; }
    }
}
