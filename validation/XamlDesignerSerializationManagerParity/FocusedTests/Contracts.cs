using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using XamlDesignerSerializationManagerParity.Validation;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesAllOfficialPublicRows()
    {
        var records = Environment.GetEnvironmentVariable("DESIGNER_MANAGER_RECORDS") ?? throw new InvalidOperationException("DESIGNER_MANAGER_RECORDS required.");
        var manifestHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(records, "prelaunch-manifest.json"))));
        if (manifestHash != Environment.GetEnvironmentVariable("DESIGNER_MANAGER_MANIFEST_SHA")) throw new InvalidOperationException("Manifest binding mismatch.");
        var manifest = ExecutionManifest.Read(Path.Combine(records, "prelaunch-manifest.json"));
        manifest.VerifyOriginalsDuringCollection();
        var assemblies = new[] { typeof(XamlDesignerSerializationManager).Assembly, typeof(Calls).Assembly, System.Reflection.Assembly.Load("PresentationCore"), System.Reflection.Assembly.Load("RPF.WindowsBase"), System.Reflection.Assembly.Load("WindowsBase"), System.Reflection.Assembly.Load("System.Xaml"), System.Reflection.Assembly.Load("RPF.Core") };
        foreach (var assembly in assemblies) manifest.VerifyLoaded(assembly);
        File.WriteAllText(Path.Combine(records, "runtime-inputs.json"), JsonSerializer.Serialize(assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid=assembly.ManifestModule.ModuleVersionId, originalSha256=manifest.Find("runner/"+Path.GetFileName(assembly.Location)).Sha256 }), new JsonSerializerOptions { WriteIndented=true }));
        var actual = Calls.Run();
        File.WriteAllText(Path.Combine(records,"actual-public-results.json"), actual);
        using var expectedRows = JsonDocument.Parse(File.ReadAllText(Path.Combine(records,"genuine-public-oracle.json")));
        using var actualRows = JsonDocument.Parse(actual);
        if (!JsonElement.DeepEquals(expectedRows.RootElement,actualRows.RootElement)) throw new InvalidOperationException("Public oracle mismatch.");
        // Product-only integration: the future serializer must receive the exact
        // original writer. No Microsoft private members are inspected.
        var writerProperty = typeof(XamlDesignerSerializationManager).GetProperty("XmlWriter", BindingFlags.Instance | BindingFlags.NonPublic)!;
        using var writer = System.Xml.XmlWriter.Create(new System.Text.StringBuilder());
        if (!ReferenceEquals(writer, writerProperty.GetValue(new XamlDesignerSerializationManager(writer)))) throw new InvalidOperationException("Original writer identity lost.");
        if (writerProperty.GetValue(new XamlDesignerSerializationManager(null!)) is not null) throw new InvalidOperationException("Null writer changed.");
        manifest.VerifyOriginalsDuringCollection();
    }
}
