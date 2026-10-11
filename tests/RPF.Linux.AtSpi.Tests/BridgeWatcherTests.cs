// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks that the watcher serves the application only while an assistive technology is switched on.</summary>
[NotInParallel]
public sealed class BridgeWatcherTests
{
    /// <summary>The environment variable that names the session bus.</summary>
    private const string SessionVariable = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The service name of the accessibility status service.</summary>
    private const string StatusService = "org.a11y.Bus";

    /// <summary>The minimum attempts needed to prove a failed start was retried.</summary>
    private const int RetriedAttemptCount = 2;

    /// <summary>The limit for observing a session disconnect.</summary>
    private const int DisconnectTimeoutSeconds = 10;

    /// <summary>The interval between session-name checks.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>The bridge starts when the switch turns on and stops when it turns off.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task BridgeFollowsTheAssistiveTechnologySwitch()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        var previous = Environment.GetEnvironmentVariable(SessionVariable);
        Environment.SetEnvironmentVariable(SessionVariable, daemon.Address);
        try
        {
            using var registry = await FakeRegistry.StartAsync(daemon.Address);
            using var status = new DBusConnection(daemon.Address);
            await status.ConnectAsync();
            var switches = new SwitchHandler();
            status.AddMethodHandler(switches);
            await status.RequestNameAsync(StatusService, RequestNameOptions.Default);
            using var ui = await UiThread.StartAsync();
            var application = await ui.InvokeAsync(static () => new Application());
            var options = new AtSpiBridgeOptions { BusAddress = daemon.Address };

            await using var watcher = await AtSpiBridgeWatcher.WatchAsync(application, options, CancellationToken.None);
            await Assert.That(watcher).IsNotNull();
            await Assert.That(watcher!.IsServing).IsFalse();

            switches.Enabled = true;
            SignalChange(status);
            await Eventually.HoldsAsync(() => watcher.IsServing);

            switches.Enabled = false;
            SignalChange(status);
            await Eventually.HoldsAsync(() => !watcher.IsServing);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SessionVariable, previous);
        }
    }

    /// <summary>A transient registry error is retried without needing another switch signal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task BridgeRetriesAfterRegistryFailure()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        var previous = Environment.GetEnvironmentVariable(SessionVariable);
        Environment.SetEnvironmentVariable(SessionVariable, daemon.Address);
        try
        {
            using var registry = new DBusConnection(daemon.Address);
            await registry.ConnectAsync();
            var embed = new RetryRegistry();
            registry.AddMethodHandler(embed);
            await registry.RequestNameAsync("org.a11y.atspi.Registry", RequestNameOptions.Default);
            using var status = new DBusConnection(daemon.Address);
            await status.ConnectAsync();
            var switches = new SwitchHandler { Enabled = true };
            status.AddMethodHandler(switches);
            await status.RequestNameAsync(StatusService, RequestNameOptions.Default);
            using var ui = await UiThread.StartAsync();
            var application = await ui.InvokeAsync(static () => new Application());
            await using var watcher = await AtSpiBridgeWatcher.WatchAsync(application, new() { BusAddress = daemon.Address }, CancellationToken.None);
            await Assert.That(watcher).IsNotNull();
            await Eventually.HoldsAsync(() => watcher!.IsServing);
            await Assert.That(embed.Attempts).IsGreaterThanOrEqualTo(RetriedAttemptCount);
            switches.Enabled = false;
            SignalChange(status);
            await Eventually.HoldsAsync(() => !watcher!.IsServing);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SessionVariable, previous);
        }
    }

    /// <summary>A switch-off during retry is observed without starting a now-unwanted bridge.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task SwitchOffDuringRetryPreventsAnotherStart()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        var previous = Environment.GetEnvironmentVariable(SessionVariable);
        Environment.SetEnvironmentVariable(SessionVariable, daemon.Address);
        try
        {
            using var registry = new DBusConnection(daemon.Address);
            await registry.ConnectAsync();
            var embed = new RetryRegistry { AlwaysReject = true };
            registry.AddMethodHandler(embed);
            await registry.RequestNameAsync("org.a11y.atspi.Registry", RequestNameOptions.Default);
            using var status = new DBusConnection(daemon.Address);
            await status.ConnectAsync();
            var switches = new SwitchHandler { Enabled = true };
            status.AddMethodHandler(switches);
            await status.RequestNameAsync(StatusService, RequestNameOptions.Default);
            using var ui = await UiThread.StartAsync();
            var application = await ui.InvokeAsync(static () => new Application());
            await using var watcher = await AtSpiBridgeWatcher.WatchAsync(application, new() { BusAddress = daemon.Address }, CancellationToken.None);
            await Assert.That(watcher).IsNotNull();
            await Eventually.HoldsAsync(() => embed.Attempts > 0);
            var reads = switches.Reads;
            switches.Enabled = false;
            SignalChange(status);
            await Eventually.HoldsAsync(() => switches.Reads > reads);
            await Assert.That(watcher!.IsServing).IsFalse();
            await Assert.That(embed.Attempts).IsEqualTo(1);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SessionVariable, previous);
        }
    }

    /// <summary>An enabled watcher retries when the accessibility bus address is temporarily unavailable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task BridgeRetriesWhenAddressBecomesAvailable()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        var previous = Environment.GetEnvironmentVariable(SessionVariable);
        Environment.SetEnvironmentVariable(SessionVariable, daemon.Address);
        try
        {
            using var registry = await FakeRegistry.StartAsync(daemon.Address);
            using var status = new DBusConnection(daemon.Address);
            await status.ConnectAsync();
            var switches = new SwitchHandler { Enabled = true };
            status.AddMethodHandler(switches);
            await status.RequestNameAsync(StatusService, RequestNameOptions.Default);
            using var ui = await UiThread.StartAsync();
            var application = await ui.InvokeAsync(static () => new Application());
            var options = new AtSpiBridgeOptions { BusAddress = string.Empty };
            await using var watcher = await AtSpiBridgeWatcher.WatchAsync(application, options, CancellationToken.None);
            await Assert.That(watcher).IsNotNull();
            await Eventually.HoldsAsync(() => switches.Reads >= RetriedAttemptCount);
            await Assert.That(watcher!.IsServing).IsFalse();
            options.BusAddress = daemon.Address;
            await Eventually.HoldsAsync(() => watcher.IsServing);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SessionVariable, previous);
        }
    }

    /// <summary>Disposal releases the session connection even when a non-transient startup failure faults the loop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task FaultedWatcherReleasesItsSession()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        var previous = Environment.GetEnvironmentVariable(SessionVariable);
        Environment.SetEnvironmentVariable(SessionVariable, daemon.Address);
        try
        {
            using var status = new DBusConnection(daemon.Address);
            await status.ConnectAsync();
            status.AddMethodHandler(new SwitchHandler { Enabled = true });
            await status.RequestNameAsync(StatusService, RequestNameOptions.Default);
            using var observer = await OwnedBus.ConnectAsync(daemon.Address);
            var before = await observer.ListNamesAsync();
            using var ui = await UiThread.StartAsync();
            var application = await ui.InvokeAsync(static () => new Application());
            await using var watcher = await AtSpiBridgeWatcher.WatchAsync(application, new() { BusAddress = " " }, CancellationToken.None);
            await Assert.That(watcher).IsNotNull();
            var loop = (Task)typeof(AtSpiBridgeWatcher).GetField("_loop", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(watcher)!;
            await Eventually.HoldsAsync(() => loop.IsCompleted);
            await Assert.That(loop.IsFaulted).IsTrue();
            List<string> owned = [];
            foreach (var name in await observer.ListNamesAsync())
            {
                if (Array.IndexOf(before, name) < 0)
                {
                    owned.Add(name);
                }
            }

            await Assert.That(owned.Count).IsEqualTo(1);
            await Assert.That(async () => await watcher!.DisposeAsync()).ThrowsException();
            await WaitForDisconnectAsync(observer, owned[0]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SessionVariable, previous);
        }
    }

    /// <summary>Waits until a watcher connection disappears from the bus.</summary>
    /// <param name="observer">The independent bus connection.</param>
    /// <param name="name">The watcher's unique name.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForDisconnectAsync(OwnedBus observer, string name)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(DisconnectTimeoutSeconds));
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        while (await observer.NameHasOwnerAsync(name, timeout.Token))
        {
            _ = await timer.WaitForNextTickAsync(timeout.Token);
        }
    }

    /// <summary>Sends the signal the accessibility service sends when a switch changes.</summary>
    /// <param name="status">The connection that owns the status service.</param>
    private static void SignalChange(DBusConnection status)
    {
        using var writer = status.GetMessageWriter();
        writer.WriteSignalHeader(null, AtSpiNames.BusPath, AtSpiNames.PropertiesInterface, AtSpiNames.PropertiesChangedSignal, "sa{sv}as");
        writer.WriteString(AtSpiNames.StatusInterface);
        var changed = writer.WriteDictionaryStart();
        writer.WriteDictionaryEnd(changed);
        writer.WriteArray(default(ReadOnlySpan<string>));
        _ = status.TrySendMessage(writer.CreateMessage());
    }

    /// <summary>Answers the two switch reads, the way the accessibility service does.</summary>
    private sealed class SwitchHandler : IPathMethodHandler
    {
        /// <summary>The number of switch reads received.</summary>
        private int _reads;

        /// <inheritdoc/>
        public string Path => AtSpiNames.BusPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets or sets a value indicating whether the service reports an assistive technology as on.</summary>
        internal bool Enabled
        {
            get => Volatile.Read(ref field);
            set => Volatile.Write(ref field, value);
        }

        /// <summary>Gets the number of switch reads received.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var reader = context.Request.GetBodyReader();
            _ = Interlocked.Increment(ref _reads);
            _ = reader.ReadString();
            var property = reader.ReadString();
            using var writer = context.CreateReplyWriter("v");
            writer.WriteVariantBool(property == AtSpiNames.IsEnabledProperty && Enabled);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Rejects the first registry attachment, or every attachment when requested.</summary>
    private sealed class RetryRegistry : IPathMethodHandler
    {
        /// <summary>The number of attachment attempts received.</summary>
        private int _attempts;

        /// <inheritdoc/>
        public string Path => AtSpiNames.RootPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets a value indicating whether every attachment is rejected.</summary>
        internal bool AlwaysReject { get; init; }

        /// <summary>Gets the number of attachment attempts received.</summary>
        internal int Attempts => Volatile.Read(ref _attempts);

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var attempt = Interlocked.Increment(ref _attempts);
            if (AlwaysReject || attempt == 1)
            {
                context.ReplyError("org.freedesktop.DBus.Error.Failed", "Temporary registry failure.");
            }
            else
            {
                using var writer = context.CreateReplyWriter("(so)");
                writer.WriteStructureStart();
                writer.WriteString(string.Empty);
                writer.WriteObjectPath(AtSpiNames.NullPath);
                context.Reply(writer.CreateMessage());
            }

            return ValueTask.CompletedTask;
        }
    }
}
