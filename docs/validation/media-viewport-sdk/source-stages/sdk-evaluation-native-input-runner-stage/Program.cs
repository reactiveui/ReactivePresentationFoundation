using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SDKVerification;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        RunContext? context = null;
        try
        {
            Require(args.Length is 3 or 6 or 7, "Usage: SOURCE_ROOT FRESH_OUTPUT SOURCE_GUARDS_JSON [ACTUAL_NATIVE_ROOT ACTUAL_NOTICES_ROOT RID [DEPENDENCY_LIST_JSON]]");
            context = new RunContext(args, TimeProvider.System);
            context.Receipt["sourceBefore"] = context.VerifySources();
            context.Receipt["runnerInputs"] = RunnerInputs();
            await SDKCases.RunAsync(context).ConfigureAwait(false);
            await NativeCases.RunAsync(context, args).ConfigureAwait(false);
            context.Receipt["sourceAfter"] = context.VerifySources();
            context.Receipt["status"] = "AllRequestedEvaluationsAndNativeInputChecksPassed";
            context.Save();
            Console.WriteLine($"PASS: {context.Cases.Count} checks; {Path.Combine(context.Output, "receipt.json")}");
            return 0;
        }
        catch (Exception error)
        {
            if (context is not null)
            {
                context.Receipt["status"] = "Failed";
                context.Receipt["failure"] = error.ToString();
                context.Save();
            }

            Console.Error.WriteLine(error);
            return 1;
        }
    }

    internal static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    internal static JsonObject Identity(string path) => new()
    {
        ["path"] = Path.GetFullPath(path),
        ["sha256"] = Hash(path),
        ["bytes"] = new FileInfo(path).Length,
    };

    internal static void WriteJson(string path, JsonNode value)
    {
        using var stream = File.Create(path);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        value.WriteTo(writer);
    }

    private static JsonArray RunnerInputs()
    {
        var result = new JsonArray();
        var directory = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
        result.Add((JsonNode)Identity(typeof(Program).Assembly.Location));
        foreach (var path in Directory.EnumerateFiles(directory, "*.runtimeconfig.json").Order(StringComparer.Ordinal))
        {
            result.Add((JsonNode)Identity(path));
        }

        return result;
    }
}

internal sealed class RunContext
{
    private readonly TimeProvider _time;
    private readonly string _guards;
    private readonly string _guardSha256;
    private readonly Dictionary<string, string> _definitionHashes = new(StringComparer.Ordinal);

    internal RunContext(string[] args, TimeProvider time)
    {
        _time = time;
        Source = Path.GetFullPath(args[0]);
        Output = Path.GetFullPath(args[1]);
        _guards = Path.GetFullPath(args[2]);
        _guardSha256 = Program.Hash(_guards);
        foreach (var path in Directory.EnumerateFiles(Path.GetDirectoryName(_guards)!).Where(static path => Path.GetExtension(path) is ".cs" or ".csproj" or ".json").Order(StringComparer.Ordinal))
        {
            _definitionHashes.Add(path, Program.Hash(path));
        }
        Program.Require(Directory.Exists(Source), "Source root does not exist.");
        Program.Require(!Directory.Exists(Output) && !File.Exists(Output), "Output must be fresh and absent.");
        Directory.CreateDirectory(Output);
        using var ownership = new FileStream(Path.Combine(Output, ".exclusive-run"), FileMode.CreateNew);
        Receipt = new JsonObject
        {
            ["status"] = "Running",
            ["startedUtc"] = _time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture),
            ["sourceRoot"] = Source,
            ["sourceGuardInput"] = Program.Identity(_guards),
            ["runnerDefinitionInputs"] = DefinitionInputs(),
            ["cases"] = Cases,
            ["scope"] = "Actual SDK imports and validation targets; no package restore, compilation, native execution, output/publish copying or license certification by these child commands.",
        };
        Save();
    }

    internal string Source { get; }

    internal string Output { get; }

    internal JsonArray Cases { get; } = [];

    internal JsonObject Receipt { get; }

    internal JsonArray VerifySources()
    {
        Program.Require(Program.Hash(_guards) == _guardSha256, "Source guard configuration changed during the run.");
        _ = DefinitionInputs();
        var guards = JsonNode.Parse(File.ReadAllText(_guards))!["files"]!.AsArray();
        var identities = new JsonArray();
        foreach (var guard in guards)
        {
            var path = Path.Combine(Source, guard!["path"]!.GetValue<string>());
            Program.Require(File.Exists(path), $"Missing guarded source: {path}");
            var identity = Program.Identity(path);
            Program.Require(identity["sha256"]!.GetValue<string>() == guard["sha256"]!.GetValue<string>(), $"Source guard mismatch: {path}");
            identities.Add((JsonNode)identity);
        }

        return identities;
    }

    internal void Save()
    {
        Receipt["lastUpdatedUtc"] = _time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
        Program.WriteJson(Path.Combine(Output, "receipt.json"), Receipt);
    }

    internal void Passed(ProcessResult result)
    {
        var sources = VerifySources();
        result.Record["sourcesAfterCase"] = sources;
        result.Record["verification"] = "Passed";
        Save();
        Console.WriteLine($"PASS {result.Record["id"]!.GetValue<string>()}");
    }

    private JsonArray DefinitionInputs()
    {
        var result = new JsonArray();
        foreach (var pair in _definitionHashes)
        {
            Program.Require(Program.Hash(pair.Key) == pair.Value, $"Runner source/config changed: {pair.Key}");
            result.Add((JsonNode)Program.Identity(pair.Key));
        }

        return result;
    }
}
