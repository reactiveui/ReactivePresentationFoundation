// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides the rendering surface of a presentation source.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF exposes an abstract composition target base whose contract is supplied by the framework.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST2300",
    Justification = "WPF CompositionTarget exposes a virtual Dispose() without a finalizer, so no Dispose(bool) overload exists to preserve.")]
public abstract class CompositionTarget : Threading.DispatcherObject, IDisposable
{
    /// <summary>Stores the subscribers that run before each frame renders.</summary>
    private EventHandler? _rendering;

    /// <summary>Stores whether the target has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="CompositionTarget"/> class.</summary>
    internal CompositionTarget()
    {
    }

    /// <summary>Occurs before each frame renders.</summary>
    public event EventHandler Rendering
    {
        add
        {
            VerifyAccess();
            _rendering += value;
        }

        remove
        {
            VerifyAccess();
            _rendering -= value;
        }
    }

    /// <summary>Gets or sets the root visual rendered by this target.</summary>
    public virtual Visual? RootVisual { get; set; }

    /// <summary>Gets the matrix that maps device coordinates to logical coordinates.</summary>
    public virtual Matrix TransformFromDevice { get; internal set; } = Matrix.Identity;

    /// <summary>Gets the matrix that maps logical coordinates to device coordinates.</summary>
    public virtual Matrix TransformToDevice { get; internal set; } = Matrix.Identity;

    /// <summary>Releases the target and stops rendering notifications.</summary>
    public virtual void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _rendering = null;
        GC.SuppressFinalize(this);
    }

    /// <summary>Raises the rendering notification for a frame.</summary>
    /// <param name="renderingTime">The estimated time at which the frame renders.</param>
    internal void RaiseRendering(TimeSpan renderingTime) => _rendering?.Invoke(this, new RenderingEventArgs(renderingTime));
}
