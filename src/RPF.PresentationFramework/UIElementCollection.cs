// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections;
using System.Windows.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Maintains visual child slots and their optional logical parent.</summary>
public class UIElementCollection : IList
{
    /// <summary>Retains the actual native slot and enumeration authority.</summary>
    private readonly VisualCollection _visualChildren;

    /// <summary>Retains physical ownership and layout invalidation.</summary>
    private readonly UIElement _visualParent;

    /// <summary>Retains the optional independent logical owner.</summary>
    private readonly FrameworkElement _logicalParent;

    /// <summary>Initializes a new instance of the <see cref="UIElementCollection"/> class.</summary>
    /// <param name="visualParent">The parent of the visual children.</param>
    /// <param name="logicalParent">The optional parent of the logical children.</param>
    public UIElementCollection(UIElement visualParent, FrameworkElement logicalParent)
    {
        if (visualParent is null)
        {
            throw new ArgumentNullException($"'visualParent' must be provided when instantiating '{GetType()}'.");
        }

        _visualChildren = new(visualParent);
        _visualParent = visualParent;
        _logicalParent = logicalParent;
    }

    /// <summary>Gets the number of visual slots.</summary>
    public virtual int Count => _visualChildren.Count;

    /// <summary>Gets whether collection access is synchronized.</summary>
    public virtual bool IsSynchronized => _visualChildren.IsSynchronized;

    /// <summary>Gets the underlying visual collection synchronization identity.</summary>
    public virtual object SyncRoot => _visualChildren.SyncRoot;

    /// <summary>Gets or sets the allocated number of slots.</summary>
    public virtual int Capacity
    {
        get => _visualChildren.Capacity;
        set
        {
            VerifyWriteAccess();
            _visualChildren.Capacity = value;
        }
    }

    /// <summary>Gets the collection's independent logical owner.</summary>
    internal FrameworkElement LogicalParent => _logicalParent;

    /// <summary>Gets or sets an element at a visual slot.</summary>
    /// <param name="index">The slot index.</param>
    /// <returns>The element, or null for an empty visual slot.</returns>
    public virtual UIElement this[int index]
    {
        get => (_visualChildren[index] as UIElement)!;
        set
        {
            VerifyWriteAccess();
            ValidateElement(value);
            if (ReferenceEquals(_visualChildren[index], value))
            {
                return;
            }

            if (_visualChildren[index] is UIElement previous)
            {
                ClearLogicalParent(previous);
            }

            _visualChildren[index] = value;
            SetLogicalParent(value);
            _visualParent.InvalidateMeasure();
        }
    }

    bool IList.IsReadOnly => false;

    bool IList.IsFixedSize => false;

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Adds an element after assigning its logical parent.</summary>
    /// <param name="element">The element to add.</param>
    /// <returns>The visual insertion index.</returns>
    public virtual int Add(UIElement element)
    {
        VerifyWriteAccess();
        return AddInternal(element);
    }

    /// <summary>Determines whether the element belongs to this visual collection.</summary>
    /// <param name="element">The element to locate.</param>
    /// <returns>Whether the visual collection contains the element.</returns>
    public virtual bool Contains(UIElement element) => _visualChildren.Contains(element);

    /// <summary>Finds the element's visual slot.</summary>
    /// <param name="element">The element to locate.</param>
    /// <returns>The visual slot, or minus one.</returns>
    public virtual int IndexOf(UIElement element) => _visualChildren.IndexOf(element);

    /// <summary>Copies all visual slots to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination starting index.</param>
    public virtual void CopyTo(Array array, int index) => _visualChildren.CopyTo(array, index);

    /// <summary>Copies all visual slots to a typed array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination starting index.</param>
    public virtual void CopyTo(UIElement[] array, int index) => _visualChildren.CopyTo((Array)array, index);

    /// <summary>Inserts an element after assigning its logical parent.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="element">The element to insert.</param>
    public virtual void Insert(int index, UIElement element)
    {
        VerifyWriteAccess();
        InsertInternal(index, element);
    }

    /// <summary>Removes an element's visual and then logical parent.</summary>
    /// <param name="element">The element to remove.</param>
    public virtual void Remove(UIElement element)
    {
        VerifyWriteAccess();
        RemoveInternal(element);
    }

    /// <summary>Removes the visual slot and then the former element's logical parent.</summary>
    /// <param name="index">The slot to remove.</param>
    public virtual void RemoveAt(int index)
    {
        VerifyWriteAccess();
        RemoveAtInternal(index);
    }

    /// <summary>Clears visual ownership before clearing logical ownership.</summary>
    public virtual void Clear()
    {
        VerifyWriteAccess();
        ClearInternal();
    }

    /// <summary>Removes up to the requested number of visual slots before clearing logical parents.</summary>
    /// <param name="index">The first slot to remove.</param>
    /// <param name="count">The maximum number of slots to remove.</param>
    public virtual void RemoveRange(int index, int count)
    {
        VerifyWriteAccess();
        RemoveRangeInternal(index, count);
    }

    /// <summary>Creates the boxed native visual collection enumerator.</summary>
    /// <returns>The visual collection enumerator.</returns>
    public virtual IEnumerator GetEnumerator() => _visualChildren.GetEnumerator();

    /// <summary>Creates a stack-only typed view of the actual visual enumerator.</summary>
    /// <returns>The allocation-free layout cursor.</returns>
    internal LayoutEnumerator GetLayoutEnumerator() => new(_visualChildren.GetEnumerator());

    /// <summary>Adds an internally generated child without granting public mutation rights to callbacks.</summary>
    /// <param name="element">The child.</param>
    /// <returns>The actual visual insertion index.</returns>
    internal int AddInternal(UIElement element)
    {
        ValidateElement(element);
        SetLogicalParent(element);
        var index = _visualChildren.Add(element);
        _visualParent.InvalidateMeasure();
        return index;
    }

    /// <summary>Inserts an internally generated child through the ordinary ownership phases.</summary>
    /// <param name="index">The insertion position.</param>
    /// <param name="element">The child.</param>
    internal void InsertInternal(int index, UIElement element)
    {
        ValidateElement(element);
        SetLogicalParent(element);
        _visualChildren.Insert(index, element);
        _visualParent.InvalidateMeasure();
    }

    /// <summary>Reorders an attached generated child without changing its ownership.</summary>
    /// <param name="source">The existing index.</param>
    /// <param name="destination">The final index.</param>
    internal void MoveInternal(int source, int destination) => _visualChildren.MoveChild(source, destination);

    /// <summary>Removes an internally generated child's visual and logical ownership.</summary>
    /// <param name="element">The child.</param>
    internal void RemoveInternal(UIElement element)
    {
        _visualChildren.Remove(element);
        ClearLogicalParent(element);
        _visualParent.InvalidateMeasure();
    }

    /// <summary>Removes an internally generated slot before withdrawing its logical ownership.</summary>
    /// <param name="index">The slot.</param>
    internal void RemoveAtInternal(int index)
    {
        var element = _visualChildren[index] as UIElement;
        _visualChildren.RemoveAt(index);
        if (element is not null)
        {
            ClearLogicalParent(element);
        }

        _visualParent.InvalidateMeasure();
    }

    /// <summary>Clears internally generated visuals before their logical parents.</summary>
    internal void ClearInternal()
    {
        var count = _visualChildren.Count;
        if (count <= 0)
        {
            return;
        }

        var removed = new Visual[count];
        for (var index = 0; index < count; index++)
        {
            removed[index] = _visualChildren[index];
        }

        _visualChildren.Clear();
        ClearLogicalParents(removed);
        _visualParent.InvalidateMeasure();
    }

    /// <summary>Removes internally generated slots through the ordinary bounded range phases.</summary>
    /// <param name="index">The first slot.</param>
    /// <param name="count">The maximum slot count.</param>
    internal void RemoveRangeInternal(int index, int count)
    {
        var available = _visualChildren.Count - index;
        if (count > available)
        {
            count = available;
        }

        if (count <= 0)
        {
            return;
        }

        var removed = new Visual[count];
        for (var offset = 0; offset < count; offset++)
        {
            removed[offset] = _visualChildren[index + offset];
        }

        _visualChildren.RemoveRange(index, count);
        ClearLogicalParents(removed);
        _visualParent.InvalidateMeasure();
    }

    /// <summary>Assigns the optional logical parent.</summary>
    /// <param name="element">The element to parent.</param>
    protected void SetLogicalParent(UIElement element) => _logicalParent?.AddLogicalChild(element);

    /// <summary>Removes the optional logical parent.</summary>
    /// <param name="element">The element to unparent.</param>
    protected void ClearLogicalParent(UIElement element) => _logicalParent?.RemoveLogicalChild(element);

    int IList.Add(object value) => Add(Cast(value));

    bool IList.Contains(object value) => Contains((value as UIElement)!);

    int IList.IndexOf(object value) => IndexOf((value as UIElement)!);

    void IList.Insert(int index, object value) => Insert(index, Cast(value));

    void IList.Remove(object value) => Remove((value as UIElement)!);

    /// <summary>Validates the untyped argument before invoking the native typed entry point.</summary>
    /// <param name="value">The untyped child.</param>
    /// <returns>The actual UI element.</returns>
    private static UIElement Cast(object value)
    {
        if (value is null)
        {
            throw new ArgumentException("Cannot add null to a collection of type 'UIElementCollection'.");
        }

        return value as UIElement ?? throw new ArgumentException(
            $"Cannot add instance of type '{value.GetType().Name}' to a collection of type 'UIElementCollection'. Only items of type 'UIElement' are allowed.");
    }

    /// <summary>Preserves the native formatted null-child parameter identity.</summary>
    /// <param name="element">The proposed child.</param>
    private void ValidateElement(UIElement element)
    {
        if (element is not null)
        {
            return;
        }

        throw new ArgumentNullException($"Children of '{GetType()}' cannot be null. Object derived from UIElement expected.");
    }

    /// <summary>Withdraws logical parents only after successful visual removal.</summary>
    /// <param name="removed">The original selected visual slots.</param>
    private void ClearLogicalParents(Visual[] removed)
    {
        foreach (var visual in removed)
        {
            if (visual is UIElement element)
            {
                ClearLogicalParent(element);
            }
        }
    }

    /// <summary>Preserves the native Panel-backed write's owner-state access before argument validation.</summary>
    private void VerifyWriteAccess()
    {
        if (_visualParent is not Panel panel || !panel.IsDataBound)
        {
            return;
        }

        throw new InvalidOperationException(
            "Cannot explicitly modify Children collection of Panel used as ItemsPanel for ItemsControl. ItemsControl generates child elements for Panel.");
    }

    /// <summary>Wraps visual enumeration for allocation-free typed layout traversal.</summary>
    internal ref struct LayoutEnumerator
    {
        /// <summary>The actual native visual enumeration state.</summary>
        private VisualCollection.Enumerator _enumerator;

        /// <summary>Initializes a new instance of the <see cref="LayoutEnumerator"/> struct.</summary>
        /// <param name="enumerator">The underlying visual cursor.</param>
        internal LayoutEnumerator(VisualCollection.Enumerator enumerator) => _enumerator = enumerator;

        /// <summary>Gets the current UI element slot.</summary>
        internal readonly UIElement Current => (_enumerator.Current as UIElement)!;

        /// <summary>Advances the actual visual cursor.</summary>
        /// <returns>Whether another slot exists.</returns>
        internal bool MoveNext() => _enumerator.MoveNext();

        /// <summary>Releases the layout cursor's references after traversal.</summary>
        internal void Dispose() => _enumerator = default;
    }
}
