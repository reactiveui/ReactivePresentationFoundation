// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/ClipboardProcessor.cs.
namespace System.Windows.Controls;

/// <summary>The clipboard representations that were written by a copy.</summary>
[Flags]
internal enum InkCanvasClipboardDataFormats
{
    /// <summary>Nothing was copied.</summary>
    None = 0,

    /// <summary>XAML was copied.</summary>
    Xaml = 1,

    /// <summary>Ink serialized format was copied.</summary>
    InkSerialized = 2,
}
