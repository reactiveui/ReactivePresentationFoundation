using System.Reflection;
using System.Security.Cryptography;

internal static class ClosureGuard
{
    internal static void Verify(string[]? arguments = null)
    {
        var manifest = Environment.GetEnvironmentVariable("EDITABLE_ADD_ITEM_CLOSURE_MANIFEST");
        if (arguments is { Length: > 0 })
        {
            if (arguments.Length != 2 || arguments[0] != "--closure-manifest")
                throw new ArgumentException("Usage: CallerHost --closure-manifest <absolute SHA256SUMS path>");
            manifest = arguments[1];
        }
        if (string.IsNullOrWhiteSpace(manifest) || !Path.IsPathFullyQualified(manifest))
            throw new InvalidOperationException("Supply an absolute expected SHA-256 manifest with --closure-manifest or EDITABLE_ADD_ITEM_CLOSURE_MANIFEST.");

        string[] names = ["PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp"];
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(manifest))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (line.Length < 67 || !line.AsSpan(0, 64).ToString().All(Uri.IsHexDigit) || line[64] != ' ' || (line[65] != ' ' && line[65] != '*'))
                throw new InvalidDataException("Expected sha256sum format in manifest: " + manifest);
            var fileName = Path.GetFileName(line[66..]);
            if (!names.Any(name => fileName == name + ".dll") || !expected.TryAdd(fileName, line[..64]))
                throw new InvalidDataException("Unexpected or duplicate closure member: " + fileName);
        }
        if (expected.Count != names.Length)
            throw new InvalidDataException("Expected manifest must contain exactly the eight physical closure DLLs.");

        foreach (var name in names)
        {
            var path = Path.Combine(AppContext.BaseDirectory, name + ".dll");
            if (!File.Exists(path)) throw new FileNotFoundException("Physical candidate closure incomplete", path);
            var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
            if (!string.Equals(actual, expected[name + ".dll"], StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Candidate closure SHA-256 mismatch: " + path);
            var loaded = System.Reflection.Assembly.Load(new AssemblyName(name));
            if (Path.GetFullPath(loaded.Location) != Path.GetFullPath(path))
                throw new InvalidOperationException("Fallback assembly loaded: " + loaded.Location);
            var diskIdentity = AssemblyName.GetAssemblyName(path);
            if (diskIdentity.Name != name || loaded.FullName != diskIdentity.FullName)
                throw new InvalidDataException("Loaded identity differs from physical closure: " + name);
            if (name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml")
            {
                var token = Convert.ToHexStringLower(diskIdentity.GetPublicKeyToken()!);
                var expectedToken = name == "System.Xaml" ? "b77a5c561934e089" : "31bf3856ad364e35";
                if (diskIdentity.Version != new Version(10, 0, 0, 0) || token != expectedToken)
                    throw new InvalidDataException("WPF closure identity differs from SDK: " + diskIdentity);
            }
            Console.WriteLine(name + " " + actual);
        }
    }
}
