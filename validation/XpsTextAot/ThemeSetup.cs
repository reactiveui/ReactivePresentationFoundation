// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Makes the Aero2 theme part of the executable, as an application does that uses no other type of the theme assembly.</summary>
public static class ThemeSetup
{
    /// <summary>Registers the Aero2 theme, which gives the document viewer its template.</summary>
    [Before(Assembly)]
    public static void RegisterThemes() => Themes.Aero2Theme.Register();
}
