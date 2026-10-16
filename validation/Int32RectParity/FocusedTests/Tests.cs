using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using Int32RectParityValidation;
public sealed class Tests
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuineObservable()
    {
        var manifestPath = Environment.GetEnvironmentVariable("INT32RECT_MANIFEST")!;
        var manifestSha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(manifestPath)));
        if (manifestSha != Environment.GetEnvironmentVariable("INT32RECT_MANIFEST_SHA256")) throw new InvalidOperationException("Immutable prelaunch manifest changed.");
        var manifest = ExecutionManifest.Read(manifestPath);
        manifest.VerifyFiles(originalsOnly: true);
        manifest.VerifyLoaded("RPF.WindowsBase.dll", typeof(Int32Rect).Assembly);
        manifest.VerifyLoaded("Int32RectParity.Genuine.dll", typeof(Calls).Assembly);
        var records = Environment.GetEnvironmentVariable("INT32RECT_RECORDS")!;
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(records, "genuine-observations.json")))!;
        var actual = Calls.Run();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name + ".dll";
            if (manifest.Files.Any(file => file.Role == "copy:" + name)) manifest.VerifyLoaded(name, assembly);
        }
        File.WriteAllText(Path.Combine(records, "actor-observations.json"), JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        var failures = expected.Zip(actual).Select((p, i) => (p, i)).Where(p => p.p.First != p.p.Second).Select(p => p.i + " expected: " + p.p.First + "\n  actual: " + p.p.Second).ToArray();
        if (expected.Length != actual.Length || failures.Length != 0) throw new InvalidOperationException("Genuine rows " + expected.Length + ", actor rows " + actual.Length + ":\n" + string.Join("\n", failures));
        File.WriteAllText(Path.Combine(records, "runtime-receipt.json"), JsonSerializer.Serialize(new { rowCount = actual.Length, actorPath = typeof(Int32Rect).Assembly.Location, actorMvid = typeof(Int32Rect).Assembly.ManifestModule.ModuleVersionId, callerPath = typeof(Calls).Assembly.Location, callerMvid = typeof(Calls).Assembly.ManifestModule.ModuleVersionId, allRowsMatch = true }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
