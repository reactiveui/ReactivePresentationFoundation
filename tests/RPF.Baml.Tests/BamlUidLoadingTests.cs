// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Controls;

namespace RPF.Baml.Tests;

/// <summary>Checks that the loader keeps <c>x:Uid</c> wherever the compiler wrote it, not only inside deferred content.</summary>
[NotInParallel]
public sealed class BamlUidLoadingTests
{
    /// <summary>The full name of the button type.</summary>
    private const string ButtonType = "System.Windows.Controls.Button";

    /// <summary>The full name of the text block type.</summary>
    private const string TextBlockType = "System.Windows.Controls.TextBlock";

    /// <summary>The uid of the root.</summary>
    private const string RootUid = "Button_1";

    /// <summary>The known property that holds the content of a content control.</summary>
    private const string ContentProperty = "ContentControl_Content";

    /// <summary>The uid of the root is set on the element that the loader creates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootUidIsSet()
    {
        var document = new BamlTestDocument().Start().Element(ButtonType, RootUid).Property(ContentProperty, "Save").EndElement().End();
        await using var stream = document.ToStream();

        var root = new BamlComponentLoader().LoadRoot(stream, PageUri(), null);

        var button = await Assert.That(root).IsTypeOf<Button>();
        await Assert.That(button!.Uid).IsEqualTo(RootUid);
        await Assert.That(button.Content).IsEqualTo("Save");
    }

    /// <summary>Any element of the document gets its uid, not only the root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UidIsSetOnAnotherElementType()
    {
        var document = new BamlTestDocument().Start().Element(TextBlockType, "Text_1").EndElement().End();
        await using var stream = document.ToStream();

        var root = new BamlComponentLoader().LoadRoot(stream, PageUri(), null);

        var text = await Assert.That(root).IsTypeOf<TextBlock>();
        await Assert.That(text!.Uid).IsEqualTo("Text_1");
    }

    /// <summary>Builds the pack URI that the tests give their roots.</summary>
    /// <returns>The pack URI.</returns>
    private static Uri PageUri() => PackUriHelper.Create(new("application://"), new("/Fixture;component/page.xaml", UriKind.Relative));
}
