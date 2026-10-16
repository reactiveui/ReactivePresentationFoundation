// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies a type that wraps content in a collection.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
#nullable disable annotations
public sealed class ContentWrapperAttribute : Attribute
{
    /// <summary>Retains the supplied wrapper type.</summary>
    private readonly Type _contentWrapper;

    /// <summary>Initializes a new instance of the <see cref="ContentWrapperAttribute"/> class.</summary>
    /// <param name="contentWrapper">The type that wraps collection content.</param>
    public ContentWrapperAttribute(Type contentWrapper) => _contentWrapper = contentWrapper;

    /// <summary>Gets the supplied wrapper type.</summary>
    public Type ContentWrapper => _contentWrapper;

    /// <summary>Gets this attribute instance as its metadata identifier.</summary>
    public override object TypeId => this;

    /// <summary>Determines whether another attribute identifies the same wrapper type.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object identifies the same wrapper type.</returns>
    public override bool Equals(object obj) => obj is ContentWrapperAttribute attribute && _contentWrapper == attribute._contentWrapper;

    /// <summary>Gets the wrapper type's hash code, or zero for a null wrapper.</summary>
    /// <returns>The hash code for this attribute.</returns>
    public override int GetHashCode() => _contentWrapper?.GetHashCode() ?? 0;
}
#nullable restore annotations
