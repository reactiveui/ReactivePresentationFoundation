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
internal sealed record Inputs(OwnerInput[] Owners, Pin[] CompilerReferences, Pin Caller, Pin[] SourcePins);
internal sealed record Physical(string Path, string Sha256, string Identity, Guid Mvid);

internal static class Program
{
    internal const string CallerName = "ProviderDescriptionGenuineCaller";
    internal const string WindowsBaseHash = "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c";
    internal static readonly IReadOnlyDictionary<string, string> ReferenceHashes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["UIAutomationClient"] = "18bb42604c7079106ce88bf3a39ddc79ab6e70d5ccb8aab7b71bc0088570da3b",
        ["UIAutomationTypes"] = "a57e6ec661984668630c3727c008802c454c79b72dec230ce6b9a6958c9d21a8",
    };
    internal static int NativeDenied;
    internal static readonly List<Physical> Delegated = [];
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static Guid Mvid(string path)
    {
        using var stream = File.OpenRead(path); using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader(); return reader.GetGuid(reader.GetModuleDefinition().Mvid);
    }
    internal static Physical Capture(string path) => new(Path.GetFullPath(path), Hash(path), AssemblyName.GetAssemblyName(path).FullName!, Mvid(path));
    internal static void Verify(Physical pin, Assembly? assembly = null, AssemblyLoadContext? context = null)
    {
        if (Capture(pin.Path) != pin || assembly is not null &&
            (AssemblyLoadContext.GetLoadContext(assembly) != context || assembly.FullName != pin.Identity ||
             Path.GetFullPath(assembly.Location) != pin.Path || assembly.ManifestModule.ModuleVersionId != pin.Mvid))
            throw new FileLoadException("Physical identity/hash/MVID/path/context mismatch: " + pin.Path);
    }
    private static void CheckPin(Pin pin)
    {
        if (!Path.IsPathFullyQualified(pin.Path) || pin.Sha256.Length != 64 || pin.Sha256.Any(c => !Uri.IsHexDigit(c)) || Hash(pin.Path) != pin.Sha256.ToLowerInvariant())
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
    internal static bool WpfName(string? name) => name is not null &&
        (ReferenceHashes.ContainsKey(name) || name.StartsWith("UIAutomation", StringComparison.Ordinal) ||
         name.StartsWith("Presentation", StringComparison.Ordinal) || name is "WindowsBase" or "ReachFramework" or "System.Printing" or "DirectWriteForwarder" or "PenImc" or "wpfgfx_cor3");
    internal static Assembly Bcl(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.IndexOfAny(['/', '\\']) >= 0 || WpfName(name.Name) || name.Name == CallerName)
            throw new FileLoadException("Default WPF/caller delegation forbidden: " + name);
        var path = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), name.Name + ".dll"));
        if (!File.Exists(path) || AssemblyName.GetAssemblyName(path).FullName != name.FullName)
            throw new FileLoadException("Dependency outside exact active-runtime identities: " + name);
        var pin = Capture(path); var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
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
                new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow }) ?? throw new InvalidDataException("Missing inputs.");
            if (inputs.Owners.Length != 2 || !inputs.Owners.Select(o => o.Name).Order(StringComparer.Ordinal).SequenceEqual(ReferenceHashes.Keys.Order(StringComparer.Ordinal)))
                throw new InvalidDataException("Exactly two distinct known owner inputs required.");
            if (inputs.CompilerReferences.Length != 1 || Path.GetFileName(inputs.CompilerReferences[0].Path) != "WindowsBase.dll" ||
                inputs.CompilerReferences[0].Sha256.ToLowerInvariant() != WindowsBaseHash)
                throw new InvalidDataException("Pin genuine 10.0.13 WindowsBase as the compiler-only third reference.");
            var pins = inputs.SourcePins.Concat(inputs.CompilerReferences).Concat(inputs.Owners.SelectMany(o => new[] { o.GenuineReference, o.Candidate })).Concat([inputs.Caller, inputPin]).ToArray();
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
            var authorities = inputs.Owners.Select(o => Capture(o.GenuineReference.Path)).Concat(inputs.CompilerReferences.Select(p => Capture(p.Path))).ToArray();
            var references = new Dictionary<string, Metadata>(StringComparer.Ordinal);
            foreach (var owner in inputs.Owners)
            {
                var reference = new Metadata(owner.GenuineReference.Path); opened.Add(reference);
                var candidate = new Metadata(owner.Candidate.Path); opened.Add(candidate); references.Add(owner.Name, reference);
                var expectedIdentity = owner.Name + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
                if (reference.Identity != expectedIdentity || candidate.Identity != reference.Identity || reference.PublicKey.Length == 0 || candidate.PublicKey != reference.PublicKey)
                    throw new InvalidDataException("Exact identity and genuine full public key required: " + owner.Name);
                reference.RequirePhysicalTypes(); candidate.RequirePhysicalTypes();
                if (owner.Name == "UIAutomationClient" && !reference.MethodKeys().SequenceEqual(candidate.MethodKeys()))
                    throw new InvalidDataException("Exact selected genuine callable member signatures differ.");
            }
            var wb = new Metadata(inputs.CompilerReferences[0].Path); opened.Add(wb);
            if (wb.Identity != "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35" || wb.PublicKey != references["UIAutomationClient"].PublicKey)
                throw new InvalidDataException("Wrong genuine compiler-only WindowsBase identity/key.");
            var callerMetadata = new Metadata(inputs.Caller.Path); opened.Add(callerMetadata);
            File.WriteAllText(Path.Combine(output, "caller.assemblyref-signatures-callsites.json"), callerMetadata.CallerContract(references));
            var context = new GuardedContext(candidates, callerPin);
            foreach (var pair in candidates)
            { var assembly = context.LoadFromAssemblyPath(pair.Value.Path); Verify(pair.Value, assembly, context); }
            var caller = context.LoadFromAssemblyPath(callerPin.Path); Verify(callerPin, caller, context);
            var bindings = callerMetadata.BindingTargets.Select(target =>
            {
                var method = caller.ManifestModule.ResolveMethod(target.Token) ?? throw new InvalidDataException("MemberRef resolution returned null.");
                if (method.DeclaringType?.AssemblyQualifiedName != target.DeclaringType || method.Name != target.Name || !method.IsPublic || method.IsStatic)
                    throw new InvalidDataException("Resolved physical member differs from genuine compiled token.");
                var assembly = method.DeclaringType.Assembly; Verify(candidates[assembly.GetName().Name!], assembly, context);
                return new { token = target.Token, target.Signature, declaringType = method.DeclaringType.AssemblyQualifiedName, method.Name,
                    owner = assembly.FullName, path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId };
            }).ToArray();
            if (bindings.Length != 8) throw new InvalidDataException("All eight genuine MemberRefs must resolve.");
            File.WriteAllText(Path.Combine(output, "runtime.member-bindings.json"), JsonSerializer.Serialize(bindings, new JsonSerializerOptions { WriteIndented = true }));
            var run = caller.GetType("ProviderDescriptionExercise", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
            var raw = (string)run.Invoke(null, null)!; File.WriteAllText(Path.Combine(output, "runtime.observations.json"), raw);
            var observations = JsonNode.Parse(raw)!; var seenOwners = observations["owners"]!.AsArray(); var seenTypes = observations["observations"]!.AsArray();
            if (observations["caseCount"]!.GetValue<int>() != 22 || observations["cases"]!.AsArray().Count != 22 || observations["callbackInvocations"]!.GetValue<int>() != 1 ||
                seenOwners.Count != 2 || seenTypes.Count != 4 || context.Assemblies.Count() != 3 || NativeDenied != 0)
                throw new InvalidDataException("Runtime case/owner/type/closure/native postcondition failed.");
            foreach (var pair in candidates)
            {
                var assembly = context.Assemblies.Single(a => a.GetName().Name == pair.Key); Verify(pair.Value, assembly, context);
                var seen = seenOwners.Single(o => o!["identity"]!.GetValue<string>() == pair.Value.Identity)!;
                if (Path.GetFullPath(seen["path"]!.GetValue<string>()) != pair.Value.Path || seen["mvid"]!.GetValue<Guid>() != pair.Value.Mvid)
                    throw new InvalidDataException("Runtime owner physical observation differs.");
                string[] expected = pair.Key == "UIAutomationClient" ? [Metadata.Description, Metadata.Callback, Metadata.Flags] : [Metadata.Simple];
                var physicalTypes = seenTypes.Where(t => t!["owner"]!.GetValue<string>() == pair.Value.Identity).ToArray();
                if (!physicalTypes.Select(t => t!["name"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)) ||
                    physicalTypes.Any(t => Path.GetFullPath(t!["path"]!.GetValue<string>()) != pair.Value.Path || t!["mvid"]!.GetValue<Guid>() != pair.Value.Mvid))
                    throw new InvalidDataException("Runtime physical type ownership differs.");
                if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == pair.Key && a != assembly))
                    throw new InvalidDataException("Duplicate owned assembly: " + pair.Key);
            }
            Verify(callerPin, caller, context);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == CallerName && a != caller)) throw new InvalidDataException("Duplicate caller.");
            foreach (var pin in authorities) Verify(pin);
            foreach (var pin in Delegated) Verify(pin, AssemblyLoadContext.Default.Assemblies.Single(a => a.FullName == pin.Identity), AssemblyLoadContext.Default);
            foreach (var pin in pins) CheckPin(pin);
            ExactDirectory([inputs.Caller.Path]); ExactDirectory(inputs.Owners.Select(o => o.Candidate.Path)); CheckNoDefaultWpf();
            var report = new
            {
                typedProviderDescriptionBindingPassed = true, caseCount = 22, callbackInvocations = 1, runtime = Environment.Version.ToString(), readyToRun = "0",
                physicalOwnerCount = 2, closureAssemblyCount = 3, resolvedMemberRefs = bindings.Length, structConstructors = 2, getters = 4, delegateConstructor = 1, delegateInvoke = 1,
                nativeDenied = NativeDenied, defaultWpfAssemblyCount = 0, fullMetadataParityEvaluated = false,
                metadataBoundary = "Only selected callable-member and genuine typed caller admission here. Root owns full REF/runtime type/field/attribute/nullability/delegate metadata parity.",
                backendBoundary = "Managed data/delegate observations only; callback returns null. No provider method, COM, accessibility tree, Windows or native behavior is exercised or claimed.",
                caller = callerPin, candidates, genuineReferences = authorities, delegatedBcl = Delegated,
                loaded = context.Assemblies.Select(a => new { a.FullName, a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray()
            };
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(output, "report.json"), json); Console.WriteLine(json); return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new { typedProviderDescriptionBindingPassed = false, nativeDenied = NativeDenied, error = ex.ToString() })); return 2;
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
