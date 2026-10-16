using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using DesignerSerializationOptionsParity.Validation;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesAllOfficialPublicRows()
    {
        var records = Environment.GetEnvironmentVariable("DESIGNER_OPTIONS_RECORDS") ?? throw new InvalidOperationException("DESIGNER_OPTIONS_RECORDS required.");
        var manifestHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(records, "prelaunch-manifest.json"))));
        if (manifestHash != Environment.GetEnvironmentVariable("DESIGNER_OPTIONS_MANIFEST_SHA")) throw new InvalidOperationException("Manifest binding mismatch.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        manifest.VerifyOriginalsDuringCollection();
        var assemblies = new[] { typeof(DesignerSerializationOptionsAttribute).Assembly, typeof(Calls).Assembly, System.Reflection.Assembly.Load("WindowsBase") };
        foreach (var assembly in assemblies) manifest.VerifyLoaded(assembly);
        File.WriteAllText(Path.Combine(records, "runtime-inputs.json"), JsonSerializer.Serialize(assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid=assembly.ManifestModule.ModuleVersionId, originalSha256=manifest.Find("runner/"+Path.GetFileName(assembly.Location)).Sha256 }), new JsonSerializerOptions { WriteIndented=true }));
        var actual = Calls.Run();
        File.WriteAllText(Path.Combine(records,"actual-public-results.json"), actual);
        using var expectedRows = JsonDocument.Parse(File.ReadAllText(Path.Combine(records,"genuine-public-oracle.json")));
        using var actualRows = JsonDocument.Parse(actual);
        if (!JsonElement.DeepEquals(expectedRows.RootElement,actualRows.RootElement)) throw new InvalidOperationException("Public oracle mismatch.");
        manifest.VerifyOriginalsDuringCollection();
    }
}
