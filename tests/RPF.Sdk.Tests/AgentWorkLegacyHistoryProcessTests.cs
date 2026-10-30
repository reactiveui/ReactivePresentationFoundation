// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.Sdk.Tests;

/// <summary>Checks that repeated carried receipts do not spawn a Git process per revision.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Git process counts stay bounded when many revisions retain the same receipt.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LegacyCheckpointScanUsesBoundedGitProcesses()
    {
        const int carriedRevisions = 16;
        const int maxAncestryProcesses = 2;
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
            var receipt = MigrationReceipt(Git(root, RemoteRevision, RemoteHead));
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            for (var index = 0; index < carriedRevisions; index++)
            {
                queue["fixtureTraceSequence"] = index;
                await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
                CommitRemoteFixture(root);
            }

            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
            _ = await CreateFileCli(root, fixture.Root);
            var (_, statePath, original) = WriteMigrationState(root, fixture.Root, receipt, MigrationCheckpointsKey);
            var shared = Path.Combine(root, ".git", "rpf-agent-work");
            _ = Directory.CreateDirectory(shared);
            File.Copy(statePath, Path.Combine(shared, "state.json"));
            var trace = Path.Combine(fixture.Root, "history-trace");
            _ = Directory.CreateDirectory(trace);
            var (code, output, error) = await RunHistoryTraceCli(root, fixture.Root, trace);
            await Assert.That(code).IsEqualTo(0).Because(error);
            await Assert.That(JsonNode.Parse(output)![MigrationReconciliationKey]).IsNull();
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(shared, "state.json"))).IsEqualTo(original);
            var counts = await ReadHistoryTraceCounts(trace);
            await Assert.That(counts.Log).IsEqualTo(1);
            await Assert.That(counts.Batch).IsEqualTo(1);
            await Assert.That(counts.MergeBase).IsLessThanOrEqualTo(maxAncestryProcesses);
            await Assert.That(counts.ParentList).IsEqualTo(0);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Runs the warmed real CLI with Trace2 isolated to the child process.</summary>
    /// <param name="root">The fixture clone.</param>
    /// <param name="fixture">The fixture directory containing the copied CLI and build output.</param>
    /// <param name="trace">The absolute trace output directory.</param>
    /// <returns>The exit code and captured command streams.</returns>
    private static async Task<(int Code, string Output, string Error)> RunHistoryTraceCli(string root, string fixture, string trace)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = FindRoot(), RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        foreach (var argument in (string[])["run", "--no-build", "--artifacts-path", Path.Combine(fixture, "file-cli-artifacts"), Path.Combine(fixture, "file-cli", CliFile), "--", RemoteListCommand])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["RPF_AGENT_WORK_ROOT"] = root;
        start.Environment["GIT_TRACE2_EVENT"] = trace;
        _ = start.Environment.Remove("RPF_AGENT_WORK_SHARED");
        _ = start.Environment.Remove("GIT_TRACE2_PARENT_SID");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start traced file CLI fixture.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        var code = await ExitAsync(process);
        await Task.WhenAll(output, error);
        return (code, await output, await error);
    }

    /// <summary>Counts only directly launched inspection commands, excluding transport subprocesses.</summary>
    /// <param name="trace">The fixture Trace2 directory.</param>
    /// <returns>Counts of history, batch, ancestry and parent-list processes.</returns>
    private static async Task<(int Log, int Batch, int MergeBase, int ParentList)> ReadHistoryTraceCounts(string trace)
    {
        var counts = (Log: 0, Batch: 0, MergeBase: 0, ParentList: 0);
        foreach (var path in Directory.EnumerateFiles(trace))
        {
            foreach (var line in await File.ReadAllLinesAsync(path))
            {
                CountHistoryTraceLine(ref counts, line);
            }
        }

        return counts;
    }

    /// <summary>Counts one directly launched Git process when its Trace2 event starts.</summary>
    /// <param name="counts">The accumulated process counts.</param>
    /// <param name="line">One Trace2 JSON event.</param>
    private static void CountHistoryTraceLine(ref (int Log, int Batch, int MergeBase, int ParentList) counts, string line)
    {
        var record = JsonNode.Parse(line);
        if (record?["event"]?.GetValue<string>() != "start" || record["argv"] is not JsonArray arguments || !TraceHasArgument(arguments, "--no-replace-objects"))
        {
            return;
        }

        counts.Log += TraceHasBothArguments(arguments, "log", "--full-history") ? 1 : 0;
        counts.Batch += TraceHasBothArguments(arguments, "cat-file", "--batch") ? 1 : 0;
        counts.MergeBase += TraceHasArgument(arguments, "merge-base") ? 1 : 0;
        counts.ParentList += TraceHasBothArguments(arguments, "rev-list", "--parents") ? 1 : 0;
    }

    /// <summary>Matches two arguments in a single Git process.</summary>
    /// <param name="arguments">The traced argument array.</param>
    /// <param name="first">The first required argument.</param>
    /// <param name="second">The second required argument.</param>
    /// <returns>Whether both arguments are present.</returns>
    private static bool TraceHasBothArguments(JsonArray arguments, string first, string second) =>
        TraceHasArgument(arguments, first) && TraceHasArgument(arguments, second);

    /// <summary>Finds an exact argument in a Trace2 argv array.</summary>
    /// <param name="arguments">The Git process argument array.</param>
    /// <param name="expected">The exact requested argument.</param>
    /// <returns>Whether the argument is present.</returns>
    private static bool TraceHasArgument(JsonArray arguments, string expected)
    {
        foreach (var argument in arguments)
        {
            if (argument?.GetValue<string>() == expected)
            {
                return true;
            }
        }

        return false;
    }
}
