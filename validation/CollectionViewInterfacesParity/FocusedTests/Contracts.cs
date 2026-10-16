using System.Reflection;
using System.Text.Json;
using System.ComponentModel;
using CollectionViewInterfacesParity.Validation;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesAllOfficialPublicRows()
    {
        var records = Environment.GetEnvironmentVariable("COLLECTION_VIEW_INTERFACES_RECORDS") ?? throw new InvalidOperationException("COLLECTION_VIEW_INTERFACES_RECORDS required.");
        var manifestHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(records, "prelaunch-manifest.json"))));
        if (manifestHash != Environment.GetEnvironmentVariable("COLLECTION_VIEW_INTERFACES_MANIFEST_SHA")) throw new InvalidOperationException("Manifest binding mismatch.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        manifest.VerifyOriginalsDuringCollection();
        var assemblies = new[] { typeof(IItemProperties).Assembly, typeof(Calls).Assembly, System.Reflection.Assembly.Load("WindowsBase"), System.Reflection.Assembly.Load("PresentationCore"), System.Reflection.Assembly.Load("RPF.WindowsBase"), System.Reflection.Assembly.Load("System.Xaml"), System.Reflection.Assembly.Load("RPF.Core") };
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
