// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks installed composite files whose names belong to built-in composite families.</summary>
[NotInParallel]
public sealed class SystemCompositeFontCollisionTests
{
    /// <summary>The baseline of the installed file, distinct from the built-in baseline.</summary>
    private const double FileBaseline = 0.5;

    /// <summary>Installed copies do not repeat the built-in family or its typefaces.</summary>
    /// <param name="name">The installed copy's family name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Global User Interface")]
    [Arguments("global monospace")]
    [Arguments("Global Sans Serif")]
    [Arguments("GLOBAL SERIF")]
    public async Task InstalledCopyDoesNotRepeatBuiltInFamily(string name)
    {
        using var scope = SystemFontScope.CreateEmpty();
        var expectedTypefaces = Fonts.SystemTypefaces.Count;
        var expectedBaseline = new FontFamily(name).Baseline;
        await File.WriteAllTextAsync(Path.Combine(scope.Folder, "installed.compositefont"), CreateComposite(name));
        await File.WriteAllTextAsync(Path.Combine(scope.Folder, "custom.compositefont"), CreateComposite("Rpf Custom Composite"));
        scope.Activate();

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var family in Fonts.SystemFontFamilies)
        {
            await Assert.That(names.Add(family.Source)).IsTrue().Because(family.Source);
        }

        await Assert.That(names.Count).IsEqualTo(SystemCompositeFont.All.Length + 1);
        await Assert.That(names.Contains(name)).IsTrue();
        await Assert.That(names.Contains("Rpf Custom Composite")).IsTrue();
        await Assert.That(Fonts.SystemTypefaces.Count).IsEqualTo(expectedTypefaces + 1);
        await Assert.That(new FontFamily(name).Baseline).IsEqualTo(expectedBaseline);
    }

    /// <summary>An explicit location still exposes a file whose name is a built-in family name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitLocationKeepsBuiltInNamedFile()
    {
        using var scope = SystemFontScope.CreateEmpty();
        await File.WriteAllTextAsync(Path.Combine(scope.Folder, "installed.compositefont"), CreateComposite("Global User Interface"));

        var families = Fonts.GetFontFamilies(new Uri(scope.Folder + Path.DirectorySeparatorChar));

        await Assert.That(families.Count).IsEqualTo(1);
        foreach (var family in families)
        {
            await Assert.That(family.Source.EndsWith("#Global User Interface", StringComparison.Ordinal)).IsTrue();
            await Assert.That(family.Baseline).IsEqualTo(FileBaseline);
            await Assert.That(family.GetTypefaces().Count).IsEqualTo(1);
        }
    }

    /// <summary>Creates a composite with metrics different from the built-in font.</summary>
    /// <param name="name">The family name.</param>
    /// <returns>The composite font XML.</returns>
    private static string CreateComposite(string name) => $$"""
        <FontFamily xmlns="http://schemas.microsoft.com/winfx/2006/xaml/composite-font"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:s="clr-namespace:System;assembly=mscorlib" Baseline="0.5" LineSpacing="1">
          <FontFamily.FamilyNames><s:String x:Key="en-US">{{name}}</s:String></FontFamily.FamilyNames>
          <FontFamily.FamilyTypefaces><FamilyTypeface Weight="Normal" /></FontFamily.FamilyTypefaces>
          <FontFamily.FamilyMaps><FontFamilyMap Target="Arial" /></FontFamily.FamilyMaps>
        </FontFamily>
        """;
}
