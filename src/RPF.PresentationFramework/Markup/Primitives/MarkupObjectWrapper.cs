// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ExtensionSimplifierMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Forwards a markup object to the object it wraps.</summary>
internal class MarkupObjectWrapper : MarkupObject
{
    /// <summary>The wrapped object.</summary>
    private readonly MarkupObject _baseObject;

    /// <summary>Initializes a new instance of the <see cref="MarkupObjectWrapper"/> class.</summary>
    /// <param name="baseObject">The object to wrap.</param>
    internal MarkupObjectWrapper(MarkupObject baseObject) => _baseObject = baseObject;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => _baseObject.Attributes;

    /// <inheritdoc/>
    public override Type ObjectType => _baseObject.ObjectType;

    /// <inheritdoc/>
    public override object Instance => _baseObject.Instance;

    /// <inheritdoc/>
    public override void AssignRootContext(IValueSerializerContext context) => _baseObject.AssignRootContext(context);

    /// <inheritdoc/>
    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs) => _baseObject.GetProperties(mapToConstructorArgs);
}
