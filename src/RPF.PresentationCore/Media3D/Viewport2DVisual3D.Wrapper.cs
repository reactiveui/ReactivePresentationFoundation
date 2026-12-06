// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Viewport2DVisual3D.cs.
namespace System.Windows.Media.Media3D;

/// <content>The dummy visual that sits between the surface and the hosted visual while the surface has a bitmap cache.</content>
public sealed partial class Viewport2DVisual3D
{
    /// <summary>Stores the visual that wraps the hosted visual while the surface has a bitmap cache.</summary>
    private ContainerVisual? _dummy;

    /// <summary>Gets the top of the hosted tree: the wrapping visual while the surface has a bitmap cache, otherwise the hosted visual.</summary>
    internal Visual? HostedRoot => Visual is null ? null : _dummy ?? Visual;

    /// <summary>Tells whether a visual is the top of the hosted tree or hangs directly below the wrapping visual of the surface.</summary>
    /// <param name="visual">The hosted visual.</param>
    /// <returns>Whether the visual has no parent but the surface and its wrapping visual.</returns>
    private bool IsHostedRoot(Visual visual) => visual.ParentVisual is null || ReferenceEquals(visual.ParentVisual, _dummy);

    /// <summary>Makes a visual the hosted one: a child of the wrapping visual while the surface has a bitmap cache, otherwise a visual of the surface itself.</summary>
    /// <param name="visual">The visual to host.</param>
    private void AttachHosted(Visual visual)
    {
        if (CacheMode is BitmapCache)
        {
            _ = GetOrCreateDummy().Children.Add(visual);
            return;
        }

        visual.SetHost3D(this);
    }

    /// <summary>Releases a hosted visual from the surface, or from the wrapping visual of the surface.</summary>
    /// <param name="visual">The visual that was hosted.</param>
    private void DetachHosted(Visual visual)
    {
        if (_dummy is { } dummy && ReferenceEquals(visual.ParentVisual, dummy))
        {
            dummy.Children.Remove(visual);
            return;
        }

        visual.SetHost3D(null);
    }

    /// <summary>Puts the wrapping visual between the surface and the hosted visual, or takes it out again, when the surface gains or loses a bitmap cache.</summary>
    /// <param name="wrap">Whether the surface has a bitmap cache now.</param>
    private void WrapHosted(bool wrap)
    {
        if (wrap)
        {
            var dummy = GetOrCreateDummy();
            if (Visual is { } hosted)
            {
                hosted.SetHost3D(null);
                _ = dummy.Children.Add(hosted);
            }

            return;
        }

        if (_dummy is not { } wrapper)
        {
            return;
        }

        _dummy = null;
        if (Visual is { } child)
        {
            wrapper.Children.Remove(child);
            child.SetHost3D(this);
        }

        wrapper.SetHost3D(null);
    }

    /// <summary>Gets the wrapping visual, creating it as a visual that the surface hosts.</summary>
    /// <returns>The wrapping visual.</returns>
    private ContainerVisual GetOrCreateDummy()
    {
        if (_dummy is not null)
        {
            return _dummy;
        }

        _dummy = new();
        _dummy.SetHost3D(this);
        return _dummy;
    }
}
