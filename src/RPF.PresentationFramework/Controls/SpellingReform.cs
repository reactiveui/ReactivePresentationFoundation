// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies the spelling reform rules used by the spellchecker of the text editing control (i.e. <see cref="TextBox" /> or <see cref="RichTextBox" />).</summary>
public enum SpellingReform
{
    /// <summary>Use spelling rules from both before and after the spelling reform.</summary>
    PreAndPostreform = 0,

    /// <summary>Use spelling rules from before the spelling reform.</summary>
    Prereform = 1,

    /// <summary>Use spelling rules from after the spelling reform.</summary>
    Postreform = 2,
}
