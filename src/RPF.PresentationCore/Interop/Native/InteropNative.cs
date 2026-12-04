// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Holds the native services of the interop classes. Tests replace them with a fake.</summary>
internal static class InteropNative
{
    /// <summary>The services in use.</summary>
    private static IInteropNative _current = new SystemInteropNative();

    /// <summary>Gets or sets the services in use; a null value restores the services of the operating system.</summary>
    internal static IInteropNative Current
    {
        get => Volatile.Read(ref _current);
        set => Volatile.Write(ref _current, value ?? new SystemInteropNative());
    }
}
