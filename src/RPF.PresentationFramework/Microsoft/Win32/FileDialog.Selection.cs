// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;

namespace Microsoft.Win32;

/// <content>Processes selections before exposing them to the application.</content>
public abstract partial class FileDialog
{
    /// <summary>Gets or sets the read-only choice included in a native selection.</summary>
    private protected virtual bool NativeReadOnly { get; set; }

    /// <summary>Validates a tentative selection and rolls it back when rejected or when user code throws.</summary>
    /// <param name="names">The native selection.</param>
    /// <param name="filterIndex">The selected one-based filter.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether the selection was accepted.</returns>
    internal bool TryAccept(string[] names, int filterIndex, Func<string, bool> confirm, Action<string> message)
        => TryAcceptCore(names, filterIndex, confirm, message, suppressCallbackFailure: false);

    /// <summary>Handles a native selection using the WPF callback failure result.</summary>
    /// <param name="names">The native selection.</param>
    /// <param name="filterIndex">The selected one-based filter.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether the native chooser should close.</returns>
    internal bool TryAcceptFromNative(string[] names, int filterIndex, Func<string, bool> confirm, Action<string> message)
        => TryAcceptCore(names, filterIndex, confirm, message, suppressCallbackFailure: true);

    /// <summary>Processes a Shell selection while preserving the previous state on rejection.</summary>
    /// <param name="readNames">Reads the Shell parsing names.</param>
    /// <param name="readFilterIndex">Reads the Shell's selected filter index.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether the selection was accepted.</returns>
    internal bool TryAcceptFromWindows(Func<string?[]> readNames, Func<int> readFilterIndex, Func<string, bool> confirm, Action<string> message)
    {
        var previous = Items;
        var previousFilter = FilterIndex;
        var filterCaptured = false;
        var namesCaptured = false;
        var accepted = false;
        try
        {
            Items = readNames();
            namesCaptured = true;
            previousFilter = FilterIndex;
            filterCaptured = true;
            FilterIndex = readFilterIndex();
            if (ValidateNames && !ProcessWindowsSelection(confirm, message))
            {
                return false;
            }

            var args = new CancelEventArgs();
            OnItemOk(args);
            accepted = !args.Cancel;
            return accepted;
        }
        finally
        {
            if (!accepted && namesCaptured)
            {
                // WPF retains reentrant result-reader changes if retrieval itself fails.
                Items = previous;
                if (filterCaptured)
                {
                    FilterIndex = previousFilter;
                }
            }
        }
    }

    /// <summary>Checks existence using WPF's full-path and overlong-path handling.</summary>
    /// <param name="name">The selected name.</param>
    /// <returns>Whether the file exists.</returns>
    private static bool WindowsFileExists(string name)
    {
        try
        {
            return File.Exists(Path.GetFullPath(name));
        }
        catch (PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>Submits panel results through the same transaction as other native dialogs.</summary>
    /// <param name="names">The selected paths.</param>
    /// <param name="filterIndex">The selected filter.</param>
    /// <param name="readOnly">The optional read-only choice.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The warning presenter.</param>
    /// <returns>Whether to close the panel.</returns>
    private bool AcceptPlatformSelection(string[] names, int filterIndex, bool? readOnly, Func<string, bool> confirm, Action<string> message)
        => TryAcceptCore(names, filterIndex, confirm, message, suppressCallbackFailure: true, readOnly);

    /// <summary>Processes one tentative native selection.</summary>
    /// <param name="names">The native selection.</param>
    /// <param name="filterIndex">The selected one-based filter.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <param name="suppressCallbackFailure">Whether a managed callback failure closes the native chooser.</param>
    /// <param name="readOnly">The optional read-only choice.</param>
    /// <returns>Whether the selection was accepted or a native callback failure closed the chooser.</returns>
    private bool TryAcceptCore(string[] names, int filterIndex, Func<string, bool> confirm, Action<string> message, bool suppressCallbackFailure, bool? readOnly = null)
    {
        var previousReadOnly = readOnly.HasValue && NativeReadOnly;
        var previous = Items;
        var previousFilter = FilterIndex;
        var accepted = false;
        try
        {
            if (readOnly.HasValue)
            {
                NativeReadOnly = readOnly.Value;
            }

            Items = (string[])names.Clone();
            FilterIndex = filterIndex;
            try
            {
                if (names.Length == 0 || (ValidateNames && !ProcessSelection(confirm, message)))
                {
                    return false;
                }

                var args = new CancelEventArgs();
                OnItemOk(args);
                accepted = !args.Cancel;
                return accepted;
            }
            catch (Exception) when (suppressCallbackFailure)
            {
                // WPF closes after managed preprocessing or FileOk fails, restoring prior state.
                return true;
            }
        }
        finally
        {
            if (!accepted)
            {
                Items = previous;
                FilterIndex = previousFilter;
                if (readOnly.HasValue)
                {
                    NativeReadOnly = previousReadOnly;
                }
            }
        }
    }

    /// <summary>Applies extensions, path validation and save confirmations.</summary>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether every selected path is usable.</returns>
    private bool ProcessSelection(Func<string, bool> confirm, Action<string> message)
    {
        var extensions = GetExtensions();
        for (var index = 0; index < Items.Length; index++)
        {
            if (!PrepareName(index, extensions, message) || !ValidateCommonPath(Items[index], message) || !ValidateSelectedPath(Items[index], confirm, message))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Performs the managed processing WPF applies after the Shell has validated a file.</summary>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether every selected file was accepted.</returns>
    private bool ProcessWindowsSelection(Func<string, bool> confirm, Action<string> message)
    {
        var extensions = GetExtensions();
        for (var index = 0; index < Items.Length; index++)
        {
            var name = Items[index];
            if (AddExtension && !Path.HasExtension(name))
            {
                name = AppendExtension(name, extensions);
                Items[index] = name;
            }

            if (!PromptWindowsSelection(name, confirm, message))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies WPF's managed missing-file and save confirmation checks.</summary>
    /// <param name="name">The selected name.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private bool PromptWindowsSelection(string name, Func<string, bool> confirm, Action<string> message)
    {
        if (CheckFileExists && !WindowsFileExists(name))
        {
            message(string.Format(CultureInfo.CurrentCulture, CommonDialogResources.GetString("FileDialogFileNotFound"), name));
            return false;
        }

        return this is not SaveFileDialog save || save.ConfirmSelectedPath(name, File.Exists(name), confirm);
    }

    /// <summary>Normalizes a single selected path and applies link and extension preferences.</summary>
    /// <param name="index">The selected item index.</param>
    /// <param name="extensions">The extension candidates.</param>
    /// <param name="message">The error presenter.</param>
    /// <returns>Whether normalization succeeded.</returns>
    private bool PrepareName(int index, List<string> extensions, Action<string> message)
    {
        string name;
        try
        {
            name = Path.GetFullPath(Items[index]);
        }
        catch (ArgumentException)
        {
            message("The selected file name is invalid.");
            return false;
        }

        if (AddExtension && !Path.HasExtension(name))
        {
            name = AppendExtension(name, extensions);
        }

        if (DereferenceLinks && File.Exists(name))
        {
            name = new FileInfo(name).ResolveLinkTarget(true)?.FullName ?? name;
        }

        Items[index] = name;
        return true;
    }

    /// <summary>Checks file and parent-directory existence without changing the file system.</summary>
    /// <param name="name">The selected path.</param>
    /// <param name="message">The error presenter.</param>
    /// <returns>Whether the selection satisfies the configured checks.</returns>
    private bool ValidateCommonPath(string name, Action<string> message)
    {
        if (!Directory.Exists(name) && (!CheckPathExists || Directory.Exists(Path.GetDirectoryName(name))))
        {
            if (!CheckFileExists || File.Exists(name))
            {
                return true;
            }

            message(string.Format(CultureInfo.CurrentCulture, CommonDialogResources.GetString("FileDialogFileNotFound"), name));
            return false;
        }

        message($"The selected file or directory is unavailable:\n{name}");
        return false;
    }

    /// <summary>Tries extensions in WPF order, preferring DefaultExt to selected filter patterns.</summary>
    /// <param name="name">The unextended path.</param>
    /// <param name="extensions">The candidate extensions.</param>
    /// <returns>The first permitted path, or the unextended original.</returns>
    private string AppendExtension(string name, List<string> extensions)
    {
        foreach (var extension in extensions)
        {
            var currentExtension = Path.GetExtension(name);
            var unextendedName = name[..(name.Length - currentExtension.Length)];
            var candidate = extension.Contains('*') || extension.Contains('?') ? unextendedName : $"{unextendedName}.{extension}";
            if (!CheckFileExists || File.Exists(candidate))
            {
                return candidate;
            }
        }

        return name;
    }

    /// <summary>Gets extension candidates from the current options.</summary>
    /// <returns>The ordered candidates.</returns>
    private List<string> GetExtensions()
    {
        var result = new List<string>();
        if (_defaultExtension is not null)
        {
            result.Add(_defaultExtension);
        }

        if (Filter.Length != 0)
        {
            var tokens = Filter.Split('|', StringSplitOptions.RemoveEmptyEntries);
            var index = unchecked((FilterIndex * FilterPairSize) - 1);
            if (index >= tokens.Length)
            {
                throw new InvalidOperationException(CommonDialogResources.GetString("FileDialogInvalidFilterIndex"));
            }

            if (FilterIndex > 0)
            {
                foreach (var pattern in tokens[index].Split(';'))
                {
                    var dot = pattern.LastIndexOf('.');
                    if (dot >= 0)
                    {
                        result.Add(pattern[(dot + 1)..]);
                    }
                }
            }
        }

        return result;
    }
}
