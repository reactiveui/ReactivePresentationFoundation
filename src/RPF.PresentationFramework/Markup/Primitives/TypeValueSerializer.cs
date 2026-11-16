// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Converts a type to its prefixed name, declaring the prefix in the scope when needed.</summary>
internal sealed class TypeValueSerializer : ValueSerializer
{
    /// <summary>The scope whose prefixes are used.</summary>
    private readonly MarkupScope _scope;

    /// <summary>Initializes a new instance of the <see cref="TypeValueSerializer"/> class.</summary>
    /// <param name="scope">The scope whose prefixes are used.</param>
    internal TypeValueSerializer(MarkupScope scope) => _scope = scope;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        var type = value as Type ?? throw new InvalidOperationException();
        var uri = _scope.MakeAddressable(type);
        var prefix = _scope.GetPrefixOf(uri);
        return string.IsNullOrEmpty(prefix) ? type.Name : $"{prefix}:{type.Name}";
    }

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context) =>
        value is Type type ? [type] : base.TypeReferences(value, context);
}
