// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Describes a change of the presentation source that presents an element.</summary>
public sealed class SourceChangedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="SourceChangedEventArgs"/> class.</summary>
    /// <param name="oldSource">The previous presentation source.</param>
    /// <param name="newSource">The new presentation source.</param>
    public SourceChangedEventArgs(PresentationSource oldSource, PresentationSource newSource)
        : this(oldSource, newSource, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SourceChangedEventArgs"/> class.</summary>
    /// <param name="oldSource">The previous presentation source.</param>
    /// <param name="newSource">The new presentation source.</param>
    /// <param name="element">The element whose source changed.</param>
    /// <param name="oldParent">The element's previous parent.</param>
    public SourceChangedEventArgs(PresentationSource oldSource, PresentationSource newSource, IInputElement element, IInputElement oldParent)
    {
        OldSource = oldSource;
        NewSource = newSource;
        Element = element;
        OldParent = oldParent;
    }

    /// <summary>Gets the element whose source changed.</summary>
    public IInputElement Element { get; }

    /// <summary>Gets the new presentation source.</summary>
    public PresentationSource NewSource { get; }

    /// <summary>Gets the element's previous parent.</summary>
    public IInputElement OldParent { get; }

    /// <summary>Gets the previous presentation source.</summary>
    public PresentationSource OldSource { get; }

    /// <summary>Invokes a <see cref="SourceChangedEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="SourceChangedEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (SourceChangedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles a presentation source change.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The source change event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF SourceChangedEventHandler delegate name.")]
public delegate void SourceChangedEventHandler(object sender, SourceChangedEventArgs e);

#nullable restore annotations
