// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Coordinates leased work across processes and linked Git worktrees.</summary>
public sealed class AgentWork
{
    /// <summary>Working tree root.</summary>
    private readonly string _root;

    /// <summary>Shared Git coordination directory.</summary>
    private readonly string _shared;

    /// <summary>Remote coordination backend.</summary>
    private readonly AgentWorkRemote? _remote;

    /// <summary>Operation clock.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="AgentWork"/> class.</summary>
    /// <param name="repositoryRoot">Working tree root.</param>
    /// <param name="sharedDirectory">Isolated test directory, or null to resolve Git common directory.</param>
    public AgentWork(string repositoryRoot, string? sharedDirectory)
        : this(repositoryRoot, sharedDirectory, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AgentWork"/> class.</summary>
    /// <param name="repositoryRoot">Working tree root.</param>
    /// <param name="sharedDirectory">Isolated test state directory.</param>
    /// <param name="remoteName">Explicit Git remote.</param>
    /// <param name="branchName">Explicit authority branch.</param>
    public AgentWork(string repositoryRoot, string? sharedDirectory, string? remoteName, string? branchName)
        : this(repositoryRoot, sharedDirectory, remoteName, branchName, TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AgentWork"/> class.</summary>
    /// <param name="repositoryRoot">Working tree root.</param>
    /// <param name="sharedDirectory">Isolated test state directory.</param>
    /// <param name="remoteName">Explicit Git remote.</param>
    /// <param name="branchName">Explicit authority branch.</param>
    /// <param name="timeProvider">Clock for deterministic lease validation.</param>
    public AgentWork(string repositoryRoot, string? sharedDirectory, string? remoteName, string? branchName, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _time = timeProvider;
        _root = Path.GetFullPath(repositoryRoot);
        _shared = sharedDirectory ?? Path.Combine(Path.GetFullPath(Git("rev-parse", "--git-common-dir").TrimEnd('\r', '\n'), _root), "rpf-agent-work");
        _ = Directory.CreateDirectory(_shared);
        _remote = sharedDirectory is null || remoteName is not null ? new(_root, _shared, remoteName ?? "origin", branchName ?? "main", _time) : null;
    }

    /// <summary>Formats a result with generated metadata for reflection-disabled callers.</summary>
    /// <param name="value">The result document.</param>
    /// <returns>Indented JSON with line feed line endings on every host.</returns>
    public static string Format(JsonObject value) =>
        JsonSerializer.Serialize(value, AgentWorkJsonContext.Default.JsonObject).ReplaceLineEndings("\n");

    /// <summary>Executes an operation under an exclusive process lock.</summary>
    /// <param name="command">List, claim-next, claim, renew, release, checkpoint or complete.</param>
    /// <param name="arguments">Owner, id, token, implementation SHA, summary and test evidence.</param>
    /// <returns>Effective queue or operation receipt.</returns>
    public JsonObject Execute(string command, params string[] arguments)
    {
        using var gate = Lock();
        if (_remote is not null)
        {
            return _remote.Execute(command, arguments, VerifyCommit);
        }

        if (File.Exists(Path.Combine(_shared, "remote-authority")))
        {
            throw new InvalidOperationException("This repository uses remote coordination; local mutations are disabled.");
        }

        var context = new AgentWorkContext(_root, _shared, _time.GetUtcNow());
        if (command == "list")
        {
            return context.List();
        }

        var request = new AgentWorkRequest(command, arguments);
        var target = context.Find(request);
        JsonObject result;
        if (command is "claim" or "claim-next")
        {
            result = context.Claim(target, request);
        }
        else
        {
            context.VerifyOwner(target, request);
            result = Mutate(context, target, request);
        }

        context.Save();
        return result;
    }

    /// <summary>Applies a mutation to an owned claim.</summary>
    /// <param name="context">The context value.</param>
    /// <param name="target">The target value.</param>
    /// <param name="request">The request value.</param>
    /// <returns>The operation result.</returns>
    private JsonObject Mutate(AgentWorkContext context, JsonObject target, AgentWorkRequest request)
    {
        if (request.Command == "renew")
        {
            return context.Renew(target);
        }

        if (request.Command == "release")
        {
            return context.Release(target);
        }

        if (request.Command is "complete" or "checkpoint")
        {
            VerifyCommit(target, request.Commit);
            return request.Command == "complete" ? context.Complete(target, request) : context.Checkpoint(target, request);
        }

        throw new ArgumentException("Unknown command.", nameof(request));
    }

    /// <summary>Verifies implementation ancestry and at least one owned changed path.</summary>
    /// <param name="target">The target value.</param>
    /// <param name="commit">The commit value.</param>
    private void VerifyCommit(JsonObject target, string commit)
    {
        const int shaLength = 40;
        if (commit.Length != shaLength)
        {
            throw new ArgumentException("Use a full commit SHA.", nameof(commit));
        }

        foreach (var character in commit)
        {
            if (!Uri.IsHexDigit(character))
            {
                throw new ArgumentException("Use a hexadecimal commit SHA.", nameof(commit));
            }
        }

        _ = Git("cat-file", "-e", $"{commit}^{{commit}}");
        _ = Git("merge-base", "--is-ancestor", commit, "HEAD");
        var touched = false;
        var changes = Git("diff-tree", "--root", "--no-commit-id", "--name-only", "--no-renames", "--diff-merges=first-parent", "-z", "-r", commit);
        foreach (var path in changes.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var owned = false;
            foreach (var scope in target["scopes"]!.AsArray())
            {
                if (path.StartsWith(scope!.GetValue<string>(), StringComparison.OrdinalIgnoreCase))
                {
                    owned = true;
                    break;
                }
            }

            if (!owned)
            {
                throw new InvalidOperationException("Implementation commit changes a path outside the owned scopes.");
            }

            touched = true;
        }

        if (touched)
        {
            return;
        }

        throw new InvalidOperationException("Commit does not touch an owned scope.");
    }

    /// <summary>Acquires the common-directory lock with a bounded retry period.</summary>
    /// <returns>The operation result.</returns>
    private FileStream Lock()
    {
        const int timeoutSeconds = 30;
        const int retryMilliseconds = 25;
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            try
            {
                return new(Path.Combine(_shared, "coordination.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(timeoutSeconds))
            {
                Thread.Sleep(retryMilliseconds);
            }
        }
    }

    /// <summary>Runs a Git plumbing command without shell interpolation.</summary>
    /// <param name="arguments">The arguments value.</param>
    /// <returns>The operation result.</returns>
    private string Git(params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = _root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var key in new[] { "GIT_INDEX_FILE", "GIT_DIR", "GIT_WORK_TREE", "GIT_COMMON_DIR", "GIT_OBJECT_DIRECTORY", "GIT_ALTERNATE_OBJECT_DIRECTORIES" })
        {
            _ = start.Environment.Remove(key);
        }

        start.Environment["GIT_GRAFT_FILE"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        start.ArgumentList.Add("--no-replace-objects");
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start git.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Git verification failed: {error}");
        }

        return output;
    }
}
