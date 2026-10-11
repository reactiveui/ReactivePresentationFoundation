// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Keeps the line tests independent of the fonts installed on the machine.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>The application switch of the composite font fallback of the managed shaper.</summary>
    private const string FallbackSwitchName = "RPF.TextFormatterFontFallbackEnabled";

    /// <summary>Switches the composite font fallback of the managed shaper off, so that characters the test font lacks are measured with its missing glyph.</summary>
    [Before(Class)]
    public static void DisableFontFallback() => ReflectionFallbackCacheIsolation.SetSwitch(FallbackSwitchName, false);

    /// <summary>Switches the composite font fallback of the managed shaper on again.</summary>
    [After(Class)]
    public static void RestoreFontFallback() => ReflectionFallbackCacheIsolation.SetSwitch(FallbackSwitchName, true);
}
