// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes property behavior used by framework elements.</summary>
[Flags]
public enum FrameworkPropertyMetadataOptions
{
    /// <summary>Uses the default behavior.</summary>
    None = 0,

    /// <summary>Invalidates the element's desired size.</summary>
    AffectsMeasure = 1,

    /// <summary>Invalidates the element's arrangement.</summary>
    AffectsArrange = 2,

    /// <summary>Invalidates the parent's desired size.</summary>
    AffectsParentMeasure = 4,

    /// <summary>Invalidates the parent's arrangement.</summary>
    AffectsParentArrange = 8,

    /// <summary>Invalidates the element's rendering.</summary>
    AffectsRender = 16,

    /// <summary>Inherits effective values through the element tree.</summary>
    Inherits = 32,

    /// <summary>Allows inherited values across inheritance-behavior boundaries.</summary>
    OverridesInheritanceBehavior = 64,

    /// <summary>Prohibits data binding to the property.</summary>
    NotDataBindable = 128,

    /// <summary>Uses two-way binding by default.</summary>
    BindsTwoWayByDefault = 256,

    /// <summary>Retains the value in a navigation journal.</summary>
    Journal = 1024,

    /// <summary>Avoids render invalidation for changes inside the value.</summary>
    SubPropertiesDoNotAffectRender = 2048
}
