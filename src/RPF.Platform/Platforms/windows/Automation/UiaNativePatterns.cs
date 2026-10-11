// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Finds the managed provider for a pattern object of a native provider: every pattern that WPF has a managed provider interface for, and the second text pattern.</summary>
internal static class UiaNativePatterns
{
    /// <summary>The interface ids and the wrappers by pattern identifier.</summary>
    private static readonly Dictionary<int, (Guid Iid, Func<UiaNativePattern, object> Wrap)> Wrappers = new(22)
    {
        [InvokePatternIdentifiers.Pattern.Id] = (UiaInvokePattern.Iid, static pattern => new UiaNativeInvoke(pattern)),
        [TogglePatternIdentifiers.Pattern.Id] = (UiaTogglePattern.Iid, static pattern => new UiaNativeToggle(pattern)),
        [ValuePatternIdentifiers.Pattern.Id] = (UiaValuePattern.Iid, static pattern => new UiaNativeValue(pattern)),
        [RangeValuePatternIdentifiers.Pattern.Id] = (UiaRangeValuePattern.Iid, static pattern => new UiaNativeRangeValue(pattern)),
        [ExpandCollapsePatternIdentifiers.Pattern.Id] = (UiaExpandCollapsePattern.Iid, static pattern => new UiaNativeExpandCollapse(pattern)),
        [SelectionItemPatternIdentifiers.Pattern.Id] = (UiaSelectionItemPattern.Iid, static pattern => new UiaNativeSelectionItem(pattern)),
        [SelectionPatternIdentifiers.Pattern.Id] = (UiaSelectionPattern.Iid, static pattern => new UiaNativeSelection(pattern)),
        [ScrollPatternIdentifiers.Pattern.Id] = (UiaScrollPattern.Iid, static pattern => new UiaNativeScroll(pattern)),
        [ScrollItemPatternIdentifiers.Pattern.Id] = (UiaScrollItemPattern.Iid, static pattern => new UiaNativeScrollItem(pattern)),
        [VirtualizedItemPatternIdentifiers.Pattern.Id] = (UiaVirtualizedItemPattern.Iid, static pattern => new UiaNativeVirtualizedItem(pattern)),
        [GridPatternIdentifiers.Pattern.Id] = (UiaGridPattern.Iid, static pattern => new UiaNativeGrid(pattern)),
        [GridItemPatternIdentifiers.Pattern.Id] = (UiaGridItemPattern.Iid, static pattern => new UiaNativeGridItem(pattern)),
        [TablePatternIdentifiers.Pattern.Id] = (UiaTablePattern.Iid, static pattern => new UiaNativeTable(pattern)),
        [TableItemPatternIdentifiers.Pattern.Id] = (UiaTableItemPattern.Iid, static pattern => new UiaNativeTableItem(pattern)),
        [WindowPatternIdentifiers.Pattern.Id] = (UiaWindowPattern.Iid, static pattern => new UiaNativeWindow(pattern)),
        [TransformPatternIdentifiers.Pattern.Id] = (UiaTransformPattern.Iid, static pattern => new UiaNativeTransform(pattern)),
        [DockPatternIdentifiers.Pattern.Id] = (UiaDockPattern.Iid, static pattern => new UiaNativeDock(pattern)),
        [MultipleViewPatternIdentifiers.Pattern.Id] = (UiaMultipleViewPattern.Iid, static pattern => new UiaNativeMultipleView(pattern)),
        [SynchronizedInputPatternIdentifiers.Pattern.Id] = (UiaSynchronizedInputPattern.Iid, static pattern => new UiaNativeSynchronizedInput(pattern)),
        [TextPatternIdentifiers.Pattern.Id] = (UiaTextPattern.Iid, UiaNativeText.Create),
        [UiaConstants.Text2PatternId] = (UiaTextPattern.Iid2, static pattern => new UiaNativeText2(new(pattern, UiaNativePattern.PassesVariantInline))),
        [ItemContainerPatternIdentifiers.Pattern.Id] = (UiaItemContainerPattern.Iid, static pattern => new UiaNativeItemContainer(pattern, UiaNativePattern.PassesVariantInline)),
    };

    /// <summary>Wraps the pattern object that a native provider returned.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="patternId">The pattern identifier.</param>
    /// <param name="unknown">The <c>IUnknown</c> pointer of the pattern object; the caller keeps its reference.</param>
    /// <returns>The managed provider, or null when the pattern is not one of the supported ones or the object lacks its interface.</returns>
    internal static object? Wrap(IUiaServices services, int patternId, nint unknown)
    {
        if (unknown == 0 || !Wrappers.TryGetValue(patternId, out var entry) || ComClient.QueryInterface(unknown, entry.Iid, out var pointer) < 0 || pointer == 0)
        {
            return null;
        }

        UiaNativePattern pattern = new(services, pointer);
        _ = ComClient.Release(pointer);
        return entry.Wrap(pattern);
    }
}
