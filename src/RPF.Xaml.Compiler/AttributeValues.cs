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
        "Text", "Content", "Title", "Name", "Header", "HeaderStringFormat", "GroupName", "DisplayMemberPath", "SelectedValuePath", "ContentStringFormat", "Password", "ToolTip", "CommandParameter",
        "DataContext",
    ];

    /// <summary>The Boolean property names accepted by the compiler.</summary>
    private static readonly HashSet<string> BooleanProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "IsCheckable", "IsSubmenuOpen", "StaysOpenOnClick", "Topmost", "IsEnabled", "IsChecked", "Focusable", "IsReadOnly", "AcceptsReturn", "AcceptsTab", "IsKeyboardFocused", "HasError",
        "IsDirectionReversed", "IsMoveToPointEnabled", "IsIndeterminate",
        "IsExpanded", "HasHeader", "CanContentScroll", "ScrollViewer.CanContentScroll", "LastChildFill", "ClipToBounds", "IsSelected", "IsSynchronizedWithCurrentItem", "RetainsContent",
        "IsEditable", "IsDropDownOpen", "IsTextSearchEnabled", "IsTextSearchCaseSensitive", "StaysOpenOnEdit", "IsDocumentEnabled",
        "ShowsPreview", "IsOpen", "StaysOpen", "IsInactiveSelectionHighlightEnabled", "ShowOnDisabled", "IsMuted", "ScrubbingEnabled", "ValidatesOnTargetUpdated",
        "IsTabStop", "KeyboardNavigation.IsTabStop", "FocusManager.IsFocusScope",
    ];

    /// <summary>The non-negative integer property names accepted by the compiler.</summary>
    private static readonly HashSet<string> IntegerProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "MaxLength", "CaretIndex", "SelectionStart", "SelectionLength", "Grid.Row", "Grid.Column", "Grid.RowSpan", "Grid.ColumnSpan",
        "SelectedIndex", "Rows", "Columns", "FirstColumn", "Delay", "Interval", "InitialShowDelay", "ShowDuration", "BetweenShowDelay",
        "Panel.ZIndex", "TabIndex", "KeyboardNavigation.TabIndex",
    ];

    /// <summary>The finite floating-point properties accepted by the compiler.</summary>
    private static readonly HashSet<string> DoubleProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Width", "Height", "FontSize", "Opacity", "Minimum", "Maximum", "Value", "SmallChange", "LargeChange", "MinHeight", "MaxHeight", "MinWidth", "MaxWidth",
        "KeyboardIncrement", "DragIncrement", "SelectionOpacity", "HorizontalOffset", "VerticalOffset", "ItemWidth", "ItemHeight", "MaxDropDownHeight",
        "Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom", "Volume", "Balance", "SpeedRatio",
    ];

    /// <summary>The properties constructing solid color brushes from literals.</summary>
    private static readonly HashSet<string> BrushProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Background", "Foreground", "BorderBrush", "CaretBrush", "SelectionBrush", "SelectionTextBrush",
    ];

    /// <summary>The properties constructing URI values from literals.</summary>
    private static readonly HashSet<string> UriProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "StartupUri", "Source", "NavigateUri",
    ];

    /// <summary>The properties constructing thickness values from literals.</summary>
    private static readonly HashSet<string> ThicknessProperties =
    [
        with(comparer: StringComparer.Ordinal),
        "Margin", "Padding", "BorderThickness",
    ];

    /// <summary>The source page diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>Initializes a new instance of the <see cref="AttributeValues"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    internal AttributeValues(XamlSyntax syntax) => _syntax = syntax;

    /// <summary>Declares only the public CharacterCasing names and values for BCL conversion without a presentation dependency.</summary>
    private enum CharacterCasingLiteral
    {
        /// <summary>Preserves the entered characters.</summary>
        Normal = 0,

        /// <summary>Converts entered characters to lowercase.</summary>
        Lower = 1,

        /// <summary>Converts entered characters to uppercase.</summary>
        Upper = 2,
    }

    /// <summary>Compiles a supported attribute literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <returns>The generated C# value expression.</returns>
    internal string Parse(XamlAttribute attribute) => Parse(attribute, attribute.Name.LocalName);

    /// <summary>Compiles an attached-property literal while preserving the original attribute's location and namespace context.</summary>
    /// <param name="attribute">The original source attribute.</param>
    /// <param name="property">The scalar property name without its attached owner.</param>
    /// <returns>The generated C# value expression.</returns>
    internal string Parse(XamlAttribute attribute, string property)
        => attribute.Value.StartsWith('{')
            ? throw _syntax.Error(attribute, "Unsupported markup extension.")
            : ParseValue(attribute, property);

    /// <summary>Builds a runtime conversion of an input scope category.</summary>
    /// <param name="attribute">The literal input scope.</param>
    /// <returns>The generated conversion expression.</returns>
    private static string InputScopeValue(XamlAttribute attribute)
    {
        const string Converter = "(global::System.Windows.Input.InputScope)new global::System.Windows.Input.InputScopeConverter().ConvertFromInvariantString";
        return $"{Converter}({XamlSyntax.Quote(attribute.Value)})!";
    }

    /// <summary>Compiles a bitmap URI literal.</summary>
    /// <param name="attribute">The image source attribute.</param>
    /// <returns>The bitmap construction expression.</returns>
    private static string ImageSource(XamlAttribute attribute)
    {
        var uri = $"new global::System.Uri({XamlSyntax.Quote(attribute.Value)}, global::System.UriKind.RelativeOrAbsolute)";
        return $"new global::System.Windows.Media.Imaging.BitmapImage({uri})";
    }

    /// <summary>Compiles a solid color brush literal.</summary>
    /// <param name="attribute">The source brush attribute.</param>
    /// <returns>The brush construction expression.</returns>
    private static string BrushValue(XamlAttribute attribute)
    {
        var color = $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)})";
        return $"new global::System.Windows.Media.SolidColorBrush({color})";
    }

    /// <summary>Checks whether a Canvas offset uses its automatic positioning value.</summary>
    /// <param name="name">The source property name.</param>
    /// <param name="number">The parsed numeric value.</param>
    /// <returns>Whether the offset is automatic.</returns>
    private static bool IsAutomaticCanvasOffset(string name, double number) =>
        name is "Canvas.Left" or "Canvas.Top" or "Canvas.Right" or "Canvas.Bottom" && double.IsNaN(number);

    /// <summary>Checks whether a property contains a keyboard-navigation mode.</summary>
    /// <param name="property">The property name.</param>
    /// <returns>Whether the property contains a navigation mode.</returns>
    private static bool IsKeyboardNavigationModeProperty(string property) =>
        property is "KeyboardNavigation.TabNavigation" or "KeyboardNavigation.ControlTabNavigation" or "KeyboardNavigation.DirectionalNavigation";

    /// <summary>Checks a parsed integer against property-specific ranges.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The parsed value.</param>
    /// <returns>Whether the value is valid.</returns>
    private static bool IsValidInteger(string property, int value)
    {
        if (property is "Panel.ZIndex" or "TabIndex" or "KeyboardNavigation.TabIndex")
        {
            return true;
        }

        var minimum = property == "SelectedIndex" ? -1 : 0;
        return value >= minimum && (value != 0 || property is not ("Grid.RowSpan" or "Grid.ColumnSpan"));
    }

    /// <summary>Compiles text, resource, and scalar forms for a literal.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="property">The scalar property name.</param>
    /// <returns>The generated C# value expression.</returns>
    private string ParseValue(XamlAttribute attribute, string property)
    {
        if (attribute.Parent?.Name.LocalName is "RowDefinition" or "ColumnDefinition" && property is "Width" or "Height")
        {
            return GridLength(attribute);
        }

        if (BooleanProperties.Contains(property))
        {
            return Boolean(attribute);
        }

        if (DoubleProperties.Contains(property))
        {
            return Number(attribute, property);
        }

        return IntegerProperties.Contains(property) ? Integer(attribute, property) : ParseKnownValue(attribute, property);
    }

    /// <summary>Compiles the named text, resource, or scalar forms.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="property">The scalar property name.</param>
    /// <returns>The generated C# value expression.</returns>
    private string ParseKnownValue(XamlAttribute attribute, string property)
    {
        if (TextProperties.Contains(property))
        {
            return XamlSyntax.Quote(attribute.Value);
        }

        return BrushProperties.Contains(property) ? BrushValue(attribute) : ParseStructuredValue(attribute, property);
    }

    /// <summary>Compiles URI, font, geometry, and other structured scalar literals.</summary>
    /// <param name="attribute">The original source attribute.</param>
    /// <param name="property">The scalar property name.</param>
    /// <returns>The generated value expression.</returns>
    private string ParseStructuredValue(XamlAttribute attribute, string property)
    {
        if (property == "Source" && attribute.Parent?.Name.LocalName == "Image")
        {
            return ImageSource(attribute);
        }

        if (UriProperties.Contains(property))
        {
            return $"new global::System.Uri({XamlSyntax.Quote(attribute.Value)}, global::System.UriKind.RelativeOrAbsolute)";
        }

        return ThicknessProperties.Contains(property)
            ? Thickness(attribute, "Thickness")
            : property switch
            {
                "Color" when attribute.Parent?.Name.LocalName is "SolidColorBrush" or "GradientStop" =>
                    $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(attribute.Value)})",
                "PasswordChar" => Character(attribute),
                "FontFamily" => $"new global::System.Windows.Media.FontFamily({XamlSyntax.Quote(attribute.Value)})",
                "CornerRadius" => Thickness(attribute, "CornerRadius"),
                "Command" => CommandLiteral.Parse(attribute, _syntax),
                "InputScope" or "InputMethod.InputScope" => InputScopeValue(attribute),
                _ => ParseScalar(attribute, property),
            };
    }

    /// <summary>Compiles enumeration, number, or Boolean property values.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="property">The scalar property name.</param>
    /// <returns>The generated scalar value expression.</returns>
    private string ParseScalar(XamlAttribute attribute, string property) => IsKeyboardNavigationModeProperty(property)
        ? KeyboardNavigationMode(attribute)
        : ParseStandardScalar(attribute, property);

    /// <summary>Compiles supported non-navigation scalar values.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="property">The target property.</param>
    /// <returns>The generated scalar expression.</returns>
    private string ParseStandardScalar(XamlAttribute attribute, string property) => property switch
        {
        "HorizontalAlignment" or "VerticalAlignment" => $"global::System.Windows.{property}.{attribute.Value}",
        "HorizontalContentAlignment" => $"global::System.Windows.HorizontalAlignment.{attribute.Value}",
        "VerticalContentAlignment" => $"global::System.Windows.VerticalAlignment.{attribute.Value}",
        "Orientation" => $"global::System.Windows.Controls.Orientation.{attribute.Value}",
        "CharacterCasing" => CharacterCasing(attribute),
        "DockPanel.Dock" or "TabStripPlacement" => $"global::System.Windows.Controls.Dock.{attribute.Value}",
        "LoadedBehavior" or "UnloadedBehavior" => $"global::System.Windows.Controls.MediaState.{attribute.Value}",
        "Stretch" => $"global::System.Windows.Media.Stretch.{attribute.Value}",
        "StretchDirection" => $"global::System.Windows.Controls.StretchDirection.{attribute.Value}",
        "ClickMode" => $"global::System.Windows.Controls.ClickMode.{attribute.Value}",
        "ResizeDirection" => $"global::System.Windows.Controls.GridResizeDirection.{attribute.Value}",
        "ResizeBehavior" => $"global::System.Windows.Controls.GridResizeBehavior.{attribute.Value}",
        "Placement" => $"global::System.Windows.Controls.Primitives.PlacementMode.{attribute.Value}",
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
        "ValidationStep" => $"global::System.Windows.Controls.ValidationStep.{attribute.Value}",
        "Topmost" or "IsEnabled" or "IsChecked" => Boolean(attribute),
        _ => throw _syntax.Error(attribute, $"Unsupported property '{attribute.Name.LocalName}'."),
        };

    /// <summary>Compiles one defined keyboard-navigation mode.</summary>
    /// <param name="attribute">The source mode attribute.</param>
    /// <returns>The typed enumeration expression.</returns>
    private string KeyboardNavigationMode(XamlAttribute attribute)
    {
        var names = new[] { "Continue", "Once", "Cycle", "None", "Contained", "Local" };
        return names.Contains(attribute.Value, StringComparer.Ordinal)
            ? $"global::System.Windows.Input.KeyboardNavigationMode.{attribute.Value}"
            : throw _syntax.Error(attribute, "Keyboard navigation mode must be Continue, Once, Cycle, None, Contained, or Local.");
    }

    /// <summary>Compiles a defined TextBox casing literal.</summary>
    /// <param name="attribute">The source casing attribute.</param>
    /// <returns>The typed casing expression.</returns>
    private string CharacterCasing(XamlAttribute attribute)
    {
        CharacterCasingLiteral value;
        try
        {
            value = (CharacterCasingLiteral)new System.ComponentModel.EnumConverter(typeof(CharacterCasingLiteral)).ConvertFromInvariantString(attribute.Value)!;
        }
        catch (Exception error) when (error is FormatException or ArgumentException or NotSupportedException)
        {
            throw _syntax.Error(attribute, "CharacterCasing must convert to a defined Normal, Lower, or Upper value.");
        }

        return value is CharacterCasingLiteral.Normal or CharacterCasingLiteral.Lower or CharacterCasingLiteral.Upper
            ? $"global::System.Windows.Controls.CharacterCasing.{value}"
            : throw _syntax.Error(attribute, "CharacterCasing must convert to a defined Normal, Lower, or Upper value.");
    }

    /// <summary>Compiles a single UTF-16 password mask character.</summary>
    /// <param name="attribute">The mask character attribute.</param>
    /// <returns>The C# character expression.</returns>
    private string Character(XamlAttribute attribute) => attribute.Value.Length == 1
        ? $"{XamlSyntax.Quote(attribute.Value)}[0]"
        : throw _syntax.Error(attribute, "PasswordChar requires one UTF-16 character.");

    /// <summary>Compiles fixed, automatic, and proportional grid lengths.</summary>
    /// <param name="attribute">The definition length.</param>
    /// <returns>The grid length expression.</returns>
    private string GridLength(XamlAttribute attribute)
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
    /// <param name="property">The scalar property name.</param>
    /// <returns>The generated double literal.</returns>
    private string Number(XamlAttribute attribute, string property)
    {
        if (!double.TryParse(attribute.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw _syntax.Error(attribute, "Expected a finite number.");
        }

        if (property is "MaxWidth" or "MaxHeight" && double.IsPositiveInfinity(number))
        {
            return "global::System.Double.PositiveInfinity";
        }

        if (IsAutomaticCanvasOffset(property, number))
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
    private string Boolean(XamlAttribute attribute)
    {
        if (!bool.TryParse(attribute.Value, out var boolean))
        {
            throw _syntax.Error(attribute, "Expected True or False.");
        }

        return boolean ? "true" : "false";
    }

    /// <summary>Requires an integer literal within the property's allowed range.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="property">The scalar property name.</param>
    /// <returns>The invariant integer literal.</returns>
    private string Integer(XamlAttribute attribute, string property)
    {
        if (!int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || !IsValidInteger(property, value))
        {
            throw _syntax.Error(attribute, property is "Panel.ZIndex" or "TabIndex" or "KeyboardNavigation.TabIndex" ? "Expected a signed integer." : "Expected a non-negative integer.");
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Requires one, two, or four finite components.</summary>
    /// <param name="attribute">The source thickness or corner-radius attribute.</param>
    /// <param name="type">The runtime value type name.</param>
    /// <returns>The generated value constructor.</returns>
    private string Thickness(XamlAttribute attribute, string type)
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
