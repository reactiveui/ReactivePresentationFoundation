// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Describes whether a <c>System.Windows.Controls.ValidationError</c> object has been added or cleared. </summary>
public enum ValidationErrorEventAction
{
    /// <summary> A new <c>System.Windows.Controls.ValidationError</c> object has been detected. </summary>
    Added = 0,

    /// <summary> An existing <c>System.Windows.Controls.ValidationError</c> object has been cleared. </summary>
    Removed = 1,
}
