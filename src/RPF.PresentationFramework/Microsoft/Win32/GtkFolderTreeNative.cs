// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>GTK and GObject ABI used by the folder tree.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The GTK library name.</summary>
    private const string Gtk = "libgtk-3.so.0";

    /// <summary>The GObject library name.</summary>
    private const string GObject = "libgobject-2.0.so.0";

    /// <summary>Invokes the native ScrolledWindowNew operation.</summary>
    /// <param name="horizontal">The horizontal argument.</param>
    /// <param name="vertical">The vertical argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_scrolled_window_new")]
    internal static partial nint ScrolledWindowNew(nint horizontal, nint vertical);

    /// <summary>Invokes the native RefSink operation.</summary>
    /// <param name="instance">The instance argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_ref_sink")]
    internal static partial nint RefSink(nint instance);

    /// <summary>Invokes the native Unref operation.</summary>
    /// <param name="instance">The instance argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_object_unref")]
    internal static partial void Unref(nint instance);

    /// <summary>Invokes the native SetSizeRequest operation.</summary>
    /// <param name="widget">The widget argument.</param>
    /// <param name="width">The width argument.</param>
    /// <param name="height">The height argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_widget_set_size_request")]
    internal static partial void SetSizeRequest(nint widget, int width, int height);

    /// <summary>Invokes the native TypeFromName operation.</summary>
    /// <param name="name">The name argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_type_from_name", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint TypeFromName(string name);

    /// <summary>Invokes the native TreeStoreNew operation.</summary>
    /// <param name="columns">The columns argument.</param>
    /// <param name="types">The types argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_store_newv")]
    internal static partial nint TreeStoreNew(int columns, nint* types);

    /// <summary>Invokes the native TreeViewNew operation.</summary>
    /// <param name="model">The model argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_new_with_model")]
    internal static partial nint TreeViewNew(nint model);

    /// <summary>Invokes the native SetHeadersVisible operation.</summary>
    /// <param name="tree">The tree argument.</param>
    /// <param name="visible">The visible argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_set_headers_visible")]
    internal static partial void SetHeadersVisible(nint tree, int visible);

    /// <summary>Invokes the native CellRendererTextNew operation.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_cell_renderer_text_new")]
    internal static partial nint CellRendererTextNew();

    /// <summary>Invokes the native TreeViewColumnNew operation.</summary>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_column_new")]
    internal static partial nint TreeViewColumnNew();

    /// <summary>Invokes the native ColumnPackStart operation.</summary>
    /// <param name="column">The column argument.</param>
    /// <param name="renderer">The renderer argument.</param>
    /// <param name="expand">The expand argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_column_pack_start")]
    internal static partial void ColumnPackStart(nint column, nint renderer, int expand);

    /// <summary>Invokes the native ColumnAddAttribute operation.</summary>
    /// <param name="column">The column argument.</param>
    /// <param name="renderer">The renderer argument.</param>
    /// <param name="attribute">The attribute argument.</param>
    /// <param name="modelColumn">The modelColumn argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_column_add_attribute", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void ColumnAddAttribute(nint column, nint renderer, string attribute, int modelColumn);

    /// <summary>Invokes the native TreeViewAppendColumn operation.</summary>
    /// <param name="tree">The tree argument.</param>
    /// <param name="column">The column argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_append_column")]
    internal static partial int TreeViewAppendColumn(nint tree, nint column);

    /// <summary>Invokes the native ContainerAdd operation.</summary>
    /// <param name="container">The container argument.</param>
    /// <param name="child">The child argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_container_add")]
    internal static partial void ContainerAdd(nint container, nint child);

    /// <summary>Invokes the native TreeViewGetSelection operation.</summary>
    /// <param name="tree">The tree argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_get_selection")]
    internal static partial nint TreeViewGetSelection(nint tree);

    /// <summary>Invokes the native TreeStoreAppend operation.</summary>
    /// <param name="store">The store argument.</param>
    /// <param name="iter">The iter argument.</param>
    /// <param name="parent">The parent argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_store_append")]
    internal static partial void TreeStoreAppend(nint store, out TreeIter iter, TreeIter* parent);

    /// <summary>Inserts a row before a sibling in a tree store.</summary>
    /// <param name="store">The tree store.</param>
    /// <param name="iter">The inserted row.</param>
    /// <param name="parent">The parent row.</param>
    /// <param name="sibling">The following row, or null to append.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_store_insert_before")]
    internal static partial void TreeStoreInsertBefore(nint store, out TreeIter iter, TreeIter* parent, TreeIter* sibling);

    /// <summary>Invokes the native TreeStoreSetValue operation.</summary>
    /// <param name="store">The store argument.</param>
    /// <param name="iter">The iter argument.</param>
    /// <param name="column">The column argument.</param>
    /// <param name="value">The value argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_store_set_value")]
    internal static partial void TreeStoreSetValue(nint store, ref TreeIter iter, int column, ref Value value);

    /// <summary>Invokes the native TreeModelGetValue operation.</summary>
    /// <param name="model">The model argument.</param>
    /// <param name="iter">The iter argument.</param>
    /// <param name="column">The column argument.</param>
    /// <param name="value">The value argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_model_get_value")]
    internal static partial void TreeModelGetValue(nint model, ref TreeIter iter, int column, ref Value value);

    /// <summary>Invokes the native TreeModelIterChildren operation.</summary>
    /// <param name="model">The model argument.</param>
    /// <param name="child">The child argument.</param>
    /// <param name="parent">The parent argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_model_iter_children")]
    internal static partial int TreeModelIterChildren(nint model, out TreeIter child, ref TreeIter parent);

    /// <summary>Gets the first root iterator in a tree model.</summary>
    /// <param name="model">The model.</param>
    /// <param name="iter">The first iterator.</param>
    /// <returns>Nonzero when a row exists.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_model_get_iter_first")]
    internal static partial int TreeModelIterFirst(nint model, out TreeIter iter);

    /// <summary>Advances an iterator to its next sibling.</summary>
    /// <param name="model">The model.</param>
    /// <param name="iter">The iterator to advance.</param>
    /// <returns>Nonzero when another sibling exists.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_model_iter_next")]
    internal static partial int TreeModelIterNext(nint model, ref TreeIter iter);

    /// <summary>Gets an owned path for a model iterator.</summary>
    /// <param name="model">The model.</param>
    /// <param name="iter">The iterator.</param>
    /// <returns>The owned GTK tree path.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_model_get_path")]
    internal static partial nint TreeModelGetPath(nint model, ref TreeIter iter);

    /// <summary>Releases an owned tree path.</summary>
    /// <param name="path">The path.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_path_free")]
    internal static partial void TreePathFree(nint path);

    /// <summary>Expands a tree row.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="path">The row path.</param>
    /// <param name="all">Whether to expand descendants.</param>
    /// <returns>Nonzero when the row expanded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_view_expand_row")]
    internal static partial int TreeViewExpandRow(nint tree, nint path, int all);

    /// <summary>Selects a model row.</summary>
    /// <param name="selection">The tree selection.</param>
    /// <param name="iter">The row iterator.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_selection_select_iter")]
    internal static partial void TreeSelectionSelectIter(nint selection, ref TreeIter iter);

    /// <summary>Clears the tree selection.</summary>
    /// <param name="selection">The tree selection.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_selection_unselect_all")]
    internal static partial void TreeSelectionUnselectAll(nint selection);

    /// <summary>Invokes the native TreeStoreRemove operation.</summary>
    /// <param name="store">The store argument.</param>
    /// <param name="iter">The iter argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_store_remove")]
    internal static partial int TreeStoreRemove(nint store, ref TreeIter iter);

    /// <summary>Invokes the native TreeSelectionGetSelected operation.</summary>
    /// <param name="selection">The selection argument.</param>
    /// <param name="model">The model argument.</param>
    /// <param name="iter">The iter argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(Gtk, EntryPoint = "gtk_tree_selection_get_selected")]
    internal static partial int TreeSelectionGetSelected(nint selection, out nint model, out TreeIter iter);

    /// <summary>Invokes the native ValueInit operation.</summary>
    /// <param name="value">The value argument.</param>
    /// <param name="type">The type argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_value_init")]
    internal static partial nint ValueInit(ref Value value, nint type);

    /// <summary>Invokes the native ValueSetString operation.</summary>
    /// <param name="value">The value argument.</param>
    /// <param name="text">The text argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_value_set_string", StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void ValueSetString(ref Value value, string text);

    /// <summary>Invokes the native ValueGetString operation.</summary>
    /// <param name="value">The value argument.</param>
    /// <returns>The native result.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_value_get_string")]
    internal static partial nint ValueGetString(ref Value value);

    /// <summary>Invokes the native ValueUnset operation.</summary>
    /// <param name="value">The value argument.</param>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport(GObject, EntryPoint = "g_value_unset")]
    internal static partial void ValueUnset(ref Value value);

    /// <summary>Represents a native GTK tree iterator with sequential layout.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct TreeIter : IEquatable<TreeIter>
    {
        /// <summary>The native _stamp field.</summary>
        private readonly int _stamp;

        /// <summary>The native _userData field.</summary>
        private readonly nint _userData;

        /// <summary>The native _userData2 field.</summary>
        private readonly nint _userData2;

        /// <summary>The native _userData3 field.</summary>
        private readonly nint _userData3;

        /// <summary>Initializes a new instance of the <see cref="TreeIter"/> struct.</summary>
        public TreeIter()
        {
            _stamp = 0;
            _userData = 0;
            _userData2 = 0;
            _userData3 = 0;
        }

        /// <inheritdoc/>
        public bool Equals(TreeIter other) => _stamp == other._stamp && _userData == other._userData && _userData2 == other._userData2 && _userData3 == other._userData3;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is TreeIter other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_stamp, _userData, _userData2, _userData3);
    }

    /// <summary>Represents a native GValue with sequential layout.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct Value : IEquatable<Value>
    {
        /// <summary>The native _type field.</summary>
        private readonly nuint _type;

        /// <summary>The native _data1 field.</summary>
        private readonly ulong _data1;

        /// <summary>The native _data2 field.</summary>
        private readonly ulong _data2;

        /// <summary>Initializes a new instance of the <see cref="Value"/> struct.</summary>
        public Value()
        {
            _type = 0;
            _data1 = 0;
            _data2 = 0;
        }

        /// <inheritdoc/>
        public bool Equals(Value other) => _type == other._type && _data1 == other._data1 && _data2 == other._data2;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Value other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_type, _data1, _data2);
    }
}
