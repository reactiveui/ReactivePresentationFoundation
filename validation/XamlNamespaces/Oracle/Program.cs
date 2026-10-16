using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

internal static class Program
{
    private const string PackageHash = "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2";
    private const string PackageId = "Microsoft.WindowsDesktop.App.Runtime.win-x64";
    private const string PackageVersion = "10.0.13";
    private const string RuntimeVersion = ".NET 10.0.12";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 4 && args[0] == "prepare") return Prepare(args[1], args[2], args[3]);
            if (args.Length == 6 && args[0] == "probe") return Probe(args[1], args[2], args[3], args[4], args[5]);
            throw new ArgumentException("Use prepare NUPKG NEW_DIRECTORY NEW_MANIFEST, or probe MANIFEST CASE_ID NS_KIND PREFIX_KIND NEW_REPORT. Parent must enforce a 10-second child timeout.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(Failure(error), JsonOptions));
            return 2;
        }
    }

    private static int Prepare(string package, string directory, string manifestPath)
    {
        if (Hash(package) != PackageHash) throw new InvalidDataException("Package differs from verified official acquisition.");
        if (Directory.Exists(directory)) throw new IOException("Extract directory must be new.");
        using var archive = ZipFile.OpenRead(package);
        var nuspec = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
        using var metadataStream = nuspec.Open();
        var metadata = XDocument.Load(metadataStream).Descendants().Single(element => element.Name.LocalName == "metadata");
        string Value(string name) => metadata.Elements().Single(element => element.Name.LocalName == name).Value;
        if (Value("id") != PackageId || Value("version") != PackageVersion) throw new InvalidDataException("Unexpected official package identity.");
        const string member = "runtimes/win-x64/lib/net10.0/System.Xaml.dll";
        var entry = archive.GetEntry(member) ?? throw new InvalidDataException("Expected managed package member absent.");
        if (entry.Length > 16 * 1024 * 1024) throw new InvalidDataException("Managed entry exceeds bounded extraction size.");
        Directory.CreateDirectory(directory);
        var path = Path.GetFullPath(Path.Combine(directory, "System.Xaml.dll"));
        using (var input = entry.Open())
        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) input.CopyTo(output, 65536);
        if (new FileInfo(path).Length != entry.Length) throw new InvalidDataException("Extracted length mismatch.");
        var identity = AssemblyName.GetAssemblyName(path);
        if (identity.Name != "System.Xaml" || identity.Version != new Version(10, 0, 0, 0)
            || Convert.ToHexStringLower(identity.GetPublicKeyToken() ?? []) != "b77a5c561934e089") throw new InvalidDataException("Unexpected managed assembly identity.");
        using var pe = new PEReader(File.OpenRead(path));
        var reader = pe.GetMetadataReader();
        var referenceFacade = reader.GetAssemblyDefinition().GetCustomAttributes().Any(handle => IsReferenceAttribute(reader, reader.GetCustomAttribute(handle)));
        if (referenceFacade) throw new InvalidDataException("Reference assembly execution is prohibited.");
        var asset = new Asset(path, Hash(path), identity.FullName);
        var manifest = new Manifest(PackageId, PackageVersion, Path.GetFullPath(package), PackageHash, [asset]);
        WriteNew(manifestPath, manifest);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            passed = true, package = PackageId, version = PackageVersion, packageSha256 = PackageHash,
            member, bytes = entry.Length, asset, referenceFacade,
            machine = pe.PEHeaders.CoffHeader.Machine.ToString(),
            corFlags = pe.PEHeaders.CorHeader?.Flags.ToString(),
            managedNativeHeaderSize = pe.PEHeaders.CorHeader?.ManagedNativeHeaderDirectory.Size,
            scope = "ZIP copy and assembly/public PE metadata only. No class load or Microsoft method-body read.",
        }, JsonOptions));
        return 0;
    }

    private static bool IsReferenceAttribute(MetadataReader reader, CustomAttribute attribute)
    {
        if (attribute.Constructor.Kind != HandleKind.MemberReference) return false;
        var parent = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
        if (parent.Kind != HandleKind.TypeReference) return false;
        var type = reader.GetTypeReference((TypeReferenceHandle)parent);
        return reader.GetString(type.Namespace) == "System.Runtime.CompilerServices" && reader.GetString(type.Name) == "ReferenceAssemblyAttribute";
    }

    private static int Probe(string manifestPath, string caseId, string namespaceKind, string prefixKind, string reportPath)
    {
        if (RuntimeInformation.FrameworkDescription != RuntimeVersion
            || Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") != "0"
            || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0") throw new InvalidOperationException("Pinned Linux runtime/ReadyToRun settings required.");
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("This observation is explicitly the Linux managed oracle.");
        var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(manifestPath)) ?? throw new InvalidDataException("Manifest absent.");
        if (manifest.PackageId != PackageId || manifest.PackageVersion != PackageVersion || manifest.PackageSha256 != PackageHash)
            throw new InvalidDataException("Manifest package identity mismatch.");
        var selected = manifest.Assets.Single(asset => AssemblyName.GetAssemblyName(asset.Path).Name == "System.Xaml");
        foreach (var asset in manifest.Assets)
            if (Hash(asset.Path) != asset.Sha256 || AssemblyName.GetAssemblyName(asset.Path).FullName != asset.Identity) throw new InvalidDataException("Official asset changed.");
        var context = new OfficialContext(manifest.Assets);
        string? ns = Input(namespaceKind, "urn:sample");
        string? prefix = Input(prefixKind, "sample");
        object? observation = null;
        object? failure = null;
        Assembly? assembly = null;
        var phase = "load";
        var blocked = false;
        try
        {
            assembly = context.LoadFromAssemblyPath(selected.Path);
            var type = assembly.GetType("System.Xaml.NamespaceDeclaration", throwOnError: true) ?? throw new TypeLoadException();
            var constructor = type.GetConstructor(BindingFlags.Public | BindingFlags.Instance, binder: null, [typeof(string), typeof(string)], modifiers: null)
                ?? throw new MissingMethodException("Public constructor absent.");
            var namespaceProperty = type.GetProperty("Namespace", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                ?? throw new MissingMemberException("Public Namespace getter absent.");
            var prefixProperty = type.GetProperty("Prefix", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                ?? throw new MissingMemberException("Public Prefix getter absent.");
            phase = "constructor";
            var instance = constructor.Invoke([ns, prefix]) ?? throw new InvalidDataException("Public constructor returned null.");
            phase = "public-getters";
            var observedNamespace = namespaceProperty.GetValue(instance);
            var observedPrefix = prefixProperty.GetValue(instance);
            if (observedNamespace is not (null or string) || observedPrefix is not (null or string)) throw new InvalidDataException("Unexpected public property type.");
            phase = "public-object-equality";
            var other = constructor.Invoke([ns, prefix]);
            var firstHash = instance.GetHashCode();
            observation = new
            {
                @namespace = observedNamespace, prefix = observedPrefix,
                selfEquals = instance.Equals(instance), differentSameValuesEquals = instance.Equals(other),
                wrongTypeEquals = instance.Equals(new object()),
                distinctInstances = !ReferenceEquals(instance, other), hashFirst = firstHash,
                hashRepeated = instance.GetHashCode(), nullEquals = instance.Equals(null),
            };
            phase = "completed";
        }
        catch (Exception error)
        {
            var actual = Unwrap(error);
            failure = Failure(actual);
            blocked = phase != "constructor" || actual is not ArgumentException;
        }

        var owners = context.Assemblies.Select(assembly => new
        {
            identity = assembly.FullName, path = assembly.Location, sha256 = Hash(assembly.Location),
            context = AssemblyLoadContext.GetLoadContext(assembly)?.Name,
            isDefaultContext = AssemblyLoadContext.GetLoadContext(assembly) == AssemblyLoadContext.Default,
        }).ToArray();
        var ownerValid = assembly is not null && assembly.Location == selected.Path
            && AssemblyLoadContext.GetLoadContext(assembly) == context && Hash(assembly.Location) == selected.Sha256;
        var assetsUnchanged = manifest.Assets.All(asset => Hash(asset.Path) == asset.Sha256);
        var coreDirectory = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
        var probePath = Assembly.GetExecutingAssembly().Location;
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies().Select(loaded => new
        {
            identity = loaded.FullName, path = loaded.Location, sha256 = Hash(loaded.Location),
            context = AssemblyLoadContext.GetLoadContext(loaded)?.Name,
            isDefaultContext = AssemblyLoadContext.GetLoadContext(loaded) == DefaultContext,
            allowed = AssemblyLoadContext.GetLoadContext(loaded) == context
                ? manifest.Assets.Any(asset => asset.Path == loaded.Location && asset.Sha256 == Hash(loaded.Location))
                : AssemblyLoadContext.GetLoadContext(loaded) == DefaultContext
                    && (loaded.Location == probePath || Path.GetFullPath(loaded.Location).StartsWith(coreDirectory, StringComparison.Ordinal)),
        }).ToArray();
        var dependenciesValid = loadedAssemblies.All(loaded => loaded.allowed);
        var success = !blocked && ownerValid && assetsUnchanged && dependenciesValid && (caseId != "healthy" || failure is null);
        WriteNew(reportPath, new
        {
            passed = success, caseId, phase, ns, prefix, observation, failure, blocked, ownerValid, assetsUnchanged, dependenciesValid, owners, loadedAssemblies,
            package = manifest.PackageId, packageVersion = manifest.PackageVersion, packageSha256 = manifest.PackageSha256,
            manifestSha256 = Hash(manifestPath), framework = RuntimeInformation.FrameworkDescription,
            coreRuntime = RuntimeEnvironment.GetRuntimeDirectory(), os = RuntimeInformation.OSDescription,
            architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"),
            comPlusReadyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),
            scope = "Official Microsoft public API behavior on Linux managed CoreCLR10.0.12/WindowsDesktop10.0.13 with ReadyToRun disabled. Not native Windows certification. No Microsoft implementation bodies or private fields inspected.",
        });
        Console.WriteLine(JsonSerializer.Serialize(new { passed = success, caseId, phase, blocked, ownerValid, report = reportPath }));
        return success ? 0 : 1;
    }

    private static string? Input(string kind, string value) => kind switch
    {
        "null" => null, "empty" => string.Empty, "value" => value,
        _ => throw new ArgumentException("Input kind must be null, empty or value."),
    };

    private static AssemblyLoadContext DefaultContext => AssemblyLoadContext.Default;

    private static Exception Unwrap(Exception error)
    {
        while (error is TargetInvocationException { InnerException: { } inner }) error = inner;
        return error;
    }

    private static object Failure(Exception error) => new { type = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName };
    private static string Hash(string path) { using var input = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(input)); }
    private static void WriteNew(string path, object value) { using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write); JsonSerializer.Serialize(output, value, JsonOptions); }
    private sealed record Asset(string Path, string Sha256, string Identity);
    private sealed record Manifest(string PackageId, string PackageVersion, string PackagePath, string PackageSha256, Asset[] Assets);

    private sealed class OfficialContext : AssemblyLoadContext
    {
        private readonly Asset[] _assets;
        internal OfficialContext(Asset[] assets) : base("Official-System.Xaml-public-oracle", isCollectible: false) => _assets = assets;

        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name is null || name.Name.StartsWith("RPF", StringComparison.Ordinal)) throw new FileLoadException("RPF/unnamed dependency prohibited.");
            var asset = _assets.SingleOrDefault(asset => AssemblyName.GetAssemblyName(asset.Path).Name == name.Name);
            if (asset is not null)
            {
                if (Hash(asset.Path) != asset.Sha256 || AssemblyName.GetAssemblyName(asset.Path).FullName != asset.Identity) throw new InvalidDataException("Official dependency changed.");
                return LoadFromAssemblyPath(asset.Path);
            }

            if (name.Name is "System.Xaml" or "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Printing" or "ReachFramework")
                throw new FileNotFoundException("Desktop dependency must be explicitly pinned from the verified package.");
            var shared = Default.LoadFromAssemblyName(name);
            var coreDirectory = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
            if (string.IsNullOrEmpty(shared.Location) || !Path.GetFullPath(shared.Location).StartsWith(coreDirectory, StringComparison.Ordinal)
                || GetLoadContext(shared) != Default) throw new FileLoadException("Only actual shared core runtime dependencies are allowed.");
            return shared;
        }
    }
}
