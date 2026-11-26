// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CustomPlaceConfigurationOracle;

/// <summary>Records genuine WPF's custom-place configuration without displaying a dialog.</summary>
[NotInParallel]
public sealed class CustomPlaceConfigurationTests
{
    /// <summary>The fake IFileDialog vtable size.</summary>
    private const int SlotCount = 29;

    /// <summary>The apartment probe timeout in seconds.</summary>
    private const int TimeoutSeconds = 20;

    /// <summary>The calls made by WPF into the fake Shell dialog and observed collection.</summary>
    private static readonly List<string> Calls = [];

    /// <summary>The model being configured on the dedicated apartment.</summary>
    private static OpenFolderDialog? _model;

    /// <summary>Whether SetOptions replaces the caller's collection.</summary>
    private static bool _replaceOnOptions;

    /// <summary>The second fixture directory.</summary>
    private static string _second = string.Empty;

    /// <summary>Checks call order, enumeration, null handling, and reentrant collection replacement.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <param name="expected">The normalized call sequence.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("order", "title|name|options|place:first:0|place:second:0")]
    [Arguments("replace-options", "title|name|options|place:second:0")]
    [Arguments("enumeration", "title|name|options|enumerate")]
    [Arguments("empty-enumeration", "title|name|options")]
    [Arguments("replace-count", "title|name|options|count|place:first:0")]
    [Arguments("null-list", "title|name|options")]
    public async Task ConfigurationMatchesWpf11(string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(mode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>Builds a fake IFileDialog with only the slots exercised by these cases.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <returns>The normalized native calls.</returns>
    private static unsafe string Observe(string mode)
    {
        var root = Directory.CreateTempSubdirectory("rpf-wpf-custom-places-");
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
        _second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
        Calls.Clear();
        _replaceOnOptions = mode == "replace-options";
        _model = new OpenFolderDialog { CustomPlaces = [new(first), new(_second)] };
        _model.CustomPlaces = mode switch
        {
            "enumeration" => new TrackingPlaces(includeEmptyPath: true),
            "empty-enumeration" => new TrackingPlaces(includeEmptyPath: false),
            "replace-count" => new CountPlaces(first),
            "null-list" => null!,
            _ => _model.CustomPlaces,
        };

        nint* slots = stackalloc nint[SlotCount];
        new Span<nint>(slots, SlotCount).Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        slots[1] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Reference;
        slots[2] = slots[1];
        slots[9] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&Options;
        slots[15] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&Name;
        slots[17] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&Title;
        slots[21] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int>)&Place;
        nint* instance = stackalloc nint[1];
        instance[0] = (nint)slots;
#if RPF_CANDIDATE
        try
        {
            var backend = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            _ = backend.GetMethod("Configure", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)instance, _model]);
            return string.Join("|", Calls);
        }
        finally
        {
            _model = null;
            root.Delete(recursive: true);
        }
#else
        var nativeDialog = Marshal.GetObjectForIUnknown((nint)instance);
        try
        {
            _ = typeof(CommonItemDialog).GetMethod("PrepareDialog", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_model, [nativeDialog]);
            return string.Join("|", Calls);
        }
        finally
        {
            _ = Marshal.FinalReleaseComObject(nativeDialog);
            _model = null;
            root.Delete(recursive: true);
        }
#endif
    }

    /// <summary>Returns the fake interface for the requested WPF Shell contract.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="identifier">The native identifier.</param>
    /// <param name="result">The returned interface pointer.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint instance, Guid* identifier, nint* result)
    {
        *result = instance;
        return 0;
    }

    /// <summary>Keeps the stack-owned fake interface alive until configuration returns.</summary>
    /// <param name="instance">The native instance.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Reference(nint instance) => 1;

    /// <summary>Records options and optionally replaces the custom-place collection.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="options">The native options.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Options(nint instance, uint options)
    {
        Calls.Add("options");
        if (_replaceOnOptions)
        {
            _model!.CustomPlaces = [new(_second)];
        }

        return 0;
    }

    /// <summary>Records the initial file name.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="name">The native name.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Name(nint instance, char* name)
    {
        Calls.Add("name");
        return 0;
    }

    /// <summary>Records the dialog title.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="title">The native title.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Title(nint instance, char* title)
    {
        Calls.Add("title");
        return 0;
    }

    /// <summary>Reads the real Shell item's filesystem name and native insertion position.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="item">The native item.</param>
    /// <param name="position">The native position.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Place(nint instance, nint item, int position)
    {
        nint name = 0;
        var table = *(nint**)item;
        var result = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)table[5])(item, 0x80028000, &name);
        try
        {
            Calls.Add($"place:{Path.GetFileName(Marshal.PtrToStringUni(name))}:{position}");
            return result;
        }
        finally
        {
            Marshal.FreeCoTaskMem(name);
        }
    }

    /// <summary>Replaces the model property while WPF reads the original list's count.</summary>
    private sealed class CountPlaces : Collection<FileDialogCustomPlace>, ICollection<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="CountPlaces"/> class.</summary>
        /// <param name="path">The retained path.</param>
        public CountPlaces(string path) => Add(new(path));

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Calls.Add("count");
                _model!.CustomPlaces = [new(_second)];
                return Count;
            }
        }
    }

    /// <summary>Records acquisition of the collection's enumerator.</summary>
    private sealed class TrackingPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="TrackingPlaces"/> class.</summary>
        /// <param name="includeEmptyPath">Whether to include an empty path descriptor.</param>
        public TrackingPlaces(bool includeEmptyPath)
        {
            if (!includeEmptyPath)
            {
                return;
            }

            Add(new(string.Empty));
        }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Calls.Add("enumerate");
            return GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();
    }
}
