// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>The ways a print dialog of a platform host ends.</summary>
public enum PrintDialogOutcome
{
    /// <summary>The user gave the dialog up and nothing was chosen.</summary>
    Cancel,

    /// <summary>The user chose to print.</summary>
    Print,

    /// <summary>The user applied the choices without printing: the choices count, but <c>ShowDialog</c> returns false.</summary>
    Apply,
}
