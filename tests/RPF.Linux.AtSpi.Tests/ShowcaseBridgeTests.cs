// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks the showcase accessibility workspace against a private AT-SPI registry.</summary>
[NotInParallel]
public sealed class ShowcaseBridgeTests
{
    /// <summary>Bounds the child application and D-Bus exchange.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(45);

    /// <summary>A separate client can read the showcase tree while its bridge is running.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ShowcaseStartsServesAndStops()
    {
        var application = Environment.GetEnvironmentVariable("RPF_SHOWCASE_ATSPI_APP");
        if (string.IsNullOrWhiteSpace(application))
        {
            Skip.Test("Set RPF_SHOWCASE_ATSPI_APP to the instrumented portable showcase.");
            return;
        }

        using var daemon = await PrivateDaemon.StartAsync();
        using var registry = new DBusConnection(daemon.Address);
        await registry.ConnectAsync();
        var handler = new RecordingRegistry();
        registry.AddMethodHandler(handler);
        await registry.RequestNameAsync("org.a11y.atspi.Registry", RequestNameOptions.Default);
        var directory = Path.Join(Path.GetTempPath(), $"rpf-atspi-showcase-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var ready = Path.Join(directory, "ready");
        var release = Path.Join(directory, "release");
        var report = Path.Join(directory, "report");
        using var process = CreateProcess(application, daemon.Address, ready, release, report);
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            var target = await handler.Embedded.Task.WaitAsync(Deadline);
            await Eventually.HoldsAsync(() => File.Exists(ready) || process.HasExited);
            await Assert.That(process.HasExited).IsFalse();
            using var client = new DBusConnection(daemon.Address);
            await client.ConnectAsync();
            await Assert.That(await ReadNameAsync(client, target)).IsEqualTo("Nexus Operations");
            await Assert.That(await CountChildrenAsync(client, target)).IsGreaterThan(0);
            await File.WriteAllTextAsync(release, "continue");
            await process.WaitForExitAsync().WaitAsync(Deadline);
            var diagnostics = await stdout + await stderr;
            await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
            await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
            var contents = await File.ReadAllTextAsync(report);
            foreach (var line in new[] { "accessibility-open=True", "accessibility-contrast=True", "accessibility-scenario=True", "accessibility-close=True" })
            {
                await Assert.That(contents.Contains(line, StringComparison.Ordinal)).IsTrue().Because(diagnostics);
            }
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }

            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Closing the workspace cancels an in-flight registry attachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ClosingShowcaseCancelsPendingStart()
    {
        var application = Environment.GetEnvironmentVariable("RPF_SHOWCASE_ATSPI_APP");
        if (string.IsNullOrWhiteSpace(application))
        {
            Skip.Test("Set RPF_SHOWCASE_ATSPI_APP to the instrumented portable showcase.");
            return;
        }

        using var daemon = await PrivateDaemon.StartAsync();
        using var registry = new DBusConnection(daemon.Address);
        await registry.ConnectAsync();
        var handler = new RecordingRegistry { BlockReplies = true };
        registry.AddMethodHandler(handler);
        await registry.RequestNameAsync("org.a11y.atspi.Registry", RequestNameOptions.Default);
        var directory = Path.Join(Path.GetTempPath(), $"rpf-atspi-cancel-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var ready = Path.Join(directory, "ready");
        var release = Path.Join(directory, "release");
        var report = Path.Join(directory, "report");
        using var process = CreateProcess(application, daemon.Address, ready, release, report);
        process.StartInfo.Environment["RPF_DASHBOARD_PROBE_PHASE"] = "accessibility-cancel";
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            _ = await handler.Embedded.Task.WaitAsync(Deadline);
            await Eventually.HoldsAsync(() => File.Exists(ready) || process.HasExited);
            await Assert.That(process.HasExited).IsFalse();
            await File.WriteAllTextAsync(release, "continue");
            await process.WaitForExitAsync().WaitAsync(Deadline);
            var diagnostics = await stdout + await stderr;
            await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
            var contents = await File.ReadAllTextAsync(report);
            await Assert.That(contents.Contains("accessibility-cancel-scenario=True", StringComparison.Ordinal)).IsTrue().Because(diagnostics);
        }
        finally
        {
            _ = handler.Release.TrySetResult();
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }

            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Configures the showcase process for an isolated accessibility probe.</summary>
    /// <param name="application">The showcase assembly.</param>
    /// <param name="address">The private bus address.</param>
    /// <param name="ready">The ready marker.</param>
    /// <param name="release">The release marker.</param>
    /// <param name="report">The result report.</param>
    /// <returns>The configured process.</returns>
    private static Process CreateProcess(string application, string address, string ready, string release, string report)
    {
        Process process = new() { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_DASHBOARD_PROBE_PHASE"] = "accessibility";
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = report;
        process.StartInfo.Environment["RPF_ATSPI_TEST_ADDRESS"] = address;
        process.StartInfo.Environment["RPF_ATSPI_TEST_READY"] = ready;
        process.StartInfo.Environment["RPF_ATSPI_TEST_RELEASE"] = release;
        return process;
    }

    /// <summary>Reads the exposed application name from the accessibility bus.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <returns>The application name.</returns>
    private static Task<string> ReadNameAsync(DBusConnection client, string target)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, AtSpiNames.RootPath, AtSpiNames.PropertiesInterface, "Get", "ss");
            writer.WriteString(AtSpiNames.AccessibleInterface);
            writer.WriteString("Name");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadVariantValue().GetString());
    }

    /// <summary>Counts exposed top-level windows.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <returns>The number of root children.</returns>
    private static Task<int> CountChildrenAsync(DBusConnection client, string target)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, AtSpiNames.RootPath, AtSpiNames.AccessibleInterface, "GetChildren");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) =>
        {
            var reader = reply.GetBodyReader();
            var end = reader.ReadArrayStart(DBusType.Struct);
            var count = 0;
            while (reader.HasNext(end))
            {
                reader.AlignStruct();
                _ = reader.ReadString();
                _ = reader.ReadObjectPathAsString();
                count++;
            }

            return count;
        });
    }

    /// <summary>Records the bridge's unique bus name when the application embeds itself.</summary>
    private sealed class RecordingRegistry : IPathMethodHandler
    {
        /// <inheritdoc/>
        public string Path => AtSpiNames.RootPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets the first embedded bridge connection name.</summary>
        internal TaskCompletionSource<string> Embedded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets a value indicating whether the registry holds the reply.</summary>
        internal bool BlockReplies { get; init; }

        /// <summary>Gets the signal that releases a held reply.</summary>
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var reader = context.Request.GetBodyReader();
            reader.AlignStruct();
            _ = Embedded.TrySetResult(reader.ReadString());
            _ = reader.ReadObjectPathAsString();
            if (BlockReplies)
            {
                return ReplyAfterReleaseAsync(context);
            }

            Reply(context);
            return ValueTask.CompletedTask;
        }

        /// <summary>Replies to an embed request.</summary>
        /// <param name="context">The pending call.</param>
        private static void Reply(MethodContext context)
        {
            using var writer = context.CreateReplyWriter("(so)");
            writer.WriteStructureStart();
            writer.WriteString(string.Empty);
            writer.WriteObjectPath(AtSpiNames.NullPath);
            context.Reply(writer.CreateMessage());
        }

        /// <summary>Waits before replying to simulate a registry that is slow to attach.</summary>
        /// <param name="context">The pending call.</param>
        /// <returns>The asynchronous reply task.</returns>
        private async ValueTask ReplyAfterReleaseAsync(MethodContext context)
        {
            await Release.Task;
            Reply(context);
        }
    }
}
