// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/LocalizationComments.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>A localization comment or localizability attribute that applies to one property.</summary>
internal sealed class PropertyComment
{
    /// <summary>Gets or sets the name of the property the comment applies to.</summary>
    internal string PropertyName { get; set; }

    /// <summary>Gets or sets the comment, which is a string or a <see cref="LocalizabilityGroup"/>.</summary>
    internal object Value { get; set; }
}

#nullable restore annotations
