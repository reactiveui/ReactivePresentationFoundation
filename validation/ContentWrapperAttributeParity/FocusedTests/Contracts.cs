using System.Reflection;
using System.Text.Json.Nodes;

public sealed class Contracts
{
    [Test]
    public void FrozenCanonicalCallerPreservesEveryOracleRow()
    {
        var directory = AppContext.BaseDirectory;
        var caller = System.Reflection.Assembly.LoadFrom(Path.Combine(directory, "Caller.dll"));
        caller.EntryPoint!.Invoke(null, [new[] { Path.Combine(directory, "System.Xaml.dll"), Path.Combine(directory, "observations.json"), Path.Combine(directory, "manifest.json") }]);
        File.WriteAllText(Path.Combine(directory, "runtime-identity.json"), System.Text.Json.JsonSerializer.Serialize(AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is "System.Xaml" or "Caller").Select(a => new { path=a.Location, mvid=a.ManifestModule.ModuleVersionId }),new System.Text.Json.JsonSerializerOptions {WriteIndented=true}));
        if (!JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "oracle.json"))), JsonNode.Parse(File.ReadAllText(Path.Combine(directory, "observations.json"))))) throw new InvalidOperationException("Canonical runtime rows differ");
    }
}
