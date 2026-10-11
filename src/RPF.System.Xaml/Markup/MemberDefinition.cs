// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Describes a member declared by XAML markup.</summary>
#nullable disable annotations
public abstract class MemberDefinition
{
    /// <summary>Initializes a new instance of the <see cref="MemberDefinition"/> class.</summary>
    protected MemberDefinition()
    {
    }

    /// <summary>Gets or sets the declared member name.</summary>
    public abstract string Name { get; set; }
}
#nullable restore annotations
