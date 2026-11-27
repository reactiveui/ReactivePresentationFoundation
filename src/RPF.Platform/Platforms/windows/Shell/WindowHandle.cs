// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Shell;

/// <summary>A window handle that the application does not own: the window outlives the integration that uses it.</summary>
internal readonly record struct WindowHandle
{
    /// <summary>Initializes a new instance of the <see cref="WindowHandle"/> struct.</summary>
    /// <param name="handle">The handle.</param>
    internal WindowHandle(nint handle) => Handle = handle;

    /// <summary>Gets the handle.</summary>
    internal nint Handle { get; }
}
