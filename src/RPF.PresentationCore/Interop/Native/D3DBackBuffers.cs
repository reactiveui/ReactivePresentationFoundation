// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Holds the factory that opens Direct3D surfaces. Tests replace it with a fake.</summary>
internal static class D3DBackBuffers
{
    /// <summary>The factory in use.</summary>
    private static ID3DBackBufferFactory _factory = new SystemD3DBackBufferFactory();

    /// <summary>Gets or sets the factory in use; a null value restores the factory of the operating system.</summary>
    internal static ID3DBackBufferFactory Factory
    {
        get => Volatile.Read(ref _factory);
        set => Volatile.Write(ref _factory, value ?? new SystemD3DBackBufferFactory());
    }

    /// <summary>Opens surfaces with Direct3D 9 on Windows; elsewhere there is no Direct3D.</summary>
    private sealed class SystemD3DBackBufferFactory : ID3DBackBufferFactory
    {
        /// <inheritdoc />
        public ID3DBackBuffer Open(IntPtr surface) => OperatingSystem.IsWindows()
            ? Direct3D9BackBuffer.Open(surface)
            : throw new PlatformNotSupportedException("Direct3D surfaces exist only on Windows.");
    }
}
