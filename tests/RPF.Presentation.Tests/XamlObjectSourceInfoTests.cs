// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies source information supplied to XAML object lifecycle callbacks.</summary>
public sealed class XamlObjectSourceInfoTests
{
    /// <summary>The element line in the callback fixture.</summary>
    private const int ElementLineNumber = 3;

    /// <summary>The default line number for lifecycle callbacks without source data.</summary>
    private const int DefaultLineNumber = 0;

    /// <summary>The element position in the callback fixture.</summary>
    private const int ElementLinePosition = 2;

    /// <summary>The default line position for lifecycle callbacks without source data.</summary>
    private const int DefaultLinePosition = 0;

    /// <summary>The XAML text places its root element on a known line.</summary>
    private const string Markup = "\n\n<Button xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Content=\"source\" />";

    /// <summary>Checks null validation and the default source information of the public constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicConstructorPreservesInstanceAndUsesDefaultSourceInformation()
    {
        var instance = new object();
        var value = new XamlObjectEventArgs(instance);

        await Assert.That(value.Instance).IsSameReferenceAs(instance);
        await Assert.That(value.ElementLineNumber).IsEqualTo(DefaultLineNumber);
        await Assert.That(value.ElementLinePosition).IsEqualTo(DefaultLinePosition);
        await Assert.That(value.SourceBamlUri).IsNull();
        await Assert.That(static () => new XamlObjectEventArgs(null!)).Throws<ArgumentNullException>();
        foreach (var property in typeof(XamlObjectEventArgs).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            await Assert.That(property.GetSetMethod(nonPublic: true)?.IsPrivate).IsTrue();
        }
    }

    /// <summary>Checks that parsed start-object coordinates and the configured source URI reach the begin-init callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AfterBeginInitReceivesStartObjectSourceCoordinates()
    {
        Uri sourceUri = new("themes/generic.xaml", UriKind.Relative);
        List<XamlObjectEventArgs> beginArgs = [];
        XamlObjectEventArgs? beforeArgs = null;
        XamlObjectEventArgs? afterPropertiesArgs = null;
        XamlObjectEventArgs? endArgs = null;
        var settings = new XamlObjectWriterSettings
        {
            SourceBamlUri = sourceUri,
            AfterBeginInitHandler = (_, args) => beginArgs.Add(args),
            BeforePropertiesHandler = (_, args) => beforeArgs = args,
            AfterPropertiesHandler = (_, args) => afterPropertiesArgs = args,
            AfterEndInitHandler = (_, args) => endArgs = args,
        };

        using var reader = new XamlXmlReader(new StringReader(Markup), new XamlXmlReaderSettings { ProvideLineInfo = true });
        var writer = new XamlObjectWriter(reader.SchemaContext, settings);
        XamlServices.Transform(reader, writer, closeWriter: false);

        await Assert.That(beginArgs.Count).IsEqualTo(1);
        var result = beginArgs[0];
        var button = result.Instance as Button ?? throw new InvalidOperationException("The source callback did not contain a Button.");
        await Assert.That(button.Content).IsEqualTo("source");
        await Assert.That(result.ElementLineNumber).IsEqualTo(ElementLineNumber);
        await Assert.That(result.ElementLinePosition).IsEqualTo(ElementLinePosition);
        await Assert.That(result.SourceBamlUri).IsSameReferenceAs(sourceUri);
        await AssertDefaultSourceInfo(beforeArgs);
        await AssertDefaultSourceInfo(afterPropertiesArgs);
        await AssertDefaultSourceInfo(endArgs);
    }

    /// <summary>The reader base URI takes precedence over the fallback source BAML URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderBaseUriPrecedesSourceBamlUri()
    {
        Uri baseUri = new("https://example.test/view.xaml");
        List<XamlObjectEventArgs> beginArgs = [];
        var settings = new XamlObjectWriterSettings
        {
            SourceBamlUri = new("themes/fallback.xaml", UriKind.Relative),
            AfterBeginInitHandler = (_, args) => beginArgs.Add(args),
        };
        using var reader = new XamlXmlReader(new StringReader(Markup), new XamlXmlReaderSettings { BaseUri = baseUri, ProvideLineInfo = true });
        using var writer = new XamlObjectWriter(reader.SchemaContext, settings);
        XamlServices.Transform(reader, writer, closeWriter: false);
        await Assert.That(beginArgs.Count).IsEqualTo(1);
        var result = beginArgs[0];
        await Assert.That(result.SourceBamlUri!.OriginalString).IsEqualTo(baseUri.OriginalString);
        await Assert.That(result.ElementLineNumber).IsEqualTo(ElementLineNumber);
    }

    /// <summary>Checks that lifecycle callbacks without canonical start-object source data keep default values.</summary>
    /// <param name="args">The callback arguments.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDefaultSourceInfo(XamlObjectEventArgs? args)
    {
        var result = args ?? throw new InvalidOperationException("The lifecycle callback was not received.");
        await Assert.That(result.ElementLineNumber).IsEqualTo(DefaultLineNumber);
        await Assert.That(result.ElementLinePosition).IsEqualTo(DefaultLinePosition);
        await Assert.That(result.SourceBamlUri).IsNull();
    }
}
