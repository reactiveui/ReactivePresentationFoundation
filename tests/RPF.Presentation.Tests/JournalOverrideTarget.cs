// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Overrides journal metadata for the inherited test dependency property.</summary>
public sealed class JournalOverrideTarget : JournalTarget
{
    /// <summary>Initializes the <see cref="JournalOverrideTarget"/> class.</summary>
    static JournalOverrideTarget()
    {
        JournalValueProperty.OverrideMetadata(
            typeof(JournalOverrideTarget),
            new FrameworkPropertyMetadata(DefaultJournalValue, FrameworkPropertyMetadataOptions.Journal));
    }
}
