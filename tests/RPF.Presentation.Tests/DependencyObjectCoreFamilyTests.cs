// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical inherited calls and RPF extension reads on the actual framework target families.</summary>
[NotInParallel]
public sealed class DependencyObjectCoreFamilyTests
{
    /// <summary>The actual assigned integer.</summary>
    private const int Local = 31;

    /// <summary>The current effective integer.</summary>
    private const int Current = 47;

    /// <summary>Registers a property shared by the statically typed family callers.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register("CoreFamilyValue", typeof(int), typeof(DependencyObject), new(0));

    /// <summary>Confirms inherited ordinary/current/clear calls remain operational on all framework families.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task InheritedCallsPreserveFamilyPropertySemantics()
    {
        FrameworkElement element = new();
        FrameworkContentElement content = new();
        TextElement text = new Run();
        Button button = new();
        element.SetValue(ValueProperty, Local);
        content.SetValue(ValueProperty, Local);
        text.SetValue(ValueProperty, Local);
        button.SetValue(ValueProperty, Local);
        element.SetCurrentValue(ValueProperty, Current);
        content.SetCurrentValue(ValueProperty, Current);
        text.SetCurrentValue(ValueProperty, Current);
        button.SetCurrentValue(ValueProperty, Current);
        var values = new[] { element.GetValue(ValueProperty), content.GetValue(ValueProperty), text.GetValue(ValueProperty), button.GetValue(ValueProperty) };
        var raw = new[] { element.ReadLocalValue(ValueProperty), content.ReadLocalValue(ValueProperty), text.ReadLocalValue(ValueProperty), button.ReadLocalValue(ValueProperty) };
        element.ClearValue(ValueProperty);
        content.ClearValue(ValueProperty);
        text.ClearValue(ValueProperty);
        button.ClearValue(ValueProperty);
        foreach (var value in values)
        {
            await Assert.That(value).IsEqualTo(Current);
        }

        foreach (var value in raw)
        {
            await Assert.That(value).IsEqualTo(Current);
        }

        await Assert.That(element.GetValue(ValueProperty)).IsEqualTo(0);
        await Assert.That(content.GetValue(ValueProperty)).IsEqualTo(0);
        await Assert.That(text.GetValue(ValueProperty)).IsEqualTo(0);
        await Assert.That(button.GetValue(ValueProperty)).IsEqualTo(0);
    }

    /// <summary>Confirms derived optional read hooks remain reachable through inherited family entry points.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DerivedFamilyHooksReceiveInheritedReads()
    {
        var element = new HookElement();
        var content = new HookContent();
        var run = new HookRun();
        FrameworkElement elementView = element;
        FrameworkContentElement contentView = content;
        TextElement textView = run;
        var beforeElement = element.Reads;
        var beforeContent = content.Reads;
        var beforeRun = run.Reads;
        _ = elementView.GetValue(ValueProperty);
        _ = contentView.GetValue(ValueProperty);
        _ = textView.GetValue(ValueProperty);
        await Assert.That(element.Reads).IsEqualTo(beforeElement + 1);
        await Assert.That(content.Reads).IsEqualTo(beforeContent + 1);
        await Assert.That(run.Reads).IsEqualTo(beforeRun + 1);
    }

    /// <summary>Extends the FE core rather than overriding a nonvirtual canonical member.</summary>
    private sealed class HookElement : FrameworkElement
    {
        /// <summary>Gets the actual read count.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, ValueProperty))
            {
                Reads++;
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Extends the FCE core while preserving its inheritance tracking.</summary>
    private sealed class HookContent : FrameworkContentElement
    {
        /// <summary>Gets the actual read count.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, ValueProperty))
            {
                Reads++;
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Extends the document core while preserving TextElement formatting policy.</summary>
    private sealed class HookRun : Run
    {
        /// <summary>Gets the actual read count.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, ValueProperty))
            {
                Reads++;
            }

            return base.GetValueCore(dp);
        }
    }
}
