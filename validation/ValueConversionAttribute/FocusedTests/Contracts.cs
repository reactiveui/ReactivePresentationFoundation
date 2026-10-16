using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Data;

public sealed class Contracts
{
    [Test]
    public void GenuineCallerMatchesOracle()
    {
        var rows = JsonSerializer.SerializeToNode(Caller.Observe());
        var expected = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!["rows"];
        if (!JsonNode.DeepEquals(rows, expected)) throw new InvalidOperationException("Product contract differs from genuine managed oracle.");
        var assembly = typeof(ValueConversionAttribute).Assembly;
        var expectedPath = Path.Combine(AppContext.BaseDirectory, "PresentationFramework.dll");
        if (assembly.Location != expectedPath) throw new InvalidOperationException("Unexpected test runtime path.");
        var caller = typeof(Caller).Assembly;
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, loadedSha256 = Hash(assembly.Location), callerPath = caller.Location, callerSha256 = Hash(caller.Location), note = "Collector may instrument DLL and PDB during this run; loaded hash is not asserted equal to pristine bytes." }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
