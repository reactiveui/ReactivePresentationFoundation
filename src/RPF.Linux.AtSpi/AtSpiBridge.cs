// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Linux.AtSpi;

/// <summary>
/// Serves an RPF application's UI Automation peer tree to Linux screen readers over AT-SPI2. AT-SPI2 travels over D-Bus, so it works the same
/// under X11 and Wayland. While a bridge runs, the application's elements are mirrored into a compact table that D-Bus requests read without
/// touching the UI thread; changes flow the other way as AT-SPI events.
/// </summary>
[DebuggerDisplay("AtSpiBridge: {_bus.UniqueName}")]
public sealed class AtSpiBridge : IDisposable
{
    /// <summary>How long the registry may take to accept the application.</summary>
    private static readonly TimeSpan EmbedTimeout = TimeSpan.FromSeconds(5);

    /// <summary>The connection to the accessibility bus.</summary>
    private readonly OwnedBus _bus;

    /// <summary>The mirror of the peer tree.</summary>
    private readonly TreeMirror _mirror;

    /// <summary>1 once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="AtSpiBridge"/> class.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="mirror">The mirror of the peer tree.</param>
    private AtSpiBridge(OwnedBus bus, TreeMirror mirror)
    {
        _bus = bus;
        _mirror = mirror;
    }

    /// <summary>Gets the unique name of the bridge's connection on the accessibility bus.</summary>
    internal string BusName => _bus.UniqueName ?? string.Empty;

    /// <summary>Checks whether a screen reader or another assistive technology is switched on for this session.</summary>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns><see langword="true"/> when an assistive technology is on; <see langword="false"/> when none is, or when the session has no accessibility service.</returns>
    public static async Task<bool> IsAssistiveTechnologyEnabledAsync(CancellationToken cancellationToken)
    {
        using var session = await AtSpiSessionBus.TryConnectAsync(cancellationToken).ConfigureAwait(false);
        return session is not null && await AtSpiSessionBus.IsEnabledAsync(session, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Starts serving an application's windows to screen readers.</summary>
    /// <param name="application">The application whose windows are served.</param>
    /// <param name="options">The settings, or null for the defaults.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The running bridge, to dispose when the application stops serving, or null when there is no accessibility bus.</returns>
    public static Task<AtSpiBridge?> StartAsync(Application application, AtSpiBridgeOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);
        return StartAsync(new ApplicationRootSource(application), application.Dispatcher, options ?? new(), cancellationToken);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _mirror.Dispose();
        _bus.Dispose();
    }

    /// <summary>Starts a bridge over any source of root peers.</summary>
    /// <param name="roots">The peers at the top of the tree.</param>
    /// <param name="dispatcher">The dispatcher of the UI thread.</param>
    /// <param name="options">The settings.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The running bridge, or null when there is no accessibility bus.</returns>
    internal static async Task<AtSpiBridge?> StartAsync(IPeerRootSource roots, Dispatcher dispatcher, AtSpiBridgeOptions options, CancellationToken cancellationToken)
    {
        var address = options.BusAddress ?? await FindBusAddressAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(address))
        {
            return null;
        }

        var bus = await OwnedBus.ConnectAsync(address, cancellationToken).ConfigureAwait(false);
        TreeMirror? mirror = null;
        try
        {
            var protocol = bus.ProtocolConnection;
            AtSpiBackend backend = new(protocol);
            var store = new NodeStore(backend);
            mirror = new(store, dispatcher, roots, options);
            var name = options.ApplicationName ?? System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "RPF";
            await dispatcher.InvokeAsync(() => mirror.Start(name), DispatcherPriority.Normal, cancellationToken);
            AtSpiRequestHandler handler = new(mirror);
            protocol.AddMethodHandler(handler);
            await EmbedAsync(protocol, cancellationToken).ConfigureAwait(false);
            return new(bus, mirror);
        }
        catch
        {
            mirror?.Dispose();
            bus.Dispose();
            throw;
        }
    }

    /// <summary>Asks the session bus for the address of the accessibility bus.</summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The address, or null when the session has no accessibility bus.</returns>
    private static async Task<string?> FindBusAddressAsync(CancellationToken cancellationToken)
    {
        using var session = await AtSpiSessionBus.TryConnectAsync(cancellationToken).ConfigureAwait(false);
        return session is null ? null : await AtSpiSessionBus.GetBusAddressAsync(session, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Attaches the application to the registry's tree, which is what makes screen readers see it.</summary>
    /// <param name="protocol">The connection to the accessibility bus.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that finishes when the registry has accepted the application.</returns>
    private static async Task EmbedAsync(ProtocolBus protocol, CancellationToken cancellationToken)
    {
        MessageBuffer message;
        using (var writer = protocol.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(AtSpiNames.RegistryService, AtSpiNames.RootPath, AtSpiNames.SocketInterface, AtSpiNames.EmbedMethod, "(so)");
            writer.WriteStructureStart();
            writer.WriteString(protocol.UniqueName ?? string.Empty);
            writer.WriteObjectPath(AtSpiNames.RootPath);
            message = writer.CreateMessage();
        }

        await protocol.CallMethodAsync(message).WaitAsync(EmbedTimeout, cancellationToken).ConfigureAwait(false);
    }
}
