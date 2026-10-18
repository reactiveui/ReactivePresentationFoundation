using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class BaselineGuard
{
    // Read-only capture of the actual existing eight physical baseline assemblies.
    // This is a baseline identity guard; candidate hashes are sealed independently.
    private static readonly Dictionary<string, string> Expected = new(StringComparer.Ordinal)
    {
        ["PresentationFramework.dll"] = "256a6829e660e64f544c0d12f6ba2422308c4a1265fb62f16bb4ea5ac87ac018",
        ["PresentationCore.dll"] = "e5f005c5c5cb19e1121eb2b89bdbdf5c64357646354b279e9a23fec77086f9fc",
        ["WindowsBase.dll"] = "482eded98939f775bdd408cfa9c0a66c76d3eb47925513adc85a581089d944f3",
        ["RPF.WindowsBase.dll"] = "dbf8fcc76b6e5cb070e92bb07707a0e79ab076d33e5a674f02e6bd5baf048940",
        ["RPF.Core.dll"] = "f968a03ec1babe49b8f511657ec52697f95e9ceb9fc3896b31643bc2b6110ecc",
        ["System.Xaml.dll"] = "b20e73c0938602cfdc7bf36210f39b586994fa492ead07f1511091c1592187b2",
        ["ReactiveUI.Primitives.dll"] = "be645d1a548dcac7ddbce248ab61555499f3345f1ae7404610ec28e19215ce4f",
        ["AngleSharp.dll"] = "3b957dcbc83e406e32268f8d4ab1fe069691b11ca32823168e751a192812cfc6",
    };

    internal static void Verify(string directory)
    {
        var results = Expected.Select(pair =>
        {
            var path = Path.GetFullPath(Path.Combine(directory, pair.Key));
            var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
            if (hash != pair.Value) throw new InvalidDataException("Actual baseline assembly hash mismatch: " + path);
            var identity = AssemblyName.GetAssemblyName(path);
            if (identity.Name != Path.GetFileNameWithoutExtension(pair.Key)) throw new InvalidDataException("Baseline identity mismatch: " + path);
            return new { path, sha256 = hash, identity = identity.FullName };
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { baselineAssemblyCount = results.Length, actualExistingBaseline = true, inputs = results }));
    }
}
