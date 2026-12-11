// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The fixed UI labels permitted in diagnostic evidence.</summary>
    private static readonly HashSet<string> SeatWidgetLabels =
    [
        "Cancel", "_Cancel", "Open", "_Open", "Select", "_Select", "Name", "Name:", "_Name:",
        "Places", "Folders", "Search", "Recent", "Other Locations", "Computer", "Home",
    ];

    /// <summary>Captures an opt-in, bounded widget snapshot on GTK's owner thread.</summary>
    /// <param name="window">The live chooser window.</param>
    /// <param name="sync">The existing private evidence directory.</param>
    /// <returns>The asynchronous evidence write, or a completed task when disabled.</returns>
    private static Task WriteSeatWidgetTree(nint window, string sync)
    {
        if (Environment.GetEnvironmentVariable("RPF_SEAT_TEST_WIDGET_TREE") != "1")
        {
            return Task.CompletedTask;
        }

        var report = new StringBuilder(
            "GTK chooser snapshot; coordinates are widget allocations in chooser space, not clipped hit regions.\n" +
            "Text is restricted to known UI labels; other content is redacted.\n");
        var remaining = 512;
        AppendSeatWidget(report, window, window, 0, ref remaining);
        return File.WriteAllTextAsync(Path.Combine(sync, "chooser-widget-tree.txt"), report.ToString());
    }

    /// <summary>Visits borrowed child widgets without retaining any native objects.</summary>
    /// <param name="report">The diagnostic report.</param>
    /// <param name="widget">The widget being inspected.</param>
    /// <param name="window">The chooser coordinate target.</param>
    /// <param name="depth">The current traversal depth.</param>
    /// <param name="remaining">The remaining widget budget.</param>
    private static void AppendSeatWidget(StringBuilder report, nint widget, nint window, int depth, ref int remaining)
    {
        const int maximumDepth = 32;
        const int indentationWidth = 2;
        if (remaining <= 0 || depth > maximumDepth)
        {
            _ = report.AppendLine("traversal-limit");
            return;
        }

        remaining--;
        var type = Marshal.PtrToStringUTF8(NativeMethods.SeatWidgetTypeName(widget));
        var translated = NativeMethods.FileListTranslate(widget, window, 0, 0, out var x, out var y) != 0;
        _ = report.Append(' ', depth * indentationWidth).Append(type)
            .Append(string.Create(CultureInfo.InvariantCulture, $" visible={NativeMethods.SeatWidgetVisible(widget)} mapped={NativeMethods.SeatWidgetMapped(widget)}"))
            .Append(string.Create(CultureInfo.InvariantCulture, $" translated={translated} x={x} y={y}"))
            .Append(string.Create(CultureInfo.InvariantCulture, $" width={NativeMethods.SeatWidgetWidth(widget)} height={NativeMethods.SeatWidgetHeight(widget)}"));
        if (NativeMethods.IsInstance(widget, NativeMethods.GtkLabelType()) != 0)
        {
            _ = report.Append(" text=").Append(SeatWidgetSafeText(Marshal.PtrToStringUTF8(NativeMethods.GtkLabelText(widget))));
        }
        else if (NativeMethods.IsInstance(widget, NativeMethods.EntryType()) != 0)
        {
            _ = report.Append(" text=<entry-redacted>");
        }

        _ = report.AppendLine();
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0)
        {
            return;
        }

        var children = NativeMethods.ContainerChildren(widget);
        try
        {
            for (var node = children; node != 0 && remaining > 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                AppendSeatWidget(report, Marshal.ReadIntPtr(node), window, depth + 1, ref remaining);
            }
        }
        finally
        {
            NativeMethods.FreeWindows(children);
        }
    }

    /// <summary>Allows only fixed UI labels, preventing arbitrary chooser paths entering evidence.</summary>
    /// <param name="text">The borrowed label's managed text.</param>
    /// <returns>A fixed label or a redaction marker.</returns>
    private static string SeatWidgetSafeText(string? text) => text switch
    {
        null => "<null>",
        "" => "<empty>",
        _ => SeatWidgetLabels.Contains(text) ? text : "<redacted>",
    };

    /// <summary>Declares read-only GTK widget diagnostics.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a borrowed instance type name.</summary>
        /// <param name="instance">The GObject instance.</param>
        /// <returns>The static UTF-8 type name.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_name_from_instance")]
        internal static partial nint SeatWidgetTypeName(nint instance);

        /// <summary>Gets the widget's visible flag.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The native boolean flag.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        internal static partial int SeatWidgetVisible(nint widget);

        /// <summary>Gets the widget's mapped flag.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The native boolean flag.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_mapped")]
        internal static partial int SeatWidgetMapped(nint widget);

        /// <summary>Gets the allocated widget width.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The allocated width.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_allocated_width")]
        internal static partial int SeatWidgetWidth(nint widget);

        /// <summary>Gets the allocated widget height.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>The allocated height.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_allocated_height")]
        internal static partial int SeatWidgetHeight(nint widget);
    }
}
