// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ExtensionSimplifierMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Forwards a markup property to the property it wraps.</summary>
internal class MarkupPropertyWrapper : MarkupProperty
{
    /// <summary>The wrapped property.</summary>
    private readonly MarkupProperty _baseProperty;

    /// <summary>Initializes a new instance of the <see cref="MarkupPropertyWrapper"/> class.</summary>
    /// <param name="baseProperty">The property to wrap.</param>
    internal MarkupPropertyWrapper(MarkupProperty baseProperty) => _baseProperty = baseProperty;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => _baseProperty.Attributes;

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items => _baseProperty.Items;

    /// <inheritdoc/>
    public override string Name => _baseProperty.Name;

    /// <inheritdoc/>
    public override Type PropertyType => _baseProperty.PropertyType;

    /// <inheritdoc/>
    public override string StringValue => _baseProperty.StringValue;

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences => _baseProperty.TypeReferences;

    /// <inheritdoc/>
    public override object Value => _baseProperty.Value;

    /// <inheritdoc/>
    public override DependencyProperty DependencyProperty => _baseProperty.DependencyProperty;

    /// <inheritdoc/>
    public override bool IsAttached => _baseProperty.IsAttached;

    /// <inheritdoc/>
    public override bool IsComposite => _baseProperty.IsComposite;

    /// <inheritdoc/>
    public override bool IsConstructorArgument => _baseProperty.IsConstructorArgument;

    /// <inheritdoc/>
    public override bool IsKey => _baseProperty.IsKey;

    /// <inheritdoc/>
    public override bool IsValueAsString => _baseProperty.IsValueAsString;

    /// <inheritdoc/>
    public override bool IsContent => _baseProperty.IsContent;

    /// <inheritdoc/>
    public override PropertyDescriptor PropertyDescriptor => _baseProperty.PropertyDescriptor;

    /// <inheritdoc/>
    internal override void VerifyOnlySerializableTypes() => _baseProperty.VerifyOnlySerializableTypes();
}
