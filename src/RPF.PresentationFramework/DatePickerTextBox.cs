// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Edits the date text shown by a date picker.</summary>
public sealed class DatePickerTextBox : TextBox
{
    /// <summary>Applies the template using the text box template behaviour.</summary>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF DatePickerTextBox public override.")]
    public override void OnApplyTemplate() => base.OnApplyTemplate();

    /// <summary>Handles focus by using the text box focus behaviour.</summary>
    /// <param name="e">The routed event data.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the pinned WPF DatePickerTextBox protected override.")]
    protected override void OnGotFocus(RoutedEventArgs e) => base.OnGotFocus(e);
}
