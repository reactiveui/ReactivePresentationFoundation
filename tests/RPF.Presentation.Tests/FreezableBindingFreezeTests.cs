// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks freezing when a current value overlays a retained binding.</summary>
public sealed class FreezableBindingFreezeTests
{
    /// <summary>The current-value proposal.</summary>
    private const double CurrentOffset = 0.5;

    /// <summary>The replacement binding source offset.</summary>
    private const double ChangedOffset = 0.75;

    /// <summary>The retained expression blocks freezing, while a current-value copy is independent.</summary>
    /// <param name="mode">The binding transfer mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.TwoWay)]
    public async Task CurrentValueDoesNotMakeBoundFreezableFreezable(BindingMode mode)
    {
        var source = new Source();
        var stop = new GradientStop();
        _ = BindingOperations.SetBinding(stop, GradientStop.OffsetProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        stop.SetCurrentValue(GradientStop.OffsetProperty, CurrentOffset);

        var canFreeze = stop.CanFreeze;
        var copy = stop.CloneCurrentValue();
        var frozenCopy = (GradientStop)stop.GetCurrentValueAsFrozen();
        await Assert.That(canFreeze).IsFalse();
        await Assert.That(() => stop.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(BindingOperations.IsDataBound(stop, GradientStop.OffsetProperty)).IsTrue();
        await Assert.That(BindingOperations.IsDataBound(copy, GradientStop.OffsetProperty)).IsFalse();
        await Assert.That(copy.CanFreeze).IsTrue();
        await Assert.That(frozenCopy.IsFrozen).IsTrue();

        source.Value = ChangedOffset;
        await Assert.That(copy.Offset).IsEqualTo(CurrentOffset);
        await Assert.That(frozenCopy.Offset).IsEqualTo(CurrentOffset);
        BindingOperations.ClearBinding(stop, GradientStop.OffsetProperty);
        await Assert.That(stop.CanFreeze).IsTrue();
        stop.Freeze();
        await Assert.That(stop.IsFrozen).IsTrue();
    }

    /// <summary>A current value without a retained expression permits freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnboundCurrentValueCanFreeze()
    {
        var stop = new GradientStop();
        stop.SetCurrentValue(GradientStop.OffsetProperty, CurrentOffset);
        await Assert.That(stop.CanFreeze).IsTrue();
        stop.Freeze();
        await Assert.That(stop.Offset).IsEqualTo(CurrentOffset);
    }

    /// <summary>A current value does not detach a dynamic resource expression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentResourceBlocksFreezeButCurrentCloneCanFreeze()
    {
        var completion = new TaskCompletionSource<(bool CanFreeze, bool CopyCanFreeze, Color CopyColor)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var stop = (GradientStop)XamlReader.Parse("<GradientStop xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Color='{DynamicResource Accent}' />");
                var brush = new LinearGradientBrush(new GradientStopCollection { stop });
                var owner = new Border { Background = brush };
                owner.Resources["Accent"] = Colors.Red;
                _ = stop.Color;
                stop.SetCurrentValue(GradientStop.ColorProperty, Colors.Blue);
                var canFreeze = stop.CanFreeze;
                var copy = stop.CloneCurrentValue();
                completion.SetResult((canFreeze, copy.CanFreeze, copy.Color));
                GC.KeepAlive(owner);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        var observed = await completion.Task;
        await Assert.That(observed.CanFreeze).IsFalse();
        await Assert.That(observed.CopyCanFreeze).IsTrue();
        await Assert.That(observed.CopyColor).IsEqualTo(Colors.Blue);
    }

    /// <summary>Provides a notifying binding source.</summary>
    public sealed class Source : INotifyPropertyChanged
    {
        /// <summary>The initial binding source offset.</summary>
        private const double InitialOffset = 0.25;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source offset.</summary>
        public double Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = InitialOffset;
    }
}
