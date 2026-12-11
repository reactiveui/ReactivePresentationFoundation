// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ITextContainer.cs.
namespace System.Windows.Documents;

/// <summary>
/// A container of text and its symbols, as <c>ITextContainer</c> of WPF. This is the part of that interface that a read-only fixed text container needs:
/// the members for static pointers, highlights, the selection, undo, change events and character offsets are not ported.
/// </summary>
internal interface ITextContainer
{
    /// <summary>Gets a value indicating whether the container refuses changes.</summary>
    bool IsReadOnly { get; }

    /// <summary>Gets the position at the start of the container.</summary>
    ITextPointer Start { get; }

    /// <summary>Gets the position at the end of the container.</summary>
    ITextPointer End { get; }

    /// <summary>Gets the object that holds the container.</summary>
    DependencyObject? Parent { get; }

    /// <summary>Gets the number of changes made to the container.</summary>
    uint Generation { get; }

    /// <summary>Gets the number of symbols of the container.</summary>
    int SymbolCount { get; }

    /// <summary>Gets or sets the view of the container.</summary>
    ITextView? TextView { get; set; }

    /// <summary>Begins a change; a read-only container does nothing.</summary>
    void BeginChange();

    /// <summary>Ends a change; a read-only container does nothing.</summary>
    void EndChange();

    /// <summary>Creates a position some symbols from the start of the container.</summary>
    /// <param name="offset">The distance in symbols.</param>
    /// <param name="direction">The direction of the position.</param>
    /// <returns>The position.</returns>
    ITextPointer CreatePointerAtOffset(int offset, LogicalDirection direction);
}
