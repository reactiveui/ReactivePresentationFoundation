// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Anchoring/AttachmentLevel.cs.
namespace MS.Internal.Annotations;

/// <summary>How much of the anchor of an annotation could be resolved in the content.</summary>
[Flags]
internal enum AttachmentLevel
{
    /// <summary>Nothing resolved.</summary>
    Unresolved = 0x0,

    /// <summary>The end of the anchor resolved.</summary>
    EndPortion = 0x1,

    /// <summary>The middle of the anchor resolved.</summary>
    MiddlePortion = 0x2,

    /// <summary>The start of the anchor resolved.</summary>
    StartPortion = 0x4,

    /// <summary>The whole anchor resolved.</summary>
    Full = StartPortion | MiddlePortion | EndPortion,

    /// <summary>Only a part of the path to the anchor resolved.</summary>
    Incomplete = 0x100,
}
