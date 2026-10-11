// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
using System.Windows.Input;

namespace System.Windows;

/// <summary>
/// Makes the stylus attached properties inherit. <see cref="Stylus"/> registers them in the core assembly without inheritance; the framework
/// elements and framework content elements own them again with inheriting metadata, as WPF does.
/// </summary>
internal static class StylusPropertyInheritance
{
    /// <summary>Adds an owner of the four inheriting stylus properties.</summary>
    /// <param name="owner">The type that owns the properties: <see cref="FrameworkElement"/> or <see cref="FrameworkContentElement"/>.</param>
    internal static void AddOwner(Type owner)
    {
        _ = Stylus.IsPressAndHoldEnabledProperty.AddOwner(owner, new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));
        _ = Stylus.IsFlicksEnabledProperty.AddOwner(owner, new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));
        _ = Stylus.IsTapFeedbackEnabledProperty.AddOwner(owner, new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));
        _ = Stylus.IsTouchFeedbackEnabledProperty.AddOwner(owner, new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));
    }
}
