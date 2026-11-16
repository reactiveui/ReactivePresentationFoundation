// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ExtensionSimplifierMarkupObject.cs.
using System.Text;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Wraps a markup property so that a markup extension value is written as text where possible.</summary>
internal sealed class ExtensionSimplifierProperty : MarkupPropertyWrapper
{
    /// <summary>The number of characters in the string "Extension".</summary>
    private const int ExtensionLength = 9;

    /// <summary>The number of characters of the literal marker "{}".</summary>
    private const int LiteralMarkerLength = 2;

    /// <summary>The suffix of markup extension type names that is left out of the markup.</summary>
    private const string ExtensionSuffix = "Extension";

    /// <summary>The context of the serializers of the wrapped property.</summary>
    private readonly IValueSerializerContext _context;

    /// <summary>Initializes a new instance of the <see cref="ExtensionSimplifierProperty"/> class.</summary>
    /// <param name="baseProperty">The property to wrap.</param>
    /// <param name="context">The context of the serializers.</param>
    internal ExtensionSimplifierProperty(MarkupProperty baseProperty, IValueSerializerContext context)
        : base(baseProperty) => _context = context;

    /// <inheritdoc/>
    public override bool IsComposite => base.IsComposite && CalculateIsComposite();

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items => WrapItems();

    /// <inheritdoc/>
    public override string StringValue => base.IsComposite ? ConvertFirstItemToString() : AddEscapeToLiteralString(base.StringValue);

    /// <summary>Escapes a literal string that starts with a brace by a leading pair of braces.</summary>
    /// <param name="literalString">The string.</param>
    /// <returns>The string to write.</returns>
    internal static string AddEscapeToLiteralString(string literalString) =>
        !string.IsNullOrEmpty(literalString) && literalString[0] == '{' ? $"{{}}{literalString}" : literalString;

    /// <inheritdoc/>
    internal override void VerifyOnlySerializableTypes()
    {
        base.VerifyOnlySerializableTypes();
        if (!base.IsComposite)
        {
            return;
        }

        foreach (var item in Items)
        {
            MarkupWriter.VerifyTypeIsSerializable(item.ObjectType);
            foreach (var property in item.Properties)
            {
                property.VerifyOnlySerializableTypes();
            }
        }
    }

    /// <summary>Appends text with the characters that are special in a markup extension escaped.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="value">The text.</param>
    private static void AppendEscaped(StringBuilder builder, ReadOnlySpan<char> value)
    {
        foreach (var ch in value)
        {
            if (ch is '{' or '}' or ',')
            {
                _ = builder.Append('\\');
            }

            _ = builder.Append(ch);
        }
    }

    /// <summary>Appends the value of a property of a markup extension.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="stringValue">The text of the value.</param>
    private static void AppendPropertyValue(StringBuilder builder, string stringValue)
    {
        ReadOnlySpan<char> value = stringValue;
        if (value.IsEmpty)
        {
            return;
        }

        if (value[0] == '{' && !(value.Length > 1 && value[1] == '}'))
        {
            // A nested markup extension is inserted as it is.
            _ = builder.Append(value);
            return;
        }

        // A literal that starts with a brace has its literal marker removed and its text escaped.
        AppendEscaped(builder, value[0] == '{' ? value[LiteralMarkerLength..] : value);
    }

    /// <summary>Gets a value indicating whether the items cannot be written as the text of one markup extension.</summary>
    /// <returns>True when the value needs element syntax.</returns>
    private bool CalculateIsComposite()
    {
        // A collection is composite.
        if (IsCollectionProperty)
        {
            return true;
        }

        var first = true;
        foreach (var item in Items)
        {
            // More than one markup extension, or an item that is not one, cannot be written as text.
            if (!first || !typeof(MarkupExtension).IsAssignableFrom(item.ObjectType) || HasCompositeProperty(item))
            {
                return true;
            }

            first = false;
        }

        // The extension is written as text when there was one.
        return first;
    }

    /// <summary>Gets a value indicating whether an item has a composite property, which this check recurses through the wrapping.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when a property of the item is composite.</returns>
    private bool HasCompositeProperty(MarkupObject item)
    {
        item.AssignRootContext(_context);
        foreach (var property in item.Properties)
        {
            if (property.IsComposite)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Wraps the items of the property so that their markup extensions are simplified.</summary>
    /// <returns>The wrapped items.</returns>
    private List<MarkupObject> WrapItems()
    {
        var result = new List<MarkupObject>();
        foreach (var baseItem in base.Items)
        {
            var item = new ExtensionSimplifierMarkupObject(baseItem, _context);
            item.AssignRootContext(_context);
            result.Add(item);
        }

        return result;
    }

    /// <summary>Converts the first item of the property to text.</summary>
    /// <returns>The text, or an empty string when there is no item.</returns>
    private string ConvertFirstItemToString()
    {
        var items = WrapItems();
        return items.Count > 0 ? ConvertMarkupItemToString(items[0]) : string.Empty;
    }

    /// <summary>Converts a markup extension to its text form.</summary>
    /// <param name="item">The markup extension.</param>
    /// <returns>The text, in braces.</returns>
    private string ConvertMarkupItemToString(MarkupObject item)
    {
        var typeSerializer = _context.GetValueSerializerFor(typeof(Type));
        var typeName = typeSerializer.ConvertToString(item.ObjectType, _context);

        // The Extension suffix is optional, so the normalized form is without it.
        if (typeName.EndsWith(ExtensionSuffix, StringComparison.Ordinal))
        {
            typeName = typeName[..^ExtensionLength];
        }

        var resultBuilder = new StringBuilder();
        _ = resultBuilder.Append('{').Append(typeName);
        var first = true;
        foreach (var property in item.Properties)
        {
            _ = resultBuilder.Append(first ? " " : ", ");
            first = false;
            if (!property.IsConstructorArgument)
            {
                _ = resultBuilder.Append(property.Name).Append('=');
            }

            AppendPropertyValue(resultBuilder, property.StringValue);
        }

        return resultBuilder.Append('}').ToString();
    }
}
