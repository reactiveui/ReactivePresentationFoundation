using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class ClosureGuard
{
    internal static readonly string[] Names = ["PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp"];
    internal sealed record Input(string file, string sha256, string identity);

    internal static Input[] Verify(string directory, bool write = true)
    {
        directory = Path.GetFullPath(directory);
        var expected = Names.Select(n => n + ".dll").ToHashSet(StringComparer.Ordinal);
        var sealedFiles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(Path.Combine(directory, "CANDIDATE-SHA256SUMS")))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit))
                throw new InvalidDataException("Invalid SHA256 manifest row: " + line);
            var filename = parts[1].StartsWith('*') ? parts[1][1..] : parts[1];
            // Only a basename or its exact absolute path is accepted; no traversal or aliases.
            var basename = Path.GetFileName(filename);
            if (!expected.Contains(basename) || (filename != basename && filename != Path.Combine(directory, basename)))
                throw new InvalidDataException("Manifest entry outside exact eight-file closure: " + filename);
            if (!sealedFiles.TryAdd(basename, parts[0].ToLowerInvariant()))
                throw new InvalidDataException("Duplicate manifest entry: " + filename);
        }
        if (sealedFiles.Count != Names.Length) throw new InvalidDataException("Exactly eight unique manifest rows required.");
        var inputs = Names.Select(name =>
        {
            var file = Path.Combine(directory, name + ".dll");
            var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
            if (actual != sealedFiles[name + ".dll"]) throw new InvalidDataException("Sealed closure mismatch: " + file);
            var identity = AssemblyName.GetAssemblyName(file);
            if (identity.Name != name) throw new InvalidDataException("Wrong assembly: " + file);
            var token = name switch
            {
                "WindowsBase" or "PresentationCore" or "PresentationFramework" => "31bf3856ad364e35",
                "System.Xaml" => "b77a5c561934e089",
                _ => null
            };
            if (token is not null && identity.FullName != $"{name}, Version=10.0.0.0, Culture=neutral, PublicKeyToken={token}")
                throw new InvalidDataException("Wrong canonical WPF identity: " + identity.FullName);
            return new Input(file, actual, identity.FullName!);
        }).ToArray();
        if (write) Console.WriteLine(JsonSerializer.Serialize(new { passed = true, inputs }));
        return inputs;
    }
}
