// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Supplies an automatically discovered static attached-property owner.</summary>
internal static class AttachedOwner
{
    /// <summary>Identifies this class as an attached-property owner.</summary>
    internal static readonly System.Windows.DependencyProperty ValueProperty = new();

    /// <summary>Records actual CLR initialization.</summary>
    static AttachedOwner() => InitializationCounts.Record("Attached");
}
