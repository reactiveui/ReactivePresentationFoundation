// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform;
using RPF.Platform.Linux;
using RPF.Platform.Linux.Tests;
using RPF.Presentation;
using RPF.Wayland;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.IBus.Benchmarks;

/// <summary>
/// Measures the key path of the IBus input method: a key of the focused window goes to IBus with <c>ProcessKeyEvent</c>, and the operation ends when
/// the key reaches the window (an engine that does not use it) or when the preedit notification that the engine sent for it is taken (an engine that
/// composes). The IBus daemon is the in-process fake of the tests on a private <c>dbus-daemon</c>, so a round trip through the bus is part of every key.
/// </summary>
public class IBusKeyBenchmarks : IDisposable
{
    /// <summary>The surface of the window.</summary>
    private const uint Surface = 1;

    /// <summary>The keysym of the letter k.</summary>
    private const uint KeyK = 0x6b;

    /// <summary>The Linux code of K.</summary>
    private const uint CodeK = 37;

    /// <summary>The number of keys typed before the measurement.</summary>
    private const int WarmKeys = 64;

    /// <summary>The bound of a wait.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>The key that is typed.</summary>
    private static readonly WaylandKeyEvent Typed = new(CodeK, true, 0, KeyK, '\0', KeyK, 0);

    /// <summary>Set when the input method wakes the window thread.</summary>
    private readonly ManualResetEventSlim _wake = new();

    /// <summary>Counts the keys that reach the window.</summary>
    private readonly CountingTarget _target = new();

    /// <summary>The private bus.</summary>
    private PrivateBusDaemon? _bus;

    /// <summary>The fake daemon.</summary>
    private FakeIBusDaemon? _daemon;

    /// <summary>The input method.</summary>
    private IBusTextInput? _input;

    /// <summary>Gets or sets a value indicating whether the engine uses the key and sends a preedit text for it.</summary>
    [Params(false, true)]
    public bool Composing { get; set; }

    /// <summary>Starts the bus, the daemon and the input method and gives the window the focus.</summary>
    /// <returns>The asynchronous setup.</returns>
    [GlobalSetup]
    public async Task SetupAsync()
    {
        try
        {
            await StartAsync();
        }
        catch
        {
            // A setup that fails gets no cleanup call, and a daemon left running would outlive the process.
            Cleanup();
            throw;
        }
    }

    /// <summary>Stops the input method, the daemon and the bus.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _input?.Dispose();
        _input = null;
        _daemon?.Dispose();
        _daemon = null;
        _bus?.Dispose();
        _bus = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Types one key and waits until it reached the window or its preedit notification was taken.</summary>
    /// <returns>One.</returns>
    [Benchmark]
    public int Key()
    {
        var input = _input!;
        var before = _target.Count;
        var held = input.TryFilter(Surface, in Typed);
        while (true)
        {
            _wake.Reset();
            input.ReleaseKeys();
            if (Composing ? input.TryDequeue(Surface, out NativeTextInputEvent _) : _target.Count != before)
            {
                return 1;
            }

            if (!_wake.Wait(Deadline))
            {
                throw new TimeoutException(
                    $"The key was not answered: held {held}, connected {input.IsConnected}, focus {input.ContextSurface}, wait {input.TimeUntilRelease()}, " +
                    $"requests {string.Join(", ", _daemon!.Requests())}.");
            }
        }
    }

    /// <summary>Stops everything and releases the wake event.</summary>
    /// <param name="disposing">Whether the call comes from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        Cleanup();
        _wake.Dispose();
    }

    /// <summary>Starts the bus, the daemon and the input method, gives the window the focus and types the warm-up keys.</summary>
    /// <returns>The asynchronous start.</returns>
    private async Task StartAsync()
    {
        _bus = await PrivateBusDaemon.StartAsync();
        _daemon = await FakeIBusDaemon.StartAsync(_bus.Address);
        var daemon = _daemon;
        if (Composing)
        {
            daemon.KeyEngine = (_, _, _) =>
            {
                daemon.SendPreedit("k", 1, true);
                return true;
            };
        }

        var address = _bus.Address;
        _input = new(cancellation => OwnedBus.ConnectAsync(address, cancellation), _target, _wake.Set, "rpf-benchmark");
        _input.Start();
        await _input.Started.WaitAsync(Deadline);
        _input.SetEnabled(Surface, true, TextInputPurpose.Normal);
        _input.OnKeyboardFocus(Surface);
        if (_input.ContextSurface != Surface)
        {
            throw new InvalidOperationException("The input context did not get the focus.");
        }

        for (var index = 0; index < WarmKeys; index++)
        {
            _ = Key();
        }
    }

    /// <summary>Counts the keys that reach the window.</summary>
    private sealed class CountingTarget : IIBusKeyTarget
    {
        /// <summary>The number of keys.</summary>
        private int _count;

        /// <summary>Gets the number of keys.</summary>
        internal int Count => Volatile.Read(ref _count);

        /// <inheritdoc />
        public void Deliver(uint surface, in WaylandKeyEvent key) => Interlocked.Increment(ref _count);
    }
}
