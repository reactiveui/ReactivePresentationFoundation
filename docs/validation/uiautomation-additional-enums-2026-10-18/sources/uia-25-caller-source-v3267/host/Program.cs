using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal sealed record Pin(string Path, string Sha256);
internal sealed record Inputs(Pin GenuineReference, Pin GenuineRuntime, Pin Caller, Pin Candidate, Pin[] SourcePins);
internal sealed record Physical(string Path, string Sha256, string Identity, Guid Mvid);

internal static class Program
{
    internal const string GenuineHash = "a57e6ec661984668630c3727c008802c454c79b72dec230ce6b9a6958c9d21a8";
    internal const string GenuineRuntimeHash = "c3d11d351ff9ec736e611fa9aac7074af459bce9f9ac6f139c7f82356f3bf214";
    private const string ExpectedIdentity = "UIAutomationTypes, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    internal static int NativeDenied;
    internal static readonly List<Physical> Delegated = [];
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static Guid Mvid(string path)
    { using var s = File.OpenRead(path); using var pe = new PEReader(s); var md = pe.GetMetadataReader(); return md.GetGuid(md.GetModuleDefinition().Mvid); }
    internal static Physical Capture(string path) => new(System.IO.Path.GetFullPath(path), Hash(path), AssemblyName.GetAssemblyName(path).FullName!, Mvid(path));
    internal static void Verify(Physical p, Assembly? a = null, AssemblyLoadContext? context = null)
    {
        if (Capture(p.Path) != p || a is not null && (AssemblyLoadContext.GetLoadContext(a) != context ||
            a.FullName != p.Identity || System.IO.Path.GetFullPath(a.Location) != p.Path || a.ManifestModule.ModuleVersionId != p.Mvid))
            throw new FileLoadException("Physical assembly identity/hash/MVID/context mismatch: " + p.Path);
    }
    private static void CheckPin(Pin pin)
    {
        if (!Path.IsPathFullyQualified(pin.Path) || pin.Sha256.Length != 64 || pin.Sha256.Any(c => !Uri.IsHexDigit(c)) ||
            Hash(pin.Path) != pin.Sha256.ToLowerInvariant()) throw new InvalidDataException("Pin mismatch: " + pin.Path);
    }
    private static void OnlyDll(string path, string expectedName)
    {
        if (Path.GetFileName(path) != expectedName ||
            !Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(path)!).Select(Path.GetFullPath)
                .Order(StringComparer.Ordinal).SequenceEqual(new[] { Path.GetFullPath(path) }))
            throw new InvalidDataException("Isolated directory must contain only " + expectedName);
    }
    internal static Assembly Bcl(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.IndexOfAny(['/', '\\']) >= 0) throw new FileLoadException("Invalid dependency name.");
        var path = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), name.Name + ".dll"));
        if (!File.Exists(path) || AssemblyName.GetAssemblyName(path).FullName != name.FullName)
            throw new FileLoadException("Dependency outside exact active-runtime identities: " + name);
        var pin = Capture(path); var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        Verify(pin, assembly, AssemblyLoadContext.Default); Delegated.Add(pin); return assembly;
    }
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3) throw new ArgumentException("Use Host.dll ROOT_INPUTS_JSON ROOT_INPUTS_SHA256 NEW_OUTPUT_DIRECTORY");
            if (Environment.Version.ToString() != "10.0.13" || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
                throw new InvalidOperationException("Requires runtime exactly 10.0.13 and COMPlus_ReadyToRun=0.");
            var inputPin = new Pin(Path.GetFullPath(args[0]), args[1]); CheckPin(inputPin);
            var inputs = JsonSerializer.Deserialize<Inputs>(File.ReadAllBytes(inputPin.Path),
                new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
                ?? throw new InvalidDataException("Missing inputs.");
            var pins = inputs.SourcePins.Concat([inputs.GenuineReference, inputs.GenuineRuntime, inputs.Caller, inputs.Candidate, inputPin]).ToArray();
            foreach (var p in pins) CheckPin(p);
            string[] sourceNames = ["caller/Caller.cs", "caller/Caller.csproj", "host/Host.csproj", "host/Metadata.cs", "host/Program.cs"];
            if (inputs.SourcePins.Length != sourceNames.Length || sourceNames.Any(n => inputs.SourcePins.Count(p => p.Path.EndsWith("/" + n, StringComparison.Ordinal)) != 1))
                throw new InvalidDataException("Pin the exact five compiled source/project files.");
            if (inputs.GenuineReference.Sha256.ToLowerInvariant() != GenuineHash) throw new InvalidDataException("Wrong genuine authority reference.");
            if (inputs.GenuineRuntime.Sha256.ToLowerInvariant() != GenuineRuntimeHash) throw new InvalidDataException("Wrong genuine authority runtime.");
            OnlyDll(inputs.Caller.Path, "UiaEnumGenuineCaller.dll"); OnlyDll(inputs.Candidate.Path, "UIAutomationTypes.dll");
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name is "UIAutomationTypes" or "UiaEnumGenuineCaller"))
                throw new InvalidDataException("Caller/owner already loaded before guarded ALC.");
            var output = Path.GetFullPath(args[2]);
            if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Fresh output directory required.");
            Directory.CreateDirectory(output);
            var candidatePin = Capture(inputs.Candidate.Path); var callerPin = Capture(inputs.Caller.Path);
            using var genuine = new Metadata(inputs.GenuineReference.Path);
            using var genuineRuntime = new Metadata(inputs.GenuineRuntime.Path);
            using var candidate = new Metadata(inputs.Candidate.Path);
            using var callerMetadata = new Metadata(inputs.Caller.Path);
            if (genuine.Identity != ExpectedIdentity || genuineRuntime.Identity != genuine.Identity ||
                genuineRuntime.PublicKey != genuine.PublicKey || candidate.Identity != genuine.Identity || candidate.PublicKey != genuine.PublicKey)
                throw new InvalidDataException("Genuine reference/runtime/candidate exact assembly identity and full public key must match.");
            var genuineContracts = genuine.Contracts(false); var candidateContracts = candidate.Contracts(true);
            var runtimeContracts = genuineRuntime.Contracts(false);
            File.WriteAllText(Path.Combine(output, "genuine.contracts.json"), genuineContracts);
            File.WriteAllText(Path.Combine(output, "candidate.contracts.json"), candidateContracts);
            File.WriteAllText(Path.Combine(output, "genuine-runtime.contracts.json"), runtimeContracts);
            File.WriteAllText(Path.Combine(output, "caller.assemblyref-signatures.json"), callerMetadata.CallerContract(genuine.Identity));
            var referenceMatches = genuineContracts == candidateContracts;
            File.WriteAllText(Path.Combine(output, "reference-comparison.expected-failure.json"), JsonSerializer.Serialize(new
            {
                passed = referenceMatches, expectedPassed = false, expectedFailure = !referenceMatches,
                comparison = "exact twenty-five-enum reference/candidate raw contracts; no attributes stripped or normalized",
                reason = "Genuine reference strips runtime/source COM attributes; reference remains caller compilation and identity authority."
            }));
            var runtimeMatches = runtimeContracts == candidateContracts;
            File.WriteAllText(Path.Combine(output, "runtime-contract-comparison.json"), JsonSerializer.Serialize(new
            {
                passed = runtimeMatches, expectedPassed = true,
                comparison = "exact twenty-five-enum genuine runtime/candidate raw contracts; no attributes stripped or normalized"
            }));
            if (referenceMatches) throw new InvalidDataException("Expected exact reference comparison failure was not observed; inspect preserved raw contracts.");
            if (!runtimeMatches) throw new InvalidDataException("Selected enum runtime metadata differs; inspect preserved raw contracts.");
            var context = new GuardedContext(candidatePin, callerPin);
            var caller = context.LoadFromAssemblyPath(callerPin.Path); Verify(callerPin, caller, context);
            var run = caller.GetType("EnumExercise", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
            var raw = (string)run.Invoke(null, null)!;
            File.WriteAllText(Path.Combine(output, "runtime.observations.json"), raw);
            var observations = JsonNode.Parse(raw)!;
            var owner = context.Assemblies.Single(a => a.GetName().Name == "UIAutomationTypes");
            Verify(candidatePin, owner, context); Verify(callerPin, caller, context);
            if (observations["owner"]!.GetValue<string>() != candidatePin.Identity ||
                Path.GetFullPath(observations["path"]!.GetValue<string>()) != candidatePin.Path ||
                observations["mvid"]!.GetValue<Guid>() != candidatePin.Mvid || observations["observations"]!.AsArray().Count != 25 ||
                context.Assemblies.Count() != 2 || NativeDenied != 0)
                throw new InvalidDataException("Runtime owner/closure/native postcondition failed.");
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "UIAutomationTypes" && a != owner))
                throw new InvalidDataException("Another UIAutomationTypes assembly was loaded.");
            foreach (var p in Delegated) Verify(p, AssemblyLoadContext.Default.Assemblies.Single(a => a.FullName == p.Identity), AssemblyLoadContext.Default);
            foreach (var p in pins) CheckPin(p);
            OnlyDll(inputs.Caller.Path, "UiaEnumGenuineCaller.dll"); OnlyDll(inputs.Candidate.Path, "UIAutomationTypes.dll");
            var report = new { passed = true, scope = "twenty-five data-only enum runtime contracts and genuine-reference-compiled caller binding; no UI Automation backend evidence",
                runtime = Environment.Version.ToString(), readyToRun = "0", nativeDenied = NativeDenied, enumCount = 25,
                referenceComparisonPassed = referenceMatches, referenceComparisonExpectedFailure = !referenceMatches,
                runtimeContractComparisonPassed = runtimeMatches,
                caller = callerPin, candidate = candidatePin, genuineReference = inputs.GenuineReference,
                genuineRuntime = inputs.GenuineRuntime, delegatedBcl = Delegated,
                loaded = context.Assemblies.Select(a => new { a.FullName, a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray() };
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(output, "report.json"), json); Console.WriteLine(json); return 0;
        }
        catch (Exception ex)
        { Console.Error.WriteLine(JsonSerializer.Serialize(new { passed = false, error = ex.ToString() })); return 2; }
    }
}

internal sealed class GuardedContext(Physical candidate, Physical caller) : AssemblyLoadContext(isCollectible: false)
{
    protected override Assembly Load(AssemblyName name)
    {
        var pin = name.Name == "UIAutomationTypes" ? candidate : name.Name == "UiaEnumGenuineCaller" ? caller : null;
        if (pin is null) return Program.Bcl(name);
        if (name.FullName != pin.Identity) throw new FileLoadException("Requested identity differs: " + name);
        Program.Verify(pin); var assembly = LoadFromAssemblyPath(pin.Path); Program.Verify(pin, assembly, this); return assembly;
    }
    protected override IntPtr LoadUnmanagedDll(string name)
    { Interlocked.Increment(ref Program.NativeDenied); throw new DllNotFoundException("Native calls forbidden: " + name); }
}
