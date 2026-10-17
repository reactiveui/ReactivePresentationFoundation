using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;

internal sealed class ClosureGuard : AssemblyLoadContext
{
    private static readonly string[] Names =
    [
        "System.Windows.Controls.Ribbon", "PresentationFramework", "PresentationCore",
        "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml",
        "ReactiveUI.Primitives", "AngleSharp"
    ];

    private readonly Dictionary<string, string> paths = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> hashes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> platformPaths = new(StringComparer.Ordinal);

    private ClosureGuard(string directory, string manifestPath) : base("Verified Ribbon fixture closure", isCollectible: false)
    {
        directory = Path.GetFullPath(directory);
        foreach (var name in Names)
        {
            var path = Path.Combine(directory, name + ".dll");
            if (!File.Exists(path))
                throw new FileNotFoundException("Physical nine-assembly closure required; fallback forbidden.", path);
            paths.Add(name, path);
        }

        // sha256sum format: 64 hexadecimal characters, whitespace, then the candidate
        // filename (or its exact absolute path). Every closure file needs one entry.
        foreach (var line in File.ReadLines(Path.GetFullPath(manifestPath)))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#')) continue;
            var fields = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 2 || fields[0].Length != 64 || !fields[0].All(Uri.IsHexDigit))
                throw new InvalidDataException("Invalid SHA256 manifest record: " + line);
            var filename = fields[1].Trim();
            if (filename.StartsWith('*')) filename = filename[1..];
            var path = Path.GetFullPath(Path.IsPathRooted(filename) ? filename : Path.Combine(directory, filename));
            var name = Path.GetFileNameWithoutExtension(path);
            if (!paths.TryGetValue(name, out var expectedPath) || !string.Equals(path, expectedPath, StringComparison.Ordinal))
                throw new InvalidDataException("Manifest entry is outside the exact nine-file candidate closure: " + filename);
            if (!hashes.TryAdd(name, fields[0]))
                throw new InvalidDataException("Duplicate SHA256 manifest entry: " + filename);
        }

        // Finish every physical-file hash check before loading any actor assembly.
        foreach (var name in Names)
        {
            if (!hashes.ContainsKey(name)) throw new InvalidDataException("Missing SHA256 manifest entry: " + name);
            VerifyHash(name);
            if (AssemblyName.GetAssemblyName(paths[name]).Name != name)
                throw new InvalidDataException("Candidate assembly name does not match its physical file: " + name);
        }

        var runtimeDirectory = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
        var trustedPaths = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        foreach (var path in trustedPaths)
        {
            var fullPath = Path.GetFullPath(path);
            var name = Path.GetFileNameWithoutExtension(fullPath);
            if (!paths.ContainsKey(name) && Path.GetDirectoryName(fullPath) == Path.TrimEndingDirectorySeparator(runtimeDirectory))
                platformPaths.TryAdd(name, fullPath);
        }
    }

    internal static ClosureGuard Create(string directory, string manifestPath)
    {
        var context = new ClosureGuard(directory, manifestPath);
        foreach (var name in Names) context.LoadCandidate(name);

        var ribbon = context.LoadCandidate(Names[0]).GetName();
        if (ribbon.Name != Names[0] || ribbon.Version != new Version(10, 0, 0, 0) ||
            Convert.ToHexString(ribbon.GetPublicKeyToken() ?? []).ToLowerInvariant() != "b77a5c561934e089" ||
            !ribbon.Flags.HasFlag(AssemblyNameFlags.PublicKey))
            throw new InvalidDataException("Ribbon signed identity must be System.Windows.Controls.Ribbon, Version=10.0.0.0, PublicKeyToken=b77a5c561934e089.");

        foreach (var name in Names) Console.WriteLine(name + " " + context.hashes[name].ToLowerInvariant());
        return context;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? throw new FileLoadException("Assembly reference has no name.");
        if (paths.ContainsKey(name)) return LoadCandidate(name);
        if (platformPaths.TryGetValue(name, out var path))
        {
            var assembly = Default.LoadFromAssemblyPath(path);
            if (Path.GetFullPath(assembly.Location) != path)
                throw new FileLoadException("Unexpected platform assembly path: " + assembly.Location);
            return assembly;
        }
        throw new FileNotFoundException("Assembly is outside the verified actor closure and runtime BCL; fallback forbidden.", name);
    }

    private void VerifyHash(string name)
    {
        var actual = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(paths[name])));
        if (!string.Equals(actual, hashes[name], StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("SHA256 mismatch for candidate assembly: " + paths[name]);
    }

    private Assembly LoadCandidate(string name)
    {
        VerifyHash(name);
        var path = paths[name];
        var assembly = LoadFromAssemblyPath(path);
        if (GetLoadContext(assembly) != this || Path.GetFullPath(assembly.Location) != path || assembly.GetName().Name != name)
            throw new FileLoadException("Candidate assembly escaped its exact isolated path: " + name);
        return assembly;
    }

    internal object? Invoke(string callerPath, string callerName, string typeName)
    {
        callerPath = Path.GetFullPath(callerPath);
        if (!File.Exists(callerPath)) throw new FileNotFoundException("Genuine caller file required.", callerPath);
        if (AssemblyName.GetAssemblyName(callerPath).Name != callerName)
            throw new InvalidDataException("Wrong genuine caller assembly: " + callerPath);
        var caller = LoadFromAssemblyPath(callerPath);
        if (GetLoadContext(caller) != this || Path.GetFullPath(caller.Location) != callerPath)
            throw new FileLoadException("Genuine caller escaped its exact isolated path.");
        var method = caller.GetType(typeName, throwOnError: true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
            ?? throw new MissingMethodException(typeName, "Run");
        try { return method.Invoke(null, null); }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
