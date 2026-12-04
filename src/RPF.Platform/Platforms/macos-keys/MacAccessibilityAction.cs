// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The actions of <c>NSAccessibility</c> that the bridge carries out.</summary>
internal enum MacAccessibilityAction
{
    /// <summary>The element is pressed: <c>accessibilityPerformPress</c>.</summary>
    Press = 0,

    /// <summary>The menu of the element opens: <c>accessibilityPerformShowMenu</c>.</summary>
    ShowMenu = 1,

    /// <summary>The value rises by one step: <c>accessibilityPerformIncrement</c>.</summary>
    Increment = 2,

    /// <summary>The value falls by one step: <c>accessibilityPerformDecrement</c>.</summary>
    Decrement = 3,
}
