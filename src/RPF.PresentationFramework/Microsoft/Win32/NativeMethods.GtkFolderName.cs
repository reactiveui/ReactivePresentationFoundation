// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Declares GTK folder-name widget ABI calls.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the accessibility object associated with a GTK widget.</summary>
    /// <param name="widget">The GTK widget.</param>
    /// <returns>The borrowed accessibility object.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_accessible")]
    internal static partial nint GetWidgetAccessible(nint widget);

    /// <summary>Assigns a descriptive name to an accessibility object.</summary>
    /// <param name="accessible">The borrowed accessibility object.</param>
    /// <param name="name">The accessible name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libatk-1.0.so.0", EntryPoint = "atk_object_set_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetAccessibleName(nint accessible, string name);

    /// <summary>Gets a label's displayed text without mnemonic markup.</summary>
    /// <param name="label">The GTK label.</param>
    /// <returns>The borrowed UTF-8 text.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_label_get_text")]
    internal static partial nint GetLabelText(nint label);

    /// <summary>Creates a GTK box.</summary>
    /// <param name="orientation">The layout orientation.</param>
    /// <param name="spacing">The spacing in pixels.</param>
    /// <returns>The new widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_box_new")]
    internal static partial nint CreateBox(int orientation, int spacing);

    /// <summary>Creates a mnemonic label.</summary>
    /// <param name="text">The label text.</param>
    /// <returns>The new widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_label_new_with_mnemonic", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint CreateMnemonicLabel(string text);

    /// <summary>Creates an entry.</summary>
    /// <returns>The new widget.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_new")]
    internal static partial nint CreateEntry();

    /// <summary>Gets a child bound by the GTK widget template.</summary>
    /// <param name="widget">The widget that owns the child.</param>
    /// <param name="type">The GType declaring the template.</param>
    /// <param name="name">The bound child name.</param>
    /// <returns>The borrowed child, or zero if it is unavailable.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_get_template_child", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint GetWidgetTemplateChild(nint widget, nuint type, string name);

    /// <summary>Gets the native type of GTK's stack widget.</summary>
    /// <returns>The GTK type identifier.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_stack_get_type")]
    internal static partial nuint GetStackType();

    /// <summary>Gets the visible child name of a GTK stack.</summary>
    /// <param name="stack">The GTK stack.</param>
    /// <returns>The borrowed UTF-8 child name.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_stack_get_visible_child_name")]
    internal static partial nint GetStackVisibleChildName(nint stack);

    /// <summary>Finds a property on a GObject class.</summary>
    /// <param name="objectClass">The class of the instance.</param>
    /// <param name="property">The property name.</param>
    /// <returns>The borrowed property specification, or zero if unavailable.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_class_find_property", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint FindObjectProperty(nint objectClass, string property);

    /// <summary>Sets a widget name.</summary>
    /// <param name="widget">The widget.</param>
    /// <param name="name">The name.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_set_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetWidgetName(nint widget, string name);

    /// <summary>Associates the mnemonic label with a widget.</summary>
    /// <param name="label">The label.</param>
    /// <param name="widget">The target widget.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_label_set_mnemonic_widget")]
    internal static partial void SetMnemonicWidget(nint label, nint widget);

    /// <summary>Controls activation of the default button by the entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="activates">Whether activation is enabled.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_set_activates_default")]
    internal static partial void SetEntryActivatesDefault(nint entry, int activates);

    /// <summary>Adds a child to the start of a box.</summary>
    /// <param name="box">The box.</param>
    /// <param name="child">The child widget.</param>
    /// <param name="expand">Whether to expand.</param>
    /// <param name="fill">Whether to fill the available space.</param>
    /// <param name="padding">The padding in pixels.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_box_pack_start")]
    internal static partial void PackBox(nint box, nint child, int expand, int fill, uint padding);

    /// <summary>Moves a box child to a specific position without replacing it.</summary>
    /// <param name="box">The box.</param>
    /// <param name="child">The child widget.</param>
    /// <param name="position">The zero-based child position.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_box_reorder_child")]
    internal static partial void ReorderBoxChild(nint box, nint child, int position);

    /// <summary>Sets the chooser's extra widget.</summary>
    /// <param name="chooser">The chooser.</param>
    /// <param name="widget">The extra widget.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_set_extra_widget")]
    internal static partial void SetExtraWidget(nint chooser, nint widget);

    /// <summary>Clears the native selection after the name is edited.</summary>
    /// <param name="chooser">The chooser.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_unselect_all")]
    internal static partial void UnselectAllFolders(nint chooser);

    /// <summary>Gets the GTK file chooser interface type.</summary>
    /// <returns>The file chooser GType.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_file_chooser_get_type")]
    internal static partial nuint GetFileChooserType();

    /// <summary>Looks up a signal on a GType.</summary>
    /// <param name="name">The signal name.</param>
    /// <param name="type">The owning GType.</param>
    /// <returns>The signal identifier, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_lookup", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial uint LookupSignal(string name, nuint type);

    /// <summary>Registers a signal-wide emission observer.</summary>
    /// <param name="signal">The signal identifier.</param>
    /// <param name="detail">The signal detail.</param>
    /// <param name="callback">The observer function.</param>
    /// <param name="data">The observer state.</param>
    /// <param name="destroy">The state cleanup function.</param>
    /// <returns>The hook identifier, or zero.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_add_emission_hook")]
    internal static partial nuint AddEmissionHook(uint signal, uint detail, nint callback, nint data, nint destroy);

    /// <summary>Removes a signal-wide emission observer.</summary>
    /// <param name="signal">The signal identifier.</param>
    /// <param name="hook">The hook identifier.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_signal_remove_emission_hook")]
    internal static partial void RemoveEmissionHook(uint signal, nuint hook);

    /// <summary>Gets the object stored in a GValue.</summary>
    /// <param name="value">A pointer to the GValue.</param>
    /// <returns>The borrowed object pointer.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_value_get_object")]
    internal static partial nint GetValueObject(nint value);

    /// <summary>Sets the entry text.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="text">The text.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_set_text", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetEntryText(nint entry, string text);

    /// <summary>Gets the entry text.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The borrowed UTF-8 text.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_get_text")]
    internal static partial nint GetEntryText(nint entry);

    /// <summary>Gets the configured character limit for an entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The maximum character count, or zero for the default limit.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_get_max_length")]
    internal static partial int GetEntryMaxLength(nint entry);

    /// <summary>Creates an empty entry buffer.</summary>
    /// <param name="text">The optional initial text pointer.</param>
    /// <param name="length">The initial character count.</param>
    /// <returns>The owned buffer.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_buffer_new")]
    internal static partial nint CreateEntryBuffer(nint text, int length);

    /// <summary>Sets the buffer's character limit.</summary>
    /// <param name="buffer">The entry buffer.</param>
    /// <param name="length">The character limit.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_buffer_set_max_length")]
    internal static partial void SetEntryBufferMaxLength(nint buffer, int length);

    /// <summary>Sets the buffer text.</summary>
    /// <param name="buffer">The entry buffer.</param>
    /// <param name="text">The text.</param>
    /// <param name="length">The character count, or minus one for the whole string.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_buffer_set_text", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void SetEntryBufferText(nint buffer, string text, int length);

    /// <summary>Gets borrowed text from the entry buffer.</summary>
    /// <param name="buffer">The entry buffer.</param>
    /// <returns>The borrowed UTF-8 text.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_entry_buffer_get_text")]
    internal static partial nint GetEntryBufferText(nint buffer);
}
