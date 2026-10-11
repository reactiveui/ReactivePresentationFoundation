// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks the invalid-folder warning and the chooser's subsequent cancellation.</summary>
    /// <param name="culture">The selected UI culture.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyGtkFolderWarning(string culture)
    {
        var (expected, expectedName, expectedMnemonic) = LocalizedFolderText(culture);
        var root = Directory.CreateTempSubdirectory("rpf-warning-localization-");
        try
        {
            _ = root.CreateSubdirectory("child");
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
            var submitted = false;
            var shown = false;
            var translated = false;
            var stayedOpen = false;
            using var mnemonic = new FolderMnemonicObservation(expectedName, expectedMnemonic);
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    shown = true;
                    translated = HasGtkLabel(window, expected);
                    NativeMethods.Respond(window, Okay);
                    return;
                }

                if (shown)
                {
                    stayedOpen = CurrentFolder(window) == root.FullName;
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                var entry = FindFolderNameEntry(window);
                if (submitted || tick < SelectionTick || entry == 0 || CurrentFolder(window) != root.FullName)
                {
                    return;
                }

                if (!mnemonic.Ready(window, entry))
                {
                    return;
                }

                _ = Call("SetEntryText", entry, "\"child\" \"missing folder\"");
                mnemonic.ObserveAfterEdit(entry);
                submitted = true;
                ClickFolderSelect(window);
            });
            await Assert.That(submitted).IsTrue();
            await Assert.That(shown).IsTrue();
            await Assert.That(translated).IsTrue();
            await Assert.That(mnemonic.Matches).IsTrue();
            await Assert.That(mnemonic.AccessibleNameMatches).IsTrue();
            await Assert.That(mnemonic.AccessibleNameAfterEditMatches).IsTrue();
            await Assert.That(mnemonic.ClientMatches).IsTrue();
            await Assert.That(mnemonic.Focused).IsTrue();
            await Assert.That(mnemonic.KeyVerified).IsTrue();
            await Assert.That(stayedOpen).IsTrue();
            await Assert.That(result).IsFalse();
            await Assert.That(dialog.FolderNames.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Sends an Alt mnemonic chord through the isolated X11 display.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="mnemonic">The label's mnemonic key.</param>
    /// <returns>Whether every transition was submitted.</returns>
    private static bool SendFolderMnemonic(nint window, char mnemonic)
    {
        const nuint AltLeft = 0xffe9;
        var down = SendChooserKey(window, AltLeft, pressed: true);
        var key = false;
        var up = false;
        try
        {
            key = down && SendChooserKey(window, mnemonic, focusChooser: false);
        }
        finally
        {
            up = SendChooserKey(window, AltLeft, pressed: false, focusChooser: false);
        }

        return down && key && up;
    }

    /// <summary>Gets the expected warning and label for the tested culture.</summary>
    /// <param name="culture">The selected UI culture.</param>
    /// <returns>The warning, label and mnemonic key.</returns>
    private static (string Warning, string Name, char Mnemonic) LocalizedFolderText(string culture) => culture switch
    {
        "fr-FR" or "fr-CA" => ("Le dossier ne peut pas être ouvert ou n'existe pas.", "Nom du dossier :", 'd'),
        "ja-JP" => ("フォルダーを開けないか、フォルダーが存在しません。", "フォルダー名(N):", 'n'),
        _ => ("Folder cannot be opened or does not exist.", "Folder name:", 'n'),
    };

    /// <summary>Finds an exact GTK label within a native widget hierarchy.</summary>
    /// <param name="widget">The widget to search.</param>
    /// <param name="expected">The expected label text.</param>
    /// <returns>Whether the label exists.</returns>
    private static bool HasGtkLabel(nint widget, string expected) => FindGtkLabel(widget, expected) != 0;

    /// <summary>Finds a GTK label by its displayed text.</summary>
    /// <param name="widget">The widget to search.</param>
    /// <param name="expected">The expected text.</param>
    /// <returns>The borrowed label, or zero when absent.</returns>
    private static nint FindGtkLabel(nint widget, string expected)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.GtkLabelType()) != 0 && Marshal.PtrToStringUTF8(NativeMethods.GtkLabelText(widget)) == expected)
        {
            return widget;
        }

        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.ContainerChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindGtkLabel(Marshal.ReadIntPtr(node), expected);
                if (found != 0)
                {
                    return found;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Declares GTK label inspection.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the GTK label type.</summary>
        /// <returns>The GTK label type.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_type")]
        internal static partial nint GtkLabelType();

        /// <summary>Gets the borrowed UTF-8 label text.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The label text.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_text")]
        internal static partial nint GtkLabelText(nint label);

        /// <summary>Gets the widget associated with a GTK label mnemonic.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The borrowed target widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_widget")]
        internal static partial nint GtkMnemonicWidget(nint label);

        /// <summary>Gets the label's mnemonic key value.</summary>
        /// <param name="label">The GTK label.</param>
        /// <returns>The key value.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_keyval")]
        internal static partial uint GtkMnemonicKey(nint label);

        /// <summary>Activates the label mnemonic.</summary>
        /// <param name="widget">The GTK label.</param>
        /// <param name="groupCycling">Whether activation cycles a mnemonic group.</param>
        /// <returns>Whether activation succeeded.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_mnemonic_activate")]
        internal static partial int GtkActivateMnemonic(nint widget, int groupCycling);

        /// <summary>Gets the focused child of a GTK window.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>The borrowed focused widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_focus")]
        internal static partial nint GtkWindowFocus(nint window);
    }

    /// <summary>Tracks the native mnemonic checks across GTK timer callbacks.</summary>
    /// <param name="name">The expected label.</param>
    /// <param name="key">The expected mnemonic key.</param>
    private sealed class FolderMnemonicObservation(string name, char key) : IDisposable
    {
        /// <summary>Whether to send an XTest chord.</summary>
        private readonly bool _testKey = Environment.GetEnvironmentVariable("RPF_DIALOG_MNEMONIC_XTEST") == "1";

        /// <summary>Whether keys are sent through a nested Weston host.</summary>
        private readonly bool _nested = Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null;

        /// <summary>The optional independent accessibility client.</summary>
        private readonly string? _clientPath = Environment.GetEnvironmentVariable("RPF_FOLDER_ENTRY_ACCESSIBLE_CLIENT");

        /// <summary>Whether the independent client should reject an absent entry name.</summary>
        private readonly bool _testMissing = Environment.GetEnvironmentVariable("RPF_FOLDER_ENTRY_ACCESSIBLE_MISSING") == "1";

        /// <summary>The running accessibility client, if requested.</summary>
        private Process? _client;

        /// <summary>Whether the chord was submitted.</summary>
        private bool _keySubmitted;

        /// <summary>Gets whether the label and mnemonic target match.</summary>
        internal bool Matches { get; private set; }

        /// <summary>Gets whether the entry exposes the displayed label as its accessible name.</summary>
        internal bool AccessibleNameMatches { get; private set; }

        /// <summary>Gets whether editing the entry preserves its accessible name.</summary>
        internal bool AccessibleNameAfterEditMatches { get; private set; }

        /// <summary>Gets whether the optional external client found the named text entry.</summary>
        internal bool ClientMatches { get; private set; } = true;

        /// <summary>Gets whether programmatic activation focused the entry.</summary>
        internal bool Focused { get; private set; }

        /// <summary>Gets whether the optional XTest chord focused the entry.</summary>
        internal bool KeyVerified { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_client is null)
            {
                return;
            }

            if (!_client.HasExited)
            {
                _client.Kill(entireProcessTree: true);
            }

            _client.Dispose();
        }

        /// <summary>Advances the mnemonic check without blocking GTK event delivery.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="entry">The expected focus target.</param>
        /// <returns>Whether the remaining dialog test can proceed.</returns>
        internal bool Ready(nint window, nint entry)
        {
            if (!Matches)
            {
                Inspect(window, entry);
            }

            if (_testKey && !_keySubmitted)
            {
                if (!Focused || !IsInputWindowActive(window))
                {
                    return false;
                }

                _keySubmitted = BeginKey(window);
                return false;
            }

            KeyVerified = !_testKey || (_keySubmitted && NativeMethods.GtkWindowFocus(window) == entry);
            return KeyVerified && CheckClient();
        }

        /// <summary>Checks that the entry's accessible name still identifies it after editing.</summary>
        /// <param name="entry">The folder-name entry.</param>
        internal void ObserveAfterEdit(nint entry)
        {
            var accessible = NativeMethods.WidgetAccessible(entry);
            AccessibleNameAfterEditMatches = accessible != 0 && Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible)) == name;
        }

        /// <summary>Starts and checks the optional independent AT-SPI client.</summary>
        /// <returns>Whether the check has finished or was not requested.</returns>
        private bool CheckClient()
        {
            if (_clientPath is null)
            {
                return true;
            }

            if (_client is null)
            {
                var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
                start.ArgumentList.Add(_clientPath);
                start.ArgumentList.Add(_testMissing ? "--entry-missing" : "--entry");
                start.ArgumentList.Add(_testMissing ? $"rpf-absent-entry-{Guid.NewGuid():N}" : name);
                if (_testMissing)
                {
                    start.ArgumentList.Add(name);
                }

                _client = Process.Start(start) ?? throw new InvalidOperationException("Could not start the AT-SPI entry client.");
                return false;
            }

            if (!_client.HasExited)
            {
                return false;
            }

            const int expectedMissing = 3;
            ClientMatches = _client.ExitCode == (_testMissing ? expectedMissing : 0);
            return true;
        }

        /// <summary>Checks the Wayland window is active before sending nested Weston input.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Whether the input target is ready.</returns>
        private bool IsInputWindowActive(nint window) => !_nested || NativeMethods.NestedWindowIsActive(window) != 0;

        /// <summary>Checks the label and its programmatic focus behavior.</summary>
        /// <param name="window">The chooser.</param>
        /// <param name="entry">The expected focus target.</param>
        private void Inspect(nint window, nint entry)
        {
            var label = FindGtkLabel(window, name);
            Matches = label != 0 && NativeMethods.GtkMnemonicWidget(label) == entry && NativeMethods.GtkMnemonicKey(label) == key;
            var accessible = NativeMethods.WidgetAccessible(entry);
            AccessibleNameMatches = accessible != 0 && Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible)) == name;
            Focused = Matches && NativeMethods.GtkActivateMnemonic(label, 0) != 0 && NativeMethods.GtkWindowFocus(window) == entry;
        }

        /// <summary>Focuses Cancel before sending the mnemonic chord.</summary>
        /// <param name="window">The chooser.</param>
        /// <returns>Whether focus changed and the chord was submitted.</returns>
        private bool BeginKey(nint window)
        {
            var cancel = NativeMethods.ResponseWidget(window, Cancel);
            if (cancel == 0)
            {
                return false;
            }

            NativeMethods.EscapeGrabFocus(cancel);
            return NativeMethods.GtkWindowFocus(window) == cancel && SendFolderMnemonic(window, key);
        }
    }
}
