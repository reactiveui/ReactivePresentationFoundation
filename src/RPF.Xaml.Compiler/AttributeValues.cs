// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Converts supported attribute literals into C# expressions.</summary>
internal sealed class AttributeValues
{
    /// <summary>The source page diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>Initializes a new instance of the <see cref="AttributeValues"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    internal AttributeValues(XamlSyntax syntax) => _syntax = syntax;

    /// <summary>Compiles a supported attribute literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated C# value expression.</returns>
    internal string Parse(XAttribute attribute)
    {
        if (attribute.Value.StartsWith('{'))
        {
            throw _syntax.Error(attribute, "Unsupported markup extension.");
        }

        return attribute.Name.LocalName switch
        {
            "Text" or "Content" or "Title" or "Name" => XamlSyntax.Quote(attribute.Value),
            "StartupUri" or "Source" => $"new global::System.Uri({XamlSyntax.Quote(attribute.Value)}, global::System.UriKind.RelativeOrAbsolute)",
            "Background" or "Foreground" or "BorderBrush" => $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)}))",
            "Margin" or "Padding" => Thickness(attribute, "Thickness"),
            "CornerRadius" => Thickness(attribute, "CornerRadius"),
            _ => ParseScalar(attribute),
        };
    }

    /// <summary>Compiles enumeration, number, or Boolean property values.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated scalar value expression.</returns>
    private string ParseScalar(XAttribute attribute) => attribute.Name.LocalName switch
    {
        "HorizontalAlignment" or "VerticalAlignment" => $"global::System.Windows.{attribute.Name.LocalName}.{attribute.Value}",
        "Orientation" => $"global::System.Windows.Controls.Orientation.{attribute.Value}",
        "Width" or "Height" or "FontSize" or "Opacity" => Number(attribute),
        "Topmost" or "IsEnabled" or "IsChecked" => Boolean(attribute),
        _ => throw _syntax.Error(attribute, $"Unsupported property '{attribute.Name.LocalName}'."),
    };

    /// <summary>Requires a finite floating-point literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated double literal.</returns>
    private string Number(XAttribute attribute)
    {
        if (!double.TryParse(attribute.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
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
