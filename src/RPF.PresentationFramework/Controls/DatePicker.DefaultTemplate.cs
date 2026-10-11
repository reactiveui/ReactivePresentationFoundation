// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Registers the default style key of the date picker and moves it to its visual states.</summary>
public partial class DatePicker
{
    /// <summary>Initializes static members of the <see cref="DatePicker"/> class: the type is the default style key, as in WPF.</summary>
    static DatePicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(typeof(DatePicker)));
        IsEnabledProperty.OverrideMetadata(typeof(DatePicker), new UIPropertyMetadata(OnVisualStatePropertyChanged));
        LanguageProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(OnLanguageChanged));
    }

    /// <summary>Moves the date picker to the disabled or the normal state, as <c>DatePicker.ChangeVisualState</c> of WPF does.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        if (IsEnabled)
        {
            _ = VisualStateManager.GoToState(this, VisualStates.StateNormal, useTransitions);
        }
        else
        {
            VisualStates.GoToState(this, useTransitions, VisualStates.StateDisabled, VisualStates.StateNormal);
        }

        base.ChangeVisualState(useTransitions);
    }
}
