// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains a physical nested text shell while its split initialization is published.</summary>
public partial class Run
{
    /// <summary>Owns this shell's characters independently of its effective Text property cache.</summary>
    private string _physicalText = string.Empty;

    /// <summary>Retains the empty effective value while initialization edits the physical shell.</summary>
    private bool _isInitializingEditingShell;

    /// <summary>Gets the physical child retained until the split is lifted into a sibling.</summary>
    internal Run? EditingSplitChild { get; private set; }

    /// <summary>Gets the prefix length preceding the physical child.</summary>
    internal int EditingSplitOffset { get; private set; }

    /// <summary>Gets the text physically owned by this shell, excluding a nested trailing shell.</summary>
    internal string PhysicalText => _physicalText;

    /// <summary>Reads all physical characters, including a retained trailing shell, without materializing Text.</summary>
    /// <returns>The current physical content of the complete shell.</returns>
    internal string GetPhysicalTextContent() => EditingSplitChild is { } child
        ? string.Concat(_physicalText, child.GetPhysicalTextContent())
        : _physicalText;

    /// <summary>Attaches the trailing shell inside its original Run before publishing text initialization.</summary>
    /// <param name="child">The new trailing shell.</param>
    /// <param name="offset">The retained prefix length.</param>
    internal void BeginEditingSplit(Run child, int offset)
    {
        var retained = EditingSplitChild;
        EditingSplitChild = child;
        EditingSplitOffset = offset;
        child._physicalText = _physicalText[offset..];
        if (retained is not null)
        {
            child.AttachClonedPhysicalChild(retained);
        }

        _physicalText = _physicalText[..offset];
        if (!HasCoercedValueModifier(TextProperty) && !HasLocalExpression(TextProperty))
        {
            InstallDeferredCurrentValueRequest(TextProperty, GetPhysicalTextContent);
        }

        child.CaptureEditingInheritance();
        _ = child.SetContainerParentWithoutNotification(this);
        child.PublishEditingInheritance();
    }

    /// <summary>Removes the physical child immediately before it becomes a sibling.</summary>
    internal void EndEditingSplit() => EditingSplitChild = null;

    /// <summary>Attaches an existing physical child without replaying an editing mutation.</summary>
    /// <param name="child">The retained or cloned trailing shell.</param>
    internal void AttachClonedPhysicalChild(Run child)
    {
        EditingSplitChild = child;
        EditingSplitOffset = _physicalText.Length;
        _ = child.SetContainerParentWithoutNotification(this);
    }

    /// <summary>Publishes initial shell text without applying a second text-edit journal.</summary>
    /// <param name="observerPrevious">The typed value captured before a hosted split.</param>
    /// <param name="preserveObserverHistory">Whether the caller supplied pre-split observer history.</param>
    internal void InitializeEditingText(object? observerPrevious = null, bool preserveObserverHistory = false)
    {
        var mutation = _physicalMutation;
        _physicalMutation = new(0, 0, _physicalText.Length);
        try
        {
            CompleteEditingInitialization();
            var previous = CaptureDeferredCurrentValue(TextProperty);
            var history = preserveObserverHistory ? observerPrevious : CapturePhysicalObserverPrevious(TextProperty, previous, GetPhysicalTextContent);
            PublishPhysicalCurrentValueWithHistory(TextProperty, previous, _physicalText, GetPhysicalTextContent, TextProperty.GetMetadata(typeof(Run)).CoerceValueCallback!, history);
        }
        finally
        {
            _physicalMutation = mutation;
        }
    }

    /// <summary>Publishes the surviving characters while retaining native empty-prefix deferred cache behavior.</summary>
    /// <param name="observerPrevious">The typed value captured before a hosted split.</param>
    /// <param name="preserveObserverHistory">Whether the caller supplied pre-split observer history.</param>
    internal void InitializeSurvivingEditingText(object? observerPrevious = null, bool preserveObserverHistory = false)
    {
        if (_physicalText.Length == 0)
        {
            return;
        }

        InitializeEditingText(observerPrevious, preserveObserverHistory);
    }

    /// <summary>Attaches a copied empty sibling while initialization keeps effective and physical text independent.</summary>
    /// <param name="inlines">The original run's containing collection.</param>
    /// <param name="index">The position immediately after the original run.</param>
    internal void InsertEmptyEditingSibling(InlineCollection inlines, int index)
    {
        var mutation = _physicalMutation;
        var initializing = _isInitializingEditingShell;
        _physicalText = string.Empty;
        _physicalMutation = new(0, 0, 0);
        _isInitializingEditingShell = true;
        try
        {
            inlines.Insert(index, this);
        }
        finally
        {
            _physicalMutation = mutation;
            _isInitializingEditingShell = initializing;
        }
    }

    /// <summary>Initializes the nested shell before accepting its physical text as an effective value.</summary>
    private void CompleteEditingInitialization()
    {
        var previous = _isInitializingEditingShell;
        _isInitializingEditingShell = true;
        try
        {
            CompleteInitialization();
        }
        finally
        {
            _isInitializingEditingShell = previous;
        }
    }
}
