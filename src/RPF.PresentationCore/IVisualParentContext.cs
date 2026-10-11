// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Refreshes framework context after a transparent visual ancestor changes owner.</summary>
internal interface IVisualParentContext
{
    /// <summary>Gets the current ancestry context revision.</summary>
    ulong ContextVersion { get; }

    /// <summary>Refreshes actual inherited values and visual lifetime against the current ancestry.</summary>
    void RefreshVisualAncestorContext();
}
