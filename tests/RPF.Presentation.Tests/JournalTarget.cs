// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides journaled and ordinary dependency properties for WPF loader tests.</summary>
public class JournalTarget : FrameworkElement
{
    /// <summary>Identifies the journaled value dependency property.</summary>
    public static readonly DependencyProperty JournalValueProperty = DependencyProperty.Register(
        nameof(JournalValue),
        typeof(object),
        typeof(JournalTarget),
        new FrameworkPropertyMetadata(DefaultJournalValue));

    /// <summary>Identifies a journaled value with an object graph value type.</summary>
    public static readonly DependencyProperty JournalGraphValueProperty = DependencyProperty.Register(
        nameof(JournalGraphValue),
        typeof(object),
        typeof(JournalTarget),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Journal));

    /// <summary>Identifies an ordinary dependency property.</summary>
    public static readonly DependencyProperty OrdinaryValueProperty = DependencyProperty.Register(
        nameof(OrdinaryValue),
        typeof(string),
        typeof(JournalTarget),
        new FrameworkPropertyMetadata(null));

    /// <summary>The default journaled property value.</summary>
    internal const string DefaultJournalValue = "default-journal-value";

    /// <summary>Gets or sets the journaled value through a CLR wrapper.</summary>
    public object? JournalValue
    {
        get => GetValue(JournalValueProperty);
        set
        {
            JournalValueSetterCount++;
            SetValue(JournalValueProperty, value);
        }
    }

    /// <summary>Gets or sets the journaled object graph through a CLR wrapper.</summary>
    public object? JournalGraphValue
    {
        get => GetValue(JournalGraphValueProperty);
        set => SetValue(JournalGraphValueProperty, value);
    }

    /// <summary>Gets or sets the ordinary value through a CLR wrapper.</summary>
    public string? OrdinaryValue
    {
        get => (string?)GetValue(OrdinaryValueProperty);
        set
        {
            OrdinaryValueSetterCount++;
            SetValue(OrdinaryValueProperty, value);
        }
    }

    /// <summary>Gets the number of times the journaled CLR wrapper was invoked.</summary>
    public int JournalValueSetterCount { get; private set; }

    /// <summary>Gets the number of times the ordinary CLR wrapper was invoked.</summary>
    public int OrdinaryValueSetterCount { get; private set; }
}
