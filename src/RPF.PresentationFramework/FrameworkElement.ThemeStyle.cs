// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Finds the theme style of the element again when its default style key or the theme changes.</content>
public partial class FrameworkElement
{
    /// <summary>The theme style whose triggers are observed; null when it has no triggers.</summary>
    private Style? _themeTriggerStyle;

    /// <summary>Lets the element find its theme style again after its default style key or OverridesDefaultStyle changed.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change.</param>
    private static void OnThemeStyleKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        if (element._refreshingResources)
        {
            // A style setter changed it: the styles are collected again once the current pass ends.
            element._triggerRefreshPending = true;
            return;
        }

        element._resourcesResolved = false;
    }

    /// <summary>Observes the triggers of the current theme style, replacing the observation of a theme style the element no longer has.</summary>
    private void ObserveThemeTriggers()
    {
        var style = Controls.DefaultControlStyle.FindTriggeredStyle(this);
        if (_themeTriggersObserved && ReferenceEquals(style, _themeTriggerStyle))
        {
            return;
        }

        _themeTriggersObserved = true;
        var retired = _themeTriggerEvaluator;
        _themeTriggerEvaluator = null;
        _themeTriggerStyle = style;
        retired?.Detach();
        if (style is null)
        {
            return;
        }

        _themeTriggerEvaluator = new(this, style, RequestTriggerRefresh);
    }
}
