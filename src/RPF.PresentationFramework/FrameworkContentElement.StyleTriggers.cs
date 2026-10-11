// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Applies the triggers of the style and of the theme style of the element, which a style gives a content element as it gives an element.</content>
public partial class FrameworkContentElement
{
    /// <summary>The number of passes after which triggers that keep changing each other's conditions are reported.</summary>
    private const int MaximumTriggerPasses = 32;

    /// <summary>Whether this thread is setting or clearing a value of a style or a trigger.</summary>
    [ThreadStatic]
    private static bool _applyingStyleValue;

    /// <summary>The values the active triggers of the current style give, which are above the values of the style.</summary>
    private readonly Dictionary<DependencyProperty, object?> _contentTriggerValues = [];

    /// <summary>The properties that hold a value of a trigger of the style at present.</summary>
    private HashSet<DependencyProperty>? _contentTriggeredProperties;

    /// <summary>Observes the conditions of the triggers of the current style.</summary>
    private StyleTriggerEvaluator? _contentTriggers;

    /// <summary>The style whose triggers are observed.</summary>
    private Style? _contentTriggersStyle;

    /// <summary>Observes the conditions of the triggers of the theme style.</summary>
    private StyleTriggerEvaluator? _contentThemeTriggers;

    /// <summary>The theme style whose triggers are observed.</summary>
    private Style? _contentThemeTriggersStyle;

    /// <summary>The theme style whose setters the element holds at present; null when it holds none.</summary>
    private Style? _appliedThemeStyle;

    /// <summary>Whether the style that was collected last stops the theme style by OverridesDefaultStyle.</summary>
    private bool _themeStyleOverridden;

    /// <summary>The theme style whose setters were collected last, which the element holds once they are applied.</summary>
    private Style? _collectedThemeStyle;

    /// <summary>Whether a condition changed while the style was being applied, which applies it once more.</summary>
    private bool _contentTriggerRefreshPending;

    /// <summary>Whether the pending condition changes are being settled.</summary>
    private bool _settlingContentTriggers;

    /// <summary>Gets a value indicating whether this thread sets or clears a value of a style or a trigger of a content element, which is no edit of any content that the value reaches.</summary>
    internal static bool IsApplyingStyleValue
    {
        get => _applyingStyleValue;
        private set => _applyingStyleValue = value;
    }

    /// <summary>Tells whether a style or a style it is based on has triggers.</summary>
    /// <param name="style">The style.</param>
    /// <returns>Whether a trigger is found.</returns>
    private static bool HasTriggers(Style style)
    {
        for (var current = style; current is not null; current = current.BasedOn)
        {
            if (current.Triggers.Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the theme style the element takes at present.</summary>
    /// <returns>The theme style, or null when the element is not initialized, overrides the default style or has none.</returns>
    private Style? FindCurrentThemeStyle() =>
        _initialization.IsInitialized && !_themeStyleOverridden ? Controls.DefaultControlStyle.FindThemeStyle(this) : null;

    /// <summary>Observes the triggers of the theme style, replacing the observation of a theme style the element no longer has.</summary>
    /// <param name="style">The theme style, or null when it has no triggers.</param>
    private void ObserveContentThemeTriggers(Style? style)
    {
        if (ReferenceEquals(style, _contentThemeTriggersStyle))
        {
            return;
        }

        var retired = _contentThemeTriggers;
        _contentThemeTriggers = null;
        _contentThemeTriggersStyle = style;
        retired?.Detach();
        if (style is null)
        {
            return;
        }

        _contentThemeTriggers = new(this, style, RequestContentTriggerRefresh);
    }

    /// <summary>Observes the triggers of the style of the element, replacing the observation of a style it no longer has.</summary>
    /// <param name="style">The style, or null when there is none.</param>
    private void ObserveContentStyleTriggers(Style? style)
    {
        if (ReferenceEquals(style, _contentTriggersStyle))
        {
            return;
        }

        var retired = _contentTriggers;
        _contentTriggers = null;
        _contentTriggersStyle = style;
        retired?.Detach();
        if (style is null || !HasTriggers(style))
        {
            return;
        }

        _contentTriggers = new(this, style, RequestContentTriggerRefresh);
    }

    /// <summary>Collects the values of the active triggers of the style of the element.</summary>
    /// <param name="style">The selected style.</param>
    private void CollectContentTriggerValues(Style? style)
    {
        _contentTriggerValues.Clear();
        ObserveContentStyleTriggers(style);
        _contentTriggers?.CollectValues(_contentTriggerValues);
    }

    /// <summary>Replaces the values of the triggers of the style by the ones the active triggers give now.</summary>
    /// <param name="isCurrent">Whether callbacks have preserved the selected style.</param>
    /// <returns>Whether every value belongs to the still-current selection.</returns>
    private bool ApplyContentTriggerValues(Func<bool> isCurrent)
    {
        var applied = _contentTriggeredProperties ??= [];
        var previous = new DependencyProperty[applied.Count];
        applied.CopyTo(previous);
        foreach (var property in previous)
        {
            if (_contentTriggerValues.ContainsKey(property))
            {
                continue;
            }

            _ = applied.Remove(property);
            var applying = IsApplyingStyleValue;
            IsApplyingStyleValue = true;
            try
            {
                ClearStyleTriggerValue(property);
            }
            finally
            {
                IsApplyingStyleValue = applying;
            }

            if (!isCurrent())
            {
                return false;
            }
        }

        foreach (var pair in _contentTriggerValues)
        {
            _ = applied.Add(pair.Key);
            var applying = IsApplyingStyleValue;
            IsApplyingStyleValue = true;
            try
            {
                SetStyleTriggerValue(pair.Key, pair.Value);
            }
            finally
            {
                IsApplyingStyleValue = applying;
            }

            if (!isCurrent())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies the style again after a condition of one of its triggers changed.</summary>
    private void RequestContentTriggerRefresh()
    {
        if (_refreshingContentStyle || _selectingContentStyle || _admittingContentStyle || _contentStylePublicationDepth != 0)
        {
            _contentTriggerRefreshPending = true;
            return;
        }

        RefreshBoundContentStyleValues();
        SettleContentTriggers();
    }

    /// <summary>Applies the style again while conditions changed during the last pass, and reports triggers that never settle.</summary>
    private void SettleContentTriggers()
    {
        if (!_contentTriggerRefreshPending || _settlingContentTriggers || _refreshingContentStyle)
        {
            return;
        }

        _settlingContentTriggers = true;
        try
        {
            for (var pass = 0; _contentTriggerRefreshPending; pass++)
            {
                if (pass == MaximumTriggerPasses)
                {
                    _contentTriggerRefreshPending = false;
                    throw new InvalidOperationException("Style trigger conditions contain an unstable feedback cycle.");
                }

                _contentTriggerRefreshPending = false;
                RefreshBoundContentStyleValues();
            }
        }
        finally
        {
            _settlingContentTriggers = false;
        }
    }
}
