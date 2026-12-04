// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>Holds the stylus plug-ins that are attached to an element.</summary>
public sealed class StylusPlugInCollection : Collection<StylusPlugIn>
{
    /// <summary>Initializes a new instance of the <see cref="StylusPlugInCollection"/> class.</summary>
    /// <param name="element">The element that owns the collection.</param>
    internal StylusPlugInCollection(UIElement element) => Element = element;

    /// <summary>Gets whether the collection receives stylus input, which requires that a host reports pen or touch input.</summary>
    internal static bool IsActiveForInput => StylusInputRegistry.IsActive;

    /// <summary>Gets the element that owns the collection.</summary>
    internal UIElement Element { get; }

    /// <summary>Inserts a plug-in into the collection.</summary>
    /// <param name="index">The index to insert at.</param>
    /// <param name="item">The plug-in to insert.</param>
    protected override void InsertItem(int index, StylusPlugIn item)
    {
        Element.VerifyAccess();
        Validate(item);
        var first = Count == 0;
        base.InsertItem(index, item);
        if (first)
        {
            StylusPlugInRegistry.Register(this);
        }

        item.Added(this);
    }

    /// <summary>Removes every plug-in from the collection.</summary>
    protected override void ClearItems()
    {
        Element.VerifyAccess();
        while (Count > 0)
        {
            RemoveItem(0);
        }
    }

    /// <summary>Removes the plug-in at an index.</summary>
    /// <param name="index">The index to remove.</param>
    protected override void RemoveItem(int index)
    {
        Element.VerifyAccess();
        var removed = this[index];
        base.RemoveItem(index);
        if (Count == 0)
        {
            StylusPlugInRegistry.Unregister(this);
        }

        removed.Removed();
    }

    /// <summary>Replaces the plug-in at an index.</summary>
    /// <param name="index">The index to replace.</param>
    /// <param name="item">The replacement plug-in.</param>
    protected override void SetItem(int index, StylusPlugIn item)
    {
        Element.VerifyAccess();
        Validate(item);
        var original = this[index];
        base.SetItem(index, item);
        original.Removed();
        item.Added(this);
    }

    /// <summary>Validates a plug-in before it joins the collection.</summary>
    /// <param name="item">The plug-in to check.</param>
    private void Validate(StylusPlugIn item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!Contains(item))
        {
            return;
        }

        throw new ArgumentException("The plug-in is already in the collection.", nameof(item));
    }
}

#nullable restore annotations
