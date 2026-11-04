// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Supplies a generated lazy dependency owner.</summary>
public sealed class GeneratedOwner : System.Windows.DependencyObject
{
    /// <summary>Records actual CLR initialization.</summary>
    static GeneratedOwner() => InitializationCounts.Record("Generated");
}
