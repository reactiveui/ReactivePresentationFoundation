// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Searches the raw tree of providers for the elements that satisfy a condition.</summary>
internal static class ElementSearch
{
    /// <summary>Runs a search.</summary>
    /// <param name="start">The provider the scope is relative to.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="condition">The condition.</param>
    /// <param name="firstOnly">Whether to stop at the first element found.</param>
    /// <param name="results">The elements found, in the order of the tree.</param>
    internal static void Run(IRawElementProviderSimple start, TreeScope scope, Condition condition, bool firstOnly, List<IRawElementProviderSimple> results)
    {
        if ((scope & TreeScope.Element) != 0 && Add(start, condition, firstOnly, results))
        {
            return;
        }

        var deep = (scope & TreeScope.Descendants) != 0;
        if ((scope & (TreeScope.Children | TreeScope.Descendants)) != 0 && SearchChildren(start, deep, condition, firstOnly, results))
        {
            return;
        }

        if ((scope & (TreeScope.Parent | TreeScope.Ancestors)) == 0)
        {
            return;
        }

        var all = (scope & TreeScope.Ancestors) != 0;
        for (var ancestor = ElementTree.Navigate(start, NavigateDirection.Parent); ancestor is not null; ancestor = ElementTree.Navigate(ancestor, NavigateDirection.Parent))
        {
            if (Add(ancestor, condition, firstOnly, results) || !all)
            {
                return;
            }
        }
    }

    /// <summary>Tests a provider and records it when it satisfies the condition.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="condition">The condition.</param>
    /// <param name="firstOnly">Whether the search ends at the first match.</param>
    /// <param name="results">The matches.</param>
    /// <returns>True when the search is complete.</returns>
    private static bool Add(IRawElementProviderSimple provider, Condition condition, bool firstOnly, List<IRawElementProviderSimple> results)
    {
        if (!ElementTree.Matches(provider, condition))
        {
            return false;
        }

        results.Add(provider);
        return firstOnly;
    }

    /// <summary>Searches the children of a provider, and below them when the scope is deep.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="deep">Whether to search all the descendants.</param>
    /// <param name="condition">The condition.</param>
    /// <param name="firstOnly">Whether the search ends at the first match.</param>
    /// <param name="results">The matches.</param>
    /// <returns>True when the search is complete.</returns>
    private static bool SearchChildren(IRawElementProviderSimple parent, bool deep, Condition condition, bool firstOnly, List<IRawElementProviderSimple> results)
    {
        for (var child = ElementTree.Navigate(parent, NavigateDirection.FirstChild); child is not null; child = ElementTree.Navigate(child, NavigateDirection.NextSibling))
        {
            if (Add(child, condition, firstOnly, results) || (deep && SearchChildren(child, true, condition, firstOnly, results)))
            {
                return true;
            }
        }

        return false;
    }
}
