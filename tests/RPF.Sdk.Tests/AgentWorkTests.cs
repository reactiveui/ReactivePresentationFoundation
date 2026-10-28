// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks isolated durable work coordination, including real process contention.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Tracked queue filename.</summary>
    private const string QueueFile = "work-items.json";

    /// <summary>The file-based command entry point.</summary>
    private const string CliFile = "AgentWork.cs";

    /// <summary>The repository's build-tool directory.</summary>
    private const string ToolsDirectory = "tools";

    /// <summary>Task status key.</summary>
    private const string StatusKey = "status";

    /// <summary>Next ready task key.</summary>
    private const string NextReadyKey = "nextReady";

    /// <summary>Dependency list key.</summary>
    private const string DependenciesKey = "dependsOn";

    /// <summary>Commit SHA length.</summary>
    private const int ShaLength = 40;

    /// <summary>Claim operation.</summary>
    private const string ClaimCommand = "claim";

    /// <summary>First fixture owner.</summary>
    private const string FirstOwner = "first";

    /// <summary>Second fixture owner.</summary>
    private const string SecondOwner = "second";

    /// <summary>Claim token key.</summary>
    private const string TokenKey = "token";

    /// <summary>Queue items key.</summary>
    private const string ItemsKey = "items";

    /// <summary>Completion operation.</summary>
    private const string CompleteCommand = "complete";

    /// <summary>Queue directory.</summary>
    private const string QueueDirectory = ".agents";

    /// <summary>Shared fixture directory.</summary>
    private const string SharedDirectory = "shared";

    /// <summary>Renewal operation.</summary>
    private const string RenewCommand = "renew";

    /// <summary>Manual holds and malformed manifests cannot accidentally make tasks claimable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RejectsInvalidManifestAndHonorsManualHolds()
    {
        var directory = CreateFixture();
        try
        {
            var path = Path.Combine(directory, QueueDirectory, QueueFile);
            var original = await File.ReadAllTextAsync(path);
            var work = new AgentWork(directory, Path.Combine(directory, SharedDirectory));
            var queue = JsonNode.Parse(original)!;
            queue[ItemsKey]![0]![StatusKey] = "blocked";
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(Rejected(() => work.Execute(ClaimCommand, FirstOwner, "one"))).IsTrue();
            await Assert.That(work.Execute("list")[NextReadyKey]![0]!.GetValue<string>()).IsEqualTo("two");
            queue[ItemsKey]![0]![StatusKey] = "completed";
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(InvalidManifest(() => work.Execute("list"))).IsTrue();
            queue = JsonNode.Parse(original)!;
            queue[ItemsKey]![1]!["id"] = "one";
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(InvalidManifest(() => work.Execute(ClaimCommand, FirstOwner, "one"))).IsTrue();
            queue = JsonNode.Parse(original)!;
            queue[ItemsKey]![0]![DependenciesKey] = new JsonArray("missing");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(InvalidManifest(() => work.Execute("list"))).IsTrue();
            queue[ItemsKey]![0]![DependenciesKey] = new JsonArray("two");
            queue[ItemsKey]![1]![DependenciesKey] = new JsonArray("one");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(InvalidManifest(() => work.Execute("list"))).IsTrue();
            queue = JsonNode.Parse(original)!;
            queue[ItemsKey]![0]!["scopes"] = new JsonArray("../outside/");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            await Assert.That(InvalidManifest(() => work.Execute("list"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(directory, SharedDirectory, "state.json"))).IsFalse();
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Real Git worktrees share claims, checkpoints and completion tombstones.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GitWorktreesShareClaimsAndVerifiedHandoffs()
    {
        var first = CreateFixture();
        var second = Path.Combine(first, "linked-worktree");
        try
        {
            _ = Git(first, "init");
            _ = Directory.CreateDirectory(Path.Combine(first, "src"));
            await File.WriteAllTextAsync(Path.Combine(first, "src", "implementation.txt"), "tested implementation");
            _ = Git(first, "add", ".agents/work-items.json");
            _ = Git(
                first,
                "-c",
                "user.name=AgentWorkTests",
                "-c",
                "user.email=agentwork@example.invalid",
                "-c",
                "commit.gpgsign=true",
                "-c",
                "core.hooksPath=.git/no-hooks",
                RemoteCommitKey,
                "-m",
                "test: seed isolated coordinator fixture");
            CommitRemotePaths(first, "src/implementation.txt");
            var commit = Git(first, "rev-parse", "HEAD");
            _ = Git(first, "worktree", "add", "--detach", second, "HEAD");
            var shared = Path.Combine(Path.GetFullPath(Git(first, "rev-parse", "--git-common-dir"), first), "rpf-agent-work");
            var work = new AgentWork(first, shared);
            var other = new AgentWork(second, shared);
            var claim = work.Execute(ClaimCommand, FirstOwner, "one");
            var token = claim[nameof(claim)]![TokenKey]!.GetValue<string>();
            await Assert.That(Rejected(() => other.Execute(ClaimCommand, SecondOwner, "one"))).IsTrue();
            await Assert.That(Rejected(() => work.Execute("checkpoint", FirstOwner, "one", token, new string('0', ShaLength), "partial", "tests", "next"))).IsTrue();
            _ = work.Execute("checkpoint", FirstOwner, "one", token, commit, "partial", "tests passed", "finish acceptance");
            var visible = other.Execute("list");
            await Assert.That(visible[ItemsKey]![0]!["lastCheckpoint"]!["nextActions"]!.GetValue<string>()).IsEqualTo("finish acceptance");
            await Assert.That(visible[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo("in-progress");
            await Assert.That(Rejected(() => other.Execute(ClaimCommand, SecondOwner, "one"))).IsTrue();
            _ = work.Execute(CompleteCommand, FirstOwner, "one", token, commit, "done", "tests passed");
            await Assert.That(Rejected(() => other.Execute(ClaimCommand, SecondOwner, "one"))).IsTrue();
            var tracked = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(first, QueueDirectory, QueueFile)))!;
            await Assert.That(tracked[ItemsKey]![0]!["completion"]![nameof(commit)]!.GetValue<string>()).IsEqualTo(commit);
            await Assert.That(tracked[NextReadyKey]![0]!.GetValue<string>()).IsEqualTo("two");
        }
        finally
        {
            DeleteFixture(first);
        }
    }

    /// <summary>Only an active matching owner and token can mutate a claim.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RequiresOwnerTokenAndUnexpiredLease()
    {
        var directory = CreateFixture();
        try
        {
            var work = new AgentWork(directory, Path.Combine(directory, SharedDirectory));
            var claim = work.Execute(ClaimCommand, FirstOwner, "one");
            var token = claim[nameof(claim)]![TokenKey]!.GetValue<string>();
            await Assert.That(Rejected(() => work.Execute(RenewCommand, SecondOwner, "one", token))).IsTrue();
            await Assert.That(Rejected(() => work.Execute("release", FirstOwner, "one", "wrong"))).IsTrue();
            await Assert.That(Rejected(() => work.Execute(CompleteCommand, SecondOwner, "one", token, "invalid", "summary", "tests"))).IsTrue();
            await Assert.That(Rejected(() => work.Execute(ClaimCommand, SecondOwner, "two"))).IsTrue();
            var activeQueue = work.Execute("list");
            await Assert.That(activeQueue[NextReadyKey]![0]!.GetValue<string>()).IsEqualTo("three");
            var disjoint = work.Execute("claim-next", "independent");
            await Assert.That(disjoint["id"]!.GetValue<string>()).IsEqualTo("three");
            _ = work.Execute(RenewCommand, FirstOwner, "one", token);
            _ = work.Execute("release", FirstOwner, "one", token);
            var next = work.Execute("claim-next", SecondOwner);
            await Assert.That(next["id"]!.GetValue<string>()).IsEqualTo("one");
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Expired leases are reclaimable and shared tombstones override stale manifests.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReclaimsExpiredLeaseAndHonorsCompletionTombstone()
    {
        var directory = CreateFixture();
        try
        {
            var shared = Path.Combine(directory, SharedDirectory);
            var work = new AgentWork(directory, shared);
            var claim = work.Execute(ClaimCommand, "old", "one");
            var statePath = Path.Combine(shared, "state.json");
            var state = JsonNode.Parse(await File.ReadAllTextAsync(statePath))!;
            state["claims"]!["one"]!["expiresUtc"] = TimeProvider.System.GetUtcNow().AddMinutes(-1).ToString("O");
            await File.WriteAllTextAsync(statePath, state.ToJsonString());
            await Assert.That(Rejected(() => work.Execute(RenewCommand, "old", "one", claim[nameof(claim)]![TokenKey]!.GetValue<string>()))).IsTrue();
            var fresh = work.Execute(ClaimCommand, "new", "one");
            await Assert.That(fresh[nameof(claim)]![TokenKey]!.GetValue<string>()).IsNotEqualTo(claim[nameof(claim)]![TokenKey]!.GetValue<string>());
            state = JsonNode.Parse(await File.ReadAllTextAsync(statePath))!;
            state["completed"]!["one"] = new JsonObject { ["commit"] = "historical-receipt" };
            _ = state["claims"]!.AsObject().Remove("one");
            await File.WriteAllTextAsync(statePath, state.ToJsonString());
            await Assert.That(Rejected(() => work.Execute(ClaimCommand, "third", "one"))).IsTrue();
            await Assert.That(work.Execute("list")[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo(CompleteCommand);
        }
        finally
        {
            DeleteFixture(directory);
        }
    }

    /// <summary>Separate CLI processes sharing one directory produce exactly one winning claim.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ProcessesAtomicallyContendAcrossSeparateWorkingTrees()
    {
        var first = CreateFixture();
        var second = CreateFixture();
        try
        {
            var sourceRoot = FindRoot();
            var shared = Path.Combine(first, SharedDirectory);

            // Compile once before simultaneous --no-build invocations to avoid build-cache contention.
            var warm = await RunCli(sourceRoot, first, shared, false, "list", "warm");
            await Assert.That(warm).IsEqualTo(0);
            const int processCount = 6;
            const int workingTreeCount = 2;
            var attempts = new Task<int>[processCount];
            for (var index = 0; index < processCount; index++)
            {
                var fixture = index < processCount / workingTreeCount ? first : second;
                attempts[index] = RunCli(sourceRoot, fixture, shared, true, ClaimCommand, $"process-{index}");
            }

            var results = await Task.WhenAll(attempts);
            var wins = 0;
            foreach (var result in results)
            {
                if (result == 0)
                {
                    wins++;
                }
            }

            await Assert.That(wins).IsEqualTo(1);
        }
        finally
        {
            DeleteFixture(first);
            DeleteFixture(second);
        }
    }

    /// <summary>Runs an isolated CLI process.</summary>
    /// <param name="sourceRoot">The source checkout.</param>
    /// <param name="root">The fixture root.</param>
    /// <param name="shared">The shared state directory.</param>
    /// <param name="noBuild">Whether to reuse the built CLI.</param>
    /// <param name="command">The command.</param>
    /// <param name="owner">The fixture owner.</param>
    /// <returns>The process exit code.</returns>
    private static async Task<int> RunCli(string sourceRoot, string root, string shared, bool noBuild, string command, string owner)
    {
        var cliDirectory = Path.Combine(shared, "cli");
        var cliPath = Path.Combine(cliDirectory, CliFile);
        if (!noBuild)
        {
            _ = Directory.CreateDirectory(cliDirectory);
            var source = await File.ReadAllTextAsync(Path.Combine(sourceRoot, ToolsDirectory, CliFile));
            var project = Path.Combine(sourceRoot, ToolsDirectory, "RPF.BuildTools", "RPF.BuildTools.csproj").Replace('\\', '/');
            await File.WriteAllTextAsync(cliPath, source.Replace("RPF.BuildTools/RPF.BuildTools.csproj", project, StringComparison.Ordinal));
        }

        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = sourceRoot, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add("run");
        if (noBuild)
        {
            start.ArgumentList.Add("--no-build");
        }
        else
        {
            start.ArgumentList.Add("--no-cache");
            start.ArgumentList.Add("--disable-build-servers");
        }

        start.ArgumentList.Add("--artifacts-path");
        start.ArgumentList.Add(Path.Combine(shared, "cli-build"));
        start.ArgumentList.Add(cliPath);
        start.ArgumentList.Add("--");
        start.ArgumentList.Add(command);
        start.ArgumentList.Add(owner);
        start.ArgumentList.Add("one");
        start.Environment["RPF_AGENT_WORK_ROOT"] = root;
        start.Environment["RPF_AGENT_WORK_SHARED"] = shared;
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start isolated claim process.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        var exitCode = await ExitAsync(process);
        const int drainSeconds = 10;
        await Task.WhenAll(output, error).WaitAsync(TimeSpan.FromSeconds(drainSeconds));
        if (exitCode != 0 && !(exitCode == 1 && (await error).Contains("leased", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException((await output) + Environment.NewLine + await error);
        }

        return exitCode;
    }

    /// <summary>Checks that a work operation is rejected.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>Whether ownership or state validation rejected the operation.</returns>
    private static bool Rejected(Action operation)
    {
        try
        {
            operation();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Checks that validation rejects a malformed queue.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>Whether manifest validation failed.</returns>
    private static bool InvalidManifest(Action operation)
    {
        try
        {
            operation();
            return false;
        }
        catch (InvalidDataException)
        {
            return true;
        }
    }

    /// <summary>Creates an isolated queue.</summary>
    /// <returns>The temporary directory.</returns>
    private static string CreateFixture()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-agent-work-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(Path.Combine(directory, QueueDirectory));
        File.WriteAllText(Path.Combine(directory, QueueDirectory, QueueFile), """
            { "items": [
              { "id": "one", "priority": 1, "status": "ready", "dependsOn": [], "scopes": ["src/"] },
              { "id": "two", "priority": 2, "status": "ready", "dependsOn": [], "scopes": ["src/child/"] },
              { "id": "three", "priority": 3, "status": "ready", "dependsOn": [], "scopes": ["docs/"] }
            ] }
            """);
        CreateFixtureSigner(directory);
        return directory;
    }

    /// <summary>Finds the source checkout containing the CLI.</summary>
    /// <returns>The checkout root.</returns>
    private static string FindRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "tools", "AgentWork.cs")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new DirectoryNotFoundException("Cannot locate AgentWork CLI source.");
    }

    /// <summary>Waits for a normally exiting child on each supported framework.</summary>
    /// <param name="process">The child process.</param>
    /// <returns>The normal exit code.</returns>
    private static async Task<int> ExitAsync(Process process)
    {
        const int timeoutMinutes = 2;
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(timeoutMinutes));
        try
        {
            return await WaitForExitAsync(process, deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            await KillChildAsync(process);
            throw new TimeoutException("Isolated CLI exceeded its two-minute deadline.");
        }
    }

    /// <summary>Waits for a child using a bounded caller-owned deadline.</summary>
    /// <param name="process">The child.</param>
    /// <param name="cancellationToken">The deadline.</param>
    /// <returns>The normal exit code.</returns>
    private static async Task<int> WaitForExitAsync(Process process, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        if (status.Canceled)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        if (status.Signal is not null)
        {
            throw new InvalidOperationException("Child process did not exit normally.");
        }

        return status.ExitCode;
#else
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
#endif
    }

    /// <summary>Kills a timed-out CLI and its descendants, then bounds the cleanup wait.</summary>
    /// <param name="process">The timed-out child.</param>
    /// <returns>The cleanup task.</returns>
    private static async Task KillChildAsync(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException) when (process.HasExited)
        {
            return;
        }

        const int cleanupSeconds = 10;
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(cleanupSeconds));
        await process.WaitForExitAsync(cleanup.Token);
    }

    /// <summary>Waits for normally exiting Git plumbing.</summary>
    /// <param name="process">The Git process.</param>
    /// <returns>The normal exit code.</returns>
    private static int Exit(Process process)
    {
#if NET11_0_OR_GREATER
        var status = process.WaitForExitStatus();
        if (status.Signal is not null || status.Canceled)
        {
            throw new InvalidOperationException("Git process did not exit normally.");
        }

        return status.ExitCode;
#else
        process.WaitForExit();
        return process.ExitCode;
#endif
    }

    /// <summary>Deletes only a generated fixture, including Git object read-only attributes.</summary>
    /// <param name="directory">The fixture directory.</param>
    private static void DeleteFixture(string directory)
    {
        var resolved = Path.GetFullPath(directory);
        if (!resolved.StartsWith(Path.Combine(Path.GetTempPath(), "rpf-agent-work-"), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Refusing to remove a non-fixture directory.");
        }

        foreach (var file in Directory.EnumerateFiles(resolved, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(resolved, true);
    }

    /// <summary>Runs Git against an isolated temporary repository.</summary>
    /// <param name="root">The fixture root.</param>
    /// <param name="arguments">The Git arguments.</param>
    /// <returns>The standard output.</returns>
    private static string Git(string root, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        ConfigureFixtureSigning(start, root);
        var createsCommit = false;
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
            createsCommit |= argument is RemoteCommitKey or "merge";
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start isolated Git.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        var exitCode = Exit(process);
        if (exitCode != 0)
        {
            throw new InvalidOperationException(error);
        }

        if (arguments.Length > 0 && arguments[0] == "clone")
        {
            ConfigureFixtureRepository(arguments[^1]);
        }

        if (createsCommit)
        {
            _ = Git(root, "verify-commit", "HEAD");
        }

        return output.Trim();
    }
}
