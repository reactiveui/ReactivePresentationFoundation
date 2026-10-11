// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes the text that a value serializer produces for an object that is written as a string.</summary>
internal sealed class ElementStringValueProperty : MarkupProperty
{
    /// <summary>The object that is written as a string.</summary>
    private readonly ElementMarkupObject _object;

    /// <summary>Initializes a new instance of the <see cref="ElementStringValueProperty"/> class.</summary>
    /// <param name="obj">The object that is written as a string.</param>
    internal ElementStringValueProperty(ElementMarkupObject obj) => _object = obj;

    /// <inheritdoc/>
    public override string Name => "StringValue";

    /// <inheritdoc/>
    public override Type PropertyType => typeof(string);

    /// <inheritdoc/>
    public override bool IsValueAsString => true;

    /// <inheritdoc/>
    public override object Value => StringValue;

    /// <inheritdoc/>
    public override string StringValue => GetSerializer().ConvertToString(_object.Instance, _object.Context);

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items => [];

    /// <inheritdoc/>
    public override AttributeCollection Attributes => AttributeCollection.Empty;

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences => GetSerializer().TypeReferences(_object.Instance, _object.Context);

    /// <summary>Gets the serializer of the object type, which has to be able to convert the object to a string.</summary>
    /// <returns>The serializer.</returns>
    private ValueSerializer GetSerializer() => MarkupSerializers.GetSerializerFor(_object.ObjectType, _object.Context);
}
