// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the name of the visual style that <see cref="SystemParameters"/> reports.</summary>
public sealed class UxThemeNameTests
{
    /// <summary>The path that Windows reports for the Aero style.</summary>
    private const string AeroPath = "C:\\Windows\\resources\\Themes\\Aero\\Aero.msstyles";

    /// <summary>Away from Windows the Aero look and its color scheme are reported, which is what the ribbon needs to choose its template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OtherSystemsReportAero()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        await Assert.That(SystemParameters.UxThemeName).IsEqualTo("Aero");
        await Assert.That(SystemParameters.UxThemeColor).IsEqualTo("NormalColor");
    }

    /// <summary>The name is the file name of the style without its extension, as WPF takes it from the path that Windows reports.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NameIsTheFileNameWithoutExtension()
    {
        var type = typeof(SystemParameters).Assembly.GetType("System.Windows.UxThemeInfo")!;
        var method = type.GetMethod("NameFromPath", BindingFlags.Static | BindingFlags.NonPublic)!;

        await Assert.That(method.Invoke(null, [AeroPath])).IsEqualTo("Aero");
        await Assert.That(method.Invoke(null, ["Luna"])).IsEqualTo("Luna");
        await Assert.That(method.Invoke(null, ["/usr/share/themes/Dark.theme.msstyles"])).IsEqualTo("Dark.theme");
    }
}
#endif
