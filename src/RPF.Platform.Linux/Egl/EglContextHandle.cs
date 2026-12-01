// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Egl;

/// <summary>Owns an EGL context without terminating a display that other clients may share.</summary>
internal sealed class EglContextHandle : SafeHandle
{
    /// <summary>Initializes a new instance of the <see cref="EglContextHandle"/> class.</summary>
    /// <param name="display">The borrowed EGL display.</param>
    /// <param name="context">The owned EGL context.</param>
    internal EglContextHandle(nint display, nint context)
        : base(0, ownsHandle: true)
    {
        Display = display;
        SetHandle(context);
    }

    /// <inheritdoc />
    public override bool IsInvalid => handle == 0;

    /// <summary>Gets the display that owns the context.</summary>
    internal nint Display { get; }

    /// <inheritdoc />
    protected override bool ReleaseHandle() => NativeMethods.DestroyContext(Display, handle) != 0;
}
