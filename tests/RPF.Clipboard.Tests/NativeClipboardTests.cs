// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

[assembly: TUnit.Core.NotInParallel]

namespace RPF.Clipboard.Tests;

/// <summary>Verifies the OS clipboard with separate native writer and reader processes.</summary>
public sealed class NativeClipboardTests
{
    /// <summary>The total process handshake timeout in seconds.</summary>
    private const int HandshakeTimeoutSeconds = 45;

    /// <summary>Transfers all representations while the Linux selection owner remains alive.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeClipboardTransfersAllFormatsBetweenProcesses(CancellationToken cancellationToken)
    {
        var probe = Environment.GetEnvironmentVariable("RPF_CLIPBOARD_PROBE_PATH");
        if (string.IsNullOrEmpty(probe))
        {
            Skip.Test("Run dotnet run tools/Build.cs -- clipboard first.");
            return;
        }

        var transferId = Guid.NewGuid().ToString("N");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(HandshakeTimeoutSeconds));
        using var writer = Start(probe, "write", transferId);
        var writerError = writer.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            var ready = await writer.StandardOutput.ReadLineAsync(timeout.Token);
            await Assert.That(ready).IsEqualTo("READY").Because(ready is null ? await writerError : "The writer must acknowledge successful native publication.");
            using var reader = Start(probe, "read", transferId);
            var output = reader.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = reader.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await AssertSuccessfulExit(reader, error, timeout.Token);
                var actual = await output;
                await Assert.That(actual).Contains("STANDARD_IMAGE_OK");
                foreach (var entry in ClipboardPayload.Create(transferId))
                {
                    await Assert.That(actual).Contains($"{entry.Key}\t{Convert.ToBase64String(entry.Value)}");
                }

                await Assert.That(writer.HasExited).IsFalse().Because("The selection owner must outlive the independent reader.");
                await writer.StandardInput.WriteLineAsync("RELEASE".AsMemory(), timeout.Token);
                await writer.StandardInput.FlushAsync(timeout.Token);
                await AssertSuccessfulExit(writer, writerError, timeout.Token);
            }
            finally
            {
                await Stop(reader);
            }
        }
        finally
        {
            await Stop(writer);
        }
    }

    /// <summary>Requires a successful normal child exit, retaining native diagnostics.</summary>
    /// <param name="process">The independently running clipboard process.</param>
    /// <param name="diagnostics">The asynchronously drained error output.</param>
    /// <param name="cancellationToken">The bounded handshake cancellation.</param>
    /// <returns>A task representing the exit assertions.</returns>
    private static async Task AssertSuccessfulExit(Process process, Task<string> diagnostics, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        var error = await diagnostics;
        await Assert.That(status.Signal).IsNull().Because(error);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because(error);
#else
        await process.WaitForExitAsync(cancellationToken);
        await Assert.That(process.ExitCode).IsEqualTo(0).Because(await diagnostics);
#endif
    }

    /// <summary>Starts one process without shell interpretation.</summary>
    /// <param name="probe">The helper assembly path.</param>
    /// <param name="mode">The helper operation.</param>
    /// <param name="nonce">The transfer identifier.</param>
    /// <returns>The running process.</returns>
    private static Process Start(string probe, string mode, string nonce)
    {
        var process = new Process
        {
            StartInfo = new("dotnet")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };
        process.StartInfo.ArgumentList.Add(probe);
        process.StartInfo.ArgumentList.Add(mode);
        process.StartInfo.ArgumentList.Add(nonce);
        _ = process.Start();
        return process;
    }

    /// <summary>Reaps a helper after a failed handshake or assertion.</summary>
    /// <param name="process">The helper process.</param>
    /// <returns>A task representing process cleanup.</returns>
    private static async Task Stop(Process process)
    {
        if (process.HasExited)
        {
            return;
        }

        process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync(CancellationToken.None);
    }
}
