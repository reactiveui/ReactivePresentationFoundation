// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Platform.Windows.Tests;

/// <summary>Copies from a rich text box and reads the formats from the clipboard of Windows.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class ClipboardScenarios
{
    /// <summary>The standard format of Unicode text, <c>CF_UNICODETEXT</c>.</summary>
    private const uint UnicodeText = 13;

    /// <summary>The first format that a program registers.</summary>
    private const uint FirstRegistered = 0xC000;

    /// <summary>The number of times that the clipboard is tried when another program holds it.</summary>
    private const int Attempts = 50;

    /// <summary>The time between two attempts to open the clipboard.</summary>
    private const int RetryMilliseconds = 40;

    /// <summary>The longest name of a format.</summary>
    private const int NameLength = 128;

    /// <summary>The position of the test window.</summary>
    private const int Position = 100;

    /// <summary>The size of the rich text box.</summary>
    private const int BoxExtent = 150;

    /// <summary>The size of the test window.</summary>
    private const int Extent = 300;

    /// <summary>The formats that other programs read from a copy of rich text.</summary>
    private static readonly string[] Wanted = ["CF13", "Rich Text Format", "Xaml"];

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        RichTextBox box = new() { Width = BoxExtent, Height = BoxExtent };
        Paragraph paragraph = new();
        paragraph.Inlines.Add(new Run("Hello "));
        paragraph.Inlines.Add(new Bold(new Run("world")));
        box.Document = new() { Blocks = { paragraph } };
        var window = new Window { Left = Position, Top = Position, Width = Extent, Height = Extent, ShowInTaskbar = false, Content = box };
        window.Show();
        _ = box.Focus();
        box.SelectAll();
        Clear();
        ApplicationCommands.Copy.Execute(null, box);
        lines.Add($"copy formats: {Has()}");
        lines.Add($"copy text: {Text()}");
        Clear();
        box.Selection.Select(box.Document.ContentStart, box.Document.ContentStart);
        ApplicationCommands.Copy.Execute(null, box);
        lines.Add($"empty copy formats: {Has()}");
        box.SelectAll();
        Clear();
        ApplicationCommands.Cut.Execute(null, box);
        lines.Add($"cut formats: {Has()}");
        lines.Add($"cut text: {Text()}");
        RichTextBox fresh = new();
        lines.Add($"fresh: blocks={fresh.Document.Blocks.Count} text={TextOf(fresh)}");
        window.Close();
        return lines;
    }

    /// <summary>Empties the clipboard.</summary>
    private static void Clear()
    {
        if (Open())
        {
            _ = NativeMethods.EmptyClipboard();
            _ = NativeMethods.CloseClipboard();
        }
    }

    /// <summary>Opens the clipboard, trying again while another program holds it.</summary>
    /// <returns>Whether the clipboard is open.</returns>
    private static bool Open()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (NativeMethods.OpenClipboard(0))
            {
                return true;
            }

            Thread.Sleep(RetryMilliseconds);
        }

        return false;
    }

    /// <summary>Tells which of the formats that matter to other programs are on the clipboard.</summary>
    /// <remarks>The complete list differs between WPF and RPF in the order and in the formats that the operating system synthesizes, and RPF adds the HTML format.</remarks>
    /// <returns>The formats that are present, separated by commas.</returns>
    private static string Has()
    {
        var formats = Formats().Split(',');
        StringBuilder found = new();
        foreach (var wanted in Wanted)
        {
            if (Array.IndexOf(formats, wanted) >= 0)
            {
                _ = found.Length == 0 ? found : found.Append(',');
                _ = found.Append(wanted);
            }
        }

        return found.ToString();
    }

    /// <summary>Lists the formats on the clipboard in order.</summary>
    /// <returns>The names separated by commas.</returns>
    private static string Formats()
    {
        if (!Open())
        {
            return "closed";
        }

        try
        {
            StringBuilder names = new();
            uint format = 0;
            var buffer = new byte[NameLength * sizeof(char)];
            while ((format = NativeMethods.EnumClipboardFormats(format)) != 0)
            {
                _ = names.Length == 0 ? names : names.Append(',');
                if (format < FirstRegistered)
                {
                    _ = names.Append("CF").Append(format.ToString(CultureInfo.InvariantCulture));
                    continue;
                }

                var read = NativeMethods.GetClipboardFormatName(format, ref buffer[0], NameLength);
                _ = names.Append(Encoding.Unicode.GetString(buffer, 0, read * sizeof(char)));
            }

            return names.ToString();
        }
        finally
        {
            _ = NativeMethods.CloseClipboard();
        }
    }

    /// <summary>Reads the text of the document of a rich text box with its line breaks written as tokens.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The escaped text.</returns>
    private static string TextOf(RichTextBox box) => Escape(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text);

    /// <summary>Writes the line breaks of a text as escapes, so that one observation stays on one line.</summary>
    /// <param name="text">The text, or null.</param>
    /// <returns>The escaped text.</returns>
    private static string Escape(string? text) =>
        text is null ? "none" : text.Replace("\r", "<cr>", StringComparison.Ordinal).Replace("\n", "<lf>", StringComparison.Ordinal);

    /// <summary>Reads the Unicode text on the clipboard.</summary>
    /// <returns>The text, or a note that there is none.</returns>
    private static string Text()
    {
        if (!Open())
        {
            return "closed";
        }

        try
        {
            var handle = NativeMethods.GetClipboardData(UnicodeText);
            if (handle == 0)
            {
                return "none";
            }

            var pointer = NativeMethods.GlobalLock(handle);
            try
            {
                return Escape(Marshal.PtrToStringUni(pointer));
            }
            finally
            {
                _ = NativeMethods.GlobalUnlock(handle);
            }
        }
        finally
        {
            _ = NativeMethods.CloseClipboard();
        }
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens the clipboard.</summary>
        /// <param name="owner">The window that owns it, or zero.</param>
        /// <returns>True when it is open.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool OpenClipboard(nint owner);

        /// <summary>Closes the clipboard.</summary>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool CloseClipboard();

        /// <summary>Empties the clipboard.</summary>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool EmptyClipboard();

        /// <summary>Gets the next format on the clipboard.</summary>
        /// <param name="format">The previous format, or zero.</param>
        /// <returns>The next format, or zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint EnumClipboardFormats(uint format);

        /// <summary>Gets the name of a registered format.</summary>
        /// <param name="format">The format.</param>
        /// <param name="name">The first byte of the buffer.</param>
        /// <param name="count">The size of the buffer in characters.</param>
        /// <returns>The number of characters copied.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetClipboardFormatNameW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetClipboardFormatName(uint format, ref byte name, int count);

        /// <summary>Locks a block of global memory.</summary>
        /// <param name="handle">The handle of the block.</param>
        /// <returns>The address of the block.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GlobalLock(nint handle);

        /// <summary>Unlocks a block of global memory.</summary>
        /// <param name="handle">The handle of the block.</param>
        /// <returns>True when the block is still locked.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GlobalUnlock(nint handle);

        /// <summary>Gets the data of a format.</summary>
        /// <param name="format">The format.</param>
        /// <returns>The handle of the data, or zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetClipboardData(uint format);
    }
}
