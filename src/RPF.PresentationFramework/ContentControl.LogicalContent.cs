// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Publishes content hooks and keeps logical enumeration aligned with effective content.</summary>
public partial class ContentControl
{
    /// <summary>Gets current content independently of whether an application invoked the default adoption hook.</summary>
#nullable disable annotations
    protected internal override IEnumerator LogicalChildren
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return Content is { } content ? new ContentEnumerator(content) : null;
        }
    }

    /// <summary>Reserves cleanup and request authority before any public preparation callback.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <returns>The retained content scope, or null when no distinct content identity is involved.</returns>
    internal sealed override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args) =>
        ReferenceEquals(args.Property, ContentProperty) ? Presentation.PreparePublication(args) : null;

    /// <summary>Establishes authority in actual write order, after nested public preparation has completed.</summary>
    /// <param name="args">The pending effective content transition.</param>
    /// <param name="token">The exact prepared attempt.</param>
    internal sealed override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token) => Presentation.EnterCommit(token);

    /// <summary>Invokes content and visual continuations after public scope completion, then clears the frame.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <param name="token">The exact internally prepared scope.</param>
    /// <param name="committed">Whether this invocation actually wrote effective storage.</param>
    internal sealed override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed) =>
        Presentation.ReleasePublication(args, token, committed);

    /// <summary>Removes the supplied old child and adopts the supplied new child.</summary>
    /// <param name="oldContent">The old content supplied by the caller.</param>
    /// <param name="newContent">The new effective content.</param>
#nullable disable annotations
    protected virtual void OnContentChanged(object oldContent, object newContent)
#nullable restore annotations
    {
        VerifyAccess();
        ReconcileLogicalContent(oldContent, newContent);
    }

    /// <summary>Responds after the content template selector changes.</summary>
    /// <param name="oldContentTemplateSelector">The previous selector.</param>
    /// <param name="newContentTemplateSelector">The new selector.</param>
    protected virtual void OnContentTemplateSelectorChanged(
        DataTemplateSelector? oldContentTemplateSelector,
        DataTemplateSelector? newContentTemplateSelector)
    {
    }

    /// <summary>Gets a framework object's actual logical owner without invoking application equality.</summary>
    /// <param name="content">The retained content identity.</param>
    /// <returns>The current logical owner, or null for ordinary data.</returns>
    private static DependencyObject? ReadContentParent(object content) => content switch
    {
        FrameworkElement element => element.Parent,
        FrameworkContentElement element => element.Parent,
        _ => null,
    };

    /// <summary>Executes each supplied base-hook transition, including delayed and reentrant calls.</summary>
    /// <param name="oldContent">The old content supplied by the caller.</param>
    /// <param name="newContent">The new content supplied by the caller.</param>
    private void ReconcileLogicalContent(object? oldContent, object? newContent)
    {
        RemoveLogicalChild(oldContent);
        if (newContent is null || ReferenceEquals(newContent, DisconnectedItem))
        {
            return;
        }

        if (ReadContentParent(newContent) is FrameworkElement previousOwner && !ReferenceEquals(previousOwner, this))
        {
            previousOwner.RemoveLogicalChild(newContent);
        }

        AddLogicalChild(newContent);
    }

    /// <summary>Enumerates one captured content identity without retaining its owner.</summary>
    /// <param name="content">The effective content.</param>
    private sealed class ContentEnumerator(object content) : IEnumerator
    {
        /// <summary>Stores the single-item enumeration position.</summary>
        private int _position = -1;

        /// <summary>Gets the captured member only while positioned on it.</summary>
        public object Current => _position == 0 ? content : throw new InvalidOperationException();

        /// <summary>Advances once to the captured logical member.</summary>
        /// <returns>Whether the member is current.</returns>
        public bool MoveNext()
        {
            if (_position < 0)
            {
                _position = 0;
                return true;
            }

            _position = 1;
            return false;
        }

        /// <summary>Returns to the state before the captured member.</summary>
        public void Reset() => _position = -1;
    }
}
