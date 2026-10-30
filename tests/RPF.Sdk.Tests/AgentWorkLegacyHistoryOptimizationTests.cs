// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks historical queue verification with long and merged histories.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Carried-forward receipts do not require a new Git process for every queue revision.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task LegacyHistoryProcessCountIsBoundedWhenReceiptIsCarriedForward()
    {
        const int carriedRevisions = 20;
        const int maximumProcessStarts = 8;
        const string traceVariable = "GIT_TRACE2_EVENT";
        var fixture = CreateRemoteFixture();
        var originalTrace = Environment.GetEnvironmentVariable(traceVariable);
        try
        {
            var root = fixture.First;
            var path = Path.Combine(root, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
            var receipt = MigrationReceipt(Git(root, RemoteRevision, RemoteHead));
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(root);
            for (var index = 0; index < carriedRevisions; index++)
            {
                queue["historySequence"] = index;
                await File.WriteAllTextAsync(path, queue.ToJsonString());
                CommitRemoteFixture(root);
            }

            var head = Git(root, RemoteRevision, RemoteHead);
            var trace = Path.Combine(fixture.Root, "history-trace.jsonl");
            Environment.SetEnvironmentVariable(traceVariable, trace);
            var witnessed = InspectHistoricalCheckpoint(root, head, receipt);
            Environment.SetEnvironmentVariable(traceVariable, originalTrace);

            var processStarts = 0;
            foreach (var line in await File.ReadAllLinesAsync(trace))
            {
                var entry = JsonNode.Parse(line);
                if (entry?["event"]?.GetValue<string>() == "start")
                {
                    processStarts++;
                }
            }

            await Assert.That(witnessed).IsTrue();
            await Assert.That(processStarts).IsGreaterThan(0);
            await Assert.That(processStarts).IsLessThanOrEqualTo(maximumProcessStarts);
        }
        finally
        {
            Environment.SetEnvironmentVariable(traceVariable, originalTrace);
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>A merge cannot introduce a receipt already present in its second raw parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyHistoryChecksEveryRawMergeParent()
    {
        const int commitAndTwoParents = 3;
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var baseline = Git(root, RemoteRevision, RemoteHead);
            var implementation = Git(root, "commit-tree", Git(root, RemoteRevision, "HEAD^{tree}"), "-p", baseline, "-m", "test: independent implementation");
            var receipt = MigrationReceipt(implementation);
            var path = Path.Combine(root, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(root);
            var receiptParent = Git(root, RemoteRevision, RemoteHead);
            var receiptTree = Git(root, RemoteRevision, "HEAD^{tree}");

            _ = Git(root, "reset", "--hard", implementation);
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            queue["historySequence"] = 1;
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(root);
            var implementationParent = Git(root, RemoteRevision, RemoteHead);
            var merge = Git(root, "commit-tree", receiptTree, "-p", implementationParent, "-p", receiptParent, "-m", "test: receipt carried by second parent");
            var rawParents = Git(root, "rev-list", "--parents", "-n", "1", merge).Split(' ');

            await Assert.That(rawParents.Length).IsEqualTo(commitAndTwoParents);
            await Assert.That(rawParents[1]).IsEqualTo(implementationParent);
            await Assert.That(rawParents[2]).IsEqualTo(receiptParent);
            await Assert.That(InspectHistoricalCheckpoint(root, merge, receipt)).IsFalse();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>A Git history error after a candidate witness cannot grant reconciliation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyHistoryFailureAfterWitnessFailsClosed()
    {
        const int gitObjectDirectoryPrefixLength = 2;
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var oldTree = Git(root, RemoteRevision, "HEAD^^{tree}");
            var receipt = MigrationReceipt(Git(root, RemoteRevision, RemoteHead));
            var path = Path.Combine(root, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(root);
            var witness = Git(root, RemoteRevision, RemoteHead);
            await Assert.That(InspectHistoricalCheckpoint(root, witness, receipt)).IsTrue();

            var objectPath = Path.Combine(root, ".git", "objects", oldTree[..gitObjectDirectoryPrefixLength], oldTree[gitObjectDirectoryPrefixLength..]);

            // Git writes loose objects read-only on Windows, which File.Delete rejects.
            File.SetAttributes(objectPath, FileAttributes.Normal);
            File.Delete(objectPath);
            var start = new ProcessStartInfo("git")
            {
                WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            };
            foreach (var argument in new[] { "--no-replace-objects", "log", "--full-history", "--format=%H", witness, "--", PublishedQueuePath })
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Cannot start fixture history inspection.");
            var output = await process.StandardOutput.ReadToEndAsync();
            _ = await process.StandardError.ReadToEndAsync();
            var exit = await ExitAsync(process);
            await Assert.That(output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(witness, StringComparer.Ordinal)).IsTrue();
            await Assert.That(exit).IsNotEqualTo(0);
            await Assert.That(InspectHistoricalCheckpoint(root, witness, receipt)).IsFalse();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Invokes the verifier directly so Git trace includes only one history inspection.</summary>
    /// <param name="root">The isolated checkout.</param>
    /// <param name="authority">The commit whose history is inspected.</param>
    /// <param name="receipt">The exact receipt to prove.</param>
    /// <returns>Whether the verifier found a valid historical introduction.</returns>
    private static bool InspectHistoricalCheckpoint(string root, string authority, JsonNode receipt)
    {
        var type = typeof(AgentWork).Assembly.GetType("RPF.BuildTools.AgentWorkRemoteGit", throwOnError: true)!;
        var instance = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [root, RemoteName, RemoteBranch], null)!;
        var method = type.GetMethod("HasCheckpointWitness", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (bool)method.Invoke(instance, [authority, RemoteFirstId, receipt])!;
    }
}
