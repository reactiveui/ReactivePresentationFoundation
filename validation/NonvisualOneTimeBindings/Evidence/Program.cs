using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    private static readonly string[] Names = ["RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml"];
    private static int Main(string[] args)
    {
        if (args.Length != 3 || File.Exists(args[2])) throw new ArgumentException("RUNS RUNTIME NEW_OUTPUT");
        var rows = new List<object>();
        var accepted = 0;
        var rejected = 0;
        var ownerCount = 0;
        foreach (var path in Directory.EnumerateFiles(args[0], "observation.json", SearchOption.AllDirectories).Order())
        {
            var stem = Path.GetDirectoryName(path)!;
            if (!Path.GetFileName(stem).StartsWith("NonvisualBinding.", StringComparison.Ordinal)) continue;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            var expectedReject = stem.EndsWith("-rejected", StringComparison.Ordinal);
            Require(File.ReadAllText(stem + ".exit").Trim() == (expectedReject ? "1" : "0"), "numeric exit: " + stem);
            Require(root.GetProperty("actualPrivateFramework").GetBoolean() && root.GetProperty("actualPrivateRequiredOwner").GetBoolean(), "private framework");
            Require(!root.TryGetProperty("observerError", out var observerError) || observerError.ValueKind == JsonValueKind.Null, "observer error");
            var fixture = root.GetProperty("fixture").GetString()!;
            var hash = Hash(fixture);
            Require(root.GetProperty("fixtureSha256Before").GetString() == hash && root.GetProperty("fixtureSha256After").GetString() == hash, "fixture hash");
            var actors = root.GetProperty("observedActorsDuringRun").EnumerateArray().ToArray();
            // SourceSdk references the implementation directly; the unused WindowsBase facade need not load.
            Require(Names.Where(n => n != "WindowsBase").All(n => actors.Any(a => a.GetProperty("Name").GetString() == n)), "all used private owners");
            foreach (var name in Names.Where(n => actors.Any(a => a.GetProperty("Name").GetString() == n)))
            {
                var actor = actors.Single(a => a.GetProperty("Name").GetString() == name);
                var expectedPath = Path.GetFullPath(Path.Combine(args[1], name + ".dll"));
                Require(actor.GetProperty("Path").GetString() == expectedPath && actor.GetProperty("Sha256").GetString() == Hash(expectedPath) && !actor.GetProperty("IsDefaultContext").GetBoolean(), "actual owner: " + name);
                ownerCount++;
            }
            if (expectedReject)
            {
                Require(!root.GetProperty("passed").GetBoolean() && root.GetProperty("error").GetProperty("type").GetString() == "System.NotSupportedException", "expected unsupported boundary");
                rejected++;
            }
            else
            {
                Require(root.GetProperty("passed").GetBoolean() && root.GetProperty("marker").GetInt32() == 31 && root.GetProperty("error").ValueKind == JsonValueKind.Null, "successful caller");
                accepted++;
            }
            rows.Add(new { observation = path, observationHash = Hash(path), fixture, fixtureHash = hash, expectedReject, passed = true });
        }
        Require(accepted == 7 && rejected == 12 && ownerCount == 107, "complete expected matrix");
        File.WriteAllText(args[2], JsonSerializer.Serialize(new { passed = true, accepted, expectedRejected = rejected, actualPrivateOwnerRecords = ownerCount, rows }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        return 0;
    }
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool value, string reason) { if (!value) throw new InvalidDataException(reason); }
}
