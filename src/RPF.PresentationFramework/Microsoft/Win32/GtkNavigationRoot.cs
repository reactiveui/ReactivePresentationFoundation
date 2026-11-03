// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Constrains GTK chooser navigation to an existing local root.</summary>
internal sealed class GtkNavigationRoot
{
    /// <summary>Keeps the native signal callback alive.</summary>
    private readonly FolderChangedHandler _handler;

    /// <summary>The native signal subscription.</summary>
    private readonly nuint _signal;

    /// <summary>The most recent folder inside the root.</summary>
    private string _lastFolder;

    /// <summary>An exception captured without unwinding through native GTK frames.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>Initializes a new instance of the <see cref="GtkNavigationRoot"/> class.</summary>
    /// <param name="dialog">The GTK chooser.</param>
    /// <param name="root">An existing absolute root directory.</param>
    internal GtkNavigationRoot(nint dialog, string root)
    {
        Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        _lastFolder = Root;
        _handler = FolderChanged;
        _signal = NativeMethods.Connect(dialog, "current-folder-changed", Marshal.GetFunctionPointerForDelegate(_handler), 0, 0, 0);
    }

    /// <summary>The GTK current-folder-changed callback signature.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="data">The native callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FolderChangedHandler(nint dialog, nint data);

    /// <summary>Gets the normalized navigation root.</summary>
    internal string Root { get; }

    /// <summary>Disconnects the callback before the chooser is destroyed.</summary>
    /// <param name="dialog">The borrowed GTK chooser.</param>
    internal void Disconnect(nint dialog)
    {
        NativeMethods.Disconnect(dialog, _signal);
        GC.KeepAlive(_handler);
    }

    /// <summary>Checks whether a local path is at or below the root.</summary>
    /// <param name="path">The candidate path.</param>
    /// <returns>Whether the path is within the root's lexical namespace.</returns>
    internal bool Contains(string path)
    {
        var relative = Path.GetRelativePath(Root, path);
        return relative != ".." && !relative.StartsWith("../", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }

    /// <summary>Rethrows a callback failure on the managed dispatcher stack.</summary>
    internal void ThrowIfFailed() => _failure?.Throw();

    /// <summary>Redirects an attempted navigation outside the root.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="data">The unused native callback data.</param>
    private void FolderChanged(nint dialog, nint data)
    {
        try
        {
            var native = NativeMethods.GetCurrentFolder(dialog);
            if (native == 0)
            {
                return;
            }

            string folder;
            try
            {
                folder = Marshal.PtrToStringUTF8(native)!;
            }
            finally
            {
                NativeMethods.Free(native);
            }

            if (Contains(folder))
            {
                _lastFolder = folder;
            }
            else
            {
                _ = NativeMethods.CurrentFolder(dialog, _lastFolder);
            }
        }
        catch (Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }
}
