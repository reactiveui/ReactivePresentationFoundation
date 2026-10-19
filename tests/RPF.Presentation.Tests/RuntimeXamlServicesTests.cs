// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies runtime XAML can construct ordinary WPF presentation graphs.</summary>
[NotInParallel]
public sealed class RuntimeXamlServicesTests
{
    /// <summary>The shared runtime-loaded WPF visual graph.</summary>
    private const string Markup = """
        <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                Padding="6"
                Background="#FFFFFF"
                BorderBrush="#4C51BF">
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

    /// <summary>The distinctive brush color used by runtime XAML conversion assertions.</summary>
    private const string BrushColor = "#123456";

    /// <summary>An opacity that requires object-form serialization to preserve brush state.</summary>
    private const double PartialOpacity = 0.5;

    /// <summary>The initial offset supplied to a runtime attachable-property binding.</summary>
    private const double InitialOffset = 12.5;

    /// <summary>The replacement offset supplied to a runtime attachable-property binding.</summary>
    private const double UpdatedOffset = 27.75;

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

    /// <summary>Runtime XAML resolves an attachable setter member to its dependency-property identifier before providing a binding.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ParseInstallsBindingOnAttachableDependencyProperty()
    {
        const string markup = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    Canvas.Left="{Binding Offset}" />
            """;
        var target = await Assert.That(XamlServices.Parse(markup)).IsTypeOf<Border>();
        var source = new OffsetModel { Offset = InitialOffset };
        target!.DataContext = source;
        var expression = target.GetBindingExpression(Canvas.LeftProperty);
        var initial = Canvas.GetLeft(target);
        source.Offset = UpdatedOffset;
        var updated = Canvas.GetLeft(target);

        await Assert.That(expression).IsNotNull();
        await Assert.That(initial).IsEqualTo(InitialOffset);
        await Assert.That(updated).IsEqualTo(UpdatedOffset);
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

    /// <summary>Brush metadata supplies the reversible converter required by runtime XAML and object serialization.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BrushConverterMatchesWpfStringContract()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Brush));
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(typeof(string))).IsTrue();
        var brush = await Assert.That(converter.ConvertFromInvariantString(BrushColor)).IsTypeOf<SolidColorBrush>();
        await Assert.That(brush!.Color).IsEqualTo(Color.Parse(BrushColor));
        await Assert.That(converter.ConvertToInvariantString(brush)).IsEqualTo("#FF123456");
        await Assert.That(() => converter.ConvertFromInvariantString(string.Empty)).ThrowsException();
    }

    /// <summary>The WPF value serializer preserves scalar solid brushes and rejects state it cannot represent.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BrushValueSerializerPreservesOnlyCompleteScalarState()
    {
        var serializer = new System.Windows.Media.Converters.BrushValueSerializer();
        await Assert.That(serializer.CanConvertFromString(BrushColor, context: null!)).IsTrue();
        var brush = await Assert.That(serializer.ConvertFromString(BrushColor, context: null!)).IsTypeOf<SolidColorBrush>();
        var scalarBrush = brush!;
        await Assert.That(serializer.CanConvertToString(scalarBrush, context: null!)).IsTrue();
        await Assert.That(serializer.ConvertToString(scalarBrush, context: null!)).IsEqualTo("#FF123456");

        scalarBrush.Opacity = PartialOpacity;
        await Assert.That(serializer.CanConvertToString(scalarBrush, context: null!)).IsFalse();

        var serialized = XamlServices.Save(new Border { Background = scalarBrush });
        var roundTrip = await Assert.That(XamlServices.Parse(serialized)).IsTypeOf<Border>();
        var roundTripBrush = await Assert.That(roundTrip!.Background).IsTypeOf<SolidColorBrush>();
        await Assert.That(roundTripBrush!.Color).IsEqualTo(Color.Parse(BrushColor));
        await Assert.That(roundTripBrush.Opacity).IsEqualTo(PartialOpacity);
    }

    /// <summary>Verifies the structural values shared by parsed and round-tripped graphs.</summary>
    /// <param name="result">The graph root.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertGraph(object result)
    {
        await Assert.That(result is Border).IsTrue();
        var border = (Border)result;
        await Assert.That(border.Padding).IsEqualTo(new(Padding));
        var background = await Assert.That(border.Background).IsTypeOf<SolidColorBrush>();
        var borderBrush = await Assert.That(border.BorderBrush).IsTypeOf<SolidColorBrush>();
        await Assert.That(background!.Color).IsEqualTo(Colors.White);
        await Assert.That(borderBrush!.Color).IsEqualTo(Color.Parse("#4C51BF"));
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

    /// <summary>Supplies a mutable offset to the runtime attachable-property binding.</summary>
    private sealed class OffsetModel : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the canvas offset.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "SST1473",
            Justification = "Canonical WPF contract: exact double identity controls whether this binding source publishes a dependency-property replacement.")]
        public double Offset
        {
            get;
            set
            {
                if (field.Equals(value))
                {
                    return;
                }

                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Offset)));
            }
        }
    }
}
