// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies runtime XAML can construct ordinary WPF presentation graphs.</summary>
[NotInParallel]
public sealed class RuntimeXamlServicesTests
{
    /// <summary>The shared runtime-loaded WPF visual graph.</summary>
    private const string Markup = """
        <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                Padding="6">
          <StackPanel Orientation="Vertical">
            <TextBlock Text="Runtime XAML" FontFamily="Arial" FontSize="16" />
            <TextBlock Text="Nested content" Margin="0,4,0,0" />
          </StackPanel>
        </Border>
        """;

    /// <summary>The parsed uniform padding.</summary>
    private const double Padding = 6;

    /// <summary>The expected child count.</summary>
    private const int ChildCount = 2;

    /// <summary>The parsed heading font size.</summary>
    private const double HeadingFontSize = 16;

    /// <summary>The explicit non-default font family carried through the graph.</summary>
    private const string HeadingFontFamily = "Arial";

    /// <summary>The parsed detail top margin.</summary>
    private const double DetailTopMargin = 4;

    /// <summary>The font family used to verify the reversible WPF converter contract.</summary>
    private const string FamilyName = "Segoe UI";

    /// <summary>Runtime loading resolves the WPF presentation namespace and implicit panel children.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ParseBuildsNestedPresentationGraph()
    {
        var result = XamlServices.Parse(Markup);
        await AssertGraph(result);
    }

    /// <summary>Runtime save output can be parsed into an equivalent presentation graph.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SaveAndParseRoundTripsPresentationGraph()
    {
        var original = XamlServices.Parse(Markup);
        var serialized = XamlServices.Save(original);
        var result = XamlServices.Parse(serialized);
        await AssertGraph(result);
    }

    /// <summary>Font-family metadata supplies the reversible converter required by object serialization.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FontFamilyConverterMatchesWpfStringContract()
    {
        var converter = TypeDescriptor.GetConverter(typeof(FontFamily));
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsTrue();
        var family = await Assert.That(converter.ConvertFromInvariantString(FamilyName)).IsTypeOf<FontFamily>();
        await Assert.That(family!.Source).IsEqualTo(FamilyName);
        await Assert.That(converter.ConvertToInvariantString(family)).IsEqualTo(FamilyName);
        await Assert.That(() => converter.ConvertFromInvariantString(string.Empty)).Throws<NotSupportedException>();
    }

    /// <summary>Verifies the structural values shared by parsed and round-tripped graphs.</summary>
    /// <param name="result">The graph root.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertGraph(object result)
    {
        await Assert.That(result is Border).IsTrue();
        var border = (Border)result;
        await Assert.That(border.Padding).IsEqualTo(new(Padding));
        await Assert.That(border.Child is StackPanel).IsTrue();
        var panel = (StackPanel)border.Child;
        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(panel.Children.Count).IsEqualTo(ChildCount);
        await Assert.That(panel.Children[0] is TextBlock).IsTrue();
        await Assert.That(panel.Children[1] is TextBlock).IsTrue();
        var heading = (TextBlock)panel.Children[0];
        var detail = (TextBlock)panel.Children[1];
        await Assert.That(heading.Text).IsEqualTo("Runtime XAML");
        await Assert.That(heading.FontFamily.Source).IsEqualTo(HeadingFontFamily);
        await Assert.That(heading.FontSize).IsEqualTo(HeadingFontSize);
        await Assert.That(detail.Text).IsEqualTo("Nested content");
        await Assert.That(detail.Margin).IsEqualTo(new(0, DetailTopMargin, 0, 0));
    }
}
