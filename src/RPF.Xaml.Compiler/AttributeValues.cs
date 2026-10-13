// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Converts supported attribute literals into C# expressions.</summary>
internal sealed class AttributeValues
{
    /// <summary>The properties whose literals contain plain text.</summary>
    private static readonly HashSet<string> TextProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Text", "Content", "Title", "Name", "Header", "HeaderStringFormat", "GroupName", "DisplayMemberPath", "SelectedValuePath", "ContentStringFormat",
    ];

    /// <summary>The Boolean property names accepted by the compiler.</summary>
    private static readonly HashSet<string> BooleanProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Topmost", "IsEnabled", "IsChecked", "Focusable", "IsReadOnly", "AcceptsReturn", "AcceptsTab", "IsKeyboardFocused",
        "IsDirectionReversed", "IsMoveToPointEnabled",
        "IsExpanded", "CanContentScroll", "ScrollViewer.CanContentScroll", "LastChildFill", "ClipToBounds", "IsSelected",
        "IsEditable", "IsDropDownOpen", "IsTextSearchEnabled", "IsTextSearchCaseSensitive", "StaysOpenOnEdit", "IsDocumentEnabled",
    ];

    /// <summary>The non-negative integer property names accepted by the compiler.</summary>
    private static readonly HashSet<string> IntegerProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "MaxLength", "CaretIndex", "SelectionStart", "SelectionLength", "Grid.Row", "Grid.Column", "Grid.RowSpan", "Grid.ColumnSpan",
        "SelectedIndex", "Rows", "Columns", "FirstColumn",
    ];

    /// <summary>The finite floating-point properties accepted by the compiler.</summary>
    private static readonly HashSet<string> DoubleProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Width", "Height", "FontSize", "Opacity", "Minimum", "Maximum", "Value", "SmallChange", "LargeChange", "MinHeight", "MaxHeight", "MinWidth", "MaxWidth",
        "ItemWidth", "ItemHeight", "MaxDropDownHeight", "Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom",
    ];

    /// <summary>The source page diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>Initializes a new instance of the <see cref="AttributeValues"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    internal AttributeValues(XamlSyntax syntax) => _syntax = syntax;

    /// <summary>Compiles a supported attribute literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated C# value expression.</returns>
    internal string Parse(XAttribute attribute)
        => attribute.Value.StartsWith('{')
            ? throw _syntax.Error(attribute, "Unsupported markup extension.")
            : ParseValue(attribute);

    /// <summary>Compiles a bitmap URI literal.</summary>
    /// <param name="attribute">The image source attribute.</param>
    /// <returns>The bitmap construction expression.</returns>
    private static string ImageSource(XAttribute attribute)
    {
        var uri = $"new global::System.Uri({XamlSyntax.Quote(attribute.Value)}, global::System.UriKind.RelativeOrAbsolute)";
        return $"new global::System.Windows.Media.Imaging.BitmapImage({uri})";
    }

    /// <summary>Checks whether a Canvas offset uses its automatic positioning value.</summary>
    /// <param name="name">The source property name.</param>
    /// <param name="number">The parsed numeric value.</param>
    /// <returns>Whether the offset is automatic.</returns>
    private static bool IsAutomaticCanvasOffset(string name, double number) =>
        name is "Canvas.Left" or "Canvas.Top" or "Canvas.Right" or "Canvas.Bottom" && double.IsNaN(number);

    /// <summary>Compiles text, resource, and scalar forms for a literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated C# value expression.</returns>
    private string ParseValue(XAttribute attribute)
    {
        if (attribute.Parent?.Name.LocalName is "RowDefinition" or "ColumnDefinition" && attribute.Name.LocalName is "Width" or "Height")
        {
            return GridLength(attribute);
        }

        if (BooleanProperties.Contains(attribute.Name.LocalName))
        {
            return Boolean(attribute);
        }

        if (DoubleProperties.Contains(attribute.Name.LocalName))
        {
            return Number(attribute);
        }

        return IntegerProperties.Contains(attribute.Name.LocalName) ? Integer(attribute) : ParseKnownValue(attribute);
    }

    /// <summary>Compiles the named text, resource, or scalar forms.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated C# value expression.</returns>
    private string ParseKnownValue(XAttribute attribute) => TextProperties.Contains(attribute.Name.LocalName)
        ? XamlSyntax.Quote(attribute.Value)
        : attribute.Name.LocalName switch
        {
            "Source" when attribute.Parent?.Name.LocalName == "Image" => ImageSource(attribute),
            "StartupUri" or "Source" or "NavigateUri" => $"new global::System.Uri({XamlSyntax.Quote(attribute.Value)}, global::System.UriKind.RelativeOrAbsolute)",
            "FontFamily" => $"new global::System.Windows.Media.FontFamily({XamlSyntax.Quote(attribute.Value)})",
            "Background" or "Foreground" or "BorderBrush" => $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)}))",
            "Margin" or "Padding" or "BorderThickness" => Thickness(attribute, "Thickness"),
            "CornerRadius" => Thickness(attribute, "CornerRadius"),
            _ => ParseScalar(attribute),
        };

    /// <summary>Compiles enumeration, number, or Boolean property values.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated scalar value expression.</returns>
    private string ParseScalar(XAttribute attribute) => attribute.Name.LocalName switch
    {
        "HorizontalAlignment" or "VerticalAlignment" => $"global::System.Windows.{attribute.Name.LocalName}.{attribute.Value}",
        "Orientation" => $"global::System.Windows.Controls.Orientation.{attribute.Value}",
        "DockPanel.Dock" or "TabStripPlacement" => $"global::System.Windows.Controls.Dock.{attribute.Value}",
        "SelectionMode" => $"global::System.Windows.Controls.SelectionMode.{attribute.Value}",
        "ExpandDirection" => $"global::System.Windows.Controls.ExpandDirection.{attribute.Value}",
        "Visibility" => $"global::System.Windows.Visibility.{attribute.Value}",
        "FontWeight" => $"global::System.Windows.FontWeights.{attribute.Value}",
        "FontStyle" => $"global::System.Windows.FontStyles.{attribute.Value}",
        "TextAlignment" => $"global::System.Windows.TextAlignment.{attribute.Value}",
        "TextWrapping" => $"global::System.Windows.TextWrapping.{attribute.Value}",
        "VerticalScrollBarVisibility" or "HorizontalScrollBarVisibility" or "ScrollViewer.VerticalScrollBarVisibility" or "ScrollViewer.HorizontalScrollBarVisibility"
            => $"global::System.Windows.Controls.ScrollBarVisibility.{attribute.Value}",
        "TextDecorations" => $"global::System.Windows.TextDecorations.{attribute.Value}",
        "IsIndeterminate" => throw _syntax.Error(attribute, "Indeterminate progress animation is not supported by the portable renderer."),
        "Topmost" or "IsEnabled" or "IsChecked" => Boolean(attribute),
        _ => throw _syntax.Error(attribute, $"Unsupported property '{attribute.Name.LocalName}'."),
    };

    /// <summary>Compiles fixed, automatic, and proportional grid lengths.</summary>
    /// <param name="attribute">The definition length.</param>
    /// <returns>The grid length expression.</returns>
    private string GridLength(XAttribute attribute)
    {
        var text = attribute.Value.Trim();
        if (string.Equals(text, "Auto", StringComparison.OrdinalIgnoreCase))
        {
            return "global::System.Windows.GridLength.Auto";
        }

        var star = text.EndsWith('*');
        var numberText = star ? text[..^1] : text;
        if (star && numberText.Length == 0)
        {
            numberText = "1";
        }

        if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
            !double.IsFinite(number) || number < 0)
        {
            throw _syntax.Error(attribute, "Expected Auto, a non-negative length, or a star weight.");
        }

        var unit = star ? "Star" : "Pixel";
        return $"new global::System.Windows.GridLength({number.ToString("R", CultureInfo.InvariantCulture)}d, global::System.Windows.GridUnitType.{unit})";
    }

    /// <summary>Compiles a number, allowing an unbounded maximum dimension.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated double literal.</returns>
    private string Number(XAttribute attribute)
    {
        if (!double.TryParse(attribute.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw _syntax.Error(attribute, "Expected a finite number.");
        }

        if (attribute.Name.LocalName is "MaxWidth" or "MaxHeight" && double.IsPositiveInfinity(number))
        {
            return "global::System.Double.PositiveInfinity";
        }

        if (IsAutomaticCanvasOffset(attribute.Name.LocalName, number))
        {
            return "global::System.Double.NaN";
        }

        if (!double.IsFinite(number))
        {
            throw _syntax.Error(attribute, "Expected a finite number.");
        }

        return $"{number.ToString("R", CultureInfo.InvariantCulture)}d";
    }

    /// <summary>Requires a Boolean literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated Boolean literal.</returns>
    private string Boolean(XAttribute attribute)
    {
        if (!bool.TryParse(attribute.Value, out var boolean))
        {
            throw _syntax.Error(attribute, "Expected True or False.");
        }

        return boolean ? "true" : "false";
    }

    /// <summary>Requires a non-negative integer literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The invariant integer literal.</returns>
    private string Integer(XAttribute attribute)
    {
        if (!int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ||
            value < (attribute.Name.LocalName == "SelectedIndex" ? -1 : 0) || (attribute.Name.LocalName is "Grid.RowSpan" or "Grid.ColumnSpan" && value == 0))
        {
            throw _syntax.Error(attribute, "Expected a non-negative integer.");
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Requires one, two, or four finite components.</summary>
    /// <param name="attribute">The source thickness or corner-radius attribute.</param>
    /// <param name="type">The runtime value type name.</param>
    /// <returns>The generated value constructor.</returns>
    private string Thickness(XAttribute attribute, string type)
    {
        const int PairedComponents = 2;
        const int EdgeComponents = 4;
        var pieces = attribute.Value.Split(',');
        var values = new double[pieces.Length];
        for (var index = 0; index < pieces.Length; index++)
        {
            if (!double.TryParse(pieces[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out values[index]) || !double.IsFinite(values[index]))
            {
                throw _syntax.Error(attribute, "Expected numeric components.");
            }
        }

        if (values.Length is not (1 or PairedComponents or EdgeComponents))
        {
            throw _syntax.Error(attribute, "Expected one, two, or four numeric components.");
        }

        if (values.Length == PairedComponents)
        {
            values = [values[0], values[1], values[0], values[1]];
        }

        var literals = new string[values.Length];
        for (var index = 0; index < values.Length; index++)
        {
            literals[index] = $"{values[index].ToString("R", CultureInfo.InvariantCulture)}d";
        }

        return $"new global::System.Windows.{type}({string.Join(", ", literals)})";
    }
}
