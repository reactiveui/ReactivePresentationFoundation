// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Provider;

/// <summary>Holds the fragment roots of the top-level windows of the process so that an in-process client can find them; it does not keep a window alive.</summary>
internal static class AutomationRootRegistry
{
    /// <summary>Serializes changes; readers use the published snapshot.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The registered roots in registration order, replaced whole on every change.</summary>
    private static Entry[] _entries = [];

    /// <summary>Gets the registered roots in registration order.</summary>
    /// <returns>A snapshot that later changes do not affect.</returns>
    internal static IRawElementProviderFragmentRoot[] Snapshot()
    {
        var entries = Volatile.Read(ref _entries);
        List<IRawElementProviderFragmentRoot> roots = [with(entries.Length)];
        for (var index = 0; index < entries.Length; index++)
        {
            if (entries[index].Root is { } root)
            {
                entries[index].Connect();
                roots.Add(root);
            }
        }

        return [.. roots];
    }

    /// <summary>Registers a root, or updates the handle source of a root that is already registered.</summary>
    /// <param name="root">The fragment root of a top-level window.</param>
    /// <param name="handleSource">Reads the native window handle when a client asks for it, or null when the host has none; it must not keep the window alive.</param>
    internal static void Register(IRawElementProviderFragmentRoot root, Func<IntPtr>? handleSource)
    {
        ArgumentNullException.ThrowIfNull(root);
        lock (Gate)
        {
            List<Entry> kept = [];
            foreach (var entry in _entries)
            {
                if (entry.Root is { } existing && !ReferenceEquals(existing, root))
                {
                    kept.Add(entry);
                }
            }

            kept.Add(new(root, handleSource));
            Volatile.Write(ref _entries, [.. kept]);
        }
    }

    /// <summary>Removes a root.</summary>
    /// <param name="root">The fragment root.</param>
    /// <returns>True when the root was registered.</returns>
    internal static bool Unregister(IRawElementProviderFragmentRoot root)
    {
        ArgumentNullException.ThrowIfNull(root);
        lock (Gate)
        {
            var found = false;
            List<Entry> kept = [];
            foreach (var entry in _entries)
            {
                if (entry.Root is not { } existing)
                {
                    continue;
                }

                if (ReferenceEquals(existing, root))
                {
                    found = true;
                    continue;
                }

                kept.Add(entry);
            }

            Volatile.Write(ref _entries, [.. kept]);
            return found;
        }
    }

    /// <summary>Finds the root registered for a native window handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The root, or null when no root has the handle.</returns>
    internal static IRawElementProviderFragmentRoot? FromHandle(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        var entries = Volatile.Read(ref _entries);
        for (var index = 0; index < entries.Length; index++)
        {
            if (entries[index].Root is { } root && entries[index].HasHandle(handle))
            {
                entries[index].Connect();
                return root;
            }
        }

        return null;
    }

    /// <summary>Checks whether a client has requested this registered root by handle or desktop navigation.</summary>
    /// <param name="root">The provider of the owning window.</param>
    /// <returns>True while the requested root remains registered.</returns>
    internal static bool IsConnected(IRawElementProviderFragmentRoot root)
    {
        var entries = Volatile.Read(ref _entries);
        for (var index = 0; index < entries.Length; index++)
        {
            if (entries[index].IsConnected && ReferenceEquals(entries[index].Root, root))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the position of a root in the registry.</summary>
    /// <param name="root">The provider.</param>
    /// <returns>The zero-based position among the live roots, or -1 when the provider is no registered root.</returns>
    internal static int IndexOf(IRawElementProviderSimple root)
    {
        var entries = Volatile.Read(ref _entries);
        var position = 0;
        for (var index = 0; index < entries.Length; index++)
        {
            if (entries[index].Root is not { } existing)
            {
                continue;
            }

            if (ReferenceEquals(existing, root))
            {
                return position;
            }

            position++;
        }

        return -1;
    }

    /// <summary>One registered root with its native window handle.</summary>
    private sealed class Entry
    {
        /// <summary>The root, which is held weakly so that the registry never keeps a window alive.</summary>
        private readonly WeakReference<IRawElementProviderFragmentRoot> _root;

        /// <summary>Reads the handle, or null when the root has none.</summary>
        private readonly Func<IntPtr>? _handleSource;

        /// <summary>Whether a client has obtained this registration.</summary>
        private bool _connected;

        /// <summary>Initializes a new instance of the <see cref="Entry"/> class.</summary>
        /// <param name="root">The root.</param>
        /// <param name="handleSource">Reads the handle, or null.</param>
        internal Entry(IRawElementProviderFragmentRoot root, Func<IntPtr>? handleSource)
        {
            _root = new(root);
            _handleSource = handleSource;
        }

        /// <summary>Gets the root, or null once it was collected.</summary>
        internal IRawElementProviderFragmentRoot? Root => _root.TryGetTarget(out var root) ? root : null;

        /// <summary>Gets a value indicating whether an automation client has requested the root.</summary>
        internal bool IsConnected => Volatile.Read(ref _connected);

        /// <summary>Records client access without retaining the root.</summary>
        internal void Connect() => Volatile.Write(ref _connected, true);

        /// <summary>Determines whether the root was registered with a handle.</summary>
        /// <param name="handle">The handle.</param>
        /// <returns>True when the handles are equal.</returns>
        internal bool HasHandle(IntPtr handle) => _handleSource is not null && _handleSource() == handle;
    }
}
