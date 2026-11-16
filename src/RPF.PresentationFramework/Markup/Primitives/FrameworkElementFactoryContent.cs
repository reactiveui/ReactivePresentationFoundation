// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/FrameworkElementFactoryMarkupObject.cs.
using System.Collections;
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes the child elements of a <see cref="FrameworkElementFactory"/> as its content.</summary>
internal sealed class FrameworkElementFactoryContent : ElementPropertyBase
{
    /// <summary>The factory object that owns the content.</summary>
    private readonly FrameworkElementFactoryMarkupObject _item;

    /// <summary>The factory.</summary>
    private readonly FrameworkElementFactory _factory;

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactoryContent"/> class.</summary>
    /// <param name="factory">The factory.</param>
    /// <param name="item">The factory object that owns the content.</param>
    internal FrameworkElementFactoryContent(FrameworkElementFactory factory, FrameworkElementFactoryMarkupObject item)
        : base(item.Manager)
    {
        _item = item;
        _factory = factory;
    }

    /// <inheritdoc/>
    public override string Name => "Content";

    /// <inheritdoc/>
    public override bool IsContent => true;

    /// <inheritdoc/>
    public override bool IsComposite => true;

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            var child = _factory.FirstChild;
            while (child is not null)
            {
                yield return new FrameworkElementFactoryMarkupObject(child, Manager);
                child = child.NextSibling;
            }
        }
    }

    /// <inheritdoc/>
    public override AttributeCollection Attributes => new();

    /// <inheritdoc/>
    public override Type PropertyType => typeof(IEnumerable);

    /// <inheritdoc/>
    public override object Value => _factory;

    /// <inheritdoc/>
    protected override IValueSerializerContext GetItemContext() => _item.Context;

    /// <inheritdoc/>
    protected override Type GetObjectType() => _item.ObjectType;
}
