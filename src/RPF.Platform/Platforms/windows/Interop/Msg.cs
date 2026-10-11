// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the Win32 <c>MSG</c> in its documented member order.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct Msg
{
    /// <summary>Gets or sets the window the message is for.</summary>
    internal nint Window { get; set; }

    /// <summary>Gets or sets the message identifier.</summary>
    internal uint Message { get; set; }

    /// <summary>Gets or sets the first message parameter.</summary>
    internal nuint WordParameter { get; set; }

    /// <summary>Gets or sets the second message parameter.</summary>
    internal nint LongParameter { get; set; }

    /// <summary>Gets or sets the message time.</summary>
    internal uint Time { get; set; }

    /// <summary>Gets or sets the cursor position when the message was posted.</summary>
    internal NativePoint Position { get; set; }

    /// <summary>Gets or sets a private value.</summary>
    internal uint Private { get; set; }
}
