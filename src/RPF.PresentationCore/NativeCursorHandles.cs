// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Holds the reader that the platform registers for native cursor handles. This is an RPF extension.</summary>
public static class NativeCursorHandles
{
    /// <summary>The registered reader.</summary>
    private static INativeCursorHandleReader? _reader;

    /// <summary>Gets or sets the reader that gives <see cref="System.Windows.Interop.CursorInteropHelper"/> the image of a native cursor handle on platforms without GDI.</summary>
    public static INativeCursorHandleReader? Reader
    {
        get => Volatile.Read(ref _reader);
        set => Volatile.Write(ref _reader, value);
    }
}
