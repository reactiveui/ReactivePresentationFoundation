// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland.Tests;

/// <summary>Drives caller-owned frames, and hiding and showing, through a subsurface window and the scripted compositor, for the frame measurements.</summary>
public sealed class SubsurfaceFrameBenchmarkAdapter : IDisposable
{
    /// <summary>The global name of the subcompositor.</summary>
    private const uint SubcompositorName = 20;

    /// <summary>The logical size of the parent window.</summary>
    private const int ParentSize = 300;

    /// <summary>The logical size of the subsurface.</summary>
    private const int ChildSize = 64;

    /// <summary>The compositor.</summary>
    private readonly ScriptedOutputCompositor _compositor;

    /// <summary>The client.</summary>
    private readonly WaylandClient _client;

    /// <summary>The parent window.</summary>
    private readonly WaylandWindow _parent;

    /// <summary>The subsurface window.</summary>
    private readonly WaylandWindow _child;

    /// <summary>The caller-owned buffer that the frames commit.</summary>
    private readonly WlBuffer _buffer;

    /// <summary>Initializes a new instance of the <see cref="SubsurfaceFrameBenchmarkAdapter"/> class.</summary>
    public SubsurfaceFrameBenchmarkAdapter()
    {
        _compositor = new((SubcompositorName, WlSubcompositor.InterfaceName, 1));
        var socket = _compositor.Connect();
        socket.NoDelay = true;
        _client = new(new WaylandConnection(socket));
        _parent = WaylandWindow.Open(_client, "parent"u8, ParentSize, ParentSize);
        _child = WaylandWindow.OpenSubsurface(_client, _parent, new(0, 0, ChildSize, ChildSize))
            ?? throw new InvalidOperationException("The scripted compositor offered no subcompositor.");
        _buffer = _client.Connection.Add<WlBuffer>(new(_client.Connection));
        Synchronize();
    }

    /// <summary>Commits caller-owned frames to the shown subsurface and waits for the compositor.</summary>
    /// <param name="count">The number of frames.</param>
    public void CommitFrames(int count)
    {
        for (var index = 0; index < count; index++)
        {
            _child.CommitFrame(_buffer, _child.PixelWidth, _child.PixelHeight);
        }

        Synchronize();
    }

    /// <summary>Commits a caller-owned frame, hides and shows the subsurface, and waits for the compositor.</summary>
    /// <param name="count">The number of hide and show cycles.</param>
    public void HideAndShow(int count)
    {
        for (var index = 0; index < count; index++)
        {
            _child.CommitFrame(_buffer, _child.PixelWidth, _child.PixelHeight);
            _child.SetSubsurfaceVisible(false);
            _child.SetSubsurfaceVisible(true);
        }

        Synchronize();
    }

    /// <summary>Measures the bytes that the calling thread allocates for warmed cycles of commits, hiding and showing, without the round trip.</summary>
    /// <param name="cycles">The number of cycles.</param>
    /// <returns>The allocated bytes.</returns>
    public long MeasureCycleAllocations(int cycles)
    {
        HideAndShow(cycles);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < cycles; index++)
        {
            _child.CommitFrame(_buffer, _child.PixelWidth, _child.PixelHeight);
            _child.SetSubsurfaceVisible(false);
            _child.SetSubsurfaceVisible(true);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Synchronize();
        return allocated;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _child.Dispose();
        _parent.Dispose();
        _client.Dispose();
        _compositor.Dispose();
    }

    /// <summary>Completes the requests the client has made.</summary>
    private void Synchronize()
    {
        _client.Connection.Roundtrip();
        _client.Connection.Roundtrip();
    }
}
