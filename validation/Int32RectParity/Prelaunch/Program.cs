using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Int32RectParityValidation;
var actor = Path.GetFullPath(args[0]);
var runner = Path.GetFullPath(args[1]);
var caller = Path.GetFullPath(args[2]);
var records = Path.GetFullPath(args[3]);
var files = new List<FrozenFile>();
foreach (var path in Directory.GetFiles(actor).Where(p => Path.GetExtension(p) is ".dll" or ".pdb").Concat(new[] { caller, Path.ChangeExtension(caller, ".pdb") }))
{
    var name = Path.GetFileName(path);
    var original = FrozenFile.Capture("original:" + name, path);
    var copy = FrozenFile.Capture("copy:" + name, Path.Combine(runner, name));
    if (original.Sha256 != copy.Sha256 || original.Mvid != copy.Mvid) throw new InvalidOperationException("Prelaunch copy differs: " + name);
    files.Add(original); files.Add(copy);
}
var manifest = new ExecutionManifest(files.ToArray());
manifest.VerifyFiles();
var manifestPath = Path.Combine(records, "prelaunch-manifest.json");
File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet");
start.ArgumentList.Add(Path.Combine(runner, "FocusedTests.dll"));
foreach (var option in args.Skip(4)) start.ArgumentList.Add(option);
start.Environment["INT32RECT_MANIFEST"] = manifestPath;
start.Environment["INT32RECT_MANIFEST_SHA256"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(manifestPath)));
start.Environment["INT32RECT_RECORDS"] = records;
using var process = Process.Start(start)!;
process.WaitForExit();
manifest.VerifyFiles();
File.WriteAllText(Path.Combine(records, "postlaunch.json"), JsonSerializer.Serialize(new { process.ExitCode, restoredAllOriginalAndCopiedDllPdbAndCaller = true, files }, new JsonSerializerOptions { WriteIndented = true }));
Environment.ExitCode = process.ExitCode;
