// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Tells the input method how a control wants its text handled. The values are those of the content hints of <c>zwp_text_input_v3</c>. RPF addition.</summary>
[Flags]
public enum TextInputHints
{
    /// <summary>No hint.</summary>
    None = 0,

    /// <summary>The input method may complete words.</summary>
    Completion = 1,

    /// <summary>The input method may check the spelling.</summary>
    Spellcheck = 2,

    /// <summary>The input method may capitalize the first letter of a sentence.</summary>
    AutoCapitalization = 4,

    /// <summary>The input method should type lower case letters.</summary>
    Lowercase = 8,

    /// <summary>The input method should type upper case letters.</summary>
    Uppercase = 16,

    /// <summary>The input method should type title case letters.</summary>
    Titlecase = 32,

    /// <summary>The text is hidden, as in a password.</summary>
    HiddenText = 64,

    /// <summary>The text is sensitive, so the input method should not learn from it.</summary>
    SensitiveData = 128,

    /// <summary>The text is in the Latin alphabet.</summary>
    Latin = 256,

    /// <summary>The control takes several lines.</summary>
    Multiline = 512,
}
