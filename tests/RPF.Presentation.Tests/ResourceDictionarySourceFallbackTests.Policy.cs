// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks that source factories obey the same package-origin policy as URI-backed sources.</summary>
public sealed partial class ResourceDictionarySourceFallbackTests
{
    /// <summary>URI-backed and registered sources cannot bypass explicit package bases or ambient package origins.</summary>
    /// <param name="ambientOrigin">Whether the package identity comes from the ambient XPS loader.</param>
    /// <param name="crossPackage">Whether the target is another package rather than a loose file.</param>
    /// <param name="registerSource">Whether an exact factory registration competes with URI conversion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    public async Task SourcesCannotEscapePackageBoundary(bool ambientOrigin, bool crossPackage, bool registerSource)
    {
        using var fixture = new Fixture();
        Uri packageBase = PackUriHelper.Create(new("file:///registered-origin.xps"), new("/page.xaml", UriKind.Relative));
        Uri source = crossPackage
            ? PackUriHelper.Create(new($"file:///other-{Guid.NewGuid():N}.xps"), new("/dictionary.xaml", UriKind.Relative))
            : fixture.Write("external.xaml", DictionaryMarkup);
        var factoryCalled = false;
        if (registerSource)
        {
            ResourceDictionary.RegisterSource(source, () =>
            {
                factoryCalled = true;
                return new ResourceDictionary();
            });
        }

        var dictionary = new ResourceDictionary();
        if (!ambientOrigin)
        {
            ((IUriContext)dictionary).BaseUri = packageBase;
        }

        PropertyInfo activeOrigin = typeof(UIElement).Assembly.GetType("MS.Internal.XpsLoadingContext")!
            .GetProperty("ActivePackageUri", BindingFlags.Static | BindingFlags.NonPublic)!;
        object? previous = activeOrigin.GetValue(null);
        try
        {
            if (ambientOrigin)
            {
                activeOrigin.SetValue(null, packageBase);
            }

            await Assert.That(() => dictionary.Source = source).Throws<FileFormatException>();
            await Assert.That(factoryCalled).IsFalse();
        }
        finally
        {
            activeOrigin.SetValue(null, previous);
        }
    }
}
