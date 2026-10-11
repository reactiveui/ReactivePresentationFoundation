// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlRecords.cs.
namespace RPF.Baml;

/// <summary>Describes a use of a property that goes beyond setting its value, which the map table records for each property.</summary>
internal enum BamlAttributeUsage
{
    /// <summary>A regular property that has no other use.</summary>
    Default = 0,

    /// <summary>A property that has xml:lang information.</summary>
    XmlLang,

    /// <summary>A property that has xml:space information.</summary>
    XmlSpace,

    /// <summary>A property that has the runtime name of the element.</summary>
    RuntimeName,
}
