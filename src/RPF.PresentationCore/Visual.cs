// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides visual behavior.</summary>
public class Visual : DependencyObject
{
    /// <summary>Stores the children.</summary>
    private readonly List<Visual> _children = [];

    /// <summary>Notifies subscribers when the invalidated changes.</summary>
    public event EventHandler? Invalidated;

    /// <summary>Gets the visual children.</summary>
    public IReadOnlyList<Visual> VisualChildren => _children;

    /// <summary>Gets the visual parent.</summary>
    public Visual? VisualParent { get; private set; }

    /// <summary>Gets the bounds.</summary>
    public Rect Bounds { get; protected set; }

    /// <summary>Performs the invalidate visual operation.</summary>
    public void InvalidateVisual()
    {
        VerifyAccess();
        Invalidated?.Invoke(this, EventArgs.Empty);
        VisualParent?.InvalidateVisual();
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name = "context">The context value.</param>
    public virtual void RenderDrawing(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
    }

    /// <summary>Performs the attach visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void AttachVisual(Visual child)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(child);
        child.VerifyAccess();
        if (child.VisualParent is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("A visual cannot contain itself.");
            }
        }

        _children.Add(child);
        child.VisualParent = this;
        child.OnVisualParentChanged();
        OnVisualChildrenChanged();
    }

    /// <summary>Performs the detach visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void DetachVisual(Visual child)
    {
        VerifyAccess();
        if (!_children.Remove(child))
        {
            return;
        }

        child.VisualParent = null;
        child.OnVisualParentChanged();
        OnVisualChildrenChanged();
    }

    /// <summary>Invalidates layout after children are attached or detached.</summary>
    protected virtual void OnVisualChildrenChanged()
    {
        if (VisualParent is not null)
        {
            Invalidated?.Invoke(this, EventArgs.Empty);
            VisualParent.OnVisualChildrenChanged();
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>Performs the on visual parent changed operation.</summary>
    protected virtual void OnVisualParentChanged()
    {
    }
}
