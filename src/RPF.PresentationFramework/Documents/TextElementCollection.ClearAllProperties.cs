// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Coalesces inline owners while preserving connected character positions.</summary>
public partial class TextElementCollection<TextElementType>
    where TextElementType : TextElement
{
    /// <summary>The error reported when a callback changes a hosted editing owner.</summary>
    private const string HostedOwnerChangedMessage = "TextPointer is not in the TextTree associated with this object.";

    /// <summary>Expands a hosted run around its adjacent sibling and removes the enclosed shell.</summary>
    /// <param name="index">The surviving run's index.</param>
    internal void MergeTextBlockRuns(int index)
    {
        var first = (Run)(TextElement)this[index];
        var second = (Run)(TextElement)this[index + 1];
        var container = first.GetTextContainer();
        Run bare = new() { IsHostedEditingShellExtracted = true };
        container.PrepareHostedRunTransfer(first, bare, extracting: true);
        first.TransferHostedTextTo(bare);
        Items[index] = (TextElementType)(TextElement)bare;
        _ = bare.SetContainerParentWithoutNotification(_owner);
        _ = first.SetContainerParentWithoutNotification(null);
        container.Invalidate();
        container.SynchronizePointers();
        PublishHostedShellChange();

        var currentIndex = VerifyHostedSiblingOwners(container, first, second, bare);
        container.PrepareHostedRunTransfer(bare, first, extracting: false);
        bare.TransferHostedTextTo(first);
        Items[currentIndex] = (TextElementType)(TextElement)first;
        Items.RemoveAt(currentIndex + 1);
        _ = first.SetContainerParentWithoutNotification(_owner);
        _ = first.SetParentWithoutNotification(null);
        first.AttachClonedPhysicalChild(second);
        _ = second.SetParentWithoutNotification(_owner);
        _ = bare.SetContainerParentWithoutNotification(null);
        container.Invalidate();
        container.SynchronizePointers();
        PublishHostedShellChange();

        VerifyHostedNestedOwners(container, first, second);
        _ = first.SetParentWithoutNotification(_owner);
        _ = second.SetParentWithoutNotification(first);
        first.PublishHostedMergedText();

        VerifyHostedNestedOwners(container, first, second);
        container.PrepareHostedRunMerge(first, second);
        first.CommitHostedMergedText(second);
        var secondChange = second.SetContainerParentWithoutNotification(null);
        container.Invalidate();
        container.SynchronizePointers();
        second.PublishParentChange(secondChange);
        PublishHostedShellChange();
    }

    /// <summary>Transfers adjoining run text into its surviving first owner.</summary>
    /// <param name="index">The index value.</param>
    internal void MergeResetRuns(int index)
    {
        var first = (Run)(TextElement)this[index];
        var second = (Run)(TextElement)this[index + 1];
        var document = first.RootDocument ?? throw new InvalidOperationException("The run has no document.");
        document.PrepareResetRunMerge(first, second);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document.BeginMutation();
        try
        {
            Items.RemoveAt(index + 1);
            var secondChange = second.SetContainerParentWithoutNotification(null);
            first.MergeResetText(second);
            PublishEditingParentChange(second, secondChange, ref failure);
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

    /// <summary>Rejects overwriting a detached shell that a content callback has reused or edited.</summary>
    /// <param name="first">The detached original element.</param>
    private static void VerifyDetachedHostedShell(Run first)
    {
        if (first.PhysicalParent is null && first.PhysicalText.Length == 0 && first.EditingSplitChild is null)
        {
            return;
        }

        throw new ArgumentException(HostedOwnerChangedMessage);
    }

    /// <summary>Publishes the committed opening and closing tag changes of one hosted shell.</summary>
    private void PublishHostedShellChange()
    {
        TextElement.NotifyTextBlockChanged(_owner, true);
        TextElement.NotifyTextBlockChanged(_owner, true);
    }

    /// <summary>Resolves original siblings again after a hosted extraction callback.</summary>
    /// <param name="container">The original physical text container.</param>
    /// <param name="first">The extracted surviving shell.</param>
    /// <param name="second">The adjacent physical owner to enclose.</param>
    /// <param name="bare">The independent bare-text owner retained by the host.</param>
    /// <returns>The current exact sibling index.</returns>
    private int VerifyHostedSiblingOwners(TextContainer container, Run first, Run second, Run bare)
    {
        VerifyDetachedHostedShell(first);
        var index = Items.IndexOf((TextElementType)(TextElement)bare);
        if (index < 0 || index + 1 >= Items.Count || !ReferenceEquals(Items[index + 1], second) ||
            !ReferenceEquals(bare.PhysicalParent, _owner) || !ReferenceEquals(second.PhysicalParent, _owner) ||
            !ReferenceEquals(bare.GetTextContainer(), container) || !bare.IsHostedEditingShellExtracted)
        {
            throw new ArgumentException(HostedOwnerChangedMessage);
        }

        return index;
    }

    /// <summary>Rejects a callback that has replaced either physical owner of a pending merge.</summary>
    /// <param name="container">The original physical text container.</param>
    /// <param name="first">The enclosing surviving shell.</param>
    /// <param name="second">Its exact retained physical child.</param>
    private void VerifyHostedNestedOwners(TextContainer container, Run first, Run second)
    {
        if (Items.Contains((TextElementType)(TextElement)first) &&
            ReferenceEquals(first.PhysicalParent, _owner) && ReferenceEquals(second.PhysicalParent, first) &&
            ReferenceEquals(first.GetTextContainer(), container) && ReferenceEquals(first.EditingSplitChild, second) &&
            !first.IsHostedEditingShellExtracted)
        {
            return;
        }

        throw new ArgumentException(HostedOwnerChangedMessage);
    }
}
