// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/LocatorManager.cs.
using System.Windows.Annotations;

namespace MS.Internal.Annotations.Anchoring;

/// <content>Generates locators.</content>
internal sealed partial class LocatorManager
{
    /// <summary>Appends additional locators to an initial one, which gives one locator for each additional one.</summary>
    /// <param name="initialLocator">The initial locator.</param>
    /// <param name="additionalLocators">The additional locators, which are replaced by the merged ones.</param>
    /// <returns>The merged locators.</returns>
    private static List<ContentLocatorBase> Merge(ContentLocatorBase initialLocator, List<ContentLocatorBase> additionalLocators)
    {
        if (additionalLocators.Count == 0)
        {
            return [initialLocator];
        }

        for (var i = 1; i < additionalLocators.Count; i++)
        {
            additionalLocators[i] = ((ContentLocatorBase)initialLocator.Clone()).Merge(additionalLocators[i]);
        }

        additionalLocators[0] = initialLocator.Merge(additionalLocators[0]);
        return additionalLocators;
    }

    /// <summary>Generates the locators of a selection below a path node.</summary>
    /// <param name="processor">The processor of the node.</param>
    /// <param name="startNode">The node.</param>
    /// <param name="selection">The selection, which gives the last part of each locator.</param>
    /// <returns>The locators.</returns>
    private List<ContentLocatorBase> GenerateLocators(SubTreeProcessor processor, PathNode startNode, object selection)
    {
        List<ContentLocatorBase> locatorsToReturn = [];
        var list = processor.GenerateLocator(startNode, out var continueProcessing);
        var processSelection = list is not null;
        if (continueProcessing)
        {
            processSelection = AddChildLocators(list, startNode, selection, locatorsToReturn, processSelection);
        }
        else if (list is not null)
        {
            locatorsToReturn.Add(list);
        }

        return processSelection ? AppendSelectionParts(startNode, selection, locatorsToReturn) : locatorsToReturn;
    }

    /// <summary>Generates the locators of the children of a path node and combines them with the locator of the node.</summary>
    /// <param name="list">The locator of the node, or null.</param>
    /// <param name="startNode">The node.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="locatorsToReturn">The list that receives the locators.</param>
    /// <param name="processSelection">Whether the selection still needs to add its parts.</param>
    /// <returns>True when the locators of the children do not describe the selection, so that its own parts must be added.</returns>
    private bool AddChildLocators(ContentLocator? list, PathNode startNode, object selection, List<ContentLocatorBase> locatorsToReturn, bool processSelection)
    {
        var childCount = startNode.Children.Count;
        if (childCount == 0)
        {
            if (list is not null)
            {
                locatorsToReturn.Add(list);
            }

            return processSelection;
        }

        if (childCount == 1)
        {
            var newLocators = GenerateLocators(GetSubTreeProcessor(startNode.Node), (PathNode)startNode.Children[0]!, selection);
            locatorsToReturn.AddRange(list is not null ? Merge(list, newLocators) : newLocators);
            return processSelection && newLocators.Count == 0;
        }

        var newLocator = GenerateLocatorGroup(startNode, selection);
        if (list is not null)
        {
            locatorsToReturn.Add(list.Merge(newLocator));
        }
        else if (newLocator is not null)
        {
            locatorsToReturn.Add(newLocator);
        }

        return processSelection && newLocator is null;
    }

    /// <summary>Adds the locator parts of a selection to each locator.</summary>
    /// <param name="startNode">The node the parts are relative to.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="locatorsToReturn">The locators.</param>
    /// <returns>The locators with the parts of the selection.</returns>
    private List<ContentLocatorBase> AppendSelectionParts(PathNode startNode, object selection, List<ContentLocatorBase> locatorsToReturn)
    {
        var locatorParts = GetSelectionProcessor(selection.GetType())?.GenerateLocatorParts(selection, startNode.Node);
        if (locatorParts is null || locatorParts.Count == 0)
        {
            return locatorsToReturn;
        }

        List<ContentLocatorBase> tempLocators = [with(locatorsToReturn.Count * locatorParts.Count)];
        foreach (var loc in locatorsToReturn)
        {
            tempLocators.AddRange(((ContentLocator)loc).DotProduct(locatorParts));
        }

        return tempLocators;
    }

    /// <summary>Generates a group with a locator for each child of a path node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="selection">The selection.</param>
    /// <returns>A group, a locator when there is only one, or null when there is none.</returns>
    private ContentLocatorBase? GenerateLocatorGroup(PathNode node, object selection)
    {
        var processor = GetSubTreeProcessor(node.Node);
        ContentLocatorGroup contentLocatorGroup = new();
        foreach (PathNode child in node.Children)
        {
            var tempLocators = GenerateLocators(processor, child, selection);
            if (tempLocators.Count > 0 && tempLocators[0] is ContentLocator { Parts.Count: not 0 } locator)
            {
                contentLocatorGroup.Locators.Add(locator);
            }
        }

        if (contentLocatorGroup.Locators.Count == 0)
        {
            return null;
        }

        if (contentLocatorGroup.Locators.Count != 1)
        {
            return contentLocatorGroup;
        }

        var single = contentLocatorGroup.Locators[0];
        _ = contentLocatorGroup.Locators.Remove(single);
        return single;
    }
}
