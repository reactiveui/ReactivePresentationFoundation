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

    /// <summary>Initializes a new instance of the <see cref="AgentWork"/> class.</summary>
    /// <param name="repositoryRoot">Working tree root.</param>
    /// <param name="sharedDirectory">Isolated test directory, or null to resolve Git common directory.</param>
    public AgentWork(string repositoryRoot, string? sharedDirectory)
    {
        _root = Path.GetFullPath(repositoryRoot);
        _shared = sharedDirectory ?? Path.Combine(Path.GetFullPath(Git("rev-parse", "--git-common-dir"), _root), "rpf-agent-work");
        _ = Directory.CreateDirectory(_shared);
    }

    /// <summary>Formats a result with generated metadata for reflection-disabled callers.</summary>
    /// <param name="value">The result document.</param>
    /// <returns>Indented JSON.</returns>
    public static string Format(JsonObject value) => JsonSerializer.Serialize(value, AgentWorkJsonContext.Default.JsonObject);

    /// <summary>Executes an operation under an exclusive process lock.</summary>
    /// <param name="command">List, claim-next, claim, renew, release, checkpoint or complete.</param>
    /// <param name="arguments">Owner, id, token, implementation SHA, summary and test evidence.</param>
    /// <returns>Effective queue or operation receipt.</returns>
    public JsonObject Execute(string command, params string[] arguments)
    {
        using var gate = Lock();
        var context = new AgentWorkContext(_root, _shared, TimeProvider.System.GetUtcNow());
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
        foreach (var path in Git("diff-tree", "--root", "--no-commit-id", "--name-only", "--diff-merges=first-parent", "-r", commit).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var scope in target["scopes"]!.AsArray())
            {
                if (path.StartsWith(scope!.GetValue<string>(), StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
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

        return output.Trim();
    }
}
