using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;

if (args.Length != 1) throw new ArgumentException("Usage: BitmapWindowsCapture output-directory");
var output = Path.GetFullPath(args[0]);
Directory.CreateDirectory(output);
if (Directory.EnumerateFiles(output, "*.json").Any()) throw new IOException("Use a fresh capture directory.");
string status = "HOLD";
string? diagnostic = null;
try
{
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Genuine Windows WPF capture requires Windows.");
    CaptureSources();
    var references = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "compile-references.txt"));
    var wpfReference = references.Single(path => Path.GetFileName(path) == "PresentationCore.dll");
    if (!wpfReference.Replace('\\', '/').Contains("/Microsoft.WindowsDesktop.App.Ref/10.0.13/ref/net10.0/", StringComparison.OrdinalIgnoreCase))
        throw new InvalidDataException("Compile proof requires the physical WindowsDesktop reference pack 10.0.13.");
    Write("compile-identities.json", references.Select(Identity).ToArray());
    var actor = typeof(BitmapSizeOptions).Assembly;
    if (actor.GetName().Name != "PresentationCore" || actor.GetName().Version != new Version(10, 0, 0, 0) ||
        Convert.ToHexStringLower(actor.GetName().GetPublicKeyToken()!) != "31bf3856ad364e35" ||
        actor.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))
        throw new InvalidDataException("Runtime actor is not the genuine Microsoft implementation.");
    if (AppDomain.CurrentDomain.GetAssemblies().Any(IsProduct)) throw new InvalidDataException("RPF assembly loaded into genuine capture.");
    // Keep the exact returned JSON, including every original nine-field exception object.
    var availability = BitmapOptionsReferenceCalls.Availability();
    File.WriteAllText(Path.Combine(output, "availability.raw.json"), availability);
    using var parsed = JsonDocument.Parse(availability);
    if (parsed.RootElement.GetArrayLength() != 5 || parsed.RootElement.EnumerateArray().Any(row => row.GetProperty("error").ValueKind != JsonValueKind.Null))
        throw new InvalidOperationException("Availability failed; Run is forbidden.");
    var result = BitmapOptionsReferenceCalls.Run();
    File.WriteAllText(Path.Combine(output, "run.raw.json"), result);
    if (AppDomain.CurrentDomain.GetAssemblies().Any(IsProduct)) throw new InvalidDataException("RPF assembly loaded into genuine capture.");
    status = "CAPTURED_REVIEW_REQUIRED";
}
catch (Exception error)
{
    diagnostic = error.ToString();
    Environment.ExitCode = 2;
}
finally
{
    var assemblies = AppDomain.CurrentDomain.GetAssemblies();
    Write("receipt.json", new
    {
        status, diagnostic, utc = DateTimeOffset.UtcNow, os = RuntimeInformation.OSDescription,
        osArchitecture = RuntimeInformation.OSArchitecture.ToString(), processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
        runtime = RuntimeInformation.FrameworkDescription, environmentVersion = Environment.Version.ToString(),
        process = Environment.ProcessPath, commandLine = Environment.CommandLine,
        frameworkPhysicalDirectory = RuntimeEnvironment.GetRuntimeDirectory(),
        unexpectedProductDependency = assemblies.Any(IsProduct),
        assemblies = assemblies.Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location)).Select(a => Identity(a.Location)).ToArray(),
        // Redirected capture.log is still open here; the wrapper hashes finalized artifacts.
        outputs = Directory.GetFiles(output).Where(path => Path.GetFileName(path) != "capture.log").Select(Hash).ToArray(),
        ci = new { runId = Environment.GetEnvironmentVariable("GITHUB_RUN_ID"), sha = Environment.GetEnvironmentVariable("GITHUB_SHA"), attempt = Environment.GetEnvironmentVariable("GITHUB_RUN_ATTEMPT") },
    });
}

static bool IsProduct(Assembly assembly) => assembly.GetName().Name?.StartsWith("RPF.", StringComparison.Ordinal) == true;
void Write(string name, object value) => File.WriteAllText(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
static object Hash(string path) => new { path = Path.GetFullPath(path), bytes = new FileInfo(path).Length, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) };
static object Identity(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var name = AssemblyName.GetAssemblyName(path);
    return new
    {
        file = Hash(path), fullName = name.FullName, publicKey = Convert.ToHexStringLower(name.GetPublicKey() ?? []),
        mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid), fileVersion = FileVersionInfo.GetVersionInfo(path).FileVersion,
        productVersion = FileVersionInfo.GetVersionInfo(path).ProductVersion,
        peMachine = pe.PEHeaders.CoffHeader.Machine.ToString(), peCharacteristics = pe.PEHeaders.CoffHeader.Characteristics.ToString(),
        references = reader.AssemblyReferences.Select(h => reader.GetAssemblyReference(h)).Select(r => new { name = reader.GetString(r.Name), version = r.Version.ToString(), publicKeyOrToken = Convert.ToHexStringLower(reader.GetBlobBytes(r.PublicKeyOrToken)), flags = r.Flags.ToString() }).ToArray(),
    };
}
[SuppressMessage("Security", "CA5350", Justification = "SHA1 is used only when declared by a legacy PDB source-checksum record; retained artifact provenance uses SHA256.")]
void CaptureSources()
{
    var caller = Assembly.GetExecutingAssembly().Location;
    var pdb = Path.ChangeExtension(caller, ".pdb");
    using var stream = File.OpenRead(pdb);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
    var reader = provider.GetMetadataReader();
    var documents = new List<object>();
    var destination = Path.Combine(output, "sources");
    Directory.CreateDirectory(destination);
    foreach (var handle in reader.Documents)
    {
        var document = reader.GetDocument(handle);
        var original = reader.GetString(document.Name);
        var bytes = File.ReadAllBytes(original);
        var algorithm = reader.GetGuid(document.HashAlgorithm);
        var expected = reader.GetBlobBytes(document.Hash);
        var actual = algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(bytes) : algorithm == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") ? SHA1.HashData(bytes) : throw new InvalidDataException("Unknown source hash algorithm.");
        if (!actual.SequenceEqual(expected)) throw new InvalidDataException("PDB source hash mismatch: " + original);
        var retained = Path.Combine(destination, documents.Count.ToString("D4") + "-" + Path.GetFileName(original));
        File.WriteAllBytes(retained, bytes);
        documents.Add(new { original, retained, algorithm, checksum = Convert.ToHexStringLower(expected), checksumMatched = true, file = Hash(retained) });
    }
    File.Copy(caller, Path.Combine(output, Path.GetFileName(caller)));
    File.Copy(pdb, Path.Combine(output, Path.GetFileName(pdb)));
    foreach (var name in new[] { "BitmapWindowsCapture.runtimeconfig.json", "BitmapWindowsCapture.deps.json", "compile-references.txt" })
        File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(output, name));
    Write("pdb-sources.json", new { caller = Identity(caller), pdb = Hash(pdb), documents });
}
 