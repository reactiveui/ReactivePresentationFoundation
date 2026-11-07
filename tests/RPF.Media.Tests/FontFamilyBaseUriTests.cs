// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;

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

    /// <summary>The implemented reference members retain WPF's declared metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredMetadataMatchesWpfReference()
    {
        var type = typeof(FontFamily);
        var context = new NullabilityInfoContext();
        var baseUri = type.GetProperty(nameof(FontFamily.BaseUri))!;
        var source = type.GetProperty(nameof(FontFamily.Source))!;
        var constructor = type.GetConstructor([typeof(Uri), typeof(string)])!;
        var equals = type.GetMethod(nameof(Equals), [typeof(object)])!;
        await Assert.That(context.Create(baseUri).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(source).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(constructor.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(constructor.GetParameters()[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(equals.GetParameters()[0].Name).IsEqualTo("o");
        await Assert.That(baseUri.GetMethod!.GetCustomAttribute<CompilerGeneratedAttribute>()).IsNull();
        await Assert.That(source.GetMethod!.GetCustomAttribute<CompilerGeneratedAttribute>()).IsNull();
    }
}
