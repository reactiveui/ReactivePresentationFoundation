// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Specifies when a <c>System.Windows.Controls.ValidationRule</c> runs. </summary>
public enum ValidationStep
{
    /// <summary> Runs the <c>System.Windows.Controls.ValidationRule</c> before any conversion occurs. </summary>
    RawProposedValue = 0,

    /// <summary> Runs the <c>System.Windows.Controls.ValidationRule</c> after the value is converted. </summary>
    ConvertedProposedValue = 1,

    /// <summary> Runs the <c>System.Windows.Controls.ValidationRule</c> after the source is updated. </summary>
    UpdatedValue = 2,

    /// <summary> Runs the <c>System.Windows.Controls.ValidationRule</c> after the value has been committed to the source. </summary>
    CommittedValue = 3,
}
