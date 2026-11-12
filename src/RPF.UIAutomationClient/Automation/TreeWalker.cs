// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the tree walker.</summary>
public sealed class TreeWalker
{
    /// <summary>The content view walker value.</summary>
    public static readonly TreeWalker ContentViewWalker;

    /// <summary>The control view walker value.</summary>
    public static readonly TreeWalker ControlViewWalker;

    /// <summary>The raw view walker value.</summary>
    public static readonly TreeWalker RawViewWalker;

    /// <summary>Initializes a new instance of the <see cref="TreeWalker"/> class.</summary>
    /// <param name="condition">The condition.</param>
    public TreeWalker(Condition condition)
    {
        Condition = condition;
    }

    /// <summary>Gets the condition.</summary>
    public Condition Condition { get; }

    /// <summary>Gets the first child.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetFirstChild(AutomationElement element) => throw new NotSupportedException("TreeWalker.GetFirstChild is not implemented by RPF yet.");

    /// <summary>Gets the first child.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetFirstChild(AutomationElement element, CacheRequest request) =>
        throw new NotSupportedException("TreeWalker.GetFirstChild is not implemented by RPF yet.");

    /// <summary>Gets the last child.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetLastChild(AutomationElement element) => throw new NotSupportedException("TreeWalker.GetLastChild is not implemented by RPF yet.");

    /// <summary>Gets the last child.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetLastChild(AutomationElement element, CacheRequest request) =>
        throw new NotSupportedException("TreeWalker.GetLastChild is not implemented by RPF yet.");

    /// <summary>Gets the next sibling.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetNextSibling(AutomationElement element) => throw new NotSupportedException("TreeWalker.GetNextSibling is not implemented by RPF yet.");

    /// <summary>Gets the next sibling.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetNextSibling(AutomationElement element, CacheRequest request) =>
        throw new NotSupportedException("TreeWalker.GetNextSibling is not implemented by RPF yet.");

    /// <summary>Gets the parent.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetParent(AutomationElement element) => throw new NotSupportedException("TreeWalker.GetParent is not implemented by RPF yet.");

    /// <summary>Gets the parent.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetParent(AutomationElement element, CacheRequest request) => throw new NotSupportedException("TreeWalker.GetParent is not implemented by RPF yet.");

    /// <summary>Gets the previous sibling.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetPreviousSibling(AutomationElement element) => throw new NotSupportedException("TreeWalker.GetPreviousSibling is not implemented by RPF yet.");

    /// <summary>Gets the previous sibling.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetPreviousSibling(AutomationElement element, CacheRequest request) =>
        throw new NotSupportedException("TreeWalker.GetPreviousSibling is not implemented by RPF yet.");

    /// <summary>Performs the normalize operation.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement Normalize(AutomationElement element) => throw new NotSupportedException("TreeWalker.Normalize is not implemented by RPF yet.");

    /// <summary>Performs the normalize operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement Normalize(AutomationElement element, CacheRequest request) => throw new NotSupportedException("TreeWalker.Normalize is not implemented by RPF yet.");
}
