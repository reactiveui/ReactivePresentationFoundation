using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var package, var outputDirectory, var manifestPath]) throw new ArgumentException("VERIFIED_PACKAGE NEW_DIRECTORY NEW_MANIFEST");
const string packageHash = "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2";
const string packageId = "Microsoft.WindowsDesktop.App.Runtime.win-x64";
const string version = "10.0.13";
const string member = "runtimes/win-x64/lib/net10.0/WindowsBase.dll";
if (Hash(package) != packageHash) throw new InvalidDataException("Verified official package hash changed.");
if (Directory.Exists(outputDirectory) || File.Exists(manifestPath)) throw new IOException("Outputs must be new.");
using var archive = ZipFile.OpenRead(package);
var nuspec = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
using var inputMetadata = nuspec.Open();
var metadata = XDocument.Load(inputMetadata).Descendants().Single(element => element.Name.LocalName == "metadata");
string Value(string name) => metadata.Elements().Single(element => element.Name.LocalName == name).Value;
if (Value("id") != packageId || Value("version") != version) throw new InvalidDataException("Official package identity changed.");
var entry = archive.Entries.Single(item => item.FullName == member);
if (entry.Length is <= 0 or > 16 * 1024 * 1024) throw new InvalidDataException("Exact managed asset length outside bound.");
Directory.CreateDirectory(outputDirectory);
var path = Path.GetFullPath(Path.Combine(outputDirectory, "WindowsBase.dll"));
using (var input = entry.Open()) using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write)) input.CopyTo(output, 65536);
if (new FileInfo(path).Length != entry.Length) throw new InvalidDataException("Extracted length changed.");
var identity = AssemblyName.GetAssemblyName(path);
if (identity.Name != "WindowsBase" || identity.Version != new Version(10, 0, 0, 0) || Convert.ToHexStringLower(identity.GetPublicKeyToken() ?? []) != "31bf3856ad364e35") throw new InvalidDataException("Wrong official runtime assembly.");
using var file = File.OpenRead(path);
using var pe = new PEReader(file);
var reader = pe.GetMetadataReader();
var referenceAssembly = false;
string? framework = null;
foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
{
    var attribute = reader.GetCustomAttribute(handle);
    if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
    var parent = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
    if (parent.Kind != HandleKind.TypeReference) continue;
    var type = reader.GetTypeReference((TypeReferenceHandle)parent);
    var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    if (name == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute") referenceAssembly = true;
    if (name == "System.Runtime.Versioning.TargetFrameworkAttribute")
    {
        var blob = reader.GetBlobReader(attribute.Value);
        if (blob.ReadUInt16() != 1) throw new InvalidDataException("Invalid public framework attribute blob.");
        framework = blob.ReadSerializedString();
    }
}
if (referenceAssembly || framework != ".NETCoreApp,Version=v10.0") throw new InvalidDataException("Reference/target framework guard failed.");
var group = reader.TypeDefinitions.Select(handle => reader.GetTypeDefinition(handle)).Single(type => reader.GetString(type.Namespace) == "System.ComponentModel" && reader.GetString(type.Name) == "GroupDescription");
var result = new { PackageId = packageId, PackageVersion = version, PackagePath = Path.GetFullPath(package), PackageSha256 = packageHash, Member = member,
    Asset = new { Path = path, Sha256 = Hash(path), Identity = identity.FullName, Bytes = entry.Length },
    referenceAssembly, framework, machine = pe.PEHeaders.CoffHeader.Machine.ToString(), corFlags = pe.PEHeaders.CorHeader?.Flags.ToString(), managedNativeHeaderSize = pe.PEHeaders.CorHeader?.ManagedNativeHeaderDirectory.Size,
    groupPublicFlags = group.Attributes.ToString(), scope = "Exact ZIP member copy, public assembly/type/attribute metadata only; no Microsoft class execution, bodies or private fields." };
File.WriteAllText(manifestPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, manifest = Path.GetFullPath(manifestPath), assetHash = Hash(path), member, bytes = entry.Length }));
static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
