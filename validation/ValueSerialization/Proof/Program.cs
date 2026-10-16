// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xml.Linq;

var directory = Path.GetFullPath(args[0]);
var checks = new List<object>();
void Check(bool passed, string contract)
{
    checks.Add(new { contract, passed });
    if (!passed) throw new InvalidOperationException(contract);
}
string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
try
{
    foreach (var (revision, count) in new[] { ("revision005", 11), ("revision006", 2), ("sdk", 12) })
    {
        var inputs = Directory.GetFiles(Path.Combine(directory, revision), "observation.json", SearchOption.AllDirectories);
        Check(inputs.Length == count, "Actual caller inventory: " + revision);
        foreach (var path in inputs)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var result = document.RootElement;
            var method = revision + "/" + result.GetProperty("entryType").GetString() + "." + result.GetProperty("method").GetString();
            Check(result.GetProperty("passed").GetBoolean() && result.GetProperty("marker").GetInt32() == 31 && result.GetProperty("error").ValueKind == JsonValueKind.Null, "Real public call succeeds: " + method);
            Check(result.GetProperty("fixtureSha256Before").GetString() == result.GetProperty("fixtureSha256After").GetString(), "Caller bytes unchanged while running: " + method);
            Check(result.GetProperty("actualPrivateFramework").GetBoolean() && result.GetProperty("observerFailures").GetArrayLength() == 0, "Actual private framework/no observer error: " + method);
            using var fixtureImage = new PEReader(File.OpenRead(result.GetProperty("fixture").GetString() ?? throw new InvalidOperationException()));
            var fixtureMetadata = fixtureImage.GetMetadataReader();
            var referencesFacade = fixtureMetadata.AssemblyReferences.Any(handle => fixtureMetadata.GetString(fixtureMetadata.GetAssemblyReference(handle).Name) == "WindowsBase");
            Check(referencesFacade == (revision != "sdk"), "Actual compiler-selected facade ownership: " + method);
            var requiredOwners = new List<string> { "RPF.Core", "RPF.WindowsBase", "System.Xaml", "PresentationCore", "PresentationFramework" };
            if (referencesFacade) requiredOwners.Add("WindowsBase");
            foreach (var name in requiredOwners)
            {
                var matches = result.GetProperty("observedActorsDuringRun").EnumerateArray().Where(actor => actor.GetProperty("Name").GetString() == name).ToArray();
                Check(matches.Length == 1 && !matches[0].GetProperty("IsDefaultContext").GetBoolean(), "Actual private module: " + method + "/" + name);
                Check(string.Equals(matches[0].GetProperty("Sha256").GetString(), Hash(Path.Combine(directory, "products", name + ".dll")), StringComparison.OrdinalIgnoreCase), "Exact final product bytes: " + method + "/" + name);
            }
        }
    }
    foreach (var (runtime, count) in new[] { ("windowsbase-runtime", 344), ("presentation-runtime", 1564), ("skia-runtime", 159) })
    {
        Check(File.ReadAllText(Path.Combine(directory, runtime + "-run002.exit")).Trim() == "0", "Actual suite exit: " + runtime);
        var path = Directory.GetFiles(Path.Combine(directory, runtime + "-results002"), "*.trx").Single();
        var counters = XDocument.Load(path).Descendants().Single(element => element.Name.LocalName == "Counters");
        Check((int?)counters.Attribute("total") == count && (int?)counters.Attribute("passed") == count && (int?)counters.Attribute("failed") == 0, "All actual test outcomes: " + runtime);
    }
    foreach (var (name, bytes) in new[] { ("construct", 24), ("capability", 0), ("type-references", 0), ("string-discovery", 0), ("context-discovery", 0), ("property-context", 0),
        ("attribute-discovery", 24), ("property-discovery", 24), ("converter-discovery", 24), ("parse", 24), ("format", 0), ("positive-allocation", 4120), ("construction", 120), ("get-value", 0), ("allocation-control", 4120) })
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "measure", name + ".json")));
        var result = document.RootElement.GetProperty("result");
        Check(result.GetProperty("sameThread").GetBoolean(), "Same physical measurement thread: " + name);
        Check(result.GetProperty("iterations").GetInt32() == 4096 && result.GetProperty("bytesPerOperation").GetDouble() == bytes, "Observed per-operation allocation contract: " + name);
        if (name != "capability") Check(result.GetProperty("sinkAlive").GetBoolean(), "Nonempty actual measured result: " + name);
    }
    foreach (var (name, text) in new[] { ("Direct", "12.5"), ("Context", "ref:7") })
    {
        Check(File.ReadAllText(Path.Combine(directory, "Sample" + name + "-run.exit")).Trim() == "0" && File.ReadAllText(Path.Combine(directory, "Sample" + name + "-run.txt")).Trim() == text, "Actual dotnet run example: " + name);
    }
    using (var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "lifetime.json"))))
    {
        var result = document.RootElement.GetProperty("observations");
        Check(result.GetProperty("pluginTypeAndNamedRoundtrip").GetBoolean() && result.GetProperty("converterRoundtrip").GetBoolean() && result.GetProperty("unresolvedNameThrows").GetBoolean(), "Actual collectible-context conversion/loader cases.");
        Check(result.GetProperty("heldSerializersRootPlugin").GetBoolean() && result.GetProperty("serializerAndAdapterReleasedOnLiveIdleThread").GetBoolean() && result.GetProperty("threadAlive").GetBoolean(), "Held-instance positive control and released-instance collection on live idle thread.");
        Check(!result.GetProperty("unloadCompatibilityVerified").GetBoolean(), "Collectible type unloading is explicitly unverified.");
    }
    foreach (var name in new[] { "metadata-exact", "bcl-plugin-references" })
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, name + ".json")));
        Check(document.RootElement.GetProperty("passed").GetBoolean(), "Exact contract checker: " + name);
    }
    Check(File.ReadAllText(Path.Combine(directory, "SourceSdk-build003.exit")).Trim() == "0", "Actual SDK final compile succeeded.");
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, count = checks.Count, tests = 2067, canonicalNewMembers = 14, nativeWindowsVerified = false, collectibleTypeUnloadVerified = false, checks }));
    return 0;
}
catch (Exception error)
{
    Console.WriteLine(JsonSerializer.Serialize(new { passed = false, count = checks.Count, checks, error = error.GetType().FullName, error.Message }));
    return 1;
}
