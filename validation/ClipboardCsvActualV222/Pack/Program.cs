using System.IO.Compression;
using System.Reflection;
using System.Xml.Linq;

if (args.Length != 3) throw new ArgumentException("Pack references ACTOR FRESH_PROPS | freeze V214_SOURCE FRESH_FIXTURE");
string source = Path.GetFullPath(args[1]), target = Path.GetFullPath(args[2]);
if (args[0] == "references")
{
    Guard.Require(!File.Exists(target), "Fresh external references path required.");
    var files = Directory.GetFiles(source, "*.dll", SearchOption.AllDirectories).Where(path => Guard.ManagedMvid(path) is not null).Order(StringComparer.Ordinal).ToArray();
    Guard.Require(files.Length > 0, "Complete managed actor closure required.");
    var project = new XElement("Project", new XElement("ItemGroup", files.Select(path => new XElement("Reference", new XAttribute("Include", AssemblyName.GetAssemblyName(path).FullName!), new XElement("HintPath", path), new XElement("Private", "true")))));
    using (var stream = new FileStream(target, FileMode.CreateNew)) project.Save(stream);
    Guard.Save(target + ".identities.json", files.Select(path => new { path, identity = AssemblyName.GetAssemblyName(path).FullName, sha256 = Guard.Hash(path), mvid = Guard.ManagedMvid(path) }));
}
else
{
    Guard.Require(args[0] == "freeze" && !Directory.Exists(target), "freeze requires a fresh fixture directory.");
    Directory.CreateDirectory(target);
    foreach (string file in Frozen.Files)
    {
        using var input = File.OpenRead(Path.Combine(source, "records/frozen-caller", file + ".gz"));
        using var zip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new FileStream(Path.Combine(target, file), FileMode.CreateNew);
        zip.CopyTo(output);
    }
    Frozen.Verify(target);
}
