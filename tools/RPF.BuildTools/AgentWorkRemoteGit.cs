// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Reads remote queue snapshots without creating commits or changing refs.</summary>
/// <param name="root">The local repository.</param>
/// <param name="remote">The Git remote.</param>
/// <param name="branch">The authority branch.</param>
internal sealed partial class AgentWorkRemoteGit(string root, string remote, string branch)
{
    /// <summary>The authoritative queue file.</summary>
    internal const string QueuePath = ".agents/work-items.json";

    /// <summary>Maximum Git process duration.</summary>
    private const int TimeoutMilliseconds = 60_000;

    /// <summary>Fetches objects for an explicitly observed tip without updating Git refs.</summary>
    /// <returns>The observed queue and immutable identities.</returns>
    internal AgentWorkRemoteSnapshot Read()
    {
        _ = Git("check-ref-format", $"refs/heads/{branch}");
        var head = Git("ls-remote", "--exit-code", remote, $"refs/heads/{branch}").Split('\t')[0];
        _ = Git("fetch", "--no-tags", "--no-write-fetch-head", "--refmap=", remote, head);
        var blob = Git("rev-parse", $"{head}:{QueuePath}");
        return new(head, blob, JsonNode.Parse(Git("show", $"{head}:{QueuePath}"))!.AsObject());
    }

    /// <summary>Rechecks that the verified snapshot remains the observed authority tip.</summary>
    /// <param name="commit">The verified commit.</param>
    /// <returns>Whether the authority is unchanged.</returns>
    internal bool IsCurrent(string commit) => Git("ls-remote", "--exit-code", remote, $"refs/heads/{branch}").Split('\t')[0] == commit;

    /// <summary>Verifies an explicitly published queue-only transition against its exact proposal.</summary>
    /// <param name="proposal">The private prepared proposal.</param>
    /// <param name="publication">The explicitly published commit.</param>
    /// <param name="authority">The fresh authority tip.</param>
    internal void VerifyPublication(JsonObject proposal, string publication, string authority)
    {
        const int shaLength = 40;
        if (publication.Length != shaLength)
        {
            throw new ArgumentException("Use a full hexadecimal publication SHA.", nameof(publication));
        }

        foreach (var character in publication)
        {
            if (!Uri.IsHexDigit(character))
            {
                throw new ArgumentException("Use a hexadecimal publication SHA.", nameof(publication));
            }
        }

        var predecessor = proposal["record"]!["baseCommit"]!.GetValue<string>();
        var parents = Git("rev-list", "--parents", "-n", "1", publication).Split(' ');
        if (parents.Length != 2 || parents[1] != predecessor || !IsAncestor(publication, authority))
        {
            throw new InvalidOperationException("Publication must have the prepared authority as its sole parent and remain in current authority history.");
        }

        var expected = GitInput(AgentWork.Format(proposal["queue"]!.AsObject()), "hash-object", "--stdin");
        var actual = Git("rev-parse", $"{publication}:{QueuePath}");
        var changed = Git("diff-tree", "--no-commit-id", "--name-only", "--no-renames", "-z", "-r", publication);
        var predecessorMode = Git("ls-tree", predecessor, "--", QueuePath).Split(' ')[0];
        var publicationMode = Git("ls-tree", publication, "--", QueuePath).Split(' ')[0];
        if (expected == actual && changed == $"{QueuePath}\0" && predecessorMode == publicationMode)
        {
            return;
        }

        throw new InvalidOperationException("Publication must contain the exact prepared queue, preserve its file mode and change only the queue file.");
    }

    /// <summary>Checks implementation and proposal ancestry without changing refs.</summary>
    /// <param name="ancestor">The candidate ancestor.</param>
    /// <param name="descendant">The observed authority commit.</param>
    /// <returns>Whether the first commit is an ancestor of the second.</returns>
    internal bool IsAncestor(string ancestor, string descendant) => IsAncestor(ancestor, descendant, CancellationToken.None);

    /// <summary>Checks ancestry within an inspection deadline.</summary>
    /// <param name="ancestor">The candidate ancestor.</param>
    /// <param name="descendant">The observed authority commit.</param>
    /// <param name="cancellationToken">The inspection deadline.</param>
    /// <returns>Whether the first commit is an ancestor of the second.</returns>
    private bool IsAncestor(string ancestor, string descendant, CancellationToken cancellationToken)
    {
        try
        {
            _ = GitInputCore(null, cancellationToken, "merge-base", "--is-ancestor", ancestor, descendant);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Runs a read-only Git command with bounded execution and redacted errors.</summary>
    /// <param name="arguments">The command arguments.</param>
    /// <returns>The trimmed standard output.</returns>
    private string Git(params string[] arguments) => GitInput(null, arguments);

    /// <summary>Runs read-only Git plumbing with optional standard input.</summary>
    /// <param name="input">Standard input, or null.</param>
    /// <param name="arguments">The command arguments.</param>
    /// <returns>The trimmed standard output.</returns>
    private string GitInput(string? input, params string[] arguments) => GitInputCore(input, CancellationToken.None, arguments);

    /// <summary>Runs bounded Git plumbing under an optional shared inspection deadline.</summary>
    /// <param name="input">Standard input, or null.</param>
    /// <param name="cancellationToken">The inspection deadline.</param>
    /// <param name="arguments">The command arguments.</param>
    /// <returns>The trimmed standard output.</returns>
    private string GitInputCore(string? input, CancellationToken cancellationToken, params string[] arguments)
    {
        var start = GitStartInfo(arguments);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start Git queue inspection.");
        using var cancellation = cancellationToken.Register(static state => StopBatchProcess((Process)state!), process);
        var output = new StringBuilder();
        process.OutputDataReceived += (_, data) =>
        {
            if (data.Data is null)
            {
                return;
            }

            _ = output.AppendLine(data.Data);
        };
        process.ErrorDataReceived += static (_, _) => { };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (input is not null)
        {
            process.StandardInput.Write(input);
        }

        process.StandardInput.Close();
        if (!process.WaitForExit(TimeoutMilliseconds))
        {
            process.Kill(true);
            throw new InvalidOperationException("Git queue inspection timed out; no ownership is granted.");
        }

        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("Git queue inspection failed. Check connectivity, authentication and authority configuration.");
        }

        return output.ToString().Trim();
    }

    /// <summary>Creates a sanitized Git process without starting it.</summary>
    /// <param name="arguments">The Git arguments.</param>
    /// <returns>The common process configuration.</returns>
    private ProcessStartInfo GitStartInfo(params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = root, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        foreach (var key in new[] { "GIT_INDEX_FILE", "GIT_DIR", "GIT_WORK_TREE", "GIT_COMMON_DIR", "GIT_OBJECT_DIRECTORY", "GIT_ALTERNATE_OBJECT_DIRECTORIES" })
        {
            _ = start.Environment.Remove(key);
        }

        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment["GIT_GRAFT_FILE"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        start.ArgumentList.Add("--no-replace-objects");
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return start;
    }
}
