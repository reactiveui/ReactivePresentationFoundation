// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Supplies the ordinary attached view to registered queries when reflection is available.</summary>
internal sealed class RegisteredAttachedTypeDescriptor : CustomTypeDescriptor
{
    /// <summary>The ordinary attached-property view.</summary>
    private readonly APCustomTypeDescriptor _attached;

    /// <summary>The registered provider's parent view.</summary>
    private readonly ICustomTypeDescriptor _parent;

    /// <summary>Initializes a new instance of the <see cref="RegisteredAttachedTypeDescriptor"/> class.</summary>
    /// <param name="parent">The registered provider's parent view.</param>
    /// <param name="instance">The associated component.</param>
    internal RegisteredAttachedTypeDescriptor(ICustomTypeDescriptor parent, object instance)
        : this(parent, new APCustomTypeDescriptor(parent, instance))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RegisteredAttachedTypeDescriptor"/> class.</summary>
    /// <param name="parent">The registered provider's parent view.</param>
    /// <param name="attached">The ordinary attached-property view.</param>
    private RegisteredAttachedTypeDescriptor(ICustomTypeDescriptor parent, APCustomTypeDescriptor attached)
        : base(attached)
    {
        _parent = parent;
        _attached = attached;
    }

    /// <inheritdoc/>
    public override bool? RequireRegisteredTypes => _parent.RequireRegisteredTypes;

    /// <inheritdoc/>
    public override TypeConverter GetConverterFromRegisteredType() => _parent.GetConverterFromRegisteredType();

    /// <inheritdoc/>
    public override EventDescriptorCollection GetEventsFromRegisteredType() => _parent.GetEventsFromRegisteredType();

    /// <inheritdoc/>
    public override PropertyDescriptorCollection GetPropertiesFromRegisteredType() => RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? GetPropertiesWithReflection()
        : _parent.GetPropertiesFromRegisteredType();

    /// <summary>Runs ordinary attached-property discovery when reflection fallback is enabled.</summary>
    /// <returns>The attached property view.</returns>
    [RequiresUnreferencedCode("Attached-property discovery requires preserved owner and target metadata.")]
    private PropertyDescriptorCollection GetPropertiesWithReflection() => _attached.GetProperties();
}
