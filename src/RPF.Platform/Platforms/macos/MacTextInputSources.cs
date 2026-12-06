// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using CoreFoundation;
using Foundation;
using ObjCRuntime;

namespace RPF.Platform.MacOS;

/// <summary>The functions of Text Input Sources (<c>TISInputSource</c>) the host calls. They run on the main thread, as the system requires.</summary>
internal static partial class MacTextInputSources
{
    /// <summary>The name of the constant that is the notification posted when the selected keyboard input source changes.</summary>
    internal const string SelectedChangedName = "kTISNotifySelectedKeyboardInputSourceChanged";

    /// <summary>The name of the constant that is the notification posted when the set of enabled keyboard input sources changes.</summary>
    internal const string EnabledChangedName = "kTISNotifyEnabledKeyboardInputSourcesChanged";

    /// <summary>The framework that exports the Text Input Sources functions and constants.</summary>
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";

    /// <summary>The framework that exports the Core Foundation functions.</summary>
    private const string CoreFoundationLibrary = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    /// <summary>The name of the constant that is the key of the languages of an input source.</summary>
    private const string LanguagesKeyName = "kTISPropertyInputSourceLanguages";

    /// <summary>The name of the constant that is the key of the category of an input source.</summary>
    private const string CategoryKeyName = "kTISPropertyInputSourceCategory";

    /// <summary>The name of the constant that is the category of the keyboard input sources.</summary>
    private const string KeyboardCategoryName = "kTISCategoryKeyboardInputSource";

    /// <summary>The name of the constant that is the key that tells whether an input source can type ASCII.</summary>
    private const string AsciiCapableKeyName = "kTISPropertyInputSourceIsASCIICapable";

    /// <summary>The name of the constant that is the key that tells whether an application can select an input source.</summary>
    private const string SelectCapableKeyName = "kTISPropertyInputSourceIsSelectCapable";

    /// <summary>Reads the language tags of the input source that is selected.</summary>
    /// <returns>The tags, or an empty list when the system names none.</returns>
    internal static string[] CurrentLanguages()
    {
        var source = NativeMethods.CopyCurrentKeyboardInputSource();
        if (source == 0)
        {
            return [];
        }

        try
        {
            return LanguagesOf(source);
        }
        finally
        {
            NativeMethods.Release(source);
        }
    }

    /// <summary>Tells whether the input source that is selected types ASCII, which means that no input method is open.</summary>
    /// <returns>Whether the selected input source is ASCII capable; true when the system names no source.</returns>
    internal static bool IsCurrentAsciiCapable()
    {
        var source = NativeMethods.CopyCurrentKeyboardInputSource();
        if (source == 0)
        {
            return true;
        }

        try
        {
            return Runtime.GetNSObject<NSNumber>(NativeMethods.GetProperty(source, Constant(AsciiCapableKeyName)))?.BoolValue ?? true;
        }
        finally
        {
            NativeMethods.Release(source);
        }
    }

    /// <summary>Lists the keyboard input sources the user enabled and can select.</summary>
    /// <returns>The sources; the caller disposes the list.</returns>
    internal static SourceList EnabledKeyboardSources()
    {
        var array = NativeMethods.CreateInputSourceList(0, includeAllInstalled: false);
        List<nint> sources = [];
        List<string[]> languages = [];
        var count = array == 0 ? 0 : (int)NativeMethods.ArrayCount(array);
        for (var index = 0; index < count; index++)
        {
            var source = NativeMethods.ArrayValueAt(array, index);
            if (IsSelectableKeyboardSource(source))
            {
                sources.Add(source);
                languages.Add(LanguagesOf(source));
            }
        }

        return new(array, sources, languages);
    }

    /// <summary>Reads the value of a string constant of Text Input Sources, such as the name of a notification.</summary>
    /// <param name="name">The name of the constant.</param>
    /// <returns>The string, or null when the system does not export the constant.</returns>
    internal static string? StringConstant(string name) => Constant(name) is var handle && handle != 0 ? Runtime.GetNSObject<NSString>(handle)?.ToString() : null;

    /// <summary>Reads the value of a constant that is a reference, such as a key.</summary>
    /// <param name="name">The name of the constant.</param>
    /// <returns>The reference, or zero.</returns>
    private static nint Constant(string name) =>
        NativeLibrary.TryLoad(Carbon, out var library) && NativeLibrary.TryGetExport(library, name, out var address) ? Marshal.ReadIntPtr(address) : 0;

    /// <summary>Reads the language tags of an input source.</summary>
    /// <param name="source">The input source.</param>
    /// <returns>The tags, the primary language first.</returns>
    private static string[] LanguagesOf(nint source)
    {
        var array = NativeMethods.GetProperty(source, Constant(LanguagesKeyName));
        return array == 0 ? [] : Array.ConvertAll(CFArray.StringArrayFromHandle(array) ?? [], static tag => tag ?? string.Empty);
    }

    /// <summary>Tells whether an input source is a keyboard layout or input mode that an application can select.</summary>
    /// <param name="source">The input source.</param>
    /// <returns>Whether it is a selectable keyboard input source.</returns>
    private static bool IsSelectableKeyboardSource(nint source)
    {
        var selectable = Runtime.GetNSObject<NSNumber>(NativeMethods.GetProperty(source, Constant(SelectCapableKeyName)))?.BoolValue ?? false;
        var category = Runtime.GetNSObject<NSString>(NativeMethods.GetProperty(source, Constant(CategoryKeyName)))?.ToString();
        return selectable && category == StringConstant(KeyboardCategoryName);
    }

    /// <summary>The enabled keyboard input sources, which stay valid until the list is disposed.</summary>
    /// <param name="array">The Core Foundation array that owns the sources.</param>
    /// <param name="sources">The references of the sources.</param>
    /// <param name="languages">The language tags of each source.</param>
    internal sealed class SourceList(nint array, List<nint> sources, List<string[]> languages) : IDisposable
    {
        /// <summary>Gets the number of sources.</summary>
        internal int Count => sources.Count;

        /// <inheritdoc />
        public void Dispose()
        {
            if (array == 0)
            {
                return;
            }

            NativeMethods.Release(array);
        }

        /// <summary>Gets the language tags of a source.</summary>
        /// <param name="index">The index of the source.</param>
        /// <returns>The tags.</returns>
        internal string[] LanguagesAt(int index) => languages[index];

        /// <summary>Selects a source.</summary>
        /// <param name="index">The index of the source.</param>
        /// <returns>Whether the system selected it.</returns>
        internal bool Select(int index) => NativeMethods.SelectInputSource(sources[index]) == 0;
    }

    /// <summary>The functions of Carbon and Core Foundation the host calls.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Copies the input source that is selected.</summary>
        /// <returns>The source, which the caller releases, or zero.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISCopyCurrentKeyboardInputSource")]
        internal static partial nint CopyCurrentKeyboardInputSource();

        /// <summary>Creates a list of the input sources.</summary>
        /// <param name="properties">A dictionary that filters the list, or zero for no filter.</param>
        /// <param name="includeAllInstalled">Whether the list holds the sources that are installed but not enabled.</param>
        /// <returns>The array, which the caller releases, or zero.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISCreateInputSourceList")]
        internal static partial nint CreateInputSourceList(nint properties, [MarshalAs(UnmanagedType.U1)] bool includeAllInstalled);

        /// <summary>Reads a property of an input source.</summary>
        /// <param name="source">The input source.</param>
        /// <param name="key">The key of the property.</param>
        /// <returns>The value, which the caller does not release, or zero.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISGetInputSourceProperty")]
        internal static partial nint GetProperty(nint source, nint key);

        /// <summary>Selects an input source.</summary>
        /// <param name="source">The input source.</param>
        /// <returns>The status, zero for success.</returns>
        [LibraryImport(Carbon, EntryPoint = "TISSelectInputSource")]
        internal static partial int SelectInputSource(nint source);

        /// <summary>Releases a Core Foundation object.</summary>
        /// <param name="value">The object.</param>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFRelease")]
        internal static partial void Release(nint value);

        /// <summary>Counts the elements of a Core Foundation array.</summary>
        /// <param name="array">The array.</param>
        /// <returns>The number of elements.</returns>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFArrayGetCount")]
        internal static partial nint ArrayCount(nint array);

        /// <summary>Reads an element of a Core Foundation array.</summary>
        /// <param name="array">The array.</param>
        /// <param name="index">The index.</param>
        /// <returns>The element, which the caller does not release.</returns>
        [LibraryImport(CoreFoundationLibrary, EntryPoint = "CFArrayGetValueAtIndex")]
        internal static partial nint ArrayValueAt(nint array, nint index);
    }
}
