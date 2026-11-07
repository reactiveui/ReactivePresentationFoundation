// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Tests;

/// <summary>Checks construction of font family references with a base URI.</summary>
public sealed class FontFamilyBaseUriTests
{
    /// <summary>The relative family reference.</summary>
    private const string RelativeFamily = "./#Example";

    /// <summary>The ordinary family name.</summary>
    private const string FamilyName = "Example";

    /// <summary>The specified absolute base and family source are preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesBaseAndSource()
    {
        var baseUri = new Uri("file:///fonts/document.xaml");
        var family = new FontFamily(baseUri, RelativeFamily);
        await Assert.That(family.BaseUri).IsSameReferenceAs(baseUri);
        await Assert.That(family.Source).IsEqualTo(RelativeFamily);
        await Assert.That(family.ToString()).IsEqualTo(RelativeFamily);
        await Assert.That(new FontFamily(FamilyName).BaseUri).IsNull();
    }

    /// <summary>A null name is rejected before a relative base URI is checked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatesInputsInWpfOrder()
    {
        var relative = new Uri("fonts/", UriKind.Relative);
        var nullName = await Assert.That(() => new FontFamily(relative, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(nullName!.ParamName).IsEqualTo("familyName");
        var invalidBase = await Assert.That(() => new FontFamily(relative, FamilyName)).ThrowsExactly<ArgumentException>();
        await Assert.That(invalidBase!.ParamName).IsEqualTo("baseUri");
        await Assert.That(new FontFamily(null, FamilyName).BaseUri).IsNull();
    }
}
