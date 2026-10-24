// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Checks that the watcher serves the application only while an assistive technology is switched on.</summary>
[NotInParallel]
public sealed class BridgeWatcherTests
{
    /// <summary>The environment variable that names the session bus.</summary>
    private const string SessionVariable = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The service name of the accessibility status service.</summary>
    private const string StatusService = "org.a11y.Bus";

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

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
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
