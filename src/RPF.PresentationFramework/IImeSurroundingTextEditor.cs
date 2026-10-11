// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Implemented by text editors that let a native input method delete the text around their caret.</summary>
internal interface IImeSurroundingTextEditor
{
    /// <summary>Deletes text around the caret.</summary>
    /// <param name="before">The number of UTF-16 code units to delete before the caret.</param>
    /// <param name="after">The number of UTF-16 code units to delete after the caret.</param>
    /// <returns>Whether the text was deleted.</returns>
    bool DeleteSurroundingText(int before, int after);
}
