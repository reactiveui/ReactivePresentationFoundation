// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Commits physical ranges before publishing logical ownership in sibling order.</summary>
public partial class TextElementCollection<TextElementType>
    where TextElementType : TextElement
{
    /// <summary>Transfers a contiguous sibling range into a detached formatting element.</summary>
    /// <param name="index">The first sibling index.</param>
    /// <param name="count">The number of siblings.</param>
    /// <param name="wrapper">The detached destination element.</param>
    internal void WrapEditingRange(int index, int count, Span wrapper)
    {
        if (wrapper is not TextElementType shell)
        {
            throw new InvalidOperationException("An inline range requires an inline collection.");
        }

        Validate(shell);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Count - index);
        var children = CaptureRangeChildren(index, count);
        var document = (_owner as TextElement)?.RootDocument;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document?.BeginMutation();
        try
        {
            for (var childIndex = index + count - 1; childIndex >= index; childIndex--)
            {
                Items.RemoveAt(childIndex);
            }

            Items.Insert(index, shell);
            var wrapperChange = wrapper.SetContainerParentWithoutNotification(_owner);
            foreach (var child in children)
            {
                wrapper.Inlines.Items.Add(child);
            }

            wrapper.PublishParentChange(wrapperChange);
            foreach (var child in children)
            {
                child.CaptureEditingInheritance();

                // The temporary detach publishes editing inheritance before the final attachment.
                _ = child.SetParentWithoutNotification(null);
                child.PublishEditingInheritance();
                var childChange = child.SetContainerParentWithoutNotification(wrapper);
                child.PublishEditingInheritance();
                child.PublishParentChange(childChange);
            }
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
    }

    /// <summary>Removes a contained hyperlink shell while retaining its connected children.</summary>
    /// <param name="index">The shell's position.</param>
    internal void ExtractEditingSpan(int index)
    {
        var shell = (Span)(TextElement)this[index];
        var children = new Inline[shell.Inlines.Count];
        shell.Inlines.CopyTo(children, 0);
        foreach (var child in children)
        {
            child.PrepareRangeReparenting();
        }

        var document = (_owner as TextElement)?.RootDocument;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document?.BeginMutation();
        try
        {
            var changes = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[children.Length];
            shell.Inlines.Items.Clear();
            Items.RemoveAt(index);
            for (var childIndex = 0; childIndex < children.Length; childIndex++)
            {
                var child = children[childIndex];
                Items.Insert(index, (TextElementType)(TextElement)child);
                index++;
                changes[childIndex] = child.SetContainerParentWithoutNotification(_owner);
            }

            var shellChange = shell.SetContainerParentWithoutNotification(null);
            PublishEditingParentChange(shell, shellChange, ref failure);
            for (var childIndex = 0; childIndex < children.Length; childIndex++)
            {
                PublishEditingParentChange(children[childIndex], changes[childIndex], ref failure);
            }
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

    /// <summary>Captures and checks the connected inline siblings before their atomic transfer.</summary>
    /// <param name="index">The first sibling.</param>
    /// <param name="count">The number of siblings.</param>
    /// <returns>The existing inline identities.</returns>
    private Inline[] CaptureRangeChildren(int index, int count)
    {
        var children = new Inline[count];
        for (var childIndex = 0; childIndex < count; childIndex++)
        {
            var child = (Inline)(TextElement)this[index + childIndex];
            child.VerifyAccess();
            if (!ReferenceEquals(child.Parent, _owner))
            {
                throw new InvalidOperationException("The range has inconsistent ownership.");
            }

            children[childIndex] = child;
        }

        foreach (var child in children)
        {
            child.PrepareRangeReparenting();
        }

        return children;
    }
}
