// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Supplies the object and property receiving a markup extension value.</summary>
public interface IProvideValueTarget
{
    /// <summary>Gets the receiving object.</summary>
#nullable disable annotations
    object TargetObject { get; }
#nullable restore annotations

    /// <summary>Gets the receiving dependency property or CLR property descriptor.</summary>
#nullable disable annotations
    object TargetProperty { get; }
#nullable restore annotations
}
