// Copyright (c) 2026 Chris Pulman and contributors. Licensed under MIT; see ../LICENSE.
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
if (args.Length != 1) throw new ArgumentException("Usage: Oracle NEW_OUTPUT_DIRECTORY");
var output = Path.GetFullPath(args[0]);
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Use a fresh output directory.");
Directory.CreateDirectory(output);
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
string status = "HOLD";
object? failure = null;
try
{
    if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
        throw new PlatformNotSupportedException("Only native Windows x64 is supported.");
    if (System.Threading.Thread.CurrentThread.GetApartmentState() != System.Threading.ApartmentState.STA)
        throw new InvalidOperationException("Capture requires an STA thread.");
    if (Environment.Version != new Version(10, 0, 13)) throw new InvalidDataException("Core runtime must be exactly 10.0.13.");
    var actor = typeof(PixelFormat).Assembly;
    var actorName = actor.GetName();
    if (actorName.Name != "PresentationCore" || actorName.Version != new Version(10, 0, 0, 0) ||
        Convert.ToHexStringLower(actorName.GetPublicKeyToken() ?? []) != "31bf3856ad364e35" ||
        actor.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute") ||
        !actor.Location.Replace('\\', '/').EndsWith("/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll", StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("Expected genuine installed Microsoft WindowsDesktop 10.0.13 PresentationCore implementation.");
    RejectProduct();
    var references = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "compile-references.txt"));
    var desktopReference = references.Single(path => Path.GetFileName(path) == "PresentationCore.dll");
    if (!desktopReference.Replace('\\', '/').Contains("/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/", StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("Expected physical WindowsDesktop reference pack 10.0.13.");
    Write("compile-identities.json", references.Select(Identity).ToArray());
    RetainCaller();
    Write("actor-before.json", Identity(actor.Location));
    Capture();
    RejectProduct();
    status = "CAPTURED_REVIEW_REQUIRED";
}
catch (Exception error) { failure = Error(error); Environment.ExitCode = 2; }
finally
{
    Write("receipt.json", new
    {
        status, failure, utc = DateTimeOffset.UtcNow,
        os = RuntimeInformation.OSDescription, osArchitecture = RuntimeInformation.OSArchitecture.ToString(),
        processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), environmentVersion = Environment.Version.ToString(),
        threadApartment = System.Threading.Thread.CurrentThread.GetApartmentState().ToString(),
        runtime = RuntimeInformation.FrameworkDescription, frameworkPhysicalDirectory = RuntimeEnvironment.GetRuntimeDirectory(),
        process = Environment.ProcessPath, commandLine = Environment.CommandLine,
        culture = CultureInfo.CurrentCulture.Name, uiCulture = CultureInfo.CurrentUICulture.Name,
        unexpectedProductDependency = AppDomain.CurrentDomain.GetAssemblies().Any(IsProduct),
        assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location)).Select(a => Identity(a.Location)).ToArray(),
        scope = "26 public catalog getters and independently constructed zero struct; no arbitrary GUIDs, ICC, rendering, UI, or full parity claim.",
    });
}

void Capture()
{
    string[] expected = ["Default", "Indexed1", "Indexed2", "Indexed4", "Indexed8", "BlackWhite", "Gray2", "Gray4", "Gray8", "Gray16", "Gray32Float", "Bgr555", "Bgr565", "Bgr24", "Rgb24", "Bgr32", "Bgra32", "Pbgra32", "Bgr101010", "Rgb48", "Rgba64", "Prgba64", "Rgba128Float", "Prgba128Float", "Rgb128Float", "Cmyk32"];
    var properties = typeof(PixelFormats).GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
    Write("catalog-metadata.json", properties.Select(p => new { p.Name, propertyType = p.PropertyType.FullName, getter = p.GetMethod?.ToString(), p.MetadataToken }).ToArray());
    if (!properties.Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)) ||
        properties.Any(p => p.PropertyType != typeof(PixelFormat) || p.GetMethod is not { IsPublic: true, IsStatic: true } || p.GetIndexParameters().Length != 0))
        throw new InvalidDataException("Public PixelFormats getter set differs from expected 26; retain this failure rather than silently omit values.");
    var rows = properties.Select(p => State("PixelFormats." + p.Name, () => (PixelFormat)p.GetValue(null)!)).ToList();
    rows.Add(State("default(PixelFormat)", () => default));
    Write("observations.json", new
    {
        schema = "pixel-format-windows-v2320/1", catalogCount = properties.Length, stateCount = rows.Count,
        publicGetterMechanism = "PropertyInfo.GetValue on the public static getter; TargetInvocationException wrappers retained and explicitly unwrapped in error details.",
        guidMechanism = "PRIVATE INTROSPECTION ONLY: read the existing non-public instance property System.Windows.Media.PixelFormat.Guid through reflection. No arbitrary construction or private native method invocation. It is identity support, not public API behavior.",
        independentOperations = "Each operation constructs a fresh catalog value or zero struct. BitsPerPixel and Masks failures do not suppress each other or later rows.",
        rows,
        defaultComparison = new
        {
            opEquality = Observe(() => default(PixelFormat) == PixelFormats.Default),
            opInequality = Observe(() => default(PixelFormat) != PixelFormats.Default),
            typedEquals = Observe(() => default(PixelFormat).Equals(PixelFormats.Default)),
            objectEquals = Observe(() => default(PixelFormat).Equals((object)PixelFormats.Default)),
            staticEquals = Observe(() => PixelFormat.Equals(default, PixelFormats.Default)),
            defaultHash = Observe(() => default(PixelFormat).GetHashCode()),
            namedHash = Observe(() => PixelFormats.Default.GetHashCode()),
        },
    });
}
object State(string name, Func<PixelFormat> factory) => new
{
    name,
    getter = Observe(() => { _ = factory(); return new { returned = true }; }),
    guidIdentity = Observe(() =>
    {
        var property = typeof(PixelFormat).GetProperty("Guid", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMemberException(typeof(PixelFormat).FullName, "Guid");
        if (property.PropertyType != typeof(Guid) || property.GetIndexParameters().Length != 0)
            throw new InvalidDataException("Unexpected private Guid property shape.");
        var guid = (Guid)property.GetValue(factory())!;
        return new { guid, isEmpty = guid == Guid.Empty, mechanism = "NonPublic instance Guid property read; support only" };
    }),
    toString = Observe(() => factory().ToString()),
    bitsPerPixel = Observe(() => { var value = factory(); return value.BitsPerPixel; }),
    masks = Observe(() =>
    {
        var value = factory();
        var masks = value.Masks;
        return new
        {
            collectionType = masks.GetType().FullName, channelCount = masks.Count, masks.IsReadOnly,
            channels = Enumerable.Range(0, masks.Count).Select(index => new
            {
                index,
                mask = Observe(() =>
                {
                    var bytes = masks[index].Mask;
                    return new { length = bytes.Count, bytes = bytes.Select(b => (int)b).ToArray(), hex = Convert.ToHexStringLower(bytes.ToArray()), bytes.IsReadOnly, collectionType = bytes.GetType().FullName };
                }),
            }).ToArray(),
        };
    }),
};
static object Observe<T>(Func<T> action)
{
    try { return new { status = "returned", value = (object?)action(), error = (object?)null }; }
    catch (Exception error) { return new { status = "threw", value = (object?)null, error = Error(error) }; }
}
static object Error(Exception exception)
{
    var original = exception;
    var wrappers = new List<object>();
    while (exception is TargetInvocationException { InnerException: not null } wrapper)
    {
        wrappers.Add(new { type = wrapper.GetType().FullName, wrapper.HResult, message = wrapper.Message });
        exception = wrapper.InnerException!;
    }
    return new
    {
        type = exception.GetType().FullName, hresult = exception.HResult,
        hresultHex = "0x" + unchecked((uint)exception.HResult).ToString("X8", CultureInfo.InvariantCulture), message = exception.Message,
        paramName = (exception as ArgumentException)?.ParamName,
        source = exception.Source, helpLink = exception.HelpLink, stackTrace = exception.StackTrace,
        inner = exception.InnerException == null ? null : Error(exception.InnerException),
        reflectionWrappers = wrappers, rawException = original.ToString(),
    };
}
static bool IsProduct(Assembly assembly) => assembly.GetName().Name?.StartsWith("RPF.", StringComparison.Ordinal) == true;
static void RejectProduct()
{
    if (AppDomain.CurrentDomain.GetAssemblies().Any(IsProduct)) throw new InvalidDataException("RPF assembly loaded; genuine capture rejected.");
}
void Write(string name, object value) => File.WriteAllText(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
static object Identity(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var name = AssemblyName.GetAssemblyName(path);
    return new
    {
        path = Path.GetFullPath(path), bytes = new FileInfo(path).Length,
        sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), fullName = name.FullName,
        mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid),
        fileVersion = FileVersionInfo.GetVersionInfo(path).FileVersion, productVersion = FileVersionInfo.GetVersionInfo(path).ProductVersion,
        references = reader.AssemblyReferences.Select(h => reader.GetAssemblyReference(h)).Select(r => new { name = reader.GetString(r.Name), version = r.Version.ToString(), publicKeyOrToken = Convert.ToHexStringLower(reader.GetBlobBytes(r.PublicKeyOrToken)) }).ToArray(),
    };
}
void RetainCaller()
{
    var caller = Assembly.GetExecutingAssembly().Location;
    var pdb = Path.ChangeExtension(caller, ".pdb");
    var sourceDirectory = Path.Combine(output, "pdb-sources");
    Directory.CreateDirectory(sourceDirectory);
    using var stream = File.OpenRead(pdb);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
    var reader = provider.GetMetadataReader();
    var documents = new List<object>();
    foreach (var handle in reader.Documents)
    {
        var document = reader.GetDocument(handle);
        var path = reader.GetString(document.Name);
        if (reader.GetGuid(document.HashAlgorithm) != new Guid("8829d00f-11b8-4213-878b-770e8597ac16")) throw new InvalidDataException("Only SHA256 PDB document checksums accepted.");
        var bytes = File.ReadAllBytes(path);
        var expected = reader.GetBlobBytes(document.Hash);
        if (!SHA256.HashData(bytes).SequenceEqual(expected)) throw new InvalidDataException("PDB source checksum mismatch: " + path);
        var retainedName = documents.Count.ToString("D4") + "-" + Path.GetFileName(path);
        File.WriteAllBytes(Path.Combine(sourceDirectory, retainedName), bytes);
        documents.Add(new { path, retainedName, checksum = Convert.ToHexStringLower(expected), matched = true });
    }
    foreach (var path in new[] { caller, pdb, Path.ChangeExtension(caller, ".runtimeconfig.json"), Path.ChangeExtension(caller, ".deps.json"), Path.Combine(AppContext.BaseDirectory, "compile-references.txt") }) File.Copy(path, Path.Combine(output, Path.GetFileName(path)));
    Write("pdb-documents.json", documents);
}
    }
}
