// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Diagnostics;

/// <summary>Provides the named Presentation trace sources, each created on first use.</summary>
public static partial class PresentationTraceSources
{
    /// <summary>Caches the DependencyProperty trace source.</summary>
    private static TraceSource? _dependencyPropertySource;

    /// <summary>Caches the Freezable trace source.</summary>
    private static TraceSource? _freezableSource;

    /// <summary>Caches the NameScope trace source.</summary>
    private static TraceSource? _nameScopeSource;

    /// <summary>Caches the RoutedEvent trace source.</summary>
    private static TraceSource? _routedEventSource;

    /// <summary>Caches the Animation trace source.</summary>
    private static TraceSource? _animationSource;

    /// <summary>Caches the DataBinding trace source.</summary>
    private static TraceSource? _dataBindingSource;

    /// <summary>Caches the Documents trace source.</summary>
    private static TraceSource? _documentsSource;

    /// <summary>Caches the ResourceDictionary trace source.</summary>
    private static TraceSource? _resourceDictionarySource;

    /// <summary>Caches the Markup trace source.</summary>
    private static TraceSource? _markupSource;

    /// <summary>Caches the HwndHost trace source.</summary>
    private static TraceSource? _hwndHostSource;

    /// <summary>Caches the Shell trace source.</summary>
    private static TraceSource? _shellSource;

    /// <summary>Gets the trace source for DependencyProperty.</summary>
#nullable disable annotations
    public static TraceSource DependencyPropertySource => GetOrCreate(ref _dependencyPropertySource, "System.Windows.DependencyProperty");
#nullable restore annotations

    /// <summary>Gets the trace source for Freezable.</summary>
#nullable disable annotations
    public static TraceSource FreezableSource => GetOrCreate(ref _freezableSource, "System.Windows.Freezable");
#nullable restore annotations

    /// <summary>Gets the trace source for NameScope.</summary>
#nullable disable annotations
    public static TraceSource NameScopeSource => GetOrCreate(ref _nameScopeSource, "System.Windows.NameScope");
#nullable restore annotations

    /// <summary>Gets the trace source for RoutedEvent.</summary>
#nullable disable annotations
    public static TraceSource RoutedEventSource => GetOrCreate(ref _routedEventSource, "System.Windows.RoutedEvent");
#nullable restore annotations

    /// <summary>Gets the trace source for Animation.</summary>
#nullable disable annotations
    public static TraceSource AnimationSource => GetOrCreate(ref _animationSource, "System.Windows.Media.Animation");
#nullable restore annotations

    /// <summary>Gets the trace source for DataBinding.</summary>
#nullable disable annotations
    public static TraceSource DataBindingSource => GetOrCreate(ref _dataBindingSource, "System.Windows.Data");
#nullable restore annotations

    /// <summary>Gets the trace source for Documents.</summary>
#nullable disable annotations
    public static TraceSource DocumentsSource => GetOrCreate(ref _documentsSource, "System.Windows.Documents");
#nullable restore annotations

    /// <summary>Gets the trace source for ResourceDictionary.</summary>
#nullable disable annotations
    public static TraceSource ResourceDictionarySource => GetOrCreate(ref _resourceDictionarySource, "System.Windows.ResourceDictionary");
#nullable restore annotations

    /// <summary>Gets the trace source for Markup.</summary>
#nullable disable annotations
    public static TraceSource MarkupSource => GetOrCreate(ref _markupSource, "System.Windows.Markup");
#nullable restore annotations

    /// <summary>Gets the trace source for HwndHost.</summary>
#nullable disable annotations
    public static TraceSource HwndHostSource => GetOrCreate(ref _hwndHostSource, "System.Windows.Interop.HwndHost");
#nullable restore annotations

    /// <summary>Gets the trace source for Shell.</summary>
#nullable disable annotations
    public static TraceSource ShellSource => GetOrCreate(ref _shellSource, "System.Windows.Shell");
#nullable restore annotations

    /// <summary>Returns the cached trace source, creating it on first use.</summary>
    /// <param name="source">The cache slot for the trace source.</param>
    /// <param name="sourceName">The trace source name.</param>
    /// <returns>The cached or newly created trace source.</returns>
    private static TraceSource GetOrCreate(ref TraceSource? source, string sourceName)
    {
        source ??= CreateTraceSource(sourceName);
        return source;
    }
}
