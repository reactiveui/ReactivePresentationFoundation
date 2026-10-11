// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Registers the default style key and carries the notifications that hosting date pickers use.</summary>
public partial class Calendar
{
    /// <summary>Initializes static members of the <see cref="Calendar"/> class: the type is the default style key, as in WPF.</summary>
    static Calendar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Calendar), new FrameworkPropertyMetadata(typeof(Calendar)));
        LanguageProperty.OverrideMetadata(typeof(Calendar), new FrameworkPropertyMetadata(OnLanguageChanged));
    }

    /// <summary>Occurs after an available day button is activated by the user.</summary>
    internal event EventHandler? DayButtonActivated;

    /// <summary>Occurs when a generated day or period button receives a preview key.</summary>
    internal event EventHandler<KeyEventArgs>? DayOrMonthPreviewKeyDown;

    /// <summary>Notifies hosting date pickers independently of programmatic date selection.</summary>
    internal void NotifyDayButtonActivated() => DayButtonActivated?.Invoke(this, EventArgs.Empty);

    /// <summary>Forwards generated cell input to a hosting date picker.</summary>
    /// <param name="e">The original preview key event.</param>
    internal void NotifyDayOrMonthPreviewKeyDown(KeyEventArgs e) => DayOrMonthPreviewKeyDown?.Invoke(this, e);
}
