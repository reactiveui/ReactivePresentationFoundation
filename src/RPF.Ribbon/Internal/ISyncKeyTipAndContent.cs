// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonKeyTipAndContentSyncHelper.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Implemented by the controls whose key tip and access key in the text of their content follow each other.</summary>
internal interface ISyncKeyTipAndContent
{
    /// <summary>Gets or sets a value indicating whether the key tip and the access key in the content are kept the same.</summary>
    bool KeepKeyTipAndContentInSync { get; set; }

    /// <summary>Gets or sets a value indicating whether the key tip is the one the content follows, rather than the other way around.</summary>
    bool IsKeyTipSyncSource { get; set; }

    /// <summary>Gets or sets a value indicating whether the two are being brought into line right now.</summary>
    bool SyncingKeyTipAndContent { get; set; }
}
