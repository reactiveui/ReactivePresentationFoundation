// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>
/// The state that the focused control asks of the native input method: the preferred state, conversion mode and sentence mode of
/// <see cref="InputMethod"/> and the content hints. A value of <c>DoNotCare</c> leaves that part of the input method as it is. RPF addition.
/// </summary>
/// <param name="State">Whether the input method is on or off.</param>
/// <param name="ConversionMode">The conversion mode.</param>
/// <param name="SentenceMode">The sentence mode.</param>
/// <param name="Hints">The content hints.</param>
public readonly record struct TextInputMode(InputMethodState State, ImeConversionModeValues ConversionMode, ImeSentenceModeValues SentenceMode, TextInputHints Hints);
