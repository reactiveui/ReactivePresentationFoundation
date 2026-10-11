// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Spelling;

/// <summary>One error that the Windows spell checker found in a text (<c>ISpellingError</c>).</summary>
/// <param name="Start">The UTF-16 offset of the first character of the error.</param>
/// <param name="Length">The number of UTF-16 units of the error.</param>
/// <param name="Action">What to do about the error.</param>
/// <param name="Replacement">The replacement, for <see cref="WindowsSpellingErrorAction.Replace"/>; otherwise an empty text.</param>
internal readonly record struct WindowsSpellingError(int Start, int Length, WindowsSpellingErrorAction Action, string Replacement);
