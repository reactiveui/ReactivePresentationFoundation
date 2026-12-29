// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Validation.AtSpiTreeProbe;

/// <summary>Inspects named accessible trees and entries through a separate AT-SPI client process.</summary>
internal static partial class Program
{
    /// <summary>Bounds the time spent waiting for the GTK bridge to register.</summary>
    private const int Attempts = 40;

    /// <summary>Limits recursion through the desktop accessibility hierarchy.</summary>
    private const int MaximumDepth = 16;

    /// <summary>The retry delay in milliseconds.</summary>
    private const int RetryMilliseconds = 100;

    /// <summary>The exit code for an invalid invocation or failed initialization.</summary>
    private const int InitializationFailure = 2;

    /// <summary>The maximum number of expected names supplied by the test.</summary>
    private const int MaximumArguments = 4;

    /// <summary>The minimum arguments identifying the tree and its root row.</summary>
    private const int MinimumArguments = 3;

    /// <summary>The exit code when the expected accessible object is absent.</summary>
    private const int ExpectedObjectMissing = 3;

    /// <summary>The test-only signal that permits a vetoed activation to be retried.</summary>
    private static bool _retryRequested;

    /// <summary>Runs the independent client.</summary>
    /// <param name="args">Tree names or an entry lookup or edit request.</param>
    /// <returns>Zero if the requested accessible objects were found.</returns>
    private static int Main(string[] args)
    {
        if (!ValidArguments(args) || NativeMethods.Initialize() != 0)
        {
            return InitializationFailure;
        }

        try
        {
            var expanded = false;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var result = ObserveRequest(args, ref expanded);
                if (result is not null)
                {
                    return result.Value;
                }

                Thread.Sleep(RetryMilliseconds);
            }

            return ExpectedObjectMissing;
        }
        finally
        {
            _ = NativeMethods.Shutdown();
        }
    }

    /// <summary>Checks whether the arguments identify a supported lookup.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>Whether the arguments can be processed.</returns>
    private static bool ValidArguments(string[] args) =>
        IsEntryRequest(args) || args.Length is >= MinimumArguments and <= MaximumArguments;

    /// <summary>Runs the requested tree or entry lookup.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="expanded">Whether the tree root was already expanded.</param>
    /// <returns>The process result, or null while the requested object is unavailable.</returns>
    private static int? ObserveRequest(string[] args, ref bool expanded)
    {
        if (IsEntryRequest(args))
        {
            return args[0] == "--entry" ? ObserveEntry(args[1]) : ObserveRpfEntry(args[1]);
        }

        if (args.Length == 3 && args[0] == "--edit-entry")
        {
            return ObserveEntry(args[1], args[2]);
        }

        if (args.Length == 3 && args[0] == "--edit-activate-entry")
        {
            return ObserveEntry(args[1], args[2], activate: true);
        }

        if (args.Length == 3 && args[0] == "--edit-activate-retry")
        {
            _retryRequested = true;
            return ObserveEntry(args[1], args[2], activate: true);
        }

        return IsMissingEntryRequest(args)
            ? ObserveMissingEntry(args[1], args[2])
            : ObserveDesktop(args, ref expanded);
    }

    /// <summary>Checks for a GTK or RPF entry lookup.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>Whether the arguments select an entry lookup.</returns>
    private static bool IsEntryRequest(string[] args) => args.Length == 2 && args[0] is "--entry" or "--rpf-entry";

    /// <summary>Checks whether the client should verify an absent entry.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>Whether the request checks a missing entry.</returns>
    private static bool IsMissingEntryRequest(string[] args) => args.Length == 3 && args[0] == "--entry-missing";

    /// <summary>Rejects an absent entry only after confirming that the expected real entry is visible.</summary>
    /// <param name="missing">A name that must not exist.</param>
    /// <param name="present">The real entry name.</param>
    /// <returns>The missing-name result, or null while the real entry is unavailable.</returns>
    private static int? ObserveMissingEntry(string missing, string present)
    {
        var desktop = NativeMethods.Desktop(0);
        if (desktop == 0)
        {
            return null;
        }

        try
        {
            if (!MissingNameSearch.Run(
                () => Find(desktop, present, treeOnly: false, requiredChild: null, ProbeAction.FindText, depth: 0),
                () => RefreshAccessibleCache(desktop),
                Attempts))
            {
                return null;
            }

            return MissingNameSearch.Run(
                () => Find(desktop, missing, treeOnly: false, requiredChild: null, ProbeAction.FindText, depth: 0),
                () => RefreshAccessibleCache(desktop),
                Attempts) ? 1 : ExpectedObjectMissing;
        }
        finally
        {
            NativeMethods.Unref(desktop);
        }
    }

    /// <summary>Finds the named text entry through the accessibility bus.</summary>
    /// <param name="name">The expected accessible name.</param>
    /// <param name="replacement">The optional new text.</param>
    /// <param name="activate">Whether to invoke the entry's activation action.</param>
    /// <returns>Zero if found, or null while the bridge is still loading.</returns>
    private static int? ObserveEntry(string name, string? replacement = null, bool activate = false)
    {
        var desktop = NativeMethods.Desktop(0);
        if (desktop == 0)
        {
            return null;
        }

        try
        {
            var action = EntryAction(replacement, activate);
            return MissingNameSearch.RunEntry(
                () => Find(desktop, name, treeOnly: false, requiredChild: replacement, action, depth: 0),
                () => RefreshAccessibleCache(desktop),
                Attempts,
                readOnly: replacement is null) ? 0 : null;
        }
        finally
        {
            NativeMethods.Unref(desktop);
        }
    }

    /// <summary>Finds a named entry exposed by the RPF bridge.</summary>
    /// <param name="name">The expected accessible name.</param>
    /// <returns>Zero if found, or null while the bridge is still loading.</returns>
    private static int? ObserveRpfEntry(string name)
    {
        var desktop = NativeMethods.Desktop(0);
        if (desktop == 0)
        {
            return null;
        }

        try
        {
            return MissingNameSearch.Run(
                () => Find(desktop, name, treeOnly: false, requiredChild: null, ProbeAction.FindEntry, depth: 0),
                () => RefreshAccessibleCache(desktop),
                Attempts) ? 0 : null;
        }
        finally
        {
            NativeMethods.Unref(desktop);
        }
    }

    /// <summary>Selects the requested entry operation.</summary>
    /// <param name="replacement">The optional new text.</param>
    /// <param name="activate">Whether to activate the entry.</param>
    /// <returns>The probe action.</returns>
    private static ProbeAction EntryAction(string? replacement, bool activate)
    {
        if (activate)
        {
            return !_retryRequested ? ProbeAction.EditAndActivate : ProbeAction.EditAndRetry;
        }

        return replacement is null ? ProbeAction.FindText : ProbeAction.EditText;
    }

    /// <summary>Expands the expected root and checks for its accessible child.</summary>
    /// <param name="args">The expected names and optional absent name.</param>
    /// <param name="expanded">Whether the root action was already invoked.</param>
    /// <returns>The process result, or null while the tree is still loading.</returns>
    private static int? ObserveDesktop(string[] args, ref bool expanded)
    {
        var desktop = NativeMethods.Desktop(0);
        if (desktop == 0)
        {
            return null;
        }

        try
        {
            if (!expanded)
            {
                expanded = Find(desktop, args[0], treeOnly: true, requiredChild: args[1], ProbeAction.Expand, depth: 0);
            }

            if (!expanded || !Find(desktop, args[0], treeOnly: true, requiredChild: args[2], ProbeAction.Select, depth: 0))
            {
                return null;
            }

            return args.Length == MinimumArguments || MissingNameSearch.Run(
                () => Find(desktop, args[3], treeOnly: false, requiredChild: null, ProbeAction.None, depth: 0),
                () => RefreshAccessibleCache(desktop),
                Attempts) ? 0 : 1;
        }
        finally
        {
            NativeMethods.Unref(desktop);
        }
    }

    /// <summary>Discards cached hierarchy data before a read-only retry.</summary>
    /// <param name="desktop">The borrowed accessible desktop.</param>
    private static void RefreshAccessibleCache(nint desktop)
    {
        NativeMethods.ClearCache(desktop);
        Thread.Sleep(RetryMilliseconds);
    }

    /// <summary>Searches the accessible hierarchy for a named object.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="expected">The expected accessible name.</param>
    /// <param name="treeOnly">Whether the matching object must have a tree role.</param>
    /// <param name="requiredChild">A required descendant name, or replacement text for an edit.</param>
    /// <param name="action">The action to perform on the matching row.</param>
    /// <param name="depth">The current traversal depth.</param>
    /// <returns>Whether the requested object was found.</returns>
    private static unsafe bool Find(nint node, string expected, bool treeOnly, string? requiredChild, ProbeAction action, int depth)
    {
        if (depth > MaximumDepth)
        {
            return false;
        }

        if (Matches(node, expected, treeOnly, requiredChild, action, depth))
        {
            return true;
        }

        nint error = 0;
        var count = NativeMethods.ChildCount(node, &error);
        ThrowIfError(error);
        for (var index = 0; index < count; index++)
        {
            error = 0;
            var child = NativeMethods.Child(node, index, &error);
            ThrowIfError(error);
            if (child == 0)
            {
                continue;
            }

            try
            {
                if (Find(child, expected, treeOnly, requiredChild, action, depth + 1))
                {
                    return true;
                }
            }
            finally
            {
                NativeMethods.Unref(child);
            }
        }

        return false;
    }

    /// <summary>Checks the name, optional role and optional descendant of one accessible object.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="expected">The expected name.</param>
    /// <param name="treeOnly">Whether a tree role is required.</param>
    /// <param name="requiredChild">A required descendant name, or replacement text for an edit.</param>
    /// <param name="action">The action to perform on the matching row.</param>
    /// <param name="depth">The current traversal depth.</param>
    /// <returns>Whether the object satisfies the search.</returns>
    private static unsafe bool Matches(nint node, string expected, bool treeOnly, string? requiredChild, ProbeAction action, int depth)
    {
        if (ReadText(node, &NativeMethods.Name) != expected)
        {
            return false;
        }

        var role = treeOnly || action is ProbeAction.FindText or ProbeAction.FindEntry or ProbeAction.EditText or ProbeAction.EditAndActivate or ProbeAction.EditAndRetry
            ? ReadText(node, &NativeMethods.RoleName)
            : null;
        return MatchesRole(role, treeOnly, action) && MatchesContent(node, requiredChild, action, depth);
    }

    /// <summary>Checks the role required by a tree or text-entry lookup.</summary>
    /// <param name="role">The accessible role name.</param>
    /// <param name="treeOnly">Whether a tree role is required.</param>
    /// <param name="action">The requested probe action.</param>
    /// <returns>Whether the role satisfies the lookup.</returns>
    private static bool MatchesRole(string? role, bool treeOnly, ProbeAction action) =>
        (!treeOnly || role is "tree" or "tree table") &&
        (action != ProbeAction.FindEntry || role == "entry") &&
        (action is not (ProbeAction.FindText or ProbeAction.EditText or ProbeAction.EditAndActivate or ProbeAction.EditAndRetry) || role == "text");

    /// <summary>Checks a descendant or performs the requested action on a matching object.</summary>
    /// <param name="node">The matching accessible object.</param>
    /// <param name="requiredChild">The descendant name, or replacement text for an edit.</param>
    /// <param name="action">The requested action.</param>
    /// <param name="depth">The current traversal depth.</param>
    /// <returns>Whether the requested operation succeeded.</returns>
    private static bool MatchesContent(nint node, string? requiredChild, ProbeAction action, int depth)
    {
        if (action is ProbeAction.EditText or ProbeAction.EditAndActivate or ProbeAction.EditAndRetry)
        {
            return EditEntry(node, requiredChild, action);
        }

        return requiredChild is null
            ? action switch
            {
                ProbeAction.Expand => InvokeAction(node, "expand or contract"),
                ProbeAction.Select => Select(node),
                _ => true,
            }
            : Find(node, requiredChild, treeOnly: false, requiredChild: null, action, depth + 1);
    }

    /// <summary>Edits and optionally activates or retries an entry.</summary>
    /// <param name="node">The accessible entry.</param>
    /// <param name="text">The replacement text.</param>
    /// <param name="action">The requested operation.</param>
    /// <returns>Whether the operation succeeded.</returns>
    private static bool EditEntry(nint node, string? text, ProbeAction action)
    {
        if (text is null || !EditText(node, text))
        {
            return false;
        }

        if (action == ProbeAction.EditText)
        {
            return true;
        }

        if (!InvokeAction(node, "activate"))
        {
            return false;
        }

        return action == ProbeAction.EditAndActivate || RetryActivation(node);
    }

    /// <summary>Waits for the test to observe a completed veto, then activates the same entry.</summary>
    /// <param name="node">The accessible entry retained by the client.</param>
    /// <returns>Whether the retry action was accepted.</returns>
    private static bool RetryActivation(nint node)
    {
        const int timeoutMilliseconds = 10_000;
        var input = new PollDescriptor { Descriptor = 0, Events = 1 };
        if (NativeMethods.Poll(ref input, 1, timeoutMilliseconds) == 1 && Console.Read() == '1')
        {
            return InvokeAction(node, "activate") ? true : throw new InvalidOperationException("AT-SPI retry activation failed.");
        }

        throw new TimeoutException("The chooser did not signal a completed veto.");
    }

    /// <summary>Replaces an accessible text entry's contents through AT-SPI.</summary>
    /// <param name="node">The borrowed entry.</param>
    /// <param name="text">The replacement text.</param>
    /// <returns>Whether the edit was accepted.</returns>
    private static unsafe bool EditText(nint node, string text)
    {
        var editable = NativeMethods.EditableTextInterface(node);
        if (editable == 0)
        {
            return false;
        }

        try
        {
            nint error = 0;
            var accepted = NativeMethods.SetTextContents(editable, text, &error);
            ThrowIfError(error);
            return accepted != 0;
        }
        finally
        {
            NativeMethods.Unref(editable);
        }
    }

    /// <summary>Selects an accessible row using its parent's selection interface.</summary>
    /// <param name="node">The borrowed accessible row.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static unsafe bool Select(nint node)
    {
        nint error = 0;
        var parent = NativeMethods.Parent(node, &error);
        ThrowIfError(error);
        if (parent == 0)
        {
            return false;
        }

        try
        {
            var selection = NativeMethods.SelectionInterface(parent);
            if (selection == 0)
            {
                return false;
            }

            try
            {
                var index = NativeMethods.IndexInParent(node, &error);
                ThrowIfError(error);
                if (index < 0)
                {
                    return false;
                }

                var accepted = NativeMethods.SelectChild(selection, index, &error);
                ThrowIfError(error);
                return accepted != 0;
            }
            finally
            {
                NativeMethods.Unref(selection);
            }
        }
        finally
        {
            NativeMethods.Unref(parent);
        }
    }

    /// <summary>Invokes a named action on an accessible object.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="expected">The action name.</param>
    /// <returns>Whether the action was requested.</returns>
    private static unsafe bool InvokeAction(nint node, string expected)
    {
        var action = NativeMethods.ActionInterface(node);
        if (action == 0)
        {
            return false;
        }

        try
        {
            nint error = 0;
            var count = NativeMethods.ActionCount(action, &error);
            ThrowIfError(error);
            for (var index = 0; index < count; index++)
            {
                error = 0;
                var name = NativeMethods.ActionName(action, index, &error);
                try
                {
                    ThrowIfError(error);
                    if (Marshal.PtrToStringUTF8(name) != expected)
                    {
                        continue;
                    }

                    error = 0;
                    var accepted = NativeMethods.DoAction(action, index, &error);
                    ThrowIfError(error);
                    return accepted != 0;
                }
                finally
                {
                    NativeMethods.Free(name);
                }
            }

            return false;
        }
        finally
        {
            NativeMethods.Unref(action);
        }
    }

    /// <summary>Reads and releases an AT-SPI string.</summary>
    /// <param name="node">The borrowed accessible object.</param>
    /// <param name="read">The AT-SPI reader.</param>
    /// <returns>The decoded string, if available.</returns>
    private static unsafe string? ReadText(nint node, delegate*<nint, nint*, nint> read)
    {
        nint error = 0;
        var value = read(node, &error);
        try
        {
            ThrowIfError(error);
            return Marshal.PtrToStringUTF8(value);
        }
        finally
        {
            NativeMethods.Free(value);
        }
    }

    /// <summary>Rejects and releases a returned GLib error.</summary>
    /// <param name="error">The optional error.</param>
    private static void ThrowIfError(nint error)
    {
        if (error == 0)
        {
            return;
        }

        const int messageOffset = sizeof(uint) + sizeof(int);
        var message = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(error, messageOffset));
        NativeMethods.FreeError(error);
        throw new InvalidOperationException($"An AT-SPI query failed: {message}");
    }

    /// <summary>Describes the standard input descriptor for Linux poll.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PollDescriptor
    {
        /// <summary>Gets or sets the descriptor to monitor.</summary>
        internal int Descriptor { get; set; }

        /// <summary>Gets or sets the requested events.</summary>
        internal short Events { get; set; }

        /// <summary>Gets or sets the events returned by poll.</summary>
        internal short ReturnedEvents { get; set; }
    }

    /// <summary>Declares the AT-SPI and GLib client ABI.</summary>
    private static unsafe partial class NativeMethods
    {
        /// <summary>Waits for a retry byte without blocking the client indefinitely.</summary>
        /// <param name="descriptor">The input descriptor.</param>
        /// <param name="count">The descriptor count.</param>
        /// <param name="timeout">The maximum wait in milliseconds.</param>
        /// <returns>The number of ready descriptors or a negative error code.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "poll")]
        internal static partial int Poll(ref PollDescriptor descriptor, nuint count, int timeout);

        /// <summary>Starts the AT-SPI client.</summary>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_init")]
        internal static partial int Initialize();

        /// <summary>Stops the AT-SPI client.</summary>
        /// <returns>The shutdown status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_exit")]
        internal static partial int Shutdown();

        /// <summary>Gets the accessible desktop.</summary>
        /// <param name="index">The desktop index.</param>
        /// <returns>An owned accessible object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_get_desktop")]
        internal static partial nint Desktop(int index);

        /// <summary>Clears cached properties throughout the desktop hierarchy.</summary>
        /// <param name="node">The accessible root.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_clear_cache")]
        internal static partial void ClearCache(nint node);

        /// <summary>Gets an accessible name.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An allocated UTF-8 string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_name")]
        internal static partial nint Name(nint node, nint* error);

        /// <summary>Gets an accessible role name.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An allocated UTF-8 string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_role_name")]
        internal static partial nint RoleName(nint node, nint* error);

        /// <summary>Gets the number of accessible children.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>The child count.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_child_count")]
        internal static partial int ChildCount(nint node, nint* error);

        /// <summary>Gets one accessible child.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="index">The child index.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An owned child, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_child_at_index")]
        internal static partial nint Child(nint node, int index, nint* error);

        /// <summary>Gets an accessible object's owned parent.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>The owned parent, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_parent")]
        internal static partial nint Parent(nint node, nint* error);

        /// <summary>Gets an accessible object's index within its parent.</summary>
        /// <param name="node">The accessible object.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>The index, or a negative value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_index_in_parent")]
        internal static partial int IndexInParent(nint node, nint* error);

        /// <summary>Gets an accessible object's editable-text interface.</summary>
        /// <param name="node">The accessible object.</param>
        /// <returns>The owned interface, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_editable_text_iface")]
        internal static partial nint EditableTextInterface(nint node);

        /// <summary>Replaces the entire contents of an editable text object.</summary>
        /// <param name="editable">The editable-text interface.</param>
        /// <param name="text">The replacement text.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>Nonzero if the edit succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_editable_text_set_text_contents", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SetTextContents(nint editable, string text, nint* error);

        /// <summary>Gets an owned selection interface, if available.</summary>
        /// <param name="node">The accessible object.</param>
        /// <returns>The owned interface, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_selection_iface")]
        internal static partial nint SelectionInterface(nint node);

        /// <summary>Selects a child by index.</summary>
        /// <param name="selection">The selection interface.</param>
        /// <param name="index">The child index.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>Nonzero if selected.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_selection_select_child")]
        internal static partial int SelectChild(nint selection, int index, nint* error);

        /// <summary>Gets an accessible object's action interface.</summary>
        /// <param name="node">The accessible object.</param>
        /// <returns>An owned action interface, or zero.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_accessible_get_action_iface")]
        internal static partial nint ActionInterface(nint node);

        /// <summary>Gets the number of available actions.</summary>
        /// <param name="action">The action interface.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>The action count.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_action_get_n_actions")]
        internal static partial int ActionCount(nint action, nint* error);

        /// <summary>Gets the invariant action name.</summary>
        /// <param name="action">The action interface.</param>
        /// <param name="index">The action index.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>An allocated UTF-8 string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_action_get_action_name")]
        internal static partial nint ActionName(nint action, int index, nint* error);

        /// <summary>Invokes an accessible action.</summary>
        /// <param name="action">The action interface.</param>
        /// <param name="index">The action index.</param>
        /// <param name="error">An optional error.</param>
        /// <returns>Nonzero when the action was accepted.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatspi.so.0", EntryPoint = "atspi_action_do_action")]
        internal static partial int DoAction(nint action, int index, nint* error);

        /// <summary>Releases an accessible object.</summary>
        /// <param name="value">The owned object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void Unref(nint value);

        /// <summary>Releases a GLib allocation.</summary>
        /// <param name="value">The allocation.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        internal static partial void Free(nint value);

        /// <summary>Releases a GLib error.</summary>
        /// <param name="error">The error.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_error_free")]
        internal static partial void FreeError(nint error);
    }
}
