// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the member that receives a type's implicit markup content.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
#nullable disable annotations
public sealed class ContentPropertyAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="ContentPropertyAttribute"/> class without a content designation.</summary>
    public ContentPropertyAttribute()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ContentPropertyAttribute"/> class.</summary>
    /// <param name="name">The content member name, including an empty designation that replaces inherited metadata.</param>
    public ContentPropertyAttribute(string name) => Name = name;

    /// <summary>Gets the designated content member name.</summary>
    public string Name { get; }
}
#nullable restore annotations
