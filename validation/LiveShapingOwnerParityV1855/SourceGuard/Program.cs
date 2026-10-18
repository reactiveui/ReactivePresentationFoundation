using System.Text.Json;

if (args.Length != 1) throw new ArgumentException("Pass the isolated migrated repository root.");
var root = Path.GetFullPath(args[0]);
const string oldDeclaration = "src/RPF.WindowsBase/ComponentModel/ICollectionViewLiveShaping.cs";
const string directDeclaration = "src/RPF.WindowsBase.Facade/ComponentModel/ICollectionViewLiveShaping.cs";
if (File.Exists(Path.Combine(root, oldDeclaration))) throw new InvalidDataException("Old declaration remains.");
var body = File.ReadAllText(Path.Combine(root, directDeclaration));
if (!body.Contains("#nullable disable", StringComparison.Ordinal) || !body.Contains("public interface ICollectionViewLiveShaping", StringComparison.Ordinal)) throw new InvalidDataException("Missing nullable-oblivious public interface declaration.");
var forwarders = File.ReadAllText(Path.Combine(root, "src/RPF.WindowsBase.Facade/TypeForwarders.cs"));
if (forwarders.Contains("ICollectionViewLiveShaping", StringComparison.Ordinal)) throw new InvalidDataException("Facade still forwards direct-owned interface.");
var baseProject = File.ReadAllText(Path.Combine(root, "src/RPF.WindowsBase/RPF.WindowsBase.csproj"));
if (baseProject.Contains("RPF.WindowsBase.Facade", StringComparison.Ordinal)) throw new InvalidDataException("Invalid Base-to-Facade edge.");
var mentions = new List<string>();
foreach (var directory in new[] { "src", "schema", "tools", "artifacts/generators" }) Scan(Path.Combine(root, directory));
if (mentions.Count != 1 || mentions[0] != directDeclaration) throw new InvalidDataException("Unexpected production dependency: " + JsonSerializer.Serialize(mentions));
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, directSource = directDeclaration, productionMentions = mentions, baseToFacade = false }));

void Scan(string directory)
{
    if (!Directory.Exists(directory)) return;
    foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
    {
        if (Directory.Exists(entry))
        {
            if (Path.GetFileName(entry) is not ("bin" or "obj")) Scan(entry);
            continue;
        }
        if (Path.GetExtension(entry) is not (".cs" or ".template" or ".json")) continue;
        if (File.ReadAllText(entry).Contains("ICollectionViewLiveShaping", StringComparison.Ordinal)) mentions.Add(Path.GetRelativePath(root, entry).Replace(Path.DirectorySeparatorChar, '/'));
    }
}
