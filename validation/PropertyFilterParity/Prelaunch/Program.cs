using System.Text.Json;
using PropertyFilterParity.Validation;
if (args[0] == "verify")
{
    var frozen = ExecutionManifest.Read(args[1]);
    frozen.VerifyFiles();
    Console.WriteLine($"PASS: all {frozen.Files.Length} actor, runner and canonical caller inputs restored byte-identically.");
    return;
}
var actor = Path.GetFullPath(args[0]);
var runner = Path.GetFullPath(args[1]);
if (actor == runner || Path.GetDirectoryName(Path.GetFullPath(args[2])) == runner) throw new InvalidOperationException("Frozen originals must be independent of runner.");
var files = Directory.GetFiles(actor).Where(path => Path.GetExtension(path) is ".dll" or ".pdb").Order(StringComparer.Ordinal).Select(path => FrozenFile.Capture("actor/" + Path.GetFileName(path), path))
    .Concat(Directory.GetFiles(runner).Where(path => Path.GetExtension(path) is ".dll" or ".pdb" || path.EndsWith(".deps.json", StringComparison.Ordinal) || path.EndsWith(".runtimeconfig.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(path => FrozenFile.Capture("runner/" + Path.GetFileName(path), path)))
    .Append(FrozenFile.Capture("canonical-caller", args[2])).Append(FrozenFile.Capture("canonical-caller-pdb", Path.ChangeExtension(args[2], ".pdb"))).ToArray();
var manifest = new ExecutionManifest(DateTime.UtcNow, files);
manifest.VerifyFiles();
File.WriteAllText(args[3], JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
var manifestSha = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[3])));
Console.WriteLine($"PASS: all {files.Length} actor, runner and caller inputs frozen before launch; all executed product DLL/PDB pairs and canonical caller copies match.");
if (args.Length > 4)
{
    var start = new System.Diagnostics.ProcessStartInfo(args[4]) { UseShellExecute = false };
    foreach (var argument in args.Skip(5)) start.ArgumentList.Add(argument);
    start.Environment["PROPERTY_FILTER_RECORDS"] = Path.GetDirectoryName(Path.GetFullPath(args[3]));
    start.Environment["PROPERTY_FILTER_MANIFEST_SHA"] = manifestSha;
    using var child = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("Child launch failed.");
    child.WaitForExit();
    manifest.VerifyFiles();
    if (Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[3]))) != manifestSha) throw new InvalidOperationException("Immutable manifest changed.");
    Environment.ExitCode = child.ExitCode;
}
