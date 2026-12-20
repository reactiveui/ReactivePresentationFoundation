// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/LocatorManager.cs.
using System.Windows.Annotations;

namespace MS.Internal.Annotations.Anchoring;

/// <content>Resolves locators.</content>
internal sealed partial class LocatorManager
{
    /// <summary>Resolves a locator below a node, starting at one of its parts.</summary>
    /// <param name="locator">The locator or group.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="attachmentLevel">How much of the locator resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    internal object? ResolveLocator(ContentLocatorBase locator, int offset, DependencyObject startNode, out AttachmentLevel attachmentLevel)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(startNode);
        if (locator is ContentLocator realLocator)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(offset);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(offset, realLocator.Parts.Count);
        }

        return InternalResolveLocator(locator, offset, startNode, false, out attachmentLevel);
    }

    /// <summary>Resolves a locator of an annotation below a node that is described by prefix locators.</summary>
    /// <param name="startNode">The node.</param>
    /// <param name="prefixes">The locators that describe the node, or null.</param>
    /// <param name="locator">The locator of the annotation.</param>
    /// <param name="attachmentLevel">How much of the locator resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    internal object? FindAttachedAnchor(DependencyObject startNode, ContentLocator[]? prefixes, ContentLocatorBase locator, out AttachmentLevel attachmentLevel)
    {
        ArgumentNullException.ThrowIfNull(startNode);
        ArgumentNullException.ThrowIfNull(locator);
        attachmentLevel = AttachmentLevel.Unresolved;
        var locatorPartIdx = FindMatchingPrefix(prefixes, locator, out var matched);
        if (!matched)
        {
            return null;
        }

        var realLocator = locator as ContentLocator;
        object? anchor = null;
        if (realLocator is null || locatorPartIdx < realLocator.Parts.Count)
        {
            anchor = InternalResolveLocator(locator, locatorPartIdx, startNode, locatorPartIdx != 0, prefixes, out attachmentLevel);
        }

        if (attachmentLevel != AttachmentLevel.Unresolved || locatorPartIdx <= 0)
        {
            return anchor;
        }

        attachmentLevel = realLocator is not null && locatorPartIdx < realLocator.Parts.Count ? AttachmentLevel.Incomplete : AttachmentLevel.Full;
        return startNode;
    }

    /// <summary>Finds the prefix locator that a locator starts with.</summary>
    /// <param name="prefixes">The prefixes, or null.</param>
    /// <param name="locator">The locator.</param>
    /// <param name="matched">False when there are prefixes and none matches.</param>
    /// <returns>The number of parts of the matching prefix.</returns>
    private static int FindMatchingPrefix(ContentLocator[]? prefixes, ContentLocatorBase locator, out bool matched)
    {
        matched = true;
        if (locator is not ContentLocator realLocator || prefixes is null || prefixes.Length == 0)
        {
            return 0;
        }

        matched = false;
        foreach (var prefix in prefixes)
        {
            if (realLocator.StartsWith(prefix))
            {
                matched = true;
                return prefix.Parts.Count;
            }
        }

        return 0;
    }

    /// <summary>Ends the walk below the node that matched the last part.</summary>
    /// <param name="dependencyObject">The node.</param>
    /// <param name="data">The state of the resolution.</param>
    /// <param name="visitedViaVisualTree">Whether the node was reached through the visual tree.</param>
    /// <returns>False.</returns>
    private static bool TerminateResolve(DependencyObject dependencyObject, ResolvingLocatorState data, bool visitedViaVisualTree)
    {
        data.Finished = data.Finished || ReferenceEquals(data.LastNodeMatched, dependencyObject);
        return false;
    }

    /// <summary>Decides whether the walk continues below a node, resolving the next part of the locator.</summary>
    /// <param name="dependencyObject">The node.</param>
    /// <param name="data">The state of the resolution.</param>
    /// <param name="visitedViaVisualTree">Whether the node was reached through the visual tree.</param>
    /// <returns>True to visit the children of the node.</returns>
    private bool ResolveLocatorPart(DependencyObject dependencyObject, ResolvingLocatorState data, bool visitedViaVisualTree)
    {
        if (data.Finished)
        {
            return false;
        }

        var locator = data.ContentLocatorBase;
        var locatorPart = locator.Parts[data.LocatorPartIndex];
        var processor = GetSubTreeProcessorForLocatorPart(locatorPart);
        if (processor is null)
        {
            return false;
        }

        var node = processor.ResolveLocatorPart(locatorPart, dependencyObject, out var keepResolving);
        if (node is null)
        {
            return keepResolving;
        }

        data.AttachmentLevel = AttachmentLevel.Incomplete;
        data.AttachedAnchor = node;
        data.LastNodeMatched = node;
        data.LocatorPartIndex++;
        if (data.LocatorPartIndex == locator.Parts.Count)
        {
            data.AttachmentLevel = AttachmentLevel.Full;
            return false;
        }

        return data.LocatorPartIndex != locator.Parts.Count - 1 || !ResolveLastPart(data, locator.Parts[data.LocatorPartIndex], node);
    }

    /// <summary>Resolves the last part of a locator, which a selection processor can describe, below the node of the previous part.</summary>
    /// <param name="data">The state of the resolution.</param>
    /// <param name="locatorPart">The last part.</param>
    /// <param name="node">The node of the previous part.</param>
    /// <returns>True when a selection processor handles the part, which ends the walk.</returns>
    private bool ResolveLastPart(ResolvingLocatorState data, ContentLocatorPart locatorPart, DependencyObject node)
    {
        var selProcessor = GetSelectionProcessorForLocatorPart(locatorPart);
        if (selProcessor is null)
        {
            return false;
        }

        var selection = selProcessor.ResolveLocatorPart(locatorPart, node, out var attachmentLevel);
        if (selection is null)
        {
            return true;
        }

        data.AttachmentLevel = attachmentLevel;
        data.AttachedAnchor = selection;
        return true;
    }

    /// <summary>Loads the annotations of a node before its children are visited.</summary>
    /// <param name="dependencyObject">The node.</param>
    /// <param name="data">The state of the walk.</param>
    /// <param name="visitedViaVisualTree">Whether the node was reached through the visual tree.</param>
    /// <returns>True to visit the children.</returns>
    private bool PreVisit(DependencyObject dependencyObject, ProcessingTreeState data, bool visitedViaVisualTree)
    {
        var attachedAnnotations = GetSubTreeProcessor(dependencyObject).PreProcessNode(dependencyObject, out var calledProcessAnnotations);
        if (attachedAnnotations is not null)
        {
            data.AttachedAnnotations.AddRange(attachedAnnotations);
        }

        data.CalledProcessAnnotations = data.CalledProcessAnnotations || calledProcessAnnotations;
        data.Push();
        return !calledProcessAnnotations;
    }

    /// <summary>Loads the annotations of a node after its children were visited.</summary>
    /// <param name="dependencyObject">The node.</param>
    /// <param name="data">The state of the walk.</param>
    /// <param name="visitedViaVisualTree">Whether the node was reached through the visual tree.</param>
    /// <returns>True.</returns>
    private bool PostVisit(DependencyObject dependencyObject, ProcessingTreeState data, bool visitedViaVisualTree)
    {
        var childrenCalledProcessAnnotations = data.Pop();
        var attachedAnnotations = GetSubTreeProcessor(dependencyObject).PostProcessNode(dependencyObject, childrenCalledProcessAnnotations, out var calledProcessAnnotations);
        if (attachedAnnotations is not null)
        {
            data.AttachedAnnotations.AddRange(attachedAnnotations);
        }

        data.CalledProcessAnnotations = data.CalledProcessAnnotations || calledProcessAnnotations || childrenCalledProcessAnnotations;
        return true;
    }

    /// <summary>Resolves a locator or group below a node.</summary>
    /// <param name="locator">The locator or group.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="skipStartNode">Whether the start node itself is not tested.</param>
    /// <param name="attachmentLevel">How much of the locator resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    private object? InternalResolveLocator(ContentLocatorBase locator, int offset, DependencyObject startNode, bool skipStartNode, out AttachmentLevel attachmentLevel)
        => InternalResolveLocator(locator, offset, startNode, skipStartNode, null, out attachmentLevel);

    /// <summary>Resolves a locator or group below a node, where the members of a group start with one of the prefixes that the node is described by.</summary>
    /// <param name="locator">The locator or group.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="skipStartNode">Whether the start node itself is not tested.</param>
    /// <param name="prefixes">The locators that describe the start node, or null when the group is resolved from the root of the service.</param>
    /// <param name="attachmentLevel">How much of the locator resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    private object? InternalResolveLocator(ContentLocatorBase locator, int offset, DependencyObject startNode, bool skipStartNode, ContentLocator[]? prefixes, out AttachmentLevel attachmentLevel)
    {
        attachmentLevel = AttachmentLevel.Full;
        if (locator is ContentLocator realLocator && offset == realLocator.Parts.Count - 1)
        {
            var selProcessor = GetSelectionProcessorForLocatorPart(realLocator.Parts[offset]);
            if (selProcessor is not null)
            {
                return selProcessor.ResolveLocatorPart(realLocator.Parts[offset], startNode, out attachmentLevel);
            }
        }

        IList<ContentLocator> locators;
        if (locator is ContentLocatorGroup locatorGroup)
        {
            if (prefixes is { Length: > 0 })
            {
                return ResolveGroupWithPrefixes(locatorGroup.Locators, startNode, prefixes, out attachmentLevel);
            }

            startNode = AnnotationService.GetServiceCore(startNode)?.Root ?? startNode;
            locators = locatorGroup.Locators;
            offset = 0;
            skipStartNode = false;
        }
        else
        {
            locators = [(ContentLocator)locator];
        }

        return ResolveLocators(locators, offset, startNode, skipStartNode, out attachmentLevel);
    }

    /// <summary>Resolves the locators of a group that start with the prefixes of the start node, where the node is not below a service: the document of a printed page.</summary>
    /// <param name="locators">The locators.</param>
    /// <param name="startNode">The node that the prefixes describe.</param>
    /// <param name="prefixes">The locators that describe the node.</param>
    /// <param name="attachmentLevel">How much of the group resolved.</param>
    /// <returns>The resolved anchor, or null.</returns>
    private object? ResolveGroupWithPrefixes(IList<ContentLocator> locators, DependencyObject startNode, ContentLocator[] prefixes, out AttachmentLevel attachmentLevel)
    {
        _groupPrefixes = prefixes;
        try
        {
            return ResolveLocators(locators, 0, startNode, false, out attachmentLevel);
        }
        finally
        {
            _groupPrefixes = null;
        }
    }

    /// <summary>Resolves the locators of a group, the first as the start, the last as the end and the others as the middle of an anchor.</summary>
    /// <param name="locators">The locators.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="skipStartNode">Whether the start node itself is not tested.</param>
    /// <param name="attachmentLevel">How much of the locators resolved.</param>
    /// <returns>The merged anchor, or null.</returns>
    private object? ResolveLocators(IList<ContentLocator> locators, int offset, DependencyObject startNode, bool skipStartNode, out AttachmentLevel attachmentLevel)
    {
        attachmentLevel = AttachmentLevel.Full;
        object? selection = null;
        if (locators.Count == 0)
        {
            attachmentLevel = AttachmentLevel.Unresolved;
            return null;
        }

        var data = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.StartPortion, locators[0], offset, startNode, skipStartNode);
        if (locators.Count == 1)
        {
            attachmentLevel = data.AttachmentLevel;
            return data.AttachedAnchor;
        }

        var middlePortionExists = locators.Count > 2;
        if (middlePortionExists)
        {
            ResolveMiddleLocators(ref selection, ref attachmentLevel, locators, offset, startNode, skipStartNode);
        }

        _ = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.EndPortion, locators[^1], offset, startNode, skipStartNode);
        if (!middlePortionExists && attachmentLevel == AttachmentLevel.MiddlePortion)
        {
            attachmentLevel &= ~AttachmentLevel.MiddlePortion;
        }

        if (attachmentLevel == (AttachmentLevel.StartPortion | AttachmentLevel.EndPortion))
        {
            attachmentLevel = AttachmentLevel.Full;
        }

        return selection;
    }

    /// <summary>Resolves the locators between the first and the last of a group.</summary>
    /// <param name="selection">The merged anchor.</param>
    /// <param name="attachmentLevel">The attachment level, which is set to the level of the middle portion.</param>
    /// <param name="locators">The locators.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="skipStartNode">Whether the start node itself is not tested.</param>
    private void ResolveMiddleLocators(
        ref object? selection,
        ref AttachmentLevel attachmentLevel,
        IList<ContentLocator> locators,
        int offset,
        DependencyObject startNode,
        bool skipStartNode)
    {
        var tempLevel = AttachmentLevel.Unresolved;
        var savedLevel = attachmentLevel;
        for (var i = 1; i < locators.Count - 1; i++)
        {
            _ = ResolveSingleLocator(ref selection, ref attachmentLevel, AttachmentLevel.MiddlePortion, locators[i], offset, startNode, skipStartNode);
            if (tempLevel == AttachmentLevel.Unresolved || (attachmentLevel & AttachmentLevel.MiddlePortion) != 0)
            {
                tempLevel = attachmentLevel;
            }

            attachmentLevel = savedLevel;
        }

        attachmentLevel = tempLevel;
    }

    /// <summary>Resolves one locator of a group and merges its anchor into the selection.</summary>
    /// <param name="selection">The merged anchor.</param>
    /// <param name="attachmentLevel">The attachment level, which loses the attempted portion when it does not resolve.</param>
    /// <param name="attemptedLevel">The portion that the locator is for.</param>
    /// <param name="locator">The locator.</param>
    /// <param name="offset">The index of the part to start at.</param>
    /// <param name="startNode">The node to start the search at.</param>
    /// <param name="skipStartNode">Whether the start node itself is not tested.</param>
    /// <returns>The state of the resolution of the locator.</returns>
    private ResolvingLocatorState ResolveSingleLocator(
        ref object? selection,
        ref AttachmentLevel attachmentLevel,
        AttachmentLevel attemptedLevel,
        ContentLocator locator,
        int offset,
        DependencyObject startNode,
        bool skipStartNode)
    {
        ResolvingLocatorState data = new(locator, offset);
        if (_groupPrefixes is { } prefixes)
        {
            // A member is resolved as a locator of its own, which must not resolve groups again.
            _groupPrefixes = null;
            try
            {
                data.AttachedAnchor = FindAttachedAnchor(startNode, prefixes, locator, out var memberLevel);
                data.AttachmentLevel = memberLevel;
            }
            finally
            {
                _groupPrefixes = prefixes;
            }
        }
        else
        {
            AnnotationTreeWalker.Walk(startNode, skipStartNode, ResolveLocatorPart, TerminateResolve, data, _fixedPageProcessor?.UseLogicalTree == true);
        }

        if (data.AttachmentLevel != AttachmentLevel.Full || data.AttachedAnchor is null)
        {
            attachmentLevel &= ~attemptedLevel;
            return data;
        }

        if (selection is null)
        {
            selection = data.AttachedAnchor;
            return data;
        }

        if (GetSelectionProcessor(selection.GetType())?.MergeSelections(selection, data.AttachedAnchor, out var newSelection) == true)
        {
            selection = newSelection;
            return data;
        }

        attachmentLevel &= ~attemptedLevel;
        return data;
    }

    /// <summary>The state of the resolution of one locator.</summary>
    private sealed class ResolvingLocatorState
    {
        /// <summary>Initializes a new instance of the <see cref="ResolvingLocatorState"/> class.</summary>
        /// <param name="contentLocator">The locator.</param>
        /// <param name="locatorPartIndex">The index of the first part to resolve.</param>
        internal ResolvingLocatorState(ContentLocator contentLocator, int locatorPartIndex)
        {
            ContentLocatorBase = contentLocator;
            LocatorPartIndex = locatorPartIndex;
        }

        /// <summary>Gets the locator.</summary>
        internal ContentLocator ContentLocatorBase { get; }

        /// <summary>Gets or sets the index of the next part to resolve.</summary>
        internal int LocatorPartIndex { get; set; }

        /// <summary>Gets or sets how much of the locator resolved.</summary>
        internal AttachmentLevel AttachmentLevel { get; set; } = AttachmentLevel.Unresolved;

        /// <summary>Gets or sets the resolved anchor.</summary>
        internal object? AttachedAnchor { get; set; }

        /// <summary>Gets or sets a value indicating whether the resolution is finished.</summary>
        internal bool Finished { get; set; }

        /// <summary>Gets or sets the node that matched the last resolved part.</summary>
        internal object? LastNodeMatched { get; set; }
    }
}
