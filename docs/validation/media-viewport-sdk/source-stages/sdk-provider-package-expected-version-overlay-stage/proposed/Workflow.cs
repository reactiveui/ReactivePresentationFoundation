using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

using static Contract;
internal static class PackageContractWorkflow
{
internal static async Task Execute(string[] args)
{
if (args.Length is < 4 or > 5 || args[0] is not ("run" or "inspect")) throw new ArgumentException("run|inspect SOURCE OUTPUT EXPECTED_VERSION [CORE_NATIVE_ROOT]");
Require(!string.IsNullOrWhiteSpace(args[3]), "Expected package version must be supplied explicitly.");
ValidationVersion = args[3];
var source = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
var native = args.Length == 5 ? Path.GetFullPath(args[4]) : null;
var compiler = Path.Combine(source, "artifacts/compiler");
var packages = Path.Combine(output, "packages");
var receipt = new Dictionary<string, object?> { ["scope"] = "Actual local net10.0 packages checked against a caller-supplied exact expected version; optional media/viewport engines absent; no publication, signing, full multi-framework or six-RID distribution gate claim.", ["source"] = source, ["version"] = ValidationVersion, ["expectedVersionArg"] = args[3], ["startedUtc"] = DateTimeOffset.UtcNow, ["status"] = "Started" };
var steps = new List<object>();
receipt["steps"] = steps;
Dictionary<string, string>? baseline = null;
var outputAllocated = false;
try
{
    if (args[0] == "run")
    {
        Require(!Directory.Exists(output) && !File.Exists(output), "Execution output must be fresh.");
        Require(!Directory.Exists(compiler), "Compiler output must be absent; preserve existing historical output separately before running.");
    }
    Directory.CreateDirectory(output);
    outputAllocated = true;
    foreach (var id in ids) Require(File.Exists(Path.Combine(source, $"src/{id}/{id}.csproj")), $"Missing explicit project {id}");
    Require(HashFile(Path.Combine(source, "src/RPF.Sdk/Sdk/WpfBootstrap.cs")) == BootstrapHash, "Reviewed final bootstrap guard differs.");
    baseline = Snapshot(source);
    receipt["sourceBefore"] = baseline;
    if (native is not null) receipt["coreNativeProvenance"] = NativeProvenance.ValidateNative(source, native);
    if (args[0] == "run")
    {
        Directory.CreateDirectory(packages);
        await ChildProcess.Run(source, output, receipt, steps, baseline!, "compiler-publish", ["publish", "src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj", "-c", "Release", "-f", "net10.0", "-p:TargetFrameworks=net10.0", $"-p:PackageVersion={ValidationVersion}", $"-p:Version={ValidationVersion}", "-o", compiler, "--disable-build-servers"]);
        foreach (var id in ids)
        {
            var argv = new List<string> { "pack", $"src/{id}/{id}.csproj", "-c", "Release", "-p:TargetFrameworks=net10.0", $"-p:PackageVersion={ValidationVersion}", $"-p:Version={ValidationVersion}", "-p:RPFOptionalNativeAssetsRoot=", "-p:RPFOptionalNativeNoticesRoot=", "-o", packages, "--disable-build-servers" };
            if (native is not null) argv.Add($"-p:RPFNativeAssetsRoot={native}");
            await ChildProcess.Run(source, output, receipt, steps, baseline!, id + "-pack", argv.ToArray());
        }
    }
    receipt["packages"] = PackageInspection.Inspect(source, compiler, packages, native);
    receipt["status"] = "All17ScopedLocalPackageContractsPassed";
}
catch (Exception error)
{
    receipt["status"] = "StoppedOnFailure";
    receipt["failure"] = error.ToString();
    Environment.ExitCode = 1;
}
finally
{
    if (baseline is not null)
    {
        var after = Snapshot(source);
        receipt["sourceAfter"] = after;
        var same = baseline.Count == after.Count && baseline.All(p => after.TryGetValue(p.Key, out var hash) && hash == p.Value);
        receipt["sourcesUnchanged"] = same;
        if (!same) { receipt["status"] = "StoppedOnSourceChange"; Environment.ExitCode = 1; }
    }
    receipt["finishedUtc"] = DateTimeOffset.UtcNow;
    if (outputAllocated) File.WriteAllText(Path.Combine(output, args[0] == "run" ? "receipt.json" : "inspection-receipt.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
}
Console.WriteLine(receipt["status"]);

}
}
