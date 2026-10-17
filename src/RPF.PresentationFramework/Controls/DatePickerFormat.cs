// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies date formats for a <c>System.Windows.Controls.DatePicker</c>.</summary>
public enum DatePickerFormat
{
    /// <summary>Specifies that the date should be displayed by using unabbreviated days of the week and month names. This value displays a string that is equal
    /// to the string that is returned by the <see cref="DateTime.ToLongDateString()" /> method.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserve the canonical WPF Long enum member name.")]
    Long = 0,

    /// <summary>Specifies that the date should be displayed by using abbreviated days of the week and month names. This value displays a string that is equal to
    /// the string that is returned by the <see cref="DateTime.ToShortDateString()" /> method.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserve the canonical WPF Short enum member name.")]
    Short = 1,
}
