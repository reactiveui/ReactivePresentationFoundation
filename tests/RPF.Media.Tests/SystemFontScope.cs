// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>A temporary font directory that replaces the platform font collection while it is alive.</summary>
internal sealed class SystemFontScope : IDisposable
{
    /// <summary>The OpenType weight of a regular face.</summary>
    internal const int Regular = 400;

    /// <summary>The OpenType weight of a bold face.</summary>
    internal const int Bold = 700;

    /// <summary>The OpenType weight of a light face.</summary>
    internal const int Light = 300;

    /// <summary>The name of the family with regular, bold and italic faces in separate files.</summary>
    internal const string Sample = "Rpf Sample";

    /// <summary>The name of the family with a regular face only.</summary>
    internal const string Alpha = "Rpf Alpha";

    /// <summary>The name of a second family with a regular face only.</summary>
    internal const string Beta = "Rpf Beta";

    /// <summary>The name of the family in a font collection file.</summary>
    internal const string Pair = "Rpf Pair";

    /// <summary>The typographic name of the family whose legacy name is different.</summary>
    internal const string Typo = "Rpf Typo";

    /// <summary>The name of a family that is not installed.</summary>
    internal const string Missing = "No Such Family";

    /// <summary>The face name of a regular face.</summary>
    internal const string RegularFace = "Regular";

    /// <summary>The locale name of English (United States).</summary>
    internal const string English = "en-us";

    /// <summary>The baseline of the composite fonts in em units.</summary>
    internal const double CompositeBaseline = 0.9;

    /// <summary>The line spacing of the composite fonts in em units.</summary>
    internal const double CompositeLineSpacing = 1.2;

    /// <summary>The x-height of the composite typefaces in em units.</summary>
    internal const double CompositeXHeight = 0.3;

    /// <summary>The capital height of the composite typefaces in em units.</summary>
    internal const double CompositeCapsHeight = 0.5;

    /// <summary>The underline position of the composite typefaces in em units.</summary>
    internal const double CompositeUnderlinePosition = -0.1;

    /// <summary>The underline and strikethrough thickness of the composite typefaces in em units.</summary>
    internal const double CompositeThickness = 0.05;

    /// <summary>The French language identifier of the OpenType name table.</summary>
    private const int FrenchLanguageId = 0x040C;

    /// <summary>The OpenType legacy family name identifier.</summary>
    private const int LegacyFamilyId = 1;

    /// <summary>The OpenType typographic family name identifier.</summary>
    private const int TypographicFamilyId = 16;

    /// <summary>The OpenType typographic face name identifier.</summary>
    private const int TypographicFaceId = 17;

    /// <summary>The OpenType width class of a normal face.</summary>
    private const int NormalWidth = 5;

    /// <summary>The size of the file that is not a font.</summary>
    private const int BrokenFontBytes = 16;

    /// <summary>The number of bytes kept of the truncated font.</summary>
    private const int TruncatedFontBytes = 40;

    /// <summary>Initializes a new instance of the <see cref="SystemFontScope"/> class with an empty directory.</summary>
    private SystemFontScope()
    {
        Folder = Path.Combine(Path.GetTempPath(), $"rpf-system-fonts-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(Folder);
    }

    /// <summary>Gets the directory that holds the fixture fonts.</summary>
    internal string Folder { get; }

    /// <summary>Restores the platform font collection and deletes the directory.</summary>
    public void Dispose()
    {
        SystemFontCatalog.UseDirectories(null);
        Directory.Delete(Folder, recursive: true);
    }

    /// <summary>Creates a scope whose directory holds a set of families chosen to cover regular, bold, italic, collection and localized faces, and makes it the platform collection.</summary>
    /// <returns>The active scope.</returns>
    internal static SystemFontScope CreateSample()
    {
        var scope = new SystemFontScope();
        scope.Write("sample/RpfSample-Regular.ttf", ControlledTrueTypeFont.CreateSystemFace(Sample, RegularFace, Regular, italic: false));
        scope.Write("sample/RpfSample-Bold.ttf", ControlledTrueTypeFont.CreateSystemFace(Sample, "Bold", Bold, italic: false));
        scope.Write("sample/RpfSample-Italic.ttf", ControlledTrueTypeFont.CreateSystemFace(Sample, "Italic", Regular, italic: true));
        scope.Write(
            "pair.ttc",
            ControlledTrueTypeFont.CreateSystemCollection(static index => index == 0
                ? ControlledTrueTypeFont.CreateSystemFace(Pair, RegularFace, Regular, italic: false)
                : ControlledTrueTypeFont.CreateSystemFace(Pair, "Bold", Bold, italic: false)));
        scope.Write("alpha.ttf", ControlledTrueTypeFont.CreateSystemFace(Alpha, RegularFace, Regular, italic: false));
        scope.Write("beta.ttf", ControlledTrueTypeFont.CreateSystemFace(Beta, RegularFace, Regular, italic: false));
        scope.Write(
            "typo.ttf",
            ControlledTrueTypeFont.CreateSystemFace(
                "Rpf Typo Light",
                RegularFace,
                Light,
                italic: false,
                width: NormalWidth,
                new ControlledTrueTypeFont.FamilyName(TypographicFamilyId, Typo),
                new ControlledTrueTypeFont.FamilyName(TypographicFaceId, "Light"),
                new ControlledTrueTypeFont.FamilyName(TypographicFamilyId, "Rpf Typographie", FrenchLanguageId)));
        scope.Write(
            "localized.ttf",
            ControlledTrueTypeFont.CreateSystemFace(
                "Rpf Localized",
                RegularFace,
                Regular,
                italic: false,
                width: NormalWidth,
                new ControlledTrueTypeFont.FamilyName(LegacyFamilyId, "Rpf Localisé", FrenchLanguageId)));
        scope.Write("broken.ttf", new byte[BrokenFontBytes]);
        scope.Write("truncated.ttf", ControlledTrueTypeFont.CreateSystemFace("Rpf Truncated", RegularFace, Regular, italic: false)[..TruncatedFontBytes]);
        File.WriteAllText(Path.Combine(scope.Folder, "readme.txt"), "not a font");
        scope.Activate();
        return scope;
    }

    /// <summary>Creates an active scope with an empty directory.</summary>
    /// <returns>The active scope.</returns>
    internal static SystemFontScope CreateEmpty()
    {
        var scope = new SystemFontScope();
        scope.Activate();
        return scope;
    }

    /// <summary>Writes a plain regular face of a family below the scope directory.</summary>
    /// <param name="relativePath">The path below the scope directory.</param>
    /// <param name="family">The family name.</param>
    internal void WriteRegular(string relativePath, string family) =>
        Write(relativePath, ControlledTrueTypeFont.CreateSystemFace(family, RegularFace, Regular, italic: false));

    /// <summary>Writes a file below the scope directory, creating its folder.</summary>
    /// <param name="relativePath">The path below the scope directory.</param>
    /// <param name="bytes">The file content.</param>
    internal void Write(string relativePath, byte[] bytes)
    {
        var path = Path.Combine(Folder, relativePath);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>Makes the directory of the scope the platform font collection.</summary>
    internal void Activate() => SystemFontCatalog.UseDirectories([Folder]);
}
