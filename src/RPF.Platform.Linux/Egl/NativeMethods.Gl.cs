// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Linux.Egl;

/// <summary>Creates the GLES color textures and framebuffer objects exported to Wayland.</summary>
internal static partial class NativeMethods
{
    /// <summary>The Linux OpenGL ES loader.</summary>
    private const string GlLibrary = "libGLESv2.so.2";

    /// <summary>Allocates one texture name.</summary>
    /// <param name="count">The number of names, one.</param>
    /// <param name="name">The allocated name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glGenTextures")]
    internal static partial void GenTexture(int count, out uint name);

    /// <summary>Deletes one texture name.</summary>
    /// <param name="count">The number of names, one.</param>
    /// <param name="name">The texture name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glDeleteTextures")]
    internal static partial void DeleteTexture(int count, in uint name);

    /// <summary>Binds a texture.</summary>
    /// <param name="target">The texture type.</param>
    /// <param name="name">The texture name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glBindTexture")]
    internal static partial void BindTexture(uint target, uint name);

    /// <summary>Allocates immutable storage for a color texture.</summary>
    /// <param name="target">The texture type.</param>
    /// <param name="levels">The number of mip levels.</param>
    /// <param name="format">The color format.</param>
    /// <param name="width">The texture width.</param>
    /// <param name="height">The texture height.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glTexStorage2D")]
    internal static partial void TextureStorage(uint target, int levels, uint format, int width, int height);

    /// <summary>Allocates one framebuffer name.</summary>
    /// <param name="count">The number of names, one.</param>
    /// <param name="name">The allocated name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glGenFramebuffers")]
    internal static partial void GenFramebuffer(int count, out uint name);

    /// <summary>Deletes one framebuffer name.</summary>
    /// <param name="count">The number of names, one.</param>
    /// <param name="name">The framebuffer name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glDeleteFramebuffers")]
    internal static partial void DeleteFramebuffer(int count, in uint name);

    /// <summary>Binds a framebuffer.</summary>
    /// <param name="target">The framebuffer binding point.</param>
    /// <param name="name">The framebuffer name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glBindFramebuffer")]
    internal static partial void BindFramebuffer(uint target, uint name);

    /// <summary>Attaches a color texture to a framebuffer.</summary>
    /// <param name="target">The framebuffer binding point.</param>
    /// <param name="attachment">The attachment point.</param>
    /// <param name="textureType">The texture type.</param>
    /// <param name="texture">The texture name.</param>
    /// <param name="level">The mip level.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glFramebufferTexture2D")]
    internal static partial void AttachTexture(uint target, uint attachment, uint textureType, uint texture, int level);

    /// <summary>Checks whether a framebuffer can be drawn into.</summary>
    /// <param name="target">The framebuffer binding point.</param>
    /// <returns>The framebuffer status.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glCheckFramebufferStatus")]
    internal static partial uint CheckFramebuffer(uint target);

    /// <summary>Reads the GL renderer string.</summary>
    /// <param name="name">The string selector.</param>
    /// <returns>A borrowed UTF-8 string.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GlLibrary, EntryPoint = "glGetString")]
    internal static partial nint GetString(uint name);
}
