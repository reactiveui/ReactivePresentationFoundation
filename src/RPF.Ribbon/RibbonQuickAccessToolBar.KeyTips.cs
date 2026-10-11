// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonQuickAccessToolBar.cs.
using System.Collections;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Lists the controls of the toolbar that get a generated key tip.</content>
public partial class RibbonQuickAccessToolBar
{
    /// <summary>Lists the controls of the toolbar that have no key tip yet: first those in the toolbar, then those in the overflow popup.</summary>
    private sealed class KeyTipAutoGenerationElements : IEnumerable<DependencyObject>
    {
        /// <summary>The toolbar.</summary>
        private readonly RibbonQuickAccessToolBar _quickAccessToolBar;

        /// <summary>Initializes a new instance of the <see cref="KeyTipAutoGenerationElements"/> class.</summary>
        /// <param name="quickAccessToolBar">The toolbar.</param>
        public KeyTipAutoGenerationElements(RibbonQuickAccessToolBar quickAccessToolBar) => _quickAccessToolBar = quickAccessToolBar;

        /// <summary>Enumerates the visible content of the visible controls in the toolbar, and then of those in the overflow popup, that have no key tip.</summary>
        /// <returns>The enumerator.</returns>
        public IEnumerator<DependencyObject> GetEnumerator()
        {
            var itemCount = _quickAccessToolBar.Items.Count;
            var overflowStartIndex = -1;
            for (var i = 0; i < itemCount; i++)
            {
                if (_quickAccessToolBar.ItemContainerGenerator.ContainerFromIndex(i) is not RibbonControl ribbonControl)
                {
                    continue;
                }

                if (GetIsOverflowItem(ribbonControl))
                {
                    overflowStartIndex = i;
                    break;
                }

                if (GetShownContentWithoutKeyTip(ribbonControl) is { } contentChild)
                {
                    yield return contentChild;
                }
            }

            if (overflowStartIndex == -1)
            {
                yield break;
            }

            for (var i = overflowStartIndex; i < itemCount; i++)
            {
                if (_quickAccessToolBar.ItemContainerGenerator.ContainerFromIndex(i) is not RibbonControl { Visibility: Visibility.Visible } ribbonControl || !GetIsOverflowItem(ribbonControl))
                {
                    continue;
                }

                if (GetOverflowContentWithoutKeyTip(ribbonControl) is { } contentChild)
                {
                    yield return contentChild;
                }
            }
        }

        /// <summary>Enumerates the elements.</summary>
        /// <returns>The enumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>Gets the content of a shown control when it is visible and has no key tip.</summary>
        /// <param name="ribbonControl">The control.</param>
        /// <returns>The content, or null.</returns>
        private static UIElement GetShownContentWithoutKeyTip(RibbonControl ribbonControl) =>
            ribbonControl.IsVisible && ribbonControl.ContentChild is { IsVisible: true } contentChild
            && PropertyHelper.IsDefaultValue(contentChild, KeyTipService.KeyTipProperty) ? contentChild : null;

        /// <summary>Gets the content of a control in the overflow popup when its visibility is visible and it has no key tip.</summary>
        /// <param name="ribbonControl">The control.</param>
        /// <returns>The content, or null.</returns>
        private static UIElement GetOverflowContentWithoutKeyTip(RibbonControl ribbonControl) =>
            ribbonControl.ContentChild is { Visibility: Visibility.Visible } contentChild && PropertyHelper.IsDefaultValue(contentChild, KeyTipService.KeyTipProperty) ? contentChild : null;
    }
}
