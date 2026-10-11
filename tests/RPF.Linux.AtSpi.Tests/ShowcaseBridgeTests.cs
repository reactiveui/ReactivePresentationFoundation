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
    /// <summary>The optional instrumented showcase assembly variable.</summary>
    private const string ApplicationVariable = "RPF_SHOWCASE_ATSPI_APP";

    /// <summary>The skip reason when the instrumented showcase is absent.</summary>
    private const string ApplicationRequired = "Set RPF_SHOWCASE_ATSPI_APP to the instrumented portable showcase.";

    /// <summary>The probe phase variable.</summary>
    private const string PhaseVariable = "RPF_DASHBOARD_PROBE_PHASE";

    /// <summary>The ready marker file name.</summary>
    private const string ReadyMarker = "ready";

    /// <summary>The release marker file name.</summary>
    private const string ReleaseMarker = "release";

    /// <summary>The report file name.</summary>
    private const string ReportMarker = "report";

    /// <summary>The release marker's contents.</summary>
    private const string ReleaseContent = "continue";

    /// <summary>The interval between bus-name checks.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>Bounds the child application and D-Bus exchange.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(45);

    /// <summary>A separate client can read the showcase tree while its bridge is running.</summary>
    /// <param name="inspectFolder">Whether to inspect the folder lab's named controls.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShowcaseStartsServesAndStops(bool inspectFolder)
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (string.IsNullOrWhiteSpace(application))
        {
            Skip.Test(ApplicationRequired);
            return;
        }

        using var daemon = await PrivateDaemon.StartAsync();
        using var registry = new DBusConnection(daemon.Address);
        await registry.ConnectAsync();
        var handler = new RecordingRegistry();
        registry.AddMethodHandler(handler);
        await registry.RequestNameAsync(AtSpiNames.RegistryService, RequestNameOptions.Default);
        var directory = Path.Join(Path.GetTempPath(), $"rpf-atspi-showcase-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var ready = Path.Join(directory, ReadyMarker);
        var release = Path.Join(directory, ReleaseMarker);
        var report = Path.Join(directory, ReportMarker);
        using var process = CreateProcess(application, daemon.Address, ready, release, report);
        ConfigureFolderProbe(process, inspectFolder);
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
            if (inspectFolder)
            {
                await AssertFolderNamesAsync(client, target);
            }

            await File.WriteAllTextAsync(release, ReleaseContent);
            var diagnostics = await WaitForSuccessfulExitAsync(process, stdout, stderr);
            await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
            var contents = await File.ReadAllTextAsync(report);
            foreach (var line in new[] { "accessibility-open=True", "accessibility-contrast=True", "accessibility-scenario=True", "accessibility-close=True" })
            {
                await Assert.That(contents.Contains(line, StringComparison.Ordinal)).IsTrue().Because(diagnostics);
            }
        }
        finally
        {
            await RetireProcessAsync(process);
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A signal-terminated child is not accepted as a successful showcase exit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task SignalledChildFailsExitCheck()
    {
        using var process = new Process
        {
            StartInfo = new("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false },
        };
        process.StartInfo.ArgumentList.Add("-c");
        process.StartInfo.ArgumentList.Add("kill -TERM $$");
        await Assert.That(process.Start()).IsTrue();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        await Assert.That(async () => await WaitForSuccessfulExitAsync(process, stdout, stderr)).Throws<TUnit.Assertions.Exceptions.AssertionException>();
    }

    /// <summary>Closing the workspace cancels an in-flight registry attachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ClosingShowcaseCancelsPendingStart()
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (string.IsNullOrWhiteSpace(application))
        {
            Skip.Test(ApplicationRequired);
            return;
        }

        using var daemon = await PrivateDaemon.StartAsync();
        using var registry = new DBusConnection(daemon.Address);
        await registry.ConnectAsync();
        var handler = new RecordingRegistry { BlockReplies = true };
        registry.AddMethodHandler(handler);
        await registry.RequestNameAsync(AtSpiNames.RegistryService, RequestNameOptions.Default);
        var directory = Path.Join(Path.GetTempPath(), $"rpf-atspi-cancel-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var ready = Path.Join(directory, ReadyMarker);
        var release = Path.Join(directory, ReleaseMarker);
        var report = Path.Join(directory, ReportMarker);
        using var process = CreateProcess(application, daemon.Address, ready, release, report);
        process.StartInfo.Environment[PhaseVariable] = "accessibility-cancel";
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            _ = await handler.Embedded.Task.WaitAsync(Deadline);
            await Eventually.HoldsAsync(() => File.Exists(ready) || process.HasExited);
            await Assert.That(process.HasExited).IsFalse();
            await File.WriteAllTextAsync(release, ReleaseContent);
            var diagnostics = await WaitForSuccessfulExitAsync(process, stdout, stderr);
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

    /// <summary>The showcase watcher follows an isolated desktop accessibility switch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ShowcaseWatcherFollowsAccessibilitySwitch()
    {
        var application = Environment.GetEnvironmentVariable(ApplicationVariable);
        if (string.IsNullOrWhiteSpace(application))
        {
            Skip.Test(ApplicationRequired);
            return;
        }

        using var daemon = await PrivateDaemon.StartAsync();
        using var registry = new DBusConnection(daemon.Address);
        await registry.ConnectAsync();
        var handler = new RecordingRegistry();
        registry.AddMethodHandler(handler);
        await registry.RequestNameAsync(AtSpiNames.RegistryService, RequestNameOptions.Default);
        using var status = new DBusConnection(daemon.Address);
        await status.ConnectAsync();
        var switches = new StatusHandler();
        status.AddMethodHandler(switches);
        await status.RequestNameAsync("org.a11y.Bus", RequestNameOptions.Default);
        var directory = Path.Join(Path.GetTempPath(), $"rpf-atspi-watch-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var ready = Path.Join(directory, ReadyMarker);
        var release = Path.Join(directory, ReleaseMarker);
        var report = Path.Join(directory, ReportMarker);
        using var process = CreateProcess(application, daemon.Address, ready, release, report);
        process.StartInfo.Environment[PhaseVariable] = "accessibility-watch";
        process.StartInfo.Environment["DBUS_SESSION_BUS_ADDRESS"] = daemon.Address;
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await Eventually.HoldsAsync(() => File.Exists(ready) || process.HasExited);
            await Assert.That(process.HasExited).IsFalse().Because(process.HasExited ? await stdout + await stderr : string.Empty);
            switches.Enabled = true;
            SignalStatus(status);
            var target = await WaitForEmbedAsync(handler.Embedded.Task, process, stdout, stderr, report, switches);
            using var client = new DBusConnection(daemon.Address);
            await client.ConnectAsync();
            await Assert.That(await ReadNameAsync(client, target)).IsEqualTo("Nexus Operations");
            await Eventually.HoldsAsync(() => File.Exists($"{ready}.serving") || process.HasExited);
            await Assert.That(process.HasExited).IsFalse();
            switches.Enabled = false;
            SignalStatus(status);
            await WaitForDisconnectAsync(daemon.Address, target);
            await File.WriteAllTextAsync(release, ReleaseContent);
            var diagnostics = await WaitForSuccessfulExitAsync(process, stdout, stderr);
            var contents = await File.ReadAllTextAsync(report);
            await Assert.That(contents.Contains("accessibility-watch-scenario=True", StringComparison.Ordinal)).IsTrue().Because(diagnostics);
        }
        finally
        {
            await RetireProcessAsync(process);
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Waits for a normal successful child exit and retains its diagnostics.</summary>
    /// <param name="process">The child process.</param>
    /// <param name="stdout">The asynchronously drained standard output.</param>
    /// <param name="stderr">The asynchronously drained standard error.</param>
    /// <returns>The captured diagnostics.</returns>
    private static async Task<string> WaitForSuccessfulExitAsync(Process process, Task<string> stdout, Task<string> stderr)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync().WaitAsync(Deadline);
        var diagnostics = await stdout + await stderr;
        await Assert.That(status.Signal).IsNull().Because(diagnostics);
        await Assert.That(status.ExitCode).IsEqualTo(0).Because(diagnostics);
#else
        await process.WaitForExitAsync().WaitAsync(Deadline);
        var diagnostics = await stdout + await stderr;
        await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
#endif
        return diagnostics;
    }

    /// <summary>Waits for the watcher to attach, preserving child diagnostics if it exits early.</summary>
    /// <param name="embedded">The registry attachment.</param>
    /// <param name="process">The showcase process.</param>
    /// <param name="stdout">The captured standard output.</param>
    /// <param name="stderr">The captured standard error.</param>
    /// <param name="report">The showcase report path.</param>
    /// <param name="status">The private status handler.</param>
    /// <returns>The bridge connection name.</returns>
    private static async Task<string> WaitForEmbedAsync(Task<string> embedded, Process process, Task<string> stdout, Task<string> stderr, string report, StatusHandler status)
    {
        var completion = await Task.WhenAny(embedded, process.WaitForExitAsync()).WaitAsync(Deadline);
        if (completion == embedded)
        {
            return await embedded;
        }

        await RetireProcessAsync(process);
        var contents = File.Exists(report) ? await File.ReadAllTextAsync(report) : "No report was written.";
        throw new InvalidOperationException($"The showcase did not attach to the accessibility registry. Status reads: {status.Reads}. {contents}\n{await stdout}\n{await stderr}");
    }

    /// <summary>Sends an accessibility status change on the private session bus.</summary>
    /// <param name="status">The status service connection.</param>
    private static void SignalStatus(DBusConnection status)
    {
        using var writer = status.GetMessageWriter();
        writer.WriteSignalHeader(null, AtSpiNames.BusPath, AtSpiNames.PropertiesInterface, AtSpiNames.PropertiesChangedSignal, "sa{sv}as");
        writer.WriteString(AtSpiNames.StatusInterface);
        var changed = writer.WriteDictionaryStart();
        writer.WriteDictionaryEnd(changed);
        writer.WriteArray(default(ReadOnlySpan<string>));
        _ = status.TrySendMessage(writer.CreateMessage());
    }

    /// <summary>Stops a showcase process that has not exited.</summary>
    /// <param name="process">The showcase process.</param>
    /// <returns>The asynchronous retirement task.</returns>
    private static async Task RetireProcessAsync(Process process)
    {
        if (process.HasExited)
        {
            return;
        }

        process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync();
    }

    /// <summary>Waits for a stopped bridge to release its unique bus name.</summary>
    /// <param name="address">The private bus address.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForDisconnectAsync(string address, string target)
    {
        using var timeout = new CancellationTokenSource(Deadline);
        using var bus = await RPF.Linux.DBus.DBusConnection.ConnectAsync(address, timeout.Token);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        while (await bus.NameHasOwnerAsync(target, timeout.Token))
        {
            _ = await timer.WaitForNextTickAsync(timeout.Token);
        }
    }

    /// <summary>Enables the optional folder-lab probe in the child process.</summary>
    /// <param name="process">The showcase process.</param>
    /// <param name="inspectFolder">Whether to open the folder lab.</param>
    private static void ConfigureFolderProbe(Process process, bool inspectFolder)
    {
        if (!inspectFolder)
        {
            return;
        }

        process.StartInfo.Environment["RPF_ATSPI_TEST_FOLDER"] = "1";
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

        // This fixture exercises RPF's bridge against a minimal private registry, not GTK's separate bridge.
        process.StartInfo.Environment["NO_AT_BRIDGE"] = "1";
        process.StartInfo.Environment[PhaseVariable] = "accessibility";
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = report;
        process.StartInfo.Environment["RPF_ATSPI_TEST_ADDRESS"] = address;
        process.StartInfo.Environment["RPF_ATSPI_TEST_READY"] = ready;
        process.StartInfo.Environment["RPF_ATSPI_TEST_RELEASE"] = release;
        return process;
    }

    /// <summary>Reads the exposed application name from the accessibility bus.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <param name="path">The accessible object path.</param>
    /// <returns>The application name.</returns>
    private static Task<string> ReadNameAsync(DBusConnection client, string target, string path = AtSpiNames.RootPath)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.PropertiesInterface, "Get", "ss");
            writer.WriteString(AtSpiNames.AccessibleInterface);
            writer.WriteString("Name");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadVariantValue().GetString());
    }

    /// <summary>Checks the folder lab's input names and roles through a separate bus connection.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFolderNamesAsync(DBusConnection client, string target)
    {
        var expected = new Dictionary<string, uint>(StringComparer.Ordinal)
        {
            ["Dialog title"] = AtSpiRoles.Entry,
            ["Initial directory"] = AtSpiRoles.Entry,
            ["Default directory"] = AtSpiRoles.Entry,
            ["Root directory hint"] = AtSpiRoles.Entry,
            ["Initial folder name"] = AtSpiRoles.Entry,
            ["Custom place"] = AtSpiRoles.Entry,
            ["Client GUID (optional)"] = AtSpiRoles.Entry,
            ["Tag (retained on reset)"] = AtSpiRoles.Entry,
            ["Known-folder GUID (optional)"] = AtSpiRoles.Entry,
            ["Additional custom places (one per line)"] = AtSpiRoles.Entry,
            ["Predefined known folder"] = AtSpiRoles.ComboBox,
            ["Dialog UI language"] = AtSpiRoles.ComboBox,
        };
        var pending = new Queue<string>();
        foreach (var path in await ChildrenAsync(client, target, AtSpiNames.RootPath))
        {
            if (await ReadNameAsync(client, target, path) == "Nexus Operations · folder chooser")
            {
                pending.Enqueue(path);
            }
        }

        while (pending.Count != 0 && expected.Count != 0)
        {
            var path = pending.Dequeue();
            var name = await ReadNameAsync(client, target, path);
            if (expected.TryGetValue(name, out var role) && await ReadRoleAsync(client, target, path) == role)
            {
                _ = expected.Remove(name);
            }

            foreach (var child in await ChildrenAsync(client, target, path))
            {
                pending.Enqueue(child);
            }
        }

        await Assert.That(expected.Keys).IsEmpty();
    }

    /// <summary>Reads the AT-SPI role for one accessible object.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <param name="path">The accessible object path.</param>
    /// <returns>The AT-SPI role.</returns>
    private static Task<uint> ReadRoleAsync(DBusConnection client, string target, string path)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.AccessibleInterface, "GetRole");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadUInt32());
    }

    /// <summary>Reads the object paths of the accessible children.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge connection name.</param>
    /// <param name="path">The parent object path.</param>
    /// <returns>The child object paths.</returns>
    private static Task<List<string>> ChildrenAsync(DBusConnection client, string target, string path)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.AccessibleInterface, "GetChildren");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) =>
        {
            var reader = reply.GetBodyReader();
            var end = reader.ReadArrayStart(DBusType.Struct);
            var paths = new List<string>();
            while (reader.HasNext(end))
            {
                reader.AlignStruct();
                _ = reader.ReadString();
                paths.Add(reader.ReadObjectPathAsString());
            }

            return paths;
        });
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

    /// <summary>Provides the desktop accessibility status flags on a private bus.</summary>
    private sealed class StatusHandler : IPathMethodHandler
    {
        /// <summary>The number of status requests handled.</summary>
        private int _reads;

        /// <inheritdoc/>
        public string Path => AtSpiNames.BusPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets the number of status requests handled.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <summary>Gets or sets whether assistive technology is enabled.</summary>
        internal bool Enabled
        {
            get => Volatile.Read(ref field);
            set => Volatile.Write(ref field, value);
        }

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            _ = Interlocked.Increment(ref _reads);
            var reader = context.Request.GetBodyReader();
            _ = reader.ReadString();
            var property = reader.ReadString();
            using var writer = context.CreateReplyWriter("v");
            writer.WriteVariantBool(property == AtSpiNames.IsEnabledProperty && Enabled);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }
    }
}
