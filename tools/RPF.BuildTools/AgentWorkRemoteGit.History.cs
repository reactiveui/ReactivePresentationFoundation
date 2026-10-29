// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Verifies exact superseded checkpoint attestations against authoritative history.</summary>
internal sealed partial class AgentWorkRemoteGit
{
    /// <summary>Finds exact historical publication without modifying any local ledger.</summary>
    /// <param name="authority">The freshly observed authoritative tip.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The exact local checkpoint attestation.</param>
    /// <returns>Whether exact publication and implementation ancestry are both proven.</returns>
    internal bool HasCheckpointWitness(string authority, string id, JsonNode receipt)
    {
        try
        {
            if (Git("rev-parse", "--is-shallow-repository") != "false" || !ValidImplementation(receipt, authority))
            {
                return false;
            }

            return FindCheckpoint(authority, id, receipt);
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException or InvalidDataException or FormatException or IOException or OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>Reads one byte-framed queue blob from a Git batch process.</summary>
    /// <param name="stream">The Git batch output.</param>
    /// <param name="commit">The requested historical commit.</param>
    /// <returns>The parsed historical queue, or null for an absent path.</returns>
    private static JsonObject? ReadBatchQueue(Stream stream, string commit)
    {
        const int maximumQueueBytes = 8 * 1024 * 1024;
        var header = ReadBatchHeader(stream);
        if (header == $"{commit}:{QueuePath} missing")
        {
            return null;
        }

        var fields = header.Split(' ');
        if (fields.Length != 3 || !FullSha(fields[0]) || fields[1] != "blob" ||
            !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var size) || (uint)size > maximumQueueBytes)
        {
            throw new InvalidDataException("Historical queue object is unavailable or invalid.");
        }

        var bytes = new byte[size];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != '\n')
        {
            throw new InvalidDataException("Invalid Git batch object framing.");
        }

        return JsonNode.Parse(bytes)?.AsObject() ?? throw new InvalidDataException("Invalid historical queue.");
    }

    /// <summary>Reads an ASCII batch header while bounding malformed input.</summary>
    /// <param name="stream">The Git batch output.</param>
    /// <returns>The header without its line terminator.</returns>
    private static string ReadBatchHeader(Stream stream)
    {
        const int maximumHeaderLength = 1024;
        var bytes = new byte[maximumHeaderLength];
        for (var index = 0; index < bytes.Length; index++)
        {
            var value = stream.ReadByte();
            if (value < 0)
            {
                throw new EndOfStreamException("Incomplete Git batch header.");
            }

            if (value == '\n')
            {
                return Encoding.ASCII.GetString(bytes, 0, index);
            }

            bytes[index] = (byte)value;
        }

        throw new InvalidDataException("Invalid Git batch header.");
    }

    /// <summary>Reads the actual parents from a bounded raw commit object.</summary>
    /// <param name="process">The batch Git process.</param>
    /// <param name="stream">The batch output stream.</param>
    /// <param name="commit">The requested historical commit.</param>
    /// <returns>The commit's raw parent identities.</returns>
    private static string[] ReadBatchParents(Process process, Stream stream, string commit)
    {
        const int maximumCommitBytes = 8 * 1024 * 1024;
        var request = Encoding.ASCII.GetBytes($"{commit}\n");
        process.StandardInput.BaseStream.Write(request);
        process.StandardInput.BaseStream.Flush();
        var fields = ReadBatchHeader(stream).Split(' ');
        if (fields.Length != 3 || fields[0] != commit || fields[1] != "commit" ||
            !int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var size) || (uint)size > maximumCommitBytes)
        {
            throw new InvalidDataException("Historical commit object is unavailable or invalid.");
        }

        var bytes = new byte[size];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != '\n')
        {
            throw new InvalidDataException("Invalid Git batch object framing.");
        }

        return ParseCommitParents(bytes);
    }

    /// <summary>Parses parent identities from a raw commit object.</summary>
    /// <param name="bytes">The bounded commit object bytes.</param>
    /// <returns>The commit's raw parent identities.</returns>
    private static string[] ParseCommitParents(byte[] bytes)
    {
        const string treePrefix = "tree ";
        const string parentPrefix = "parent ";
        var content = Encoding.ASCII.GetString(bytes);
        var endOfHeaders = content.IndexOf("\n\n", StringComparison.Ordinal);
        if (endOfHeaders < 0)
        {
            throw new InvalidDataException("Invalid historical commit headers.");
        }

        var headers = content[..endOfHeaders].Split('\n');
        if (headers.Length == 0 || !headers[0].StartsWith(treePrefix, StringComparison.Ordinal) || !FullSha(headers[0][treePrefix.Length..]))
        {
            throw new InvalidDataException("Invalid historical commit tree.");
        }

        var parents = new List<string>();
        var seenNonParent = false;
        foreach (var header in headers.AsSpan(1))
        {
            if (!header.StartsWith(parentPrefix, StringComparison.Ordinal))
            {
                seenNonParent = true;
                continue;
            }

            var parent = header[parentPrefix.Length..];
            if (seenNonParent || !FullSha(parent))
            {
                throw new InvalidDataException("Invalid historical parent identity.");
            }

            parents.Add(parent);
        }

        return [.. parents];
    }

    /// <summary>Stops a batch reader on timeout or early completion.</summary>
    /// <param name="process">The child process.</param>
    private static void StopBatchProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(true);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // A concurrent timeout or normal exit may already have stopped it.
        }
    }

    /// <summary>Matches every attestation field against an actual published queue.</summary>
    /// <param name="queue">The historical authoritative queue.</param>
    /// <param name="id">The exact task identity.</param>
    /// <param name="receipt">The local checkpoint receipt.</param>
    /// <returns>Whether an exact published checkpoint exists.</returns>
    private static bool ContainsCheckpoint(JsonObject queue, string id, JsonNode receipt)
    {
        if (AgentWorkReceipt.Equivalent(receipt, queue["coordination"]?["checkpoints"]?[id]))
        {
            return true;
        }

        if (queue["items"] is not JsonArray items)
        {
            return false;
        }

        foreach (var node in items)
        {
            if (node is JsonObject item && item[nameof(id)]?.GetValue<string>() == id && AgentWorkReceipt.Equivalent(receipt, item["lastCheckpoint"]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Streams framed queue blobs from one read-only Git process.</summary>
    /// <param name="authority">The immutable authority tip.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The exact local checkpoint.</param>
    /// <returns>Whether a valid historical publication was found.</returns>
    private bool FindCheckpoint(string authority, string id, JsonNode receipt)
    {
        using var timeout = new CancellationTokenSource(TimeoutMilliseconds);
        using var process = Process.Start(GitStartInfo("cat-file", "--batch")) ?? throw new InvalidOperationException("Cannot start Git queue inspection.");
        using var history = StartHistoryProcess(process, authority);
        using var cancellation = timeout.Token.Register(
            static state =>
            {
                var (batch, log) = ((Process, Process))state!;
                StopBatchProcess(batch);
                StopBatchProcess(log);
            },
            (process, history));
        process.ErrorDataReceived += static (_, _) => { };
        process.BeginErrorReadLine();
        history.ErrorDataReceived += static (_, _) => { };
        history.BeginErrorReadLine();
        try
        {
            using var output = new BufferedStream(process.StandardOutput.BaseStream);
            var found = false;
            while (history.StandardOutput.ReadLine() is { } commit)
            {
                if (!FullSha(commit))
                {
                    throw new InvalidDataException("Invalid historical commit identity.");
                }

                if (found)
                {
                    continue;
                }

                var queue = ReadHistoricalQueue(process, output, commit, timeout.Token);
                found = IsHistoricalIntroduction(process, output, queue, commit, id, receipt, timeout.Token);
            }

            process.StandardInput.Close();
            process.WaitForExit();
            history.WaitForExit();
            if (process.ExitCode != 0 || history.ExitCode != 0 || timeout.IsCancellationRequested)
            {
                throw new InvalidOperationException("Git history inspection failed; no ownership is granted.");
            }

            return found;
        }
        finally
        {
            StopBatchProcess(process);
            StopBatchProcess(history);
        }
    }

    /// <summary>Reads a queue and distinguishes a deleted path from an unavailable blob.</summary>
    /// <param name="process">The batch Git process.</param>
    /// <param name="output">The batch output stream.</param>
    /// <param name="commit">The historical commit.</param>
    /// <param name="cancellationToken">The shared inspection deadline.</param>
    /// <returns>The queue, or null when the path is absent.</returns>
    private JsonObject? ReadHistoricalQueue(Process process, Stream output, string commit, CancellationToken cancellationToken)
    {
        var request = Encoding.ASCII.GetBytes($"{commit}:{QueuePath}\n");
        process.StandardInput.BaseStream.Write(request);
        process.StandardInput.BaseStream.Flush();
        var queue = ReadBatchQueue(output, commit);
        return queue ?? (GitInputCore(null, cancellationToken, "ls-tree", commit, "--", QueuePath).Length == 0
            ? null
            : throw new InvalidDataException("Historical queue object is unavailable."));
    }

    /// <summary>Checks receipt equality and implementation ancestry before testing its introduction.</summary>
    /// <param name="process">The batch Git process.</param>
    /// <param name="output">The batch output stream.</param>
    /// <param name="queue">The candidate queue.</param>
    /// <param name="commit">The candidate publication.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The exact local checkpoint.</param>
    /// <param name="cancellationToken">The shared inspection deadline.</param>
    /// <returns>Whether this commit proves the receipt.</returns>
    private bool IsHistoricalIntroduction(Process process, Stream output, JsonObject? queue, string commit, string id, JsonNode receipt, CancellationToken cancellationToken) =>
        queue is not null && ContainsCheckpoint(queue, id, receipt) &&
        IntroducesCheckpoint(process, output, commit, id, receipt, cancellationToken) && ValidImplementation(receipt, commit, cancellationToken);

    /// <summary>Rejects a receipt carried forward from any parent of a candidate publication.</summary>
    /// <param name="process">The batch Git process.</param>
    /// <param name="output">The batch output stream.</param>
    /// <param name="commit">The candidate publication.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The exact local checkpoint.</param>
    /// <param name="cancellationToken">The shared inspection deadline.</param>
    /// <returns>Whether this commit introduced the exact receipt.</returns>
    private bool IntroducesCheckpoint(Process process, Stream output, string commit, string id, JsonNode receipt, CancellationToken cancellationToken)
    {
        foreach (var parent in ReadBatchParents(process, output, commit))
        {
            var parentQueue = ReadHistoricalQueue(process, output, parent, cancellationToken);
            if (parentQueue is not null && ContainsCheckpoint(parentQueue, id, receipt))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Starts history enumeration and stops the batch process if startup fails.</summary>
    /// <param name="batch">The already started batch process.</param>
    /// <param name="authority">The immutable authority tip.</param>
    /// <returns>The running history process.</returns>
    private Process StartHistoryProcess(Process batch, string authority)
    {
        try
        {
            return Process.Start(GitStartInfo("log", "--full-history", "--format=%H", authority, "--", QueuePath))
                ?? throw new InvalidOperationException("Cannot start Git history inspection.");
        }
        catch
        {
            StopBatchProcess(batch);
            throw;
        }
    }

    /// <summary>Checks source ancestry without mistaking it for attestation publication.</summary>
    /// <param name="receipt">The local attestation.</param>
    /// <param name="authority">The current authoritative tip.</param>
    /// <param name="cancellationToken">The optional inspection deadline.</param>
    /// <returns>Whether the receipt identifies a full ancestor implementation SHA.</returns>
    private bool ValidImplementation(JsonNode receipt, string authority, CancellationToken cancellationToken = default)
    {
        const int shaLength = 40;
        var commit = receipt["commit"]?.GetValue<string>();
        if (commit is null || commit.Length != shaLength)
        {
            return false;
        }

        foreach (var character in commit)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }
        }

        return IsAncestor(commit, authority, cancellationToken);
    }
}
