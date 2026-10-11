// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ExtensionSimplifierMarkupObject.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Wraps a markup object so that its markup extensions are written in the simplified attribute form where possible.</summary>
internal sealed class ExtensionSimplifierMarkupObject : MarkupObjectWrapper
{
    /// <summary>The context of the serializers of the wrapped object.</summary>
    private IValueSerializerContext _context;

    /// <summary>Initializes a new instance of the <see cref="ExtensionSimplifierMarkupObject"/> class.</summary>
    /// <param name="baseObject">The object to wrap.</param>
    /// <param name="context">The context of the serializers, or null until a root context is assigned.</param>
    internal ExtensionSimplifierMarkupObject(MarkupObject baseObject, IValueSerializerContext context)
        : base(baseObject) => _context = context;

    /// <inheritdoc/>
    public override void AssignRootContext(IValueSerializerContext context)
    {
        _context = context;
        base.AssignRootContext(context);
    }

    /// <inheritdoc/>
    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        foreach (var property in base.GetProperties(mapToConstructorArgs))
        {
            yield return new ExtensionSimplifierProperty(property, _context);
        }
    }
}
