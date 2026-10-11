// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/TreeWalker.cs.
using System.Windows.Automation.Provider;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Navigates a view of the tree of automation elements.</summary>
public sealed class TreeWalker
{
    /// <summary>The walker of the content view.</summary>
    public static readonly TreeWalker ContentViewWalker = new(Automation.ContentViewCondition);

    /// <summary>The walker of the control view.</summary>
    public static readonly TreeWalker ControlViewWalker = new(Automation.ControlViewCondition);

    /// <summary>The walker of the raw view.</summary>
    public static readonly TreeWalker RawViewWalker = new(Automation.RawViewCondition);

    /// <summary>Initializes a new instance of the <see cref="TreeWalker"/> class.</summary>
    /// <param name="condition">The condition that elements must satisfy to be part of the view.</param>
    public TreeWalker(Condition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        Condition = condition;
    }

    /// <summary>Gets the condition that describes the view.</summary>
    public Condition Condition { get; }

    /// <summary>Gets the first child of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The child, or null.</returns>
    public AutomationElement GetFirstChild(AutomationElement element) => GetFirstChild(element, CacheRequest.Current);

    /// <summary>Gets the first child of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the child.</param>
    /// <returns>The child, or null.</returns>
    public AutomationElement GetFirstChild(AutomationElement element, CacheRequest request) => Wrap(request, ElementTree.FilteredChild(Provider(element), true, Condition));

    /// <summary>Gets the last child of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The child, or null.</returns>
    public AutomationElement GetLastChild(AutomationElement element) => GetLastChild(element, CacheRequest.Current);

    /// <summary>Gets the last child of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the child.</param>
    /// <returns>The child, or null.</returns>
    public AutomationElement GetLastChild(AutomationElement element, CacheRequest request) => Wrap(request, ElementTree.FilteredChild(Provider(element), false, Condition));

    /// <summary>Gets the next sibling of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The sibling, or null.</returns>
    public AutomationElement GetNextSibling(AutomationElement element) => GetNextSibling(element, CacheRequest.Current);

    /// <summary>Gets the next sibling of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the sibling.</param>
    /// <returns>The sibling, or null.</returns>
    public AutomationElement GetNextSibling(AutomationElement element, CacheRequest request) =>
        Wrap(request, ElementTree.FilteredSibling(Provider(element), true, Condition));

    /// <summary>Gets the parent of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or null.</returns>
    public AutomationElement GetParent(AutomationElement element) => GetParent(element, CacheRequest.Current);

    /// <summary>Gets the parent of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the parent.</param>
    /// <returns>The parent, or null.</returns>
    public AutomationElement GetParent(AutomationElement element, CacheRequest request) => Wrap(request, ElementTree.FilteredParent(Provider(element), Condition));

    /// <summary>Gets the previous sibling of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The sibling, or null.</returns>
    public AutomationElement GetPreviousSibling(AutomationElement element) => GetPreviousSibling(element, CacheRequest.Current);

    /// <summary>Gets the previous sibling of an element in the view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the sibling.</param>
    /// <returns>The sibling, or null.</returns>
    public AutomationElement GetPreviousSibling(AutomationElement element, CacheRequest request) =>
        Wrap(request, ElementTree.FilteredSibling(Provider(element), false, Condition));

    /// <summary>Gets the element itself when it is in the view, otherwise its nearest ancestor that is.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The element or ancestor, or null when none is in the view.</returns>
    public AutomationElement Normalize(AutomationElement element) => Normalize(element, CacheRequest.Current);

    /// <summary>Gets the element itself when it is in the view, otherwise its nearest ancestor that is.</summary>
    /// <param name="element">The element.</param>
    /// <param name="request">The cache request for the result.</param>
    /// <returns>The element or ancestor, or null when none is in the view.</returns>
    public AutomationElement Normalize(AutomationElement element, CacheRequest request)
    {
        var provider = Provider(element);
        return Wrap(request, ElementTree.Matches(provider, Condition) ? provider : ElementTree.FilteredParent(provider, Condition));
    }

    /// <summary>Gets the live provider of an element after checking the argument.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The provider.</returns>
    private static IRawElementProviderSimple Provider(AutomationElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.RequireLive();
        return element.Provider;
    }

    /// <summary>Wraps the provider a navigation reached.</summary>
    /// <param name="request">The cache request.</param>
    /// <param name="reached">The provider, or null.</param>
    /// <returns>The element, or null.</returns>
    private static AutomationElement Wrap(CacheRequest request, IRawElementProviderSimple reached)
    {
        ArgumentNullException.ThrowIfNull(request);
        return reached is null ? null : AutomationElement.CreateCached(reached, request);
    }
}
