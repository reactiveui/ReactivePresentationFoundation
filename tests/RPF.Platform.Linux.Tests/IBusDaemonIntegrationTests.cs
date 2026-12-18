// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using RPF.Presentation;
using RPF.Wayland;
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>
/// Types a compose sequence through a real <c>ibus-daemon</c> and its simple engine, started for the test with a private configuration and bus.
/// Opt-in: set <c>RPF_IBUS_INTEGRATION=1</c> on a machine with IBus installed.
/// </summary>
public sealed class IBusDaemonIntegrationTests
{
    /// <summary>The variable that turns the test on.</summary>
    private const string OptInVariable = "RPF_IBUS_INTEGRATION";

    /// <summary>The surface of the window.</summary>
    private const uint Surface = 5;

    /// <summary>The keysym of the Compose key.</summary>
    private const uint MultiKey = 0xff20;

    /// <summary>The keysym of the letter e.</summary>
    private const uint KeyE = 0x65;

    /// <summary>The keysym of the apostrophe.</summary>
    private const uint Apostrophe = 0x27;

    /// <summary>The Linux code of the Compose key.</summary>
    private const uint ComposeCode = 127;

    /// <summary>The Linux code of E.</summary>
    private const uint CodeE = 18;

    /// <summary>The Linux code of the apostrophe key.</summary>
    private const uint ApostropheCode = 40;

    /// <summary>The number of keys in the compose sequence.</summary>
    private const int SequenceLength = 3;

    /// <summary>The time that late notifications get to arrive after the expected one, in milliseconds.</summary>
    private const int SettleMilliseconds = 100;

    /// <summary>The bound of every wait.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

    /// <summary>
    /// The compose sequence Compose, e, apostrophe shows a preedit text and commits é; the presses of the sequence do not reach the window,
    /// and its releases, which the engine leaves unhandled, do.
    /// </summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ComposeSequenceCommitsThroughTheSimpleEngine()
    {
        if (Environment.GetEnvironmentVariable(OptInVariable) != "1")
        {
            Skip.Test($"Set {OptInVariable}=1 on a machine with ibus-daemon to run it.");
        }

        using var session = await PrivateBusDaemon.StartAsync();
        using var daemon = await IBusDaemon.StartAsync(session.Address);
        await daemon.SetGlobalEngineAsync("xkb:us::eng");
        var target = new Target();
        var address = daemon.Address;
        using var input = new IBusTextInput(cancellation => OwnedBus.ConnectAsync(address, cancellation), target, static () => { }, "rpf-integration");
        input.Start();
        await input.Started.WaitAsync(Deadline);
        await Assert.That(input.IsConnected).IsTrue();
        input.SetEnabled(Surface, true, TextInputPurpose.Normal);
        input.OnKeyboardFocus(Surface);

        var received = new List<NativeTextInputEvent>();
        await TypeAsync(input, received, MultiKey, ComposeCode);
        await TypeAsync(input, received, KeyE, CodeE);
        await TypeAsync(input, received, Apostrophe, ApostropheCode);
        await DrainAsync(input, received, static events => events.Exists(static e => e.Kind == NativeTextInputEventKind.Commit));

        await Assert.That(received.Exists(static e => e.Kind == NativeTextInputEventKind.Preedit && e.Text.Length != 0)).IsTrue();
        await Assert.That(received.Find(static e => e.Kind == NativeTextInputEventKind.Commit).Text).IsEqualTo("é");
        await Assert.That(target.Presses).IsEqualTo(0);
        await Assert.That(target.Releases).IsEqualTo(SequenceLength);
    }

    /// <summary>Presses and releases a key and waits for the answers.</summary>
    /// <param name="input">The input method.</param>
    /// <param name="received">The notifications so far.</param>
    /// <param name="keySym">The keysym.</param>
    /// <param name="code">The Linux key code.</param>
    /// <returns>The asynchronous operation.</returns>
    private static async Task TypeAsync(IBusTextInput input, List<NativeTextInputEvent> received, uint keySym, uint code)
    {
        _ = input.TryFilter(Surface, new(code, true, 0, 0, '\0', keySym, 0));
        _ = input.TryFilter(Surface, new(code, false, 0, 0, '\0', keySym, 0));
        await DrainAsync(input, received, _ => input.TimeUntilRelease() < 0);
    }

    /// <summary>Takes notifications until a condition holds.</summary>
    /// <param name="input">The input method.</param>
    /// <param name="received">The notifications.</param>
    /// <param name="done">The condition.</param>
    /// <returns>The asynchronous operation.</returns>
    private static async Task DrainAsync(IBusTextInput input, List<NativeTextInputEvent> received, Predicate<List<NativeTextInputEvent>> done)
    {
        var finished = await IBusTestWait.UntilAsync(() =>
        {
            Take(input, received);
            return done(received);
        });
        if (!finished)
        {
            throw new TimeoutException($"IBus did not answer; got {received.Count} notifications.");
        }

        await Task.Delay(SettleMilliseconds);
        Take(input, received);
    }

    /// <summary>Gives the window the keys that are answered and takes the notifications that wait.</summary>
    /// <param name="input">The input method.</param>
    /// <param name="received">The notifications.</param>
    private static void Take(IBusTextInput input, List<NativeTextInputEvent> received)
    {
        input.ReleaseKeys();
        while (input.TryDequeue(Surface, out var next))
        {
            received.Add(next);
        }
    }

    /// <summary>Counts the keys that reach the window.</summary>
    private sealed class Target : IIBusKeyTarget
    {
        /// <summary>Gets the number of presses.</summary>
        internal int Presses { get; private set; }

        /// <summary>Gets the number of releases.</summary>
        internal int Releases { get; private set; }

        /// <inheritdoc />
        public void Deliver(uint surface, in WaylandKeyEvent key)
        {
            if (key.Pressed)
            {
                Presses++;
            }
            else
            {
                Releases++;
            }
        }
    }

    /// <summary>An <c>ibus-daemon</c> with its own configuration directory, cache and bus socket.</summary>
    private sealed class IBusDaemon : IDisposable
    {
        /// <summary>The process.</summary>
        private readonly Process _process;

        /// <summary>The directory of the daemon.</summary>
        private readonly string _directory;

        /// <summary>Initializes a new instance of the <see cref="IBusDaemon"/> class.</summary>
        /// <param name="process">The process.</param>
        /// <param name="directory">The directory.</param>
        /// <param name="address">The bus address.</param>
        private IBusDaemon(Process process, string directory, string address)
        {
            _process = process;
            _directory = directory;
            Address = address;
        }

        /// <summary>Gets the address of the bus of the daemon.</summary>
        internal string Address { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(true);
                    _ = _process.WaitForExit((int)Deadline.TotalMilliseconds);
                }

                Directory.Delete(_directory, true);
            }
            catch (IOException)
            {
                // The directory is in the temporary folder; a file that is still open is left there.
            }
            finally
            {
                _process.Dispose();
            }
        }

        /// <summary>Starts a daemon.</summary>
        /// <param name="sessionAddress">The private session bus that the daemon uses.</param>
        /// <returns>The daemon.</returns>
        internal static async Task<IBusDaemon> StartAsync(string sessionAddress)
        {
            var directory = Path.Join(Path.GetTempPath(), $"rpf-ibus-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            PrivateBusDaemon.KeepDescriptorsFromChildren();
            var socket = Path.Join(directory, "ibus.sock");
            var start = new ProcessStartInfo("ibus-daemon")
            {
                ArgumentList = { $"--address=unix:path={socket}", "--panel=disable", "--emoji-extension=disable", "--cache=none" },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            start.Environment["HOME"] = directory;
            start.Environment["XDG_CONFIG_HOME"] = Path.Join(directory, "config");
            start.Environment["XDG_CACHE_HOME"] = Path.Join(directory, "cache");
            start.Environment["GSETTINGS_BACKEND"] = "memory";
            start.Environment["DBUS_SESSION_BUS_ADDRESS"] = sessionAddress;
            start.Environment["LANG"] = "en_US.UTF-8";
            _ = start.Environment.Remove("DISPLAY");
            _ = start.Environment.Remove("WAYLAND_DISPLAY");
            var process = Process.Start(start) ?? throw new InvalidOperationException("ibus-daemon did not start.");
            process.OutputDataReceived += static (_, _) => { };
            process.ErrorDataReceived += static (_, _) => { };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            var daemon = new IBusDaemon(process, directory, $"unix:path={socket}");
            if (!await IBusTestWait.UntilAsync(() => process.HasExited || File.Exists(socket)) || process.HasExited)
            {
                daemon.Dispose();
                throw new InvalidOperationException("ibus-daemon did not open its bus.");
            }

            return daemon;
        }

        /// <summary>Selects the global engine.</summary>
        /// <param name="name">The engine.</param>
        /// <returns>The asynchronous operation.</returns>
        internal async Task SetGlobalEngineAsync(string name)
        {
            using var bus = await OwnedBus.ConnectAsync(Address);
            var protocol = bus.ProtocolConnection;
            MessageBuffer message;
            var writer = protocol.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader("org.freedesktop.IBus", "/org/freedesktop/IBus", "org.freedesktop.IBus", "SetGlobalEngine", "s");
                writer.WriteString(name);
                message = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }

            await protocol.CallMethodAsync(message).WaitAsync(Deadline);
        }
    }
}
