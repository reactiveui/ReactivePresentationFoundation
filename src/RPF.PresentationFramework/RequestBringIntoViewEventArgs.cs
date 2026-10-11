// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data for a request to bring an object into view.</summary>
public class RequestBringIntoViewEventArgs : RoutedEventArgs
{
    /// <summary>Stores the object to bring into view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    private DependencyObject _target;

    /// <summary>Stores the region in the object's coordinate space.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1169", Justification = "Preserves the canonical mutable private field used by parity checks.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "Preserves the canonical WPF private field name _rcTarget used by parity checks.")]
    private Rect _rcTarget;

    /// <summary>Initializes a new instance of the <see cref="RequestBringIntoViewEventArgs"/> class.</summary>
    /// <param name="target">The object to bring into view.</param>
    /// <param name="targetRect">The region to bring into view.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit payload getter metadata.")]
    internal RequestBringIntoViewEventArgs(DependencyObject target, Rect targetRect)
    {
        _target = target;
        _rcTarget = targetRect;
    }

    /// <summary>Gets the object to bring into view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public DependencyObject TargetObject => _target;

    /// <summary>Gets the region in the object's coordinate space to bring into view.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getters preserve canonical metadata without compiler-generated accessor attributes.")]
    public Rect TargetRect => _rcTarget;

    /// <summary>Invokes the request handler.</summary>
    /// <param name="genericHandler">The handler delegate.</param>
    /// <param name="genericTarget">The event sender.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (RequestBringIntoViewEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}
