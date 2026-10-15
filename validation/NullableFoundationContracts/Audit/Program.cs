using System.Security.Cryptography;
using System.Text.Json;

namespace NullableFoundationAudit;

internal static class Program
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        if (args is ["metadata", var wpf, var framework, var candidate, var output])
        {
            return MetadataCheck.Run(wpf, framework, candidate, output);
        }

        if (args is ["bodies", var before, var after, var paths, var result])
        {
            return BodyCheck.Run(before, after, paths, result);
        }

        throw new ArgumentException("Usage: metadata WPF-REFERENCE-DIRECTORY FRAMEWORK-REFERENCE-DIRECTORY CANDIDATE-DIRECTORY NEW-OUTPUT.json | bodies BEFORE-SOURCE-ROOT AFTER-SOURCE-ROOT PATHS.txt NEW-OUTPUT.json");
    }

    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    internal static object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Hash(path), bytes = new FileInfo(path).Length };

    internal static void Write(string output, object value)
    {
        if (File.Exists(output)) throw new IOException("Output must be new.");
        File.WriteAllText(output, JsonSerializer.Serialize(value, Json) + "\n");
    }
}
