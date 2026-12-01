// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Egl;

/// <summary>Provides the Linux EGL entry points needed to export GL images.</summary>
internal static unsafe partial class NativeMethods
{
    /// <summary>The system EGL loader.</summary>
    private const string EglLibrary = "libEGL.so.1";

    /// <summary>Loads a platform display without taking over a native window or Wayland socket.</summary>
    /// <param name="platform">The EGL platform.</param>
    /// <param name="display">The native display.</param>
    /// <param name="attributes">The optional attribute list.</param>
    /// <returns>The EGL display.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglGetPlatformDisplay")]
    internal static partial nint GetPlatformDisplay(uint platform, nint display, nint attributes);

    /// <summary>Initializes a display.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="major">The optional major version result.</param>
    /// <param name="minor">The optional minor version result.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglInitialize")]
    internal static partial uint Initialize(nint display, int* major, int* minor);

    /// <summary>Selects the client API for new contexts on this thread.</summary>
    /// <param name="api">The API to bind.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglBindAPI")]
    internal static partial uint BindApi(uint api);

    /// <summary>Reads the client API bound to the calling thread.</summary>
    /// <returns>The EGL API value.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglQueryAPI")]
    internal static partial uint QueryApi();

    /// <summary>Creates a context on an initialized display.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="config">The configuration or no-config handle.</param>
    /// <param name="share">The optional share context.</param>
    /// <param name="attributes">The context attributes.</param>
    /// <returns>The new context.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglCreateContext")]
    internal static partial nint CreateContext(nint display, nint config, nint share, int* attributes);

    /// <summary>Destroys a context after it has been detached.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="context">The context handle.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglDestroyContext")]
    internal static partial uint DestroyContext(nint display, nint context);

    /// <summary>Binds a context and its surfaces to the thread.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="draw">The draw surface.</param>
    /// <param name="read">The read surface.</param>
    /// <param name="context">The context handle.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglMakeCurrent")]
    internal static partial uint MakeCurrent(nint display, nint draw, nint read, nint context);

    /// <summary>Binds an owned context and retains its handle for the call.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="draw">The draw surface.</param>
    /// <param name="read">The read surface.</param>
    /// <param name="context">The owned context.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglMakeCurrent")]
    internal static partial uint MakeContextCurrent(nint display, nint draw, nint read, EglContextHandle context);

    /// <summary>Reads the context current on the calling thread.</summary>
    /// <returns>The current context or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglGetCurrentContext")]
    internal static partial nint GetCurrentContext();

    /// <summary>Reads the display current on the calling thread.</summary>
    /// <returns>The current display or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglGetCurrentDisplay")]
    internal static partial nint GetCurrentDisplay();

    /// <summary>Reads the draw or read surface current on the calling thread.</summary>
    /// <param name="which">The surface role.</param>
    /// <returns>The current surface or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglGetCurrentSurface")]
    internal static partial nint GetCurrentSurface(int which);

    /// <summary>Resolves a GL or EGL extension entry point.</summary>
    /// <param name="name">The function name.</param>
    /// <returns>The function pointer or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglGetProcAddress", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint GetProcAddress(string name);

    /// <summary>Reads an EGL display string.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="name">The string selector.</param>
    /// <returns>A borrowed UTF-8 string.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglQueryString")]
    internal static partial nint QueryString(nint display, int name);

    /// <summary>Creates an EGL view of a GL texture.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="context">The owning GL context.</param>
    /// <param name="target">The image source kind.</param>
    /// <param name="texture">The GL texture name.</param>
    /// <param name="attributes">The attribute list, or null.</param>
    /// <returns>The EGL image.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglCreateImage")]
    internal static partial nint CreateImage(nint display, EglContextHandle context, uint target, nint texture, nint attributes);

    /// <summary>Releases the local EGL view of a texture.</summary>
    /// <param name="display">The display handle.</param>
    /// <param name="image">The image handle.</param>
    /// <returns>Nonzero on success.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(EglLibrary, EntryPoint = "eglDestroyImage")]
    internal static partial uint DestroyImage(nint display, nint image);
}
