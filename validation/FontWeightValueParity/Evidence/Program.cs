using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using FontWeightValueParity.Evidence;

if (args.Length != 4) throw new ArgumentException("Expected actor directory, canonical caller DLL, focused runner DLL, and records directory.");
var actor = Path.GetFullPath(args[0]); var caller = Path.GetFullPath(args[1]); var runner = Path.GetFullPath(args[2]); var records = Path.GetFullPath(args[3]);
Directory.CreateDirectory(records);
var outputDirectory = Path.GetDirectoryName(runner)!;
var snapshots = new List<FrozenFile>
{
    FrozenFile.Capture("actor-dll", Path.Combine(actor, "PresentationCore.dll")),
    FrozenFile.Capture("actor-pdb", Path.Combine(actor, "PresentationCore.pdb")),
    FrozenFile.Capture("canonical-caller", caller),
    FrozenFile.Capture("canonical-caller-pdb", Path.ChangeExtension(caller, ".pdb")),
};
foreach (var path in Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories).Where(path => Path.GetExtension(path) is ".dll" or ".pdb").Order(StringComparer.Ordinal))
{
    var role = Path.GetFileName(path) switch
    {
        "PresentationCore.dll" => "loaded-product",
        "PresentationCore.pdb" => "loaded-product-pdb",
        "FontWeightValueParity.GenuineCaller.dll" => "loaded-caller",
        "FontWeightValueParity.GenuineCaller.pdb" => "loaded-caller-pdb",
        "FocusedTests.dll" => "loaded-runner",
        "FocusedTests.pdb" => "loaded-runner-pdb",
        _ => "runner-dependency:" + Path.GetRelativePath(outputDirectory, path),
    };
    snapshots.Add(FrozenFile.Capture(role, path));
}
var manifest = new ExecutionManifest(DateTime.UtcNow, snapshots.ToArray());
manifest.VerifyAllFiles();
var manifestPath = Path.Combine(records, "prelaunch-manifest.json");
File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, ExecutionManifest.JsonOptions));
var manifestSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(manifestPath)));
var runtimeReceipt = Path.Combine(records, "runtime-check.json");
if (File.Exists(runtimeReceipt)) File.Delete(runtimeReceipt);
var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
foreach (var argument in new[] { runner, "--coverage", "--coverage-output", "coverage.cobertura.xml", "--coverage-output-format", "cobertura", "--results-directory", Path.Combine(records, "actual-focused") }) start.ArgumentList.Add(argument);
start.Environment["FONT_WEIGHT_EXECUTION_MANIFEST"] = manifestPath;
start.Environment["FONT_WEIGHT_EXECUTION_MANIFEST_SHA256"] = manifestSha256;
using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start focused coverage runner.");
var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
await process.WaitForExitAsync();
File.WriteAllText(Path.Combine(records, "actual-focused.log"), await stdout + await stderr);
manifest.VerifyAllFiles();
if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(manifestPath))) != manifestSha256) throw new InvalidOperationException("Prelaunch manifest changed during collection.");
if (process.ExitCode != 0) throw new InvalidOperationException("Focused coverage runner failed with exit code " + process.ExitCode);
if (!File.Exists(runtimeReceipt)) throw new InvalidOperationException("Missing mandatory runtime path/MVID receipt.");
using var runtime = JsonDocument.Parse(File.ReadAllText(runtimeReceipt));
if (runtime.RootElement.GetProperty("manifestPath").GetString() != manifestPath || runtime.RootElement.GetProperty("manifestSha256").GetString() != manifestSha256 || !runtime.RootElement.GetProperty("passed").GetBoolean()) throw new InvalidOperationException("Runtime receipt was not bound to this prelaunch manifest.");
File.WriteAllText(Path.Combine(records, "post-collection-restoration.json"), JsonSerializer.Serialize(new { passed = true, manifestPath, manifestSha256, filesVerified = manifest.Files.Length, processExitCode = process.ExitCode, allDllPdbAndCanonicalCallerRestored = true, runtimeReceipt }, ExecutionManifest.JsonOptions));
Console.WriteLine("Guarded actor/caller runner binding and post-collection restoration PASS: " + manifest.Files.Length + " files.");
