// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using LogicalChildChange = (
    System.Windows.FrameworkElement Element,
    System.Windows.DependencyObject? Parent,
    System.Windows.DependencyObject? OldParent,
    ulong OwnershipVersion,
    ulong ContextVersion,
    ulong VisualVersion);

namespace System.Windows.Documents;

/// <summary>Embeds a visual within inline text.</summary>
[Markup.ContentProperty(nameof(Child))]
[TextElementEditingBehavior(IsMergeable = false)]
public partial class InlineUIContainer : Inline
{
    /// <summary>Records single ownership even for a UIElement without framework parent storage.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<UIElement, InlineUIContainer> ChildOwners = new();

    /// <summary>Fences inherited child publications across callback-driven replacements.</summary>
    private ulong _childVersion;

    /// <summary>Stores the currently committed embedded visual.</summary>
    private UIElement? _child;

    /// <summary>Initializes a new instance of the <see cref="InlineUIContainer"/> class.</summary>
    public InlineUIContainer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InlineUIContainer"/> class.</summary>
    /// <param name="childUIElement">The child element.</param>
#nullable disable annotations
    public InlineUIContainer(UIElement childUIElement)
        : this(childUIElement, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InlineUIContainer"/> class at a document position.</summary>
    /// <param name="childUIElement">The optional embedded element.</param>
    /// <param name="insertionPosition">The optional insertion position.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2403", Justification = "The WPF constructor inserts at the requested document position before assigning Child.")]
    public InlineUIContainer(UIElement childUIElement, TextPointer insertionPosition)
    {
        var document = insertionPosition?.Document;
        document?.BeginChange();
        try
        {
            if (insertionPosition is not null)
            {
                insertionPosition.Document.InsertInline(insertionPosition, this);
            }

            Child = childUIElement;
        }
        finally
        {
            document?.EndChange();
        }
    }

#nullable restore annotations

#nullable disable annotations
    /// <summary>Gets or sets the embedded visual.</summary>
    public UIElement Child
    {
        get
        {
            VerifyAccess();
            return _child;
        }

        set
        {
            VerifyAccess();
            if (ReferenceEquals(_child, value))
            {
                return;
            }

            ValidateChildAttachment(value);
            CommitChildReplacement(value);
        }
    }
#nullable restore annotations

    /// <summary>Gets the child text elements, excluding the embedded visual.</summary>
    internal override IEnumerable<TextElement> Children => [];

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return Child is { } child ? new object[] { child }.GetEnumerator() : Array.Empty<object>().GetEnumerator();
        }
    }

    /// <inheritdoc/>
    /// <param name="property">The inherited identity.</param>
    internal override void RefreshInheritedProperty(DependencyProperty property)
    {
        var child = Child;
        var version = _childVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.RefreshInheritedProperty(property);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (IsFormattingProperty(property))
        {
            RefreshChildProperty(child, version, property, ref failure);
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    /// <param name="property">The inherited nonformatting identity.</param>
    internal override void RefreshContentContextChildren(DependencyProperty property)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RefreshChildProperty(Child, _childVersion, property, ref failure);
        failure?.Throw();
    }

    /// <inheritdoc/>
    protected override void RefreshOwnPresentation()
    {
        var version = _childVersion;
        if (Child is not FrameworkElement child)
        {
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            child.RefreshContentParentContext();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        RefreshChildProperty(child, version, FontFamilyProperty, ref failure);
        RefreshChildProperty(child, version, FontSizeProperty, ref failure);
        RefreshChildProperty(child, version, FontWeightProperty, ref failure);
        RefreshChildProperty(child, version, FontStyleProperty, ref failure);
        RefreshChildProperty(child, version, FontStretchProperty, ref failure);
        RefreshChildProperty(child, version, ForegroundProperty, ref failure);
        failure?.Throw();
    }

    /// <inheritdoc/>
    /// <param name="args">The committed inherited value.</param>
    /// <param name="state">The previous document mutation.</param>
    protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
    {
        var child = Child;
        var version = _childVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.EndPropertyChange(args, state);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (args.Property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
        {
            RefreshChildProperty(child, version, args.Property, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Refreshes only the still-owned captured child while retaining an earlier callback failure.</summary>
    /// <param name="child">The captured child.</param>
    /// <param name="version">The captured ownership revision.</param>
    /// <param name="property">The inherited identity.</param>
    /// <param name="failure">The first callback failure.</param>
    private void RefreshChildProperty(UIElement? child, ulong version, DependencyProperty property, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_childVersion != version || child is not FrameworkElement element || !ReferenceEquals(Child, child) || !ReferenceEquals(element.Parent, this))
        {
            return;
        }

        try
        {
            element.RefreshInheritedContentProperty(property);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Validates a proposed child before any ownership pointer changes.</summary>
    /// <param name="value">The proposed embedded visual.</param>
    private void ValidateChildAttachment(UIElement? value)
    {
        if (value is null)
        {
            return;
        }

        value.VerifyAccess();
        if (ChildOwners.TryGetValue(value, out var owner) && !ReferenceEquals(owner, this))
        {
            throw new InvalidOperationException("The embedded element already has an inline owner.");
        }

        if (value.ParentVisual is not null)
        {
            throw new InvalidOperationException("The embedded element already has a visual parent.");
        }

        FrameworkElement.PrepareLogicalChildAttachment(this, value);
        Visual.ValidateParentContextAttachment(this, value);
    }

    /// <summary>Commits replacement before publishing any ownership callbacks.</summary>
    /// <param name="value">The proposed embedded visual.</param>
    private void CommitChildReplacement(UIElement? value)
    {
        var previous = _child;
        _child = value;
        _childVersion = unchecked(_childVersion + 1);
        if (previous is not null)
        {
            _ = ChildOwners.Remove(previous);
        }

        if (value is not null)
        {
            ChildOwners.Add(value, this);
        }

        var previousIsland = _island;
        _island = null;
        var visuals = previousIsland?.CommitRootReplacement(null) ?? default;
        LogicalChildChange? removed = previous is null ? null : FrameworkElement.CommitLogicalChildDetachment(this, previous);
        var added = value is null ? null : FrameworkElement.CommitPreparedLogicalChildAttachment(this, value);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        FrameworkElement.PublishChildParentChanges(removed, visuals.Removed, ref failure);
        FrameworkElement.PublishChildParentChanges(added, visuals.Added, ref failure);
        CaptureFailure(RefreshOwnPresentation, ref failure);
        CaptureFailure(() => NotifyChanged(), ref failure);
        failure?.Throw();
    }
}
