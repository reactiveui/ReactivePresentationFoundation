// Copyright (c) 2026 Chris Pulman and contributors. Licensed under MIT.
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private static readonly string[] GateNames = ["git-expected-ancestor", "git-project-diff", "git-project-status"];

    private static async Task<int> Main(string[] args)
    {
        var results = new List<object>();
        var failures = new List<string>();
        string? runnerSha256 = null;
        try
        {
            Require(args.Length == 2, "Usage: GuardTests ACTUAL_ROOT_BUILT_RUNNER_DLL_ABSOLUTE CASES_JSON_ABSOLUTE");
            Require(Environment.Version == new Version(10, 0, 13), "Host requires runtime 10.0.13.");
            Require(Path.IsPathFullyQualified(args[0]) && Path.IsPathFullyQualified(args[1]), "Both inputs must be absolute paths.");
            var fixture = JsonSerializer.Deserialize<Fixture>(File.ReadAllText(args[1]), JsonOptions) ?? throw new InvalidDataException("Missing fixtures.");
            var expectedIds = new[] { "exact-pinned-clean", "newer-ancestor-unrelated", "committed-capture-change", "local-tracked-capture-change", "local-untracked-capture-file", "valid-known-nonancestor" };
            Require(fixture.Cases.Select(c => c.Id).Order(StringComparer.Ordinal).SequenceEqual(expectedIds.Order(StringComparer.Ordinal)), "Exactly the six intended unique cases are required.");
            Require(File.Exists(Path.Combine(fixture.FakeBin, "dotnet")) && !File.Exists(Path.Combine(fixture.FakeBin, "git")), "Only dotnet may be shimmed.");
            runnerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[0])));
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(args[0]);
            var sessionType = assembly.GetType("Session", throwOnError: true)!;
            var constructor = sessionType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, binder: null, types: [typeof(string), typeof(string), typeof(string), typeof(string)], modifiers: null) ?? throw new MissingMethodException("Session constructor");
            var execute = sessionType.GetMethod("Execute", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMethodException("Session.Execute");
            // Deliberately never invoke assembly.EntryPoint: that is the native Windows platform guard.
            foreach (var test in fixture.Cases)
            {
                try
                {
                    await RunCase(fixture, test, constructor, execute);
                    results.Add(new { id = test.Id, passed = true, testedGate = test.Gate, status = "HOLD", expectedCommit = test.ExpectedCommit, commit = test.Head, sourceProjectScope = test.Scope });
                }
                catch (Exception error)
                {
                    failures.Add(test.Id + ": " + error.Message);
                    results.Add(new { id = test.Id, passed = false, diagnostic = error.ToString() });
                }
            }
        }
        catch (Exception error) { failures.Add(error.ToString()); }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            schema = "portable-actual-session-git-guards-v2333",
            syntheticDotnetData = true,
            actualRootBuiltRunnerSha256 = runnerSha256,
            scope = "Actual Session Git guards with real isolated Git repositories; reflection bypasses only the executable entry point. Synthetic incompatible dotnet stops execution before build/native capture. No Windows capture, platform parity, or product coverage claim.",
            allCasesPassed = failures.Count == 0 && results.Count == 6,
            cases = results,
            failures
        }, JsonOptions));
        return failures.Count == 0 && results.Count == 6 ? 0 : 1;
    }

    private static async Task RunCase(Fixture fixture, Case test, ConstructorInfo constructor, MethodInfo execute)
    {
        Require(test.Gate is "runtime" or "ancestor" or "diff" or "status", "Unknown expected gate.");
        foreach (var path in new[] { test.Root, test.Project, test.Output, fixture.FakeBin })
            Require(Path.IsPathFullyQualified(path) && IsWithin(fixture.FixtureRoot, path), "All writable fixture paths must be within the isolated fixture root.");
        Require(Path.GetRelativePath(test.Root, test.Project).Replace('\\', '/') == test.Scope, "Scope must match actual capture subdirectory.");
        Require(test.Scope == "validation/Capture source [literal]", "Space/metacharacter literal path fixture missing.");
        Require(!IsWithin(test.Root, test.Output), "Evidence must be outside checkout.");
        Require(!Directory.Exists(test.Output) && !File.Exists(test.Output) && !File.Exists(test.Output + ".zip") && !File.Exists(test.Output + ".zip.sha256.txt"), "Fresh output required; rerun setup for a fresh test.");
        Require(test.Head.Length == 40 && test.ExpectedCommit.Length == 40 && test.Head.All(Uri.IsHexDigit) && test.ExpectedCommit.All(Uri.IsHexDigit), "Full SHA fixtures required.");
        Require((test.Id == "newer-ancestor-unrelated" || test.Id == "committed-capture-change" || test.Id == "valid-known-nonancestor") == (test.Head != test.ExpectedCommit), "Expected descendant/nonancestor identity distinction missing.");
        var log = Path.Combine(fixture.FixtureRoot, "host-logs", test.Id + ".dotnet-calls.txt");
        Require(!File.Exists(log), "Fresh shim log required.");
        var savedEnvironment = new Dictionary<string, string?>();
        var environment = new Dictionary<string, string?>
        {
            ["PATH"] = fixture.FakeBin + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"),
            ["SYNTHETIC_DOTNET_CALL_LOG"] = log,
            ["GIT_CONFIG_NOSYSTEM"] = "1",
            ["GIT_CONFIG_GLOBAL"] = "/dev/null"
        };
        // Remove inherited repository/index/config overrides before invoking actual Git.
        foreach (string key in Environment.GetEnvironmentVariables().Keys)
            if (key.StartsWith("GIT_", StringComparison.Ordinal) && !environment.ContainsKey(key)) environment[key] = null;
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var previousOut = Console.Out;
        var previousError = Console.Error;
        int code;
        Directory.CreateDirectory(test.Output);
        try
        {
            foreach (var pair in environment)
            {
                savedEnvironment[pair.Key] = Environment.GetEnvironmentVariable(pair.Key);
                Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            }
            Console.SetOut(stdout);
            Console.SetError(stderr);
            var session = constructor.Invoke([test.Project, test.Root, test.Output, test.ExpectedCommit]);
            var pending = execute.Invoke(session, null) as Task<int> ?? throw new InvalidDataException("Execute did not return Task<int>.");
            code = await pending;
        }
        finally
        {
            Console.SetOut(previousOut);
            Console.SetError(previousError);
            foreach (var pair in savedEnvironment) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            File.WriteAllText(Path.Combine(fixture.FixtureRoot, "host-logs", test.Id + ".stdout.txt"), stdout.ToString());
            File.WriteAllText(Path.Combine(fixture.FixtureRoot, "host-logs", test.Id + ".stderr.txt"), stderr.ToString());
        }
        Require(code == 2, "Session must HOLD with exit code 2.");
        using var commands = Read(test.Output, "commands.json");
        var rows = commands.RootElement.EnumerateArray().ToArray();
        string[] names = test.Gate switch
        {
            "runtime" => ["git-head", .. GateNames, "dotnet-info", "dotnet-sdks", "dotnet-runtimes"],
            "ancestor" => ["git-head", "git-expected-ancestor"],
            "diff" => ["git-head", "git-expected-ancestor", "git-project-diff"],
            _ => ["git-head", .. GateNames]
        };
        Require(rows.Select(row => String(row, "name")).SequenceEqual(names), "Command gate sequence differs.");
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var name = names[index];
            var expectedExit = (test.Gate is "ancestor" or "diff") && index == rows.Length - 1 ? 1 : 0;
            Require(row.GetProperty("exitCode").GetInt32() == expectedExit, name + " exit code differs.");
            Require(row.GetProperty("started").GetBoolean() && !row.GetProperty("timedOut").GetBoolean(), name + " did not complete normally.");
            Require(row.GetProperty("timeoutSeconds").GetInt32() == 900, name + " timeout contract differs.");
            Require(String(row, "workingDirectory") == test.Project, name + " cwd differs.");
            Require(String(row, "executable") == (name.StartsWith("git-", StringComparison.Ordinal) ? "git" : "dotnet"), name + " executable differs.");
            Require(row.GetProperty("arguments").EnumerateArray().Select(a => a.GetString()).SequenceEqual(ExpectedArguments(test, name)), name + " literal argv differs.");
        }
        Require(File.ReadAllText(Path.Combine(test.Output, "git-head.stdout.log")).Trim() == test.Head, "Actual Git HEAD differs.");
        if (test.Gate == "diff")
            Require(File.ReadAllText(Path.Combine(test.Output, "git-project-diff.stdout.log")).Contains("committed capture delta", StringComparison.Ordinal), "Committed capture rejection must expose real Git diff.");
        if (test.Gate == "status")
        {
            var status = File.ReadAllText(Path.Combine(test.Output, "git-project-status.stdout.log"));
            Require(status.Contains(test.Id == "local-untracked-capture-file" ? "Untracked.cs" : "Program.cs", StringComparison.Ordinal), "Local rejection must expose actual Git porcelain.");
            Require(status.Contains(test.Id == "local-untracked-capture-file" ? "?? " : " M ", StringComparison.Ordinal), "Actual Git status marker differs.");
        }
        if (test.Gate == "runtime")
        {
            Require(File.ReadAllLines(log).SequenceEqual(new[] { "--info", "--list-sdks", "--list-runtimes" }), "Unexpected synthetic dotnet invocation; build/oracle must never execute.");
            Require(File.ReadAllText(Path.Combine(test.Output, "dotnet-runtimes.stdout.log")).Contains("SYNTHETIC TEST DATA", StringComparison.Ordinal), "Synthetic runtime label missing.");
            Require(string.IsNullOrWhiteSpace(File.ReadAllText(Path.Combine(test.Output, "git-project-status.stdout.log"))), "Permitted unrelated changes must not enter scoped status.");
        }
        else Require(!File.Exists(log), "Rejected Git gate must not invoke dotnet.");
        var reason = test.Gate switch
        {
            "runtime" => "Missing exact x64 Microsoft.NETCore.App 10.0.13",
            "ancestor" => "git-expected-ancestor failed (exit 1; timeout False)",
            "diff" => "git-project-diff failed (exit 1; timeout False)",
            _ => "The capture project must have no tracked or untracked changes."
        };
        using var receipt = Read(test.Output, "local-receipt.json");
        var receiptRoot = receipt.RootElement;
        Require(String(receiptRoot, "status") == "HOLD" && String(receiptRoot, "diagnostic").Contains(reason, StringComparison.Ordinal), "HOLD diagnostic differs.");
        Require(stderr.ToString().Contains("HOLD: " + reason, StringComparison.Ordinal), "Console HOLD reason differs.");
        CheckIdentity(receiptRoot, test);
        Require(String(receiptRoot, "evidence") == test.Output, "Receipt evidence path differs.");
        using var checkout = Read(test.Output, "checkout.json");
        CheckIdentity(checkout.RootElement, test);
        Require(String(checkout.RootElement, "checkout") == test.Root && String(checkout.RootElement, "project") == test.Project, "Checkout paths differ.");
        Require(!Directory.Exists(Path.Combine(test.Output, "native")) && !Directory.Exists(Path.Combine(test.Output, "build-inputs")) && !File.Exists(Path.Combine(test.Output, "build.binlog")), "Build/native capture must not run.");
        Require(File.Exists(test.Output + ".zip") && File.Exists(test.Output + ".zip.sha256.txt"), "Actual Session archive finalization missing.");
        Require(File.ReadAllText(test.Output + ".zip.sha256.txt").Trim() == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(test.Output + ".zip"))), "Archive SHA differs.");
    }

    private static string[] ExpectedArguments(Case test, string name) => name switch
    {
        "git-head" => ["-C", test.Root, "rev-parse", "HEAD"],
        "git-expected-ancestor" => ["-C", test.Root, "merge-base", "--is-ancestor", test.ExpectedCommit, "HEAD"],
        "git-project-diff" => ["-C", test.Root, "--literal-pathspecs", "diff", "--no-ext-diff", "--no-textconv", "--exit-code", test.ExpectedCommit, "HEAD", "--", test.Scope],
        "git-project-status" => ["-C", test.Root, "--literal-pathspecs", "status", "--porcelain=v1", "--untracked-files=all", "--", test.Scope],
        "dotnet-info" => ["--info"],
        "dotnet-sdks" => ["--list-sdks"],
        "dotnet-runtimes" => ["--list-runtimes"],
        _ => throw new InvalidDataException("Unexpected command.")
    };
    private static void CheckIdentity(JsonElement item, Case test)
    {
        Require(String(item, "commit") == test.Head && String(item, "expectedCommit") == test.ExpectedCommit, "Receipt/checkout SHA identity differs.");
        Require(String(item, "sourceProjectScope") == test.Scope, "Receipt/checkout source scope differs.");
        Require(item.GetProperty("sourceGateCommandNames").EnumerateArray().Select(n => n.GetString()).SequenceEqual(GateNames), "Receipt/checkout gate names differ.");
        Require(String(item, "commandRecords") == "commands.json", "Command receipt link differs.");
    }
    private static bool IsWithin(string root, string path) => Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    private static string String(JsonElement item, string property) => item.GetProperty(property).GetString() ?? throw new InvalidDataException("Null " + property);
    private static JsonDocument Read(string root, string name) => JsonDocument.Parse(File.ReadAllText(Path.Combine(root, name)));
    private static void Require(bool condition, string reason) { if (!condition) throw new InvalidDataException(reason); }
}

internal sealed record Fixture
{
    public required string FixtureRoot { get; init; }
    public required string FakeBin { get; init; }
    public required Case[] Cases { get; init; }
}
internal sealed record Case
{
    public required string Id { get; init; }
    public required string Root { get; init; }
    public required string Project { get; init; }
    public required string Scope { get; init; }
    public required string Output { get; init; }
    public required string Head { get; init; }
    public required string ExpectedCommit { get; init; }
    public required string Gate { get; init; }
}
