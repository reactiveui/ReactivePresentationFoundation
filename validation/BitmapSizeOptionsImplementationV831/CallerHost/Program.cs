using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

string? actor = null;
string? caller = null;
ActorContext? context = null;
try
{
    if (args.Length == 3 && args[0] == "ProbeSatellite")
    {
        actor = Path.GetFullPath(args[1]);
        context = new ActorContext(Path.GetDirectoryName(actor)!);
        var identity = new AssemblyName(args[2]);
        if (string.IsNullOrEmpty(identity.CultureName))
            throw new ArgumentException("ProbeSatellite requires an explicit non-neutral culture.");
        var satellite = context.LoadFromAssemblyName(identity);
        Console.WriteLine(JsonSerializer.Serialize(new { satellite = FileIdentity(satellite.Location) }));
        return;
    }
    if (args.Length == 3 && args[0] == "CapturePdbDocuments")
    {
        var pdbPath = Path.GetFullPath(args[1]);
        var destination = Path.GetFullPath(args[2]);
        Directory.CreateDirectory(destination);
        using var pdbStream = File.OpenRead(pdbPath);
        using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
        var pdbReader = provider.GetMetadataReader();
        var documents = new List<object>();
        int index = 0;
        foreach (var handle in pdbReader.Documents)
        {
            var document = pdbReader.GetDocument(handle);
            var original = Path.GetFullPath(pdbReader.GetString(document.Name));
            var bytes = File.ReadAllBytes(original);
            var algorithm = pdbReader.GetGuid(document.HashAlgorithm);
            var expected = pdbReader.GetBlobBytes(document.Hash);
            var actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes)
                : algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes)
                : throw new InvalidOperationException("Unsupported PDB document checksum algorithm: " + algorithm);
            if (!actual.SequenceEqual(expected)) throw new InvalidOperationException("PDB source checksum mismatch: " + original);
            var retained = Path.Combine(destination, (++index).ToString("D4") + "-" + Path.GetFileName(original));
            File.WriteAllBytes(retained, bytes);
            documents.Add(new { original, retained, algorithm, checksum = Convert.ToHexStringLower(expected), checksumMatched = true, sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) });
        }
        Console.WriteLine(JsonSerializer.Serialize(new { pdbPath, documentCount = documents.Count, documents }));
        return;
    }
    if (args.Length >= 2 && args[0] == "Inspect")
    {
        var files = args.Skip(1).SelectMany(path => Directory.Exists(path) ? Directory.GetFiles(path, "*.dll", SearchOption.TopDirectoryOnly) : new[] { path });
        Console.WriteLine(JsonSerializer.Serialize(files.Order(StringComparer.Ordinal).Select(FileIdentity).ToArray()));
        return;
    }
    if (args.Length != 4 || args[2] is not ("Availability" or "Run") || args[3] is not ("genuine" or "product"))
        throw new ArgumentException("Usage: CallerHost actor.dll caller.dll Availability|Run genuine|product; or CallerHost Inspect file-or-directory [...]");
    actor = Path.GetFullPath(args[0]);
    caller = Path.GetFullPath(args[1]);
    var method = args[2];
    var origin = args[3];
    if (IsReferenceAssembly(actor))
        throw new InvalidOperationException("The selected actor has ReferenceAssemblyAttribute; it cannot establish runtime availability.");
    context = new ActorContext(Path.GetDirectoryName(actor)!);
    var implementation = context.LoadFromAssemblyPath(actor);
    if (implementation.GetName().Name != "PresentationCore")
        throw new InvalidOperationException("Actor assembly owner must be PresentationCore.");
    if (implementation.GetName().Version != new Version(10, 0, 0, 0) ||
        Convert.ToHexStringLower(implementation.GetName().GetPublicKeyToken()!) != "31bf3856ad364e35")
        throw new InvalidOperationException("Actor identity must retain version 10.0.0.0 and Microsoft public key token 31bf3856ad364e35.");
    var consumer = context.LoadFromAssemblyPath(caller);
    using var scope = context.EnterContextualReflection();
    var entry = consumer.GetType("BitmapOptionsReferenceCalls", true)!;
    var availability = (string)entry.GetMethod("Availability")!.Invoke(null, null)!;
    using var availabilityRows = JsonDocument.Parse(availability);
    var availabilityEstablished = availabilityRows.RootElement.GetArrayLength() == 5 && !ContainsError(availabilityRows.RootElement);
    if (!availabilityEstablished && method == "Run")
        throw new InvalidOperationException("Availability failed; full matrix is forbidden. Original availability capture must be retained separately.");
    var result = method == "Availability" ? availability : (string)entry.GetMethod("Run")!.Invoke(null, null)!;
    var unexpectedProductDependency = origin == "genuine" && context.Assemblies.Any(a => a.GetName().Name!.StartsWith("RPF.", StringComparison.Ordinal));
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        hostOS = System.Runtime.InteropServices.RuntimeInformation.OSDescription, readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"), origin, method, actor = FileIdentity(implementation.Location), caller = FileIdentity(consumer.Location),
        availabilityEstablished = availabilityEstablished && !unexpectedProductDependency, unexpectedProductDependency,
        availability, result, bindings = context.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(a => FileIdentity(a.Location)).ToArray(),
        sharedBindings = AssemblyLoadContext.Default.Assemblies.Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location)).OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(a => FileIdentity(a.Location)).ToArray(),
    }));
    if (!availabilityEstablished || unexpectedProductDependency) Environment.ExitCode = 2;
}
catch (Exception exception)
{
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        hostOS = System.Runtime.InteropServices.RuntimeInformation.OSDescription, readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"), actor, caller, availabilityEstablished = false, error = Diagnostic(exception),
        bindings = context?.Assemblies.OrderBy(a => a.GetName().Name, StringComparer.Ordinal).Select(a => FileIdentity(a.Location)).ToArray(),
    }));
    Environment.ExitCode = 1;
}

static bool ContainsError(JsonElement value)
{
    if (value.ValueKind == JsonValueKind.Object)
        return value.EnumerateObject().Any(property => property.Name == "error" && property.Value.ValueKind != JsonValueKind.Null || ContainsError(property.Value));
    return value.ValueKind == JsonValueKind.Array && value.EnumerateArray().Any(ContainsError);
}

static object FileIdentity(string path)
{
    path = Path.GetFullPath(path);
    var bytes = new FileInfo(path).Length;
    var sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    if (!pe.HasMetadata) return new { path, bytes, sha256, managed = false, mvid = (Guid?)null };
    var reader = pe.GetMetadataReader();
    var definition = reader.GetAssemblyDefinition();
    return new
    {
        path, bytes, sha256, managed = true,
        name = reader.GetString(definition.Name), version = definition.Version.ToString(), culture = reader.GetString(definition.Culture),
        publicKey = Convert.ToHexStringLower(reader.GetBlobBytes(definition.PublicKey)),
        mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid), referenceAssembly = IsReferenceAssembly(path),
        references = reader.AssemblyReferences.Select(handle => reader.GetAssemblyReference(handle)).Select(reference => new
        {
            name = reader.GetString(reference.Name), version = reference.Version.ToString(), publicKeyOrToken = Convert.ToHexStringLower(reader.GetBlobBytes(reference.PublicKeyOrToken)),
        }).ToArray(),
    };
}

static bool IsReferenceAssembly(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
    {
        var constructor = reader.GetCustomAttribute(handle).Constructor;
        if (constructor.Kind != HandleKind.MemberReference) continue;
        var parent = reader.GetMemberReference((MemberReferenceHandle)constructor).Parent;
        if (parent.Kind != HandleKind.TypeReference) continue;
        var type = reader.GetTypeReference((TypeReferenceHandle)parent);
        if (reader.GetString(type.Namespace) == "System.Runtime.CompilerServices" && reader.GetString(type.Name) == "ReferenceAssemblyAttribute") return true;
    }
    return false;
}

static object Diagnostic(Exception exception) => new
{
    type = exception.GetType().AssemblyQualifiedName, message = exception.Message, hresult = exception.HResult,
    parameter = (exception as ArgumentException)?.ParamName,
    actualValue = exception is ArgumentOutOfRangeException range ? SafeActual(range.ActualValue) : null, stack = exception.StackTrace,
    inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
    loaderExceptions = exception is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
    aggregateExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null,
};

static object? SafeActual(object? value) => value is float f ? new { type = typeof(float).FullName, value = f.ToString("R", System.Globalization.CultureInfo.InvariantCulture), bits = unchecked((uint)BitConverter.SingleToInt32Bits(f)).ToString("x8", System.Globalization.CultureInfo.InvariantCulture) } : value is null ? null : new { type = value.GetType().AssemblyQualifiedName, value = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) };

sealed class ActorContext(string directory) : AssemblyLoadContext("BitmapOptionsReferenceConsumer", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        if (string.IsNullOrEmpty(name.Name) || name.Name.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-')) || name.Name is "." or "..")
            throw new FileLoadException("Unsafe assembly simple name.");
        if (!string.IsNullOrEmpty(name.CultureName))
        {
            var cultureName = name.CultureName;
            if (cultureName.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') ||
                !string.Equals(System.Globalization.CultureInfo.GetCultureInfo(cultureName).Name, cultureName, StringComparison.OrdinalIgnoreCase) ||
                !name.Name.EndsWith(".resources", StringComparison.Ordinal))
                throw new FileLoadException("Invalid satellite culture or assembly name.");
            var satellite = Path.Combine(directory, cultureName, name.Name + ".dll");
            // Throwing FileNotFoundException lets ResourceManager try the parent culture,
            // while preventing AssemblyLoadContext's default-context fallback.
            if (!File.Exists(satellite))
                throw new FileNotFoundException("Actor culture satellite is absent.", satellite);
            var root = Path.GetFullPath(directory);
            var cultureDirectory = new DirectoryInfo(Path.GetDirectoryName(satellite)!);
            var resolvedDirectory = cultureDirectory.ResolveLinkTarget(true)?.FullName ?? cultureDirectory.FullName;
            var file = new FileInfo(satellite);
            var resolvedFile = file.ResolveLinkTarget(true)?.FullName ?? file.FullName;
            if (!string.Equals(Path.GetDirectoryName(resolvedDirectory), root, StringComparison.Ordinal) ||
                !string.Equals(Path.GetDirectoryName(resolvedFile), cultureDirectory.FullName, StringComparison.Ordinal))
                throw new FileLoadException("Satellite must remain inside the actor culture directory.", satellite);
            ValidateSatellite(name, AssemblyName.GetAssemblyName(satellite), satellite);
            var assembly = LoadFromAssemblyPath(satellite);
            ValidateSatellite(name, assembly.GetName(), satellite);
            return assembly;
        }
        var candidate = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(candidate)) return LoadFromAssemblyPath(candidate);
        var frameworkCandidate = Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, name.Name + ".dll");
        if (File.Exists(frameworkCandidate) && name.Name is not ("PresentationCore" or "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml") && !name.Name!.StartsWith("RPF.", StringComparison.Ordinal))
            return Default.LoadFromAssemblyName(name);
        throw new FileNotFoundException("Required actor-directory dependency is absent; only installed BCL framework resolution is permitted.", candidate);
    }

    private static void ValidateSatellite(AssemblyName requested, AssemblyName actual, string path)
    {
        if (!string.Equals(requested.Name, actual.Name, StringComparison.Ordinal) ||
            !string.Equals(requested.CultureName, actual.CultureName, StringComparison.OrdinalIgnoreCase) ||
            requested.Version != actual.Version ||
            !(requested.GetPublicKeyToken() ?? []).SequenceEqual(actual.GetPublicKeyToken() ?? []))
            throw new FileLoadException("Actor satellite identity does not match the requested name, culture, version and public key token.", path);
    }
}
