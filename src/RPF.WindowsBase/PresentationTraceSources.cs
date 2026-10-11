// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;

namespace System.Diagnostics;

/// <summary>Provides access to the Presentation trace sources and the per-object trace level.</summary>
public static partial class PresentationTraceSources
{
    /// <summary>Identifies the attached TraceLevel property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty TraceLevelProperty =
        DependencyProperty.RegisterAttached(nameof(TraceLevel), typeof(PresentationTraceLevel), typeof(PresentationTraceSources));
#nullable restore annotations

    /// <summary>Matches the Windows IsDebuggerPresent export.</summary>
    /// <returns>true when a native debugger is present.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool IsDebuggerPresentDelegate();

    /// <summary>Raised by Refresh so that trace-source initializers can recreate their sources.</summary>
    internal static event EventHandler? TraceRefresh;

    /// <summary>Reads the attached TraceLevel property from the given element.</summary>
    /// <param name="element">The element to inspect.</param>
    /// <returns>The element's trace level, or None when it has none.</returns>
#nullable disable annotations
    public static PresentationTraceLevel GetTraceLevel(object element) => TraceLevelStore.GetTraceLevel(element);
#nullable restore annotations

    /// <summary>Writes the attached TraceLevel property to the given element.</summary>
    /// <param name="element">The element to update; a null element is ignored.</param>
    /// <param name="traceLevel">The trace level; None removes the stored value.</param>
#nullable disable annotations
    public static void SetTraceLevel(object element, PresentationTraceLevel traceLevel) => TraceLevelStore.SetTraceLevel(element, traceLevel);
#nullable restore annotations

    /// <summary>Refreshes the trace configuration and notifies trace-source initializers.</summary>
#nullable disable annotations
    public static void Refresh()
    {
        // The configuration is re-read before initializers recreate their sources.
        Trace.Refresh();
        TraceRefresh?.Invoke(null, EventArgs.Empty);
    }
#nullable restore annotations

    /// <summary>Creates a trace source and raises an Off source to Warning when a debugger is attached.</summary>
    /// <param name="sourceName">The trace source name.</param>
    /// <returns>The new trace source.</returns>
    private static TraceSource CreateTraceSource(string sourceName)
    {
        // The configuration decides whether the source traces; a debugger only lifts an Off source to Warning.
        TraceSource source = new(sourceName);
        if (source.Switch.Level == SourceLevels.Off && IsDebuggerAttached())
        {
            source.Switch.Level = SourceLevels.Warning;
        }

        return source;
    }

    /// <summary>Reports whether a managed or native debugger is attached.</summary>
    /// <returns>true when a debugger is attached.</returns>
    private static bool IsDebuggerAttached() =>
        Debugger.IsAttached || (OperatingSystem.IsWindows() && IsNativeDebuggerPresent());

    /// <summary>Reports whether a native debugger is attached, using the Windows IsDebuggerPresent export.</summary>
    /// <returns>true when a native debugger is present; always false outside Windows.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsNativeDebuggerPresent()
    {
        if (!OperatingSystem.IsWindows() || !NativeLibrary.TryLoad("kernel32.dll", out nint kernel32))
        {
            return false;
        }

        return NativeLibrary.TryGetExport(kernel32, "IsDebuggerPresent", out nint address)
            && Marshal.GetDelegateForFunctionPointer<IsDebuggerPresentDelegate>(address)();
    }
}
