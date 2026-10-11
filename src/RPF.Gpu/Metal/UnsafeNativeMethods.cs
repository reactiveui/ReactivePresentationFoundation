// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Metal;

/// <summary>Declares the Metal and Objective-C runtime entry points used to create a device and queue.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>The Metal framework binary.</summary>
    private const string MetalFramework = "/System/Library/Frameworks/Metal.framework/Metal";

    /// <summary>The Objective-C runtime.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>Returns the system default Metal device (MTLCreateSystemDefaultDevice), retained for the caller.</summary>
    /// <returns>The device, or zero when Metal is unavailable.</returns>
    [LibraryImport(MetalFramework, EntryPoint = "MTLCreateSystemDefaultDevice")]
    internal static partial nint CreateSystemDefaultDevice();

    /// <summary>Looks up a selector by name (sel_registerName).</summary>
    /// <param name="name">The selector name.</param>
    /// <returns>The selector.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint RegisterSelector(string name);

    /// <summary>Sends a message that takes no arguments and returns an object or pointer (objc_msgSend).</summary>
    /// <param name="receiver">The receiving object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendMessage(nint receiver, nint selector);

    /// <summary>Opens an autorelease pool (objc_autoreleasePoolPush).</summary>
    /// <returns>The pool token.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPush")]
    internal static partial nint PushAutoreleasePool();

    /// <summary>Drains an autorelease pool (objc_autoreleasePoolPop).</summary>
    /// <param name="pool">The token returned by <see cref="PushAutoreleasePool"/>.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPop")]
    internal static partial void PopAutoreleasePool(nint pool);
}
