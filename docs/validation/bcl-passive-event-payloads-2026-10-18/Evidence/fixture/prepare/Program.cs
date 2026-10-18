// SPDX-License-Identifier: MIT
// Root-only metadata reader; never loads or executes any candidate assembly.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 5) throw new ArgumentException("SOURCE_ROOT CALLER_DLL HOST_DLL ISOLATED_CANDIDATE_DIRECTORY NEW_MANIFEST_JSON");
var sourceRoot = Path.GetFullPath(args[0]);
var candidateDirectory = Path.GetFullPath(args[3]);
var output = Path.GetFullPath(args[4]);
if (File.Exists(output) || Directory.Exists(output)) throw new IOException("Manifest output must be new.");
const string refs = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var owners = new[] { "PresentationFramework", "ReachFramework" };
var files = Directory.GetFileSystemEntries(candidateDirectory).Order(StringComparer.Ordinal).ToArray();
if (files.Any(p => !File.Exists(p) || Path.GetExtension(p) != ".dll")) throw new InvalidDataException("Candidate directory must contain only its exact DLLs.");
var candidates = files.Select(Binary).ToDictionary(p => new AssemblyName(p.Identity).Name!, StringComparer.Ordinal);
var supportAuthorities = new HashSet<string>(StringComparer.Ordinal) { "WindowsBase", "PresentationCore", "System.Xaml", "System.Windows.Input.Manipulations" };
var sources = new[] { "caller/Caller.cs", "caller/Caller.csproj", "host/Host.csproj", "host/Metadata.cs", "host/Program.cs", "prepare/Prepare.csproj", "prepare/Program.cs" };
var manifest = new
{
    Owners = owners.Select(name => new { Name = name, GenuineReference = Binary(Path.Combine(refs, name + ".dll")), Candidate = candidates[name] }).ToArray(),
    SupportClosure = candidates.Where(p => !owners.Contains(p.Key, StringComparer.Ordinal)).Select(p => new { Candidate = p.Value, GenuineReference = supportAuthorities.Contains(p.Key) ? Binary(Path.Combine(refs, p.Key + ".dll")) : null }).ToArray(),
    Caller = Binary(args[1]), Host = Binary(args[2]),
    SourcePins = sources.Select(p => { var path = Path.GetFullPath(Path.Combine(sourceRoot, p)); return new { Path = path, Sha256 = Hash(path) }; }).ToArray()
};
var bytesToWrite = JsonSerializer.SerializeToUtf8Bytes(manifest, new JsonSerializerOptions { WriteIndented = true });
using (var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write))
    stream.Write(bytesToWrite);
Console.WriteLine(Convert.ToHexStringLower(SHA256.HashData(bytesToWrite)));

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static Physical Binary(string path)
{
    path = Path.GetFullPath(path);
    for (string? part = path; part is not null; part = Path.GetDirectoryName(part))
        if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Reparse point in input path: " + part);
    // Hash and all metadata derive from a single byte capture; no independent path opens.
    var bytes = File.ReadAllBytes(path);
    using var stream = new MemoryStream(bytes, writable: false); using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var definition = reader.GetAssemblyDefinition();
    var name = new AssemblyName { Name = reader.GetString(definition.Name), Version = definition.Version,
        CultureName = definition.Culture.IsNil ? "" : reader.GetString(definition.Culture) };
    name.SetPublicKey(reader.GetBlobBytes(definition.PublicKey));
    return new(path, Convert.ToHexStringLower(SHA256.HashData(bytes)), name.FullName!, reader.GetGuid(reader.GetModuleDefinition().Mvid));
}
internal sealed record Physical(string Path, string Sha256, string Identity, Guid Mvid);
