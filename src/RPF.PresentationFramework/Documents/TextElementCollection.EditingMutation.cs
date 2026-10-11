// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Commits a split shell and its existing inline children as one ownership change.</summary>
public partial class TextElementCollection<TextElementType>
    where TextElementType : TextElement
{
    /// <summary>Attaches the surviving trailing text before publishing the original run's truncation.</summary>
    /// <param name="index">The position immediately after the original run.</param>
    /// <param name="shell">The detached trailing run.</param>
    /// <param name="original">The original run.</param>
    /// <param name="observerPrevious">The typed value captured before a hosted split.</param>
    /// <param name="preserveObserverHistory">Whether the caller supplied pre-split observer history.</param>
    internal void InsertSplitRun(int index, TextElementType shell, Run original, object? observerPrevious = null, bool preserveObserverHistory = false)
    {
        if (shell is not Run after || !ReferenceEquals(original.EditingSplitChild, after))
        {
            throw new ArgumentException(original.GetTextContainer().TextBlock is not null
                ? "'start' and 'end' are not scoped by the same text element."
                : "The split text positions are not in the same document.");
        }

        VerifyEditingSplitOwner(original, after);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        if (!ReferenceEquals(this[index - 1], original) ||
            !ReferenceEquals(original.Parent, _owner))
        {
            throw new InvalidOperationException("A run split requires its original sibling.");
        }

        var document = original.RootDocument;
        var container = original.GetTextContainer();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document?.BeginMutation();
        try
        {
            original.CaptureEditingInheritance();

            // Temporary logical swaps publish editing inheritance while retaining physical ownership.
            _ = original.SetParentWithoutNotification(null);
            original.PublishEditingInheritance();
            PrepareSplitRunEdges(document, container, original, after);
            Items.Insert(index, shell);
            original.EndEditingSplit();
            var afterChange = after.SetContainerParentWithoutNotification(_owner);
            after.PublishEditingInheritance();
            _ = original.SetParentWithoutNotification(_owner);
            original.PublishEditingInheritance();
            try
            {
                original.InitializeSurvivingEditingText(observerPrevious, preserveObserverHistory);
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            PublishEditingParentChange(after, afterChange, ref failure);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                FinishChange(document);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Attaches a split sibling and transfers the trailing children before publishing ownership.</summary>
    /// <param name="index">The position immediately after the original sibling.</param>
    /// <param name="shell">The detached, empty split sibling.</param>
    /// <param name="source">The original sibling's inline collection.</param>
    /// <param name="sourceIndex">The first inline to transfer.</param>
    /// <param name="target">The split sibling's empty inline collection.</param>
    internal void InsertSplitShell(int index, TextElementType shell, InlineCollection source, int sourceIndex, InlineCollection target)
    {
        var children = ValidateEditingSplit(index, shell, source, sourceIndex, target);
        var document = (_owner as TextElement)?.RootDocument;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document?.BeginMutation();
        try
        {
            var changes = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[children.Length];

            // These backing-list changes deliberately bypass the ordinary collection callbacks.
            Items.Insert(index, shell);
            for (var childIndex = source.Count - 1; childIndex >= sourceIndex; childIndex--)
            {
                source.Items.RemoveAt(childIndex);
            }

            foreach (var child in children)
            {
                target.Items.Add(child);
            }

            var shellChange = shell.SetContainerParentWithoutNotification(_owner);
            for (var childIndex = 0; childIndex < children.Length; childIndex++)
            {
                changes[childIndex] = children[childIndex].SetContainerParentWithoutNotification(shell);
            }

            PublishEditingParentChange(shell, shellChange, ref failure);
            for (var childIndex = 0; childIndex < children.Length; childIndex++)
            {
                PublishEditingParentChange(children[childIndex], changes[childIndex], ref failure);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                FinishChange(document);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Initializes a split span while it still belongs to its original span.</summary>
    /// <param name="original">The existing span to divide.</param>
    /// <param name="after">The new trailing span.</param>
    /// <param name="sourceIndex">The first child to move to the trailing span.</param>
    /// <returns>The trailing span's final sibling index.</returns>
    internal int InsertSplitSpan(Span original, Span after, int sourceIndex)
    {
        if (after is not TextElementType shell)
        {
            throw new InvalidOperationException("A span split requires an inline collection.");
        }

        var source = original.Inlines;
        var target = after.Inlines;
        var initialIndex = IndexOf((TextElementType)(TextElement)original) + 1;
        var children = ValidateEditingSplit(initialIndex, shell, source, sourceIndex, target);
        var document = original.RootDocument ?? throw new InvalidOperationException("The span has no document.");
        var result = initialIndex;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document.BeginMutation();
        try
        {
            var changes = PrepareNestedSplitSpan(original, after, source, sourceIndex, target, children);
            result = LiftSplitSpan(original, after, shell, source, children, changes);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                FinishChange(document);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
        return result;
    }

    /// <summary>Journals the final shell edges in their owning text container.</summary>
    /// <param name="document">The optional document host.</param>
    /// <param name="container">The owning text container.</param>
    /// <param name="original">The surviving prefix.</param>
    /// <param name="after">The trailing shell.</param>
    private static void PrepareSplitRunEdges(FlowDocument? document, TextContainer container, Run original, Run after)
    {
        if (document is not null)
        {
            document.PrepareRunSplitEdges(original, after);
        }
        else
        {
            container.PrepareRunSplitEdges(original, after);
        }
    }

    /// <summary>Nests the trailing shell and its children before initialization.</summary>
    /// <param name="original">The original span.</param>
    /// <param name="after">The new shell.</param>
    /// <param name="source">The original child collection.</param>
    /// <param name="sourceIndex">The first child to move.</param>
    /// <param name="target">The shell child collection.</param>
    /// <param name="children">The captured trailing children.</param>
    /// <returns>The immutable child transitions retained across shell initialization.</returns>
    private static (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[] PrepareNestedSplitSpan(
        Span original,
        Span after,
        InlineCollection source,
        int sourceIndex,
        InlineCollection target,
        Inline[] children)
    {
        for (var index = source.Count - 1; index >= sourceIndex; index--)
        {
            source.Items.RemoveAt(index);
        }

        source.Items.Add(after);
        var afterChange = after.SetContainerParentWithoutNotification(original);
        var changes = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[children.Length];
        for (var childIndex = 0; childIndex < children.Length; childIndex++)
        {
            var child = children[childIndex];
            target.Items.Add(child);
            changes[childIndex] = child.SetContainerParentWithoutNotification(after);
        }

        // A throwing initialization retains this intermediate physical tree.
        after.PublishParentChange(afterChange);
        return changes;
    }

    /// <summary>Finishes a removed original's physical split before rejecting the disconnected insertion position.</summary>
    /// <param name="original">The original prefix owner.</param>
    /// <param name="after">The trailing shell.</param>
    private static void VerifyEditingSplitOwner(Run original, Run after)
    {
        if (original.Parent is not null)
        {
            return;
        }

        original.EndEditingSplit();
        _ = after.SetContainerParentWithoutNotification(null);
        original.InitializeSurvivingEditingText();
        throw new ArgumentException("The split text position is not in the original document.");
    }

    /// <summary>Gets the actual collection belonging to a supported split owner.</summary>
    /// <param name="owner">The collection owner.</param>
    /// <returns>The owner's actual block or inline collection.</returns>
    private static object? GetEditingCollection(DependencyObject owner) => owner switch
    {
        FlowDocument document => document.Blocks,
        Section section => section.Blocks,
        ListItem item => item.Blocks,
        TableCell cell => cell.Blocks,
        AnchoredBlock anchored => anchored.Blocks,
        Paragraph paragraph => paragraph.Inlines,
        Span span => span.Inlines,
        TextBlock block => block.Inlines,
        _ => null,
    };

    /// <summary>Attempts every ownership callback while preserving the earliest failure.</summary>
    /// <param name="element">The element whose final parent has been committed.</param>
    /// <param name="change">The immutable transition retained across intervening callbacks.</param>
    /// <param name="failure">The first publication failure, if any.</param>
    private static void PublishEditingParentChange(
        TextElement element,
        (DependencyObject? OldParent, DependencyObject? Parent, ulong Version) change,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            element.PublishParentChange(change);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Lifts the initialized shell while respecting callback mutations.</summary>
    /// <param name="original">The original span.</param>
    /// <param name="after">The initialized shell.</param>
    /// <param name="shell">The shell in this collection's element type.</param>
    /// <param name="source">The original child collection.</param>
    /// <param name="children">The original trailing children.</param>
    /// <param name="changes">The child transitions captured before initialization callbacks.</param>
    /// <returns>The shell's new sibling index.</returns>
    private int LiftSplitSpan(
        Span original,
        Span after,
        TextElementType shell,
        InlineCollection source,
        Inline[] children,
        (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[] changes)
    {
        if (!ReferenceEquals(after.Parent, original) || !ReferenceEquals(original.Parent, _owner) ||
            source.IndexOf(after) < 0 || IndexOf((TextElementType)(TextElement)original) < 0)
        {
            throw new ArgumentException("'startPosition' and 'endPosition' TextPointers are not in the same document.");
        }

        _ = source.Items.Remove(after);
        var index = IndexOf((TextElementType)(TextElement)original) + 1;
        Items.Insert(index, shell);
        var afterChange = after.SetContainerParentWithoutNotification(_owner);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        PublishEditingParentChange(after, afterChange, ref failure);
        for (var childIndex = 0; childIndex < children.Length; childIndex++)
        {
            var child = children[childIndex];
            if (ReferenceEquals(child.Parent, after))
            {
                PublishEditingParentChange(child, changes[childIndex], ref failure);
            }
        }

        failure?.Throw();
        return index;
    }

    /// <summary>Checks physical collection identity independently of an owner's public collection views.</summary>
    /// <param name="owner">The proposed owner.</param>
    /// <returns>Whether this collection exposes the owner's physical content.</returns>
    private bool IsEditingCollection(DependencyObject owner) =>
        GetEditingCollection(owner) is TextElementCollection<TextElementType> collection &&
        ReferenceEquals(collection._items, _items);

    /// <summary>Checks the complete proposed split before changing any backing list or logical owner.</summary>
    /// <param name="index">The shell insertion index.</param>
    /// <param name="shell">The detached split sibling.</param>
    /// <param name="source">The original inline collection.</param>
    /// <param name="sourceIndex">The first inline to transfer.</param>
    /// <param name="target">The empty destination inline collection.</param>
    /// <returns>The existing children whose ownership will change.</returns>
    private Inline[] ValidateEditingSplit(int index, TextElementType shell, InlineCollection source, int sourceIndex, InlineCollection target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        Validate(shell);
        source._owner.VerifyAccess();
        target._owner.VerifyAccess();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        ArgumentOutOfRangeException.ThrowIfNegative(sourceIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sourceIndex, source.Count);
        var original = ValidateEditingSplitOwners(index, shell, source, target);

        var document = (_owner as TextElement)?.RootDocument;
        if (!ReferenceEquals(original.RootDocument, document) || shell.RootDocument is not null)
        {
            throw new InvalidOperationException("Split content must remain in its original document.");
        }

        var children = new Inline[source.Count - sourceIndex];
        for (var childIndex = 0; childIndex < source.Count; childIndex++)
        {
            var child = source[childIndex];
            child.VerifyAccess();
            if (!ReferenceEquals(child.Parent, original))
            {
                throw new InvalidOperationException("The source inline collection has inconsistent ownership.");
            }

            HyperlinkSchema.ValidateChild(original, child);
            if (childIndex < sourceIndex)
            {
                continue;
            }

            ValidateEditingReparent(shell, child);
            children[childIndex - sourceIndex] = child;
        }

        return children;
    }

    /// <summary>Verifies that all collections belong to the exact siblings being split.</summary>
    /// <param name="index">The split shell's insertion index.</param>
    /// <param name="shell">The new sibling.</param>
    /// <param name="source">The existing sibling's inline collection.</param>
    /// <param name="target">The shell's empty inline collection.</param>
    /// <returns>The original sibling.</returns>
    private TextElement ValidateEditingSplitOwners(int index, TextElementType shell, InlineCollection source, InlineCollection target)
    {
        if (!IsEditingCollection(_owner) ||
            !ReferenceEquals(this[index - 1], source._owner) ||
            source._owner is not TextElement original ||
            !ReferenceEquals(original.Parent, _owner) ||
            !source.IsEditingCollection(original))
        {
            throw new InvalidOperationException("A split requires the original sibling's inline collection.");
        }

        if (!ReferenceEquals(target._owner, shell) ||
            !target.IsEditingCollection(shell) ||
            ReferenceEquals(source.Items, target.Items) || target.Count != 0)
        {
            throw new InvalidOperationException("A split requires a detached, empty split sibling.");
        }

        return original;
    }

    /// <summary>Checks each child's cycles and schema against both its final parent and final ancestors.</summary>
    /// <param name="shell">The proposed new parent.</param>
    /// <param name="child">The child being transferred.</param>
    private void ValidateEditingReparent(TextElementType shell, Inline child)
    {
        if (ReferenceEquals(shell, child))
        {
            throw new InvalidOperationException("Document ownership cannot contain a cycle.");
        }

        for (DependencyObject? ancestor = _owner; ancestor is not null; ancestor = LogicalTreeHelper.GetParent(ancestor))
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("Document ownership cannot contain a cycle.");
            }
        }

        HyperlinkSchema.ValidateChild(shell, child);
        HyperlinkSchema.ValidateChild(_owner, child);
    }
}
