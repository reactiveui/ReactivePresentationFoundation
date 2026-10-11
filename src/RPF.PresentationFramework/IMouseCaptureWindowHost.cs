// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally supplies native explicit mouse capture for a presentation host. This interface is an RPF addition to WPF.</summary>
/// <remarks>Hosts without this capability keep portable managed capture. A supporting host reports native activation and unexpected loss through <see cref="WindowPointerRouter"/>.</remarks>
public interface IMouseCaptureWindowHost
{
    /// <summary>Gets whether this host implements native explicit mouse capture.</summary>
    bool SupportsMouseCapture { get; }

    /// <summary>Acquires native mouse capture independently of currently pressed buttons.</summary>
    /// <returns>Whether the native host acquired capture.</returns>
    bool TryCaptureMouse();

    /// <summary>Releases this host's explicit capture without releasing another host's ownership.</summary>
    /// <remarks>The presentation source reports the resulting logical loss synchronously after this call returns.</remarks>
    void ReleaseMouseCapture();
}
