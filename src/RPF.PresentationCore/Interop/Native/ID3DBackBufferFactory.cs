// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Opens the Direct3D surfaces that a <see cref="System.Windows.Interop.D3DImage"/> shows; tests replace it with a fake.</summary>
internal interface ID3DBackBufferFactory
{
    /// <summary>Opens a surface and keeps a reference to it.</summary>
    /// <param name="surface">The address of the IDirect3DSurface9 interface.</param>
    /// <returns>The opened surface.</returns>
    /// <exception cref="ArgumentException">The pointer is not a surface.</exception>
    /// <exception cref="NotSupportedException">The format of the surface is not supported.</exception>
    ID3DBackBuffer Open(IntPtr surface);
}
