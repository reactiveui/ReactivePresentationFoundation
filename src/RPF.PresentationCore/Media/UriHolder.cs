// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Media/TypeConverterHelper.cs.
namespace System.Windows.Media;

/// <summary>Holds a URI together with the base URI that a relative reference is resolved against.</summary>
/// <param name="BaseUri">The base URI, or null when the reference is absolute or the application base applies.</param>
/// <param name="OriginalUri">The URI as written.</param>
internal readonly record struct UriHolder(Uri? BaseUri, Uri OriginalUri);
