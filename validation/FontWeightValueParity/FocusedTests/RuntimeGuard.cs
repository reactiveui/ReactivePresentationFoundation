using System.Text.Json;
using System.Security.Cryptography;
using System.Windows;
using FontWeightValueParity.Evidence;
using FontWeightValueParity.Genuine;

namespace FontWeightValueParity.Contracts;

internal static class RuntimeGuard
{
    internal static void Verify()
    {
        var manifestPath = Environment.GetEnvironmentVariable("FONT_WEIGHT_EXECUTION_MANIFEST") ?? throw new InvalidOperationException("FONT_WEIGHT_EXECUTION_MANIFEST must identify the independent prelaunch receipt.");
        manifestPath = Path.GetFullPath(manifestPath);
        var manifestSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(manifestPath)));
        if (manifestSha256 != Environment.GetEnvironmentVariable("FONT_WEIGHT_EXECUTION_MANIFEST_SHA256")) throw new InvalidOperationException("Prelaunch manifest differs from launcher binding.");
        var manifest = ExecutionManifest.Read(manifestPath);
        manifest.VerifyOriginalsDuringCollection();
        var product = typeof(FontWeight).Assembly; var caller = typeof(Calls).Assembly; var runner = typeof(Contracts).Assembly;
        manifest.VerifyLoaded("loaded-product", product);
        manifest.VerifyLoaded("loaded-caller", caller);
        manifest.VerifyLoaded("loaded-runner", runner);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(manifestPath)!, "runtime-check.json"), JsonSerializer.Serialize(new
        {
            passed = true,
            manifestPath,
            manifestSha256,
            modules = new[] { product, caller, runner }.Select(assembly => new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId }).ToArray(),
            instrumentationPolicy = "No SHA comparison of instrumented copied DLLs during collection. Original inputs remain frozen; copied bytes and PDBs are verified before launch and after collector restoration."
        }, ExecutionManifest.JsonOptions));
    }
}
