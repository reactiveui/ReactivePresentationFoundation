// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a control's text, visible ranges, and selection capabilities.</summary>
[ComVisible(true)]
[Guid("3589c92c-63f3-4367-99bb-ada653b77cf2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface ITextProvider
{
    /// <summary>Gets the currently selected text ranges.</summary>
    /// <returns>The selected text ranges, or null if no selection exists.</returns>
    /// <remarks>Providers without selection support throw an invalid-operation exception.</remarks>
    ITextRangeProvider[] GetSelection();

    /// <summary>Gets the ranges of text visible within the control.</summary>
    /// <returns>The visible text ranges, or an empty array if no text is visible.</returns>
    /// <remarks>Other windows may obscure text within the visible ranges.</remarks>
    ITextRangeProvider[] GetVisibleRanges();

    /// <summary>Gets the text range that spans the specified child element.</summary>
    /// <param name="childElement">The child element of the text container.</param>
    /// <returns>The text range enclosing the child element.</returns>
    ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement);

    /// <summary>Gets the degenerate text range nearest the specified screen location.</summary>
    /// <param name="screenLocation">The screen location within the provider's client area.</param>
    /// <returns>The degenerate range nearest the specified location.</returns>
    ITextRangeProvider RangeFromPoint(Point screenLocation);

    /// <summary>Gets the range enclosing the document's main text.</summary>
    ITextRangeProvider DocumentRange { get; }

    /// <summary>Gets the level of text selection supported by the container.</summary>
    SupportedTextSelection SupportedTextSelection { get; }
}
