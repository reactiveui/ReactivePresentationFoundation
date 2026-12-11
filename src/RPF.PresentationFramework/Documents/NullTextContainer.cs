// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/NullTextContainer.cs.
namespace System.Windows.Documents;

/// <summary>An empty container of one position: it stands for a document of a sequence that has no text container, and for the ends of the list of the documents.</summary>
internal sealed class NullTextContainer : ITextContainer
{
    /// <inheritdoc/>
    bool ITextContainer.IsReadOnly => true;

    /// <inheritdoc/>
    ITextPointer ITextContainer.Start => StartPointer;

    /// <inheritdoc/>
    ITextPointer ITextContainer.End => EndPointer;

    /// <inheritdoc/>
    DependencyObject? ITextContainer.Parent => null;

    /// <inheritdoc/>
    uint ITextContainer.Generation => 0;

    /// <inheritdoc/>
    int ITextContainer.SymbolCount => 0;

    /// <inheritdoc/>
    ITextView? ITextContainer.TextView
    {
        get => null;
        set => throw new InvalidOperationException("A NullTextContainer has no text view.");
    }

    /// <summary>Gets the position at the start of the container.</summary>
    private NullTextPointer StartPointer => field ??= new(this, LogicalDirection.Backward);

    /// <summary>Gets the position at the end of the container.</summary>
    private NullTextPointer EndPointer => field ??= new(this, LogicalDirection.Forward);

    /// <inheritdoc/>
    void ITextContainer.BeginChange()
    {
    }

    /// <inheritdoc/>
    void ITextContainer.EndChange()
    {
    }

    /// <inheritdoc/>
    ITextPointer ITextContainer.CreatePointerAtOffset(int offset, LogicalDirection direction) => ((ITextPointer)StartPointer).CreatePointer(offset, direction);
}
