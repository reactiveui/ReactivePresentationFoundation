// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Contains the scripted compositor used for configure measurements.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>Drives actual configure events through a Wayland connection.</summary>
    public sealed class ConfigureBenchmarkAdapter : IDisposable
    {
        /// <summary>The compositor feeding protocol events.</summary>
        private readonly ScriptedCompositor _compositor;

        /// <summary>The connection that dispatches events.</summary>
        private readonly WaylandClient _client;

        /// <summary>The configured window.</summary>
        private readonly WaylandWindow _window;

        /// <summary>The most recent configure serial.</summary>
        private uint _serial = FirstSerial;

        /// <summary>Initializes a new instance of the <see cref="ConfigureBenchmarkAdapter"/> class.</summary>
        public ConfigureBenchmarkAdapter()
        {
            _compositor = new(CurrentSeatVersion);
            var socket = _compositor.Connect();
            socket.NoDelay = true;
            _compositor.DisableNagle();
            _client = new(new WaylandConnection(socket));
            _window = WaylandWindow.Open(_client, ResizeTitle, WindowSize, WindowSize);
        }

        /// <summary>Dispatches a batch of surface configure events.</summary>
        /// <param name="count">The number of configure sequences.</param>
        /// <param name="withProposal">Whether each sequence includes a toplevel proposal.</param>
        public void Run(int count, bool withProposal)
        {
            for (var index = 0; index < count; index++)
            {
                if (withProposal)
                {
                    _compositor.SendSizeProposal(WindowSize, WindowSize, false, true);
                }

                _serial++;
                _compositor.SendSurfaceConfigureSerial(_serial);
            }

            Synchronize(_client);
        }

        /// <summary>Dispatches interleaved size requests and maximize/restore proposals.</summary>
        /// <param name="count">The number of complete transitions.</param>
        public void RunRestoreTransitions(int count)
        {
            const int maximized = 300;
            const int firstRequest = 120;
            const int secondRequest = 140;
            for (var index = 0; index < count; index++)
            {
                _compositor.SendSizeProposal(maximized, maximized, true);
                Synchronize(_client);
                _window.SetRequestedSize(firstRequest, double.NaN);
                _compositor.SendSizeProposal(WindowSize, WindowSize, false);
                Synchronize(_client);
                _window.SetRequestedSize(secondRequest, double.NaN);
                _compositor.SendSizeProposal(maximized, maximized, true);
                _serial++;
                _compositor.SendSurfaceConfigureSerial(_serial);
                Synchronize(_client);
                _compositor.SendSizeProposal(0, 0, false);
                _serial++;
                _compositor.SendSurfaceConfigureSerial(_serial);
                Synchronize(_client);
            }
        }

        /// <summary>Closes the window, client and compositor.</summary>
        public void Dispose()
        {
            _window.Dispose();
            _client.Dispose();
            _compositor.Dispose();
        }
    }

    /// <summary>Provides benchmark-only transport configuration.</summary>
    private sealed partial class ScriptedCompositor
    {
        /// <summary>Disables TCP batching on the scripted server connection.</summary>
        internal void DisableNagle() => _peer!.NoDelay = true;
    }
}
