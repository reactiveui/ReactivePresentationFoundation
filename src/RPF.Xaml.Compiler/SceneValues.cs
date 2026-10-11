// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Converts independently validated invariant scene literals into typed C# values.</summary>
/// <param name="syntax">The source diagnostic context.</param>
internal sealed class SceneValues(XamlSyntax syntax)
{
    /// <summary>The component count for spatial points and vectors.</summary>
    private const int SpatialComponents = 3;

    /// <summary>The component count for quaternions.</summary>
    private const int QuaternionComponents = 4;

    /// <summary>The component count for matrices.</summary>
    private const int MatrixComponents = 16;

    /// <summary>The component count for texture coordinate points.</summary>
    private const int TextureComponents = 2;

    /// <summary>The invariant component separators accepted by collection literals.</summary>
    private static readonly char[] Separators = [' ', ',', '\t', '\r', '\n'];

    /// <summary>Builds a supported literal and rejects unsupported conversions at its original source node.</summary>
    /// <param name="type">The actual property or collection type.</param>
    /// <param name="text">The source literal.</param>
    /// <param name="node">The source diagnostic node.</param>
    /// <returns>The typed C# expression.</returns>
    internal string Literal(string type, string text, XamlNode node)
    {
        if (type is "Color" or "Brush")
        {
            var color = $"global::System.Windows.Media.Color.Parse({XamlSyntax.Quote(text)})";
            return type == "Color" ? color : $"new global::System.Windows.Media.SolidColorBrush({color})";
        }

        if (text == "Identity" && type is "Matrix3D" or "Quaternion")
        {
            return $"{SceneTypes.Qualify(type)}.Identity";
        }

        return type == SceneTypes.NumberType ? Number(text, node) : Tuple(type, text, node);
    }

    /// <summary>Returns numeric tuple widths for implemented text forms.</summary>
    /// <param name="type">The public type name.</param>
    /// <returns>The tuple width or zero for object-only types.</returns>
    private static int ComponentCount(string type) => type switch
    {
        "Point3D" or "Vector3D" or "Point3DCollection" or "Vector3DCollection" => SpatialComponents,
        "Quaternion" => QuaternionComponents,
        "Matrix3D" => MatrixComponents,
        "PointCollection" => TextureComponents,
        "Int32Collection" => 1,
        _ => 0,
    };

    /// <summary>Converts structured numeric values while retaining their original tuple-count and component validation.</summary>
    /// <param name="type">The actual public value or collection type.</param>
    /// <param name="text">The source numeric text.</param>
    /// <param name="node">The original diagnostic node.</param>
    /// <returns>The typed C# expression.</returns>
    private string Tuple(string type, string text, XamlNode node)
    {
        var components = ComponentCount(type);
        if (components == 0)
        {
            throw syntax.Error(node, $"The scene property requires a {type} object or StaticResource reference.");
        }

        var tokens = text.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var collection = SceneTypes.IsCollection(type);
        ValidateComponentCount(type, tokens.Length, components, collection, node);
        var values = new string[tokens.Length];
        for (var index = 0; index < tokens.Length; index++)
        {
            values[index] = type == "Int32Collection" ? Integer(tokens[index], node) : Number(tokens[index], node);
        }

        return collection
            ? $"{SceneTypes.Qualify(type)}.Parse({XamlSyntax.Quote(string.Join(" ", tokens))})"
            : $"new {SceneTypes.Qualify(type)}({string.Join(", ", values)})";
    }

    /// <summary>Preserves complete scalar and collection tuple widths with culture-independent diagnostic numbers.</summary>
    /// <param name="type">The public type.</param>
    /// <param name="tokens">The parsed component count.</param>
    /// <param name="components">The required tuple width.</param>
    /// <param name="collection">Whether repeated complete tuples are allowed.</param>
    /// <param name="node">The original diagnostic node.</param>
    private void ValidateComponentCount(string type, int tokens, int components, bool collection, XamlNode node)
    {
        var invalid = collection ? tokens % components != 0 : tokens != components;
        if (!invalid)
        {
            return;
        }

        throw syntax.Error(node, string.Create(CultureInfo.InvariantCulture, $"Expected complete {components}-component {type} values."));
    }

    /// <summary>Emits a finite invariant double, including supported unbounded distance values.</summary>
    /// <param name="text">The literal component.</param>
    /// <param name="node">The source diagnostic node.</param>
    /// <returns>The emitted numeric literal.</returns>
    private string Number(string text, XamlNode node)
    {
        if (text == "Infinity" && node is XamlAttribute attribute && attribute.Name.LocalName is "FarPlaneDistance" or "Range")
        {
            return "global::System.Double.PositiveInfinity";
        }

        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
        {
            throw syntax.Error(node, "Expected a finite invariant scene number.");
        }

        return $"{value.ToString("R", CultureInfo.InvariantCulture)}d";
    }

    /// <summary>Validates an index collection component before invoking the real runtime parser.</summary>
    /// <param name="text">The index component.</param>
    /// <param name="node">The source diagnostic node.</param>
    /// <returns>The emitted integer literal.</returns>
    private string Integer(string text, XamlNode node)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < 0)
        {
            throw syntax.Error(node, "Expected a non-negative 32-bit scene index.");
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }
}
