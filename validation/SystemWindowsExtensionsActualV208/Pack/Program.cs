if (args.Length != 4) throw new ArgumentException("Pack CALLER_DIRECTORY OFFICIAL_EXTRACTED_PACKAGE SOURCE_ROOT NEW_FIXTURE_DIRECTORY");
string caller = Path.GetFullPath(args[0]), package = Path.GetFullPath(args[1]), source = Path.GetFullPath(args[2]), fixture = Path.GetFullPath(args[3]);
Guard.Require(!Directory.Exists(fixture), "Fresh fixture directory required.");
Directory.CreateDirectory(fixture);
var originals = new Dictionary<string, string>();
void Copy(string input, string relative)
{
    string destination = Path.Combine(fixture, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(input, destination);
    originals.Add(input, Guard.Hash(input));
}
foreach (string extension in new[] { ".dll", ".pdb" }) Copy(Path.Combine(caller, "ExtensionsBoundaryCallerV208" + extension), "callers/ExtensionsBoundaryCallerV208" + extension);
foreach (string tfm in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
{
    string upstream = tfm == "net11.0" ? "net10.0" : tfm;
    string input = Path.Combine(package, "runtimes", "win", "lib", upstream, "System.Windows.Extensions.dll");
    string destination = Path.Combine(fixture, "genuine", tfm, "System.Windows.Extensions.dll");
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(input, destination);
    originals.TryAdd(input, Guard.Hash(input));
}
// A genuine generic full owner provides an independent wrong-asset control.
Copy(Path.Combine(package, "lib", "net8.0", "System.Windows.Extensions.dll"), "generic/System.Windows.Extensions.dll");
foreach (string path in Directory.GetFiles(source, "*", SearchOption.AllDirectories).Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))) originals.TryAdd(path, Guard.Hash(path));
var files = Guard.Inventory(new[] { fixture }).ToDictionary(row => Path.GetRelativePath(fixture, row.Key), row => row.Value);
Guard.Save(Path.Combine(fixture, "manifest.json"), new { scope = "Independent public caller and original, full Microsoft assets; not a product or oracle execution receipt.", originals, files });
Guard.Fixture(fixture);
