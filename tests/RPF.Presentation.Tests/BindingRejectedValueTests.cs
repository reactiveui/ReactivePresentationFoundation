// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that a binding does not use a value its target property rejects, as WPF's BindingExpression.TransferValue.</summary>
public sealed class BindingRejectedValueTests
{
    /// <summary>A width the property rejects.</summary>
    private const double Rejected = -1;

    /// <summary>A width the property takes.</summary>
    private const double Accepted = 30;

    /// <summary>The fallback width.</summary>
    private const double Fallback = 20;

    /// <summary>A rejected value does not throw: the target keeps its default and the binding reports the failed transfer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedValueLeavesTheDefault()
    {
        var source = new WidthSource { Value = Rejected };
        var target = new Border();
        var expression = (BindingExpression)target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(WidthSource.Value)) { Source = source });

        await Assert.That(double.IsNaN(target.Width)).IsTrue();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
    }

    /// <summary>A rejected value is replaced by the fallback value of the binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedValueUsesTheFallback()
    {
        var source = new WidthSource { Value = double.PositiveInfinity };
        var target = new Border();
        _ = target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(WidthSource.Value)) { Source = source, FallbackValue = Fallback });

        await Assert.That(target.Width).IsEqualTo(Fallback);
    }

    /// <summary>A value the property takes is used after a rejected one, and a later rejected value returns the target to its default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedValueIsUsedAfterARejectedOne()
    {
        var source = new WidthSource { Value = Rejected };
        var target = new Border();
        var expression = (BindingExpression)target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(WidthSource.Value)) { Source = source });

        source.Value = Accepted;
        await Assert.That(target.Width).IsEqualTo(Accepted);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);

        source.Value = Rejected;
        await Assert.That(double.IsNaN(target.Width)).IsTrue();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
    }

    /// <summary>A source of a width that reports its changes.</summary>
    private sealed class WidthSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the width.</summary>
        public double Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }
}
