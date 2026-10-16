using System.Text.Json;
using DurationValueParity.Validation;
if (args[0] == "verify")
{
    var frozen = ExecutionManifest.Read(args[1]);
    frozen.VerifyFiles();
    Console.WriteLine($"PASS: all {frozen.Files.Length} actor, runner and canonical caller inputs restored byte-identically.");
    return;
}
var actor = Path.GetFullPath(args[0]);
var runner = Path.GetFullPath(args[1]);
var files = Directory.GetFiles(actor).Where(path => Path.GetExtension(path) is ".dll" or ".pdb").Order(StringComparer.Ordinal).Select(path => FrozenFile.Capture("actor/" + Path.GetFileName(path), path))
    .Concat(Directory.GetFiles(runner).Where(path => Path.GetExtension(path) is ".dll" or ".pdb" || path.EndsWith(".deps.json", StringComparison.Ordinal) || path.EndsWith(".runtimeconfig.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(path => FrozenFile.Capture("runner/" + Path.GetFileName(path), path)))
    .Append(FrozenFile.Capture("canonical-caller", args[2])).ToArray();
var manifest = new ExecutionManifest(DateTime.UtcNow, files);
manifest.VerifyFiles();
File.WriteAllText(args[3], JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"PASS: all {files.Length} actor, runner and caller inputs frozen before launch; all executed product DLL/PDB pairs and canonical caller copies match.");
