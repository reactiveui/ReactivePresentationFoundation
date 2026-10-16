using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is ["--metadata", var expectedFramework, var metadataReport, .. var metadataPaths])
{
    Guard.Check(metadataPaths.Length > 0, "No actual metadata inputs were supplied.");
    var observations = metadataPaths.Select(Guard.ReadMetadata).ToArray();
    foreach (var observation in observations)
    {
        Guard.Check(observation.TargetFramework == expectedFramework, "Actual reference/implementation framework metadata differs.");
    }

    using var metadataOutput = new FileStream(metadataReport, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
    JsonSerializer.Serialize(metadataOutput, new { passed = true, expectedFramework, observations }, new JsonSerializerOptions { WriteIndented = true });
    metadataOutput.Flush(true);
    return 0;
}

if (args is not [var runtimePath, var framework, var runtimeVersion, var runtimeHome, var manifestPath, var reportPath])
{
    throw new ArgumentException("Use PRIVATE-RUNTIME EXPECTED-TFM EXPECTED-RUNTIME-VERSION EXPECTED-CLR-DIR INPUTS.sha256 NEW.json");
}

var runtime = Path.GetFullPath(runtimePath);
var expected = File.ReadAllLines(manifestPath).Select(line => line.Split("  ", 2, StringSplitOptions.None))
    .ToDictionary(parts => Path.GetFullPath(parts[1]), parts => parts[0], StringComparer.Ordinal);
Guard.Check(expected.Count == 14, "The expected input manifest must contain9base products,3private dependencies and2actual CLR files.");
foreach (var input in expected)
{
    Guard.Check(Guard.Hash(input.Key) == input.Value, "An expected input hash differs: " + input.Key);
}

var names = new[] { "RPF.Core", "System.Xaml", "RPF.WindowsBase", "ReactiveUI.Disposables", "ReactiveUI.Primitives.Core", "ReactiveUI.Primitives" };
var selected = names.ToDictionary(name => name, name => Path.Combine(runtime, name + ".dll"), StringComparer.Ordinal);
Guard.Check(Directory.EnumerateFiles(runtime, "*.dll").Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal)
    .SequenceEqual(names.Order(StringComparer.Ordinal)), "The actual runtime DLL set differs from the selected base closure.");
foreach (var product in names.Take(3))
{
    foreach (var extension in new[] { "dll", "pdb", "xml" })
    {
        Guard.Check(expected.ContainsKey(Path.Combine(runtime, product + "." + extension)), "A required base-product path is not pinned.");
    }
}

foreach (var dependency in selected.Values)
{
    Guard.Check(expected.ContainsKey(dependency), "A private DLL is not an expected input.");
}

var metadata = selected.Select(pair => Guard.ReadMetadata(pair.Value)).ToArray();
var toolMetadata = Guard.ReadMetadata(Assembly.GetExecutingAssembly().Location);
Guard.Check(toolMetadata.TargetFramework == ".NETCoreApp,Version=v8.0", "The guard itself was not actually compiled for net8.");
var major = new Version(runtimeVersion).Major;
var systemRuntimeVersion = new Version(major, 0, 0, 0).ToString();
foreach (var assembly in metadata)
{
    Guard.Check(assembly.TargetFramework == framework, "Actual PE TargetFrameworkAttribute differs: " + assembly.Path);
    var systemRuntime = assembly.References.Where(reference => reference.Name == "System.Runtime").ToArray();
    Guard.Check(systemRuntime.Length == 1 && systemRuntime[0].Version == systemRuntimeVersion, "System.Runtime AssemblyRef differs: " + assembly.Path);
    foreach (var reference in assembly.References)
    {
        if (selected.ContainsKey(reference.Name))
        {
            Guard.Check(reference.Version == metadata.Single(item => item.Name == reference.Name).Version, "A private AssemblyRef version differs.");
        }
    }
}

Guard.Check(Environment.Version.ToString() == runtimeVersion, "The actual native runtime version differs from explicit host selection.");
var corelib = typeof(object).Assembly;
var expectedCorelib = Path.Combine(Path.GetFullPath(runtimeHome), "System.Private.CoreLib.dll");
var expectedNative = Path.Combine(Path.GetFullPath(runtimeHome), "libcoreclr.so");
Guard.Check(corelib.GetName().Version?.ToString() == systemRuntimeVersion, "The actual corelib identity differs.");
Guard.Check(Guard.Canonical(corelib.Location) == Guard.Canonical(expectedCorelib), "The actual corelib owner path differs.");
Guard.Check(expected.ContainsKey(expectedCorelib) && expected.ContainsKey(expectedNative), "Actual CLR inputs are not pinned.");
using var process = Process.GetCurrentProcess();
var coreclr = process.Modules.Cast<ProcessModule>().Where(module => Path.GetFileName(module.FileName) == "libcoreclr.so").ToArray();
Guard.Check(coreclr.Length == 1 && Guard.Canonical(coreclr[0].FileName) == Guard.Canonical(expectedNative), "The loaded native coreclr owner differs.");

var context = new PrivateContext(selected);
var loaded = new List<object>();
foreach (var pair in selected)
{
    var assembly = context.LoadFromAssemblyPath(pair.Value);
    Guard.Check(ReferenceEquals(AssemblyLoadContext.GetLoadContext(assembly), context), "A private owner escaped the selected load context.");
    Guard.Check(Guard.Canonical(assembly.Location) == Guard.Canonical(pair.Value), "An actual private owner path differs.");
    Guard.Check(Guard.Hash(assembly.Location) == expected[pair.Value], "An actual private owner hash differs.");
    Guard.Check(assembly.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?.FrameworkName == framework,
        "The loaded actual private TargetFrameworkAttribute differs.");
    loaded.Add(new { assembly.FullName, assembly.Location, canonical = Guard.Canonical(assembly.Location), sha256 = Guard.Hash(assembly.Location) });
}

var dispatcherType = context.Assemblies.Single(assembly => assembly.GetName().Name == "RPF.WindowsBase")
    .GetType("System.Windows.Threading.Dispatcher", throwOnError: true)!;
var dispatcher = dispatcherType.GetProperty("CurrentDispatcher")!.GetValue(null)!;
Guard.Check((bool)dispatcherType.GetMethod("CheckAccess")!.Invoke(dispatcher, null)!, "The real dispatcher does not grant owner access.");
Guard.Check(ReferenceEquals(dispatcherType.GetProperty("Thread")!.GetValue(dispatcher), Thread.CurrentThread), "The real dispatcher owner thread differs.");
var calls = 0;
Action callback = () => calls++;
var operation = dispatcherType.GetMethod("InvokeAsync", [typeof(Action)])!.Invoke(dispatcher, [callback])!;
dispatcherType.GetMethod("Pump")!.Invoke(dispatcher, null);
var task = (Task)operation.GetType().GetProperty("Task")!.GetValue(operation)!;
task.GetAwaiter().GetResult();
Guard.Check(calls == 1 && task.IsCompletedSuccessfully, "The actual portable dispatcher callback control failed.");
foreach (var input in expected)
{
    Guard.Check(Guard.Hash(input.Key) == input.Value, "An input changed during the real runtime guard.");
}

using var output = new FileStream(reportPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
JsonSerializer.Serialize(output, new
{
    passed = true, scope = "Portable RPF base-closure guard; explicitly preloaded six private owners; one existing-API callback, no native WPF execution.",
    framework, actualRuntime = Environment.Version.ToString(), description = RuntimeInformation.FrameworkDescription,
    corelib = new { corelib.FullName, corelib.Location, sha256 = Guard.Hash(corelib.Location) },
    nativeCoreclr = new { path = coreclr[0].FileName, sha256 = Guard.Hash(coreclr[0].FileName) },
    selected, metadata, toolMetadata, loaded, expected, ownerThread = Environment.CurrentManagedThreadId, calls,
}, new JsonSerializerOptions { WriteIndented = true });
output.Flush(true);
return 0;

/// <summary>Provides exact PE, hash and identity predicates without inspecting implementation bodies.</summary>
internal static class Guard
{
    /// <summary>Fails the observation instead of emitting a passing partial report.</summary>
    /// <param name="condition">The actual required comparison.</param>
    /// <param name="message">The failed predicate.</param>
    internal static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Hashes actual bytes outside any benchmark interval.</summary>
    /// <param name="path">The selected actual file.</param>
    /// <returns>The lowercase SHA256.</returns>
    internal static string Hash(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Permits an explicitly selected immutable symlink while still requiring its exact actual owner.</summary>
    /// <param name="path">The selected file.</param>
    /// <returns>The resolved actual owner path.</returns>
    internal static string Canonical(string path) => new FileInfo(path).ResolveLinkTarget(true)?.FullName ?? Path.GetFullPath(path);

    /// <summary>Reads only own/private implementation metadata headers and actual assembly-level framework attribute blobs.</summary>
    /// <param name="path">The selected private implementation.</param>
    /// <returns>Actual definitions, framework attribute and AssemblyRefs.</returns>
    internal static MetadataObservation ReadMetadata(string path)
    {
        using var input = File.OpenRead(path);
        using var image = new PEReader(input);
        var reader = image.GetMetadataReader();
        var definition = reader.GetAssemblyDefinition();
        string? framework = null;
        string? frameworkBlob = null;
        foreach (var handle in definition.GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (attribute.Constructor.Kind != HandleKind.MemberReference)
            {
                continue;
            }

            var constructor = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
            if (constructor.Parent.Kind != HandleKind.TypeReference)
            {
                continue;
            }

            var type = reader.GetTypeReference((TypeReferenceHandle)constructor.Parent);
            if (reader.GetString(type.Namespace) != "System.Runtime.Versioning" || reader.GetString(type.Name) != "TargetFrameworkAttribute")
            {
                continue;
            }

            Check(framework is null, "Duplicate framework attributes.");
            var blob = reader.GetBlobReader(attribute.Value);
            Check(blob.ReadUInt16() == 1, "Invalid actual framework custom-attribute prolog.");
            framework = blob.ReadSerializedString();
            frameworkBlob = Convert.ToHexString(reader.GetBlobBytes(attribute.Value));
        }

        var references = reader.AssemblyReferences.Select(handle =>
        {
            var reference = reader.GetAssemblyReference(handle);
            return new ReferenceObservation(reader.GetString(reference.Name), reference.Version.ToString(), reference.Flags.ToString(),
                Convert.ToHexString(reader.GetBlobBytes(reference.PublicKeyOrToken)));
        }).ToArray();
        return new(reader.GetString(definition.Name), definition.Version.ToString(), Path.GetFullPath(path), Hash(path), framework, frameworkBlob, references);
    }
}

/// <summary>Contains actual PE-only metadata, not implementation IL or filename-derived framework assumptions.</summary>
/// <param name="Name">The assembly definition name.</param>
/// <param name="Version">The assembly definition version.</param>
/// <param name="Path">The actual selected path.</param>
/// <param name="Sha256">The selected file hash.</param>
/// <param name="TargetFramework">The decoded actual assembly-level framework string.</param>
/// <param name="FrameworkAttributeBlob">The unchanged actual attribute blob.</param>
/// <param name="References">The actual AssemblyRefs.</param>
internal sealed record MetadataObservation(string Name, string Version, string Path, string Sha256, string? TargetFramework,
    string? FrameworkAttributeBlob, ReferenceObservation[] References);

/// <summary>Records actual AssemblyRef identity fields.</summary>
/// <param name="Name">The reference name.</param>
/// <param name="Version">The reference version.</param>
/// <param name="Flags">The reference flags.</param>
/// <param name="PublicKeyOrToken">The actual key/token blob.</param>
internal sealed record ReferenceObservation(string Name, string Version, string Flags, string PublicKeyOrToken);

/// <summary>Resolves private assemblies only from the explicitly selected base closure.</summary>
/// <param name="selected">The six exact expected private DLL paths.</param>
internal sealed class PrivateContext(IReadOnlyDictionary<string, string> selected) : AssemblyLoadContext(isCollectible: true)
{
    /// <inheritdoc/>
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name is { } name && selected.TryGetValue(name, out var path))
        {
            return LoadFromAssemblyPath(path);
        }

        if (assemblyName.Name is "System" or "mscorlib" or "netstandard" || assemblyName.Name?.StartsWith("System.", StringComparison.Ordinal) == true)
        {
            return null;
        }

        throw new FileNotFoundException("A private dependency is absent from the selected coherent closure.", assemblyName.Name);
    }
}
