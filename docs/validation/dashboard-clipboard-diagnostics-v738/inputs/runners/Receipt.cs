using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
string rootPath = "/workspace/ReactivePresentationFoundation";
string artifactPath = rootPath + "/artifacts/dashboard-clipboard-v738/";
string binary = File.ReadAllText(artifactPath + "coverage-test-binary.txt").Trim();
string toolDir = "/tmp/rpf-llvm-tools-v444/llvm-tools-1.99.0-x86_64-unknown-linux-gnu/llvm-tools-preview/lib/rustlib/x86_64-unknown-linux-gnu/bin/";
string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
using var data = JsonDocument.Parse(File.ReadAllText("/tmp/rpf-window-v763-coverage.json"));
var report = data.RootElement.GetProperty("data")[0];
string[] names = report.GetProperty("files").EnumerateArray().Select(f => f.GetProperty("filename").GetString()!).Order(StringComparer.Ordinal).ToArray();
var receipt = new Dictionary<string, object?>
{
 ["schema"] = "rpf-clipboard-coverage-v1", ["sourceRoot"] = rootPath,
 ["lcovPath"] = "/tmp/rpf-window-v763-coverage.lcov", ["jsonPath"] = "/tmp/rpf-window-v763-coverage.json",
 ["testProcessCount"] = 1, ["testPassed"] = 25, ["testFailed"] = 0, ["mergedRuns"] = 1,
 ["collectorExclusions"] = Array.Empty<string>(), ["rustcBootstrap"] = "1", ["rustflags"] = "-C instrument-coverage -Z coverage-options=branch",
 ["testCommand"] = binary + " clipboard::windows_ --test-threads=1",
 ["cargoBuildCommand"] = "cargo test --locked --manifest-path native/rpf-window/Cargo.toml --lib --no-run --message-format=json",
 ["rustcVersion"] = "rustc 1.99.0 (b940084d7 2026-09-28)", ["llvmMajor"] = 23,
 ["binaryPath"] = binary, ["llvmCovPath"] = toolDir + "llvm-cov", ["llvmProfdataPath"] = toolDir + "llvm-profdata",
 ["testLogPath"] = artifactPath + "cargo-coverage-tests.log", ["profiles"] = new[] { "/tmp/rpf-window-v763-only-tests.profraw" },
 ["sourceBeforePath"] = artifactPath + "coverage-source-before.sha256", ["sourceAfterCheckPath"] = artifactPath + "coverage-source-after-check.log",
 ["baselineSha256"] = Hash(rootPath + "/artifacts/dashboard-clipboard-v434/clipboard-baseline.rs"), ["reportFileCount"] = names.Length,
 ["reportFileNamesSha256"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', names) + "\n"))),
 ["reportTotals"] = report.GetProperty("totals").Clone(),
 ["sourceSha256"] = File.ReadAllLines(artifactPath + "coverage-source-before.sha256").ToDictionary(line => line[66..], line => line[..64], StringComparer.Ordinal),
};
foreach (string key in new[] { "lcov", "json", "binary", "llvmCov", "llvmProfdata", "testLog", "sourceBefore", "sourceAfterCheck" }) receipt[key + "Sha256"] = Hash((string)receipt[key + "Path"]!);
receipt["profileSha256"] = Hash("/tmp/rpf-window-v763-only-tests.profraw");
using var output = new FileStream(artifactPath + "coverage-receipt.json", FileMode.CreateNew, FileAccess.Write);
using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
writer.WriteStartObject();
foreach (var pair in receipt)
{
    writer.WritePropertyName(pair.Key);
    switch (pair.Value)
    {
        case null: writer.WriteNullValue(); break;
        case string text: writer.WriteStringValue(text); break;
        case int number: writer.WriteNumberValue(number); break;
        case string[] array:
            writer.WriteStartArray(); foreach (string text in array) writer.WriteStringValue(text); writer.WriteEndArray(); break;
        case Dictionary<string, string> source:
            writer.WriteStartObject(); foreach (var entry in source) writer.WriteString(entry.Key, entry.Value); writer.WriteEndObject(); break;
        case JsonElement element: element.WriteTo(writer); break;
        default: throw new InvalidDataException("Unexpected receipt value.");
    }
}
writer.WriteEndObject();
writer.Flush();
