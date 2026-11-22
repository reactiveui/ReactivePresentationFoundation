// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>A stretch of the text of a control that is in one language.</summary>
/// <param name="Start">The UTF-16 offset of the first character.</param>
/// <param name="End">The offset behind the last character.</param>
/// <param name="Language">The IETF language tag.</param>
internal readonly record struct SpellLanguageRun(int Start, int End, string Language);
