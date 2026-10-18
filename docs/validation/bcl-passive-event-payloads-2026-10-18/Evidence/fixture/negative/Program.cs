// SPDX-License-Identifier: MIT
// Root-only fixture preparation. Does not load or execute candidate assemblies.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length is < 3 or > 4)
    throw new ArgumentException("BASE_MANIFEST MODE NEW_ATTEMPT_ROOT [REAL_UNUSED_SUPPORT_DLL]");
var mode = args[1];
string[] modes = ["manifest-sha", "file-sha", "mvid", "identity", "extra-file", "extra-directory", "unused-support", "missing-support", "wrong-member", "wrong-bcl-member"];
if (!modes.Contains(mode, StringComparer.Ordinal)) throw new ArgumentException("Unknown fixture mode.");
var root = Path.GetFullPath(args[2]);
if (Directory.Exists(root) || File.Exists(root)) throw new IOException("Fresh fixture root required.");
var manifest = JsonNode.Parse(File.ReadAllBytes(args[0]))!.AsObject();
Directory.CreateDirectory(Path.Combine(root, "caller")); Directory.CreateDirectory(Path.Combine(root, "candidates"));
var caller = manifest["Caller"]!.AsObject();
Copy(caller, "caller");
foreach (var owner in manifest["Owners"]!.AsArray()) Copy(owner!["Candidate"]!.AsObject(), "candidates");
foreach (var support in manifest["SupportClosure"]!.AsArray()) Copy(support!["Candidate"]!.AsObject(), "candidates");
var first = manifest["Owners"]!.AsArray()[0]!["Candidate"]!.AsObject();
switch (mode)
{
    case "manifest-sha": break; // Only the supplied SHA differs; manifest is otherwise valid.
    case "file-sha":
        using (var stream = new FileStream(first["Path"]!.GetValue<string>(), FileMode.Append)) stream.WriteByte(0x5a);
        break; // Deliberately retain the old binary pin.
    case "mvid": first["Mvid"] = "11111111-1111-1111-1111-111111111111"; break;
    case "identity": first["Identity"] = first["Identity"]!.GetValue<string>().Replace("Version=10.0.0.0", "Version=9.0.0.0", StringComparison.Ordinal); break;
    case "extra-file": File.WriteAllText(Path.Combine(root, "candidates", "unexpected.txt"), "extra directory entry"); break;
    case "extra-directory": Directory.CreateDirectory(Path.Combine(root, "candidates", "unexpected")); break;
    case "missing-support":
        var closure = manifest["SupportClosure"]!.AsArray();
        if (closure.Count == 0) throw new InvalidDataException("Use a successful base attempt with an actual demanded support DLL.");
        File.Delete(closure[0]!["Candidate"]!["Path"]!.GetValue<string>()); closure.RemoveAt(0); break;
    case "unused-support":
        if (args.Length != 4) throw new ArgumentException("Supply a real non-WPF DLL not referenced by the caller/candidates (for example the compiled NegativeControl.dll).");
        var supportPath = Path.Combine(root, "candidates", Path.GetFileName(args[3])); File.Copy(args[3], supportPath);
        manifest["SupportClosure"]!.AsArray().Add(new JsonObject { ["Candidate"] = Binary(supportPath), ["GenuineReference"] = null }); break;
    case "wrong-member":
    case "wrong-bcl-member":
        var path = caller["Path"]!.GetValue<string>(); var bytes = File.ReadAllBytes(path);
        var originalName = mode == "wrong-member" ? "get_PageNumber" : "get_Cancelled";
        var wrongName = mode == "wrong-member" ? "get_FakeNumber" : "get_Badcelled";
        var needle = Encoding.UTF8.GetBytes(originalName + "\0"); var offsets = new List<int>();
        for (var index = 0; index <= bytes.Length - needle.Length; index++)
            if (bytes.AsSpan(index, needle.Length).SequenceEqual(needle)) offsets.Add(index);
        if (offsets.Count != 1) throw new InvalidDataException("Expected one exact caller metadata string occurrence.");
        Encoding.UTF8.GetBytes(wrongName + "\0").CopyTo(bytes, offsets[0]);
        using (var stream = new MemoryStream(bytes, writable: false))
        using (var pe = new PEReader(stream))
        {
            var reader = pe.GetMetadataReader();
            if (reader.MemberReferences.Count(h => reader.GetString(reader.GetMemberReference(h).Name) == wrongName) != 1 ||
                reader.MemberReferences.Any(h => reader.GetString(reader.GetMemberReference(h).Name) == originalName))
                throw new InvalidDataException("Wrong-member fixture must mutate the actual emitted MemberRef name.");
        }
        File.WriteAllBytes(path, bytes); caller["Sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes)); break;
}
var output = Path.Combine(root, "root-inputs.json");
var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllBytes(output, manifestBytes);
var hash = Convert.ToHexStringLower(SHA256.HashData(manifestBytes));
if (mode == "manifest-sha") hash = (hash[0] == '0' ? "1" : "0") + hash[1..];
Console.WriteLine(hash);

void Copy(JsonObject pin, string directory)
{
    var source = pin["Path"]!.GetValue<string>(); var target = Path.Combine(root, directory, Path.GetFileName(source));
    File.Copy(source, target); pin["Path"] = target;
}
static JsonObject Binary(string path)
{
    var bytes = File.ReadAllBytes(path); using var stream = new MemoryStream(bytes, writable: false); using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader(); var definition = reader.GetAssemblyDefinition();
    var name = new AssemblyName { Name = reader.GetString(definition.Name), Version = definition.Version, CultureName = definition.Culture.IsNil ? "" : reader.GetString(definition.Culture) };
    name.SetPublicKey(reader.GetBlobBytes(definition.PublicKey));
    return new JsonObject { ["Path"] = Path.GetFullPath(path), ["Sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes)),
        ["Identity"] = name.FullName, ["Mvid"] = reader.GetGuid(reader.GetModuleDefinition().Mvid).ToString() };
}
