// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Records canonical data-template context and parenting at initialization.</summary>
public sealed class DataTemplateContextProbe : Border
{
    /// <summary>Identifies the optional initialization callback used by reentry scenarios.</summary>
    public static readonly DependencyProperty CallbackProperty = DependencyProperty.Register(
        "Callback",
        typeof(Action<DataTemplateContextProbe>),
        typeof(DataTemplateContextProbe),
        new((object?)null));

    /// <summary>Gets the inherited or template context observed before initialization handlers run.</summary>
    public object? ContextAtInitialization { get; private set; }

    /// <summary>Gets the public value source observed during initialization.</summary>
    public BaseValueSource ContextSourceAtInitialization { get; private set; }

    /// <summary>Gets the local value observed during initialization.</summary>
    public object? LocalContextAtInitialization { get; private set; }

    /// <summary>Gets the actual visual parent observed during initialization.</summary>
    public DependencyObject? ParentAtInitialization { get; private set; }

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        ContextAtInitialization = DataContext;
        ContextSourceAtInitialization = DependencyPropertyHelper.GetValueSource(this, DataContextProperty).BaseValueSource;
        LocalContextAtInitialization = ReadLocalValue(DataContextProperty);
        ParentAtInitialization = VisualParent;
        ((Action<DataTemplateContextProbe>?)GetValue(CallbackProperty))?.Invoke(this);
        base.OnInitialized(e);
    }
}
