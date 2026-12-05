// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ElementProxy.cs.

using System.Windows.Automation;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Finds the native pattern object for a pattern identifier, as the <c>*ProviderWrapper</c> classes of WPF do.</summary>
internal static class UiaPatterns
{
    /// <summary>The pattern wrappers by pattern identifier.</summary>
    private static readonly Dictionary<int, Func<UiaBridge, object?, UiaComObject?>> Factories = new(32)
    {
        [InvokePatternIdentifiers.Pattern.Id] = UiaInvokePattern.Create,
        [SelectionPatternIdentifiers.Pattern.Id] = UiaSelectionPattern.Create,
        [ValuePatternIdentifiers.Pattern.Id] = UiaValuePattern.Create,
        [RangeValuePatternIdentifiers.Pattern.Id] = UiaRangeValuePattern.Create,
        [ScrollPatternIdentifiers.Pattern.Id] = UiaScrollPattern.Create,
        [ExpandCollapsePatternIdentifiers.Pattern.Id] = UiaExpandCollapsePattern.Create,
        [GridPatternIdentifiers.Pattern.Id] = UiaGridPattern.Create,
        [GridItemPatternIdentifiers.Pattern.Id] = UiaGridItemPattern.Create,
        [WindowPatternIdentifiers.Pattern.Id] = UiaWindowPattern.Create,
        [SelectionItemPatternIdentifiers.Pattern.Id] = UiaSelectionItemPattern.Create,
        [TablePatternIdentifiers.Pattern.Id] = UiaTablePattern.Create,
        [TableItemPatternIdentifiers.Pattern.Id] = UiaTableItemPattern.Create,
        [TogglePatternIdentifiers.Pattern.Id] = UiaTogglePattern.Create,
        [TransformPatternIdentifiers.Pattern.Id] = UiaTransformPattern.Create,
        [ScrollItemPatternIdentifiers.Pattern.Id] = UiaScrollItemPattern.Create,
        [TextPatternIdentifiers.Pattern.Id] = UiaTextPattern.Create,
        [UiaConstants.Text2PatternId] = UiaTextPattern.Create,
        [DockPatternIdentifiers.Pattern.Id] = UiaDockPattern.Create,
        [MultipleViewPatternIdentifiers.Pattern.Id] = UiaMultipleViewPattern.Create,
        [VirtualizedItemPatternIdentifiers.Pattern.Id] = UiaVirtualizedItemPattern.Create,
        [ItemContainerPatternIdentifiers.Pattern.Id] = UiaItemContainerPattern.Create,
        [SynchronizedInputPatternIdentifiers.Pattern.Id] = UiaSynchronizedInputPattern.Create,
    };

    /// <summary>Wraps the provider of a pattern.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="patternId">The pattern identifier.</param>
    /// <param name="provider">The managed provider that the element returned for the pattern.</param>
    /// <returns>The native object, or null when the pattern is not supported or the provider does not implement the interface of the pattern.</returns>
    internal static UiaComObject? Create(UiaBridge bridge, int patternId, object? provider) =>
        provider is not null && Factories.TryGetValue(patternId, out var factory) ? factory(bridge, provider) : null;
}
