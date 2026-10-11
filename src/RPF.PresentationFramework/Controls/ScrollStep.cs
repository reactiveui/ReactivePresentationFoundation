// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Identifies the size of a scroll step.</summary>
internal enum ScrollStep
{
    /// <summary>One line.</summary>
    Line,

    /// <summary>One viewport.</summary>
    Page,

    /// <summary>One mouse wheel notch.</summary>
    Wheel,
}
