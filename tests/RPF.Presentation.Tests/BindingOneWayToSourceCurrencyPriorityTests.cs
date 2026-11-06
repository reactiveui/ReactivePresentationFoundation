// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-only binding currency and priority selection against WPF.</summary>
public sealed class BindingOneWayToSourceCurrencyPriorityTests
{
    /// <summary>The initial first source value.</summary>
    private const string FirstValue = "first";

    /// <summary>The initial second source value.</summary>
    private const string SecondValue = "second";

    /// <summary>The target edit written to the source.</summary>
    private const string EditedValue = "edited";

    /// <summary>The binding fallback value.</summary>
    private const string FallbackValue = "fallback";

    /// <summary>The target value before binding attachment.</summary>
    private const string PreviousValue = "previous";

    /// <summary>The total writes after attachment and an edit.</summary>
    private const int AttachmentAndEditWrites = 2;

    /// <summary>The string target used to verify plain dependency-object binding.</summary>
    private static readonly DependencyProperty PlainValueProperty = DependencyProperty.RegisterAttached(
        "PlainValue",
        typeof(string),
        typeof(BindingOneWayToSourceCurrencyPriorityTests),
        new(string.Empty));

    /// <summary>Initial attachment resets the target before writing the fallback to the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialActivationUsesFallbackAndResetsPreviousTarget()
    {
        var source = new Source(FirstValue);
        var target = new TextBox { Text = PreviousValue, DataContext = source };
        var changes = new List<string>();
        TextChangedEventHandler handler = (_, _) => changes.Add(target.Text);
        target.AddHandler(TextBoxBase.TextChangedEvent, handler);
        source.ReadTarget = () => target.Text;
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = FallbackValue,
        });

        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(string.Empty);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo(FallbackValue);
        await Assert.That(changes).IsEquivalentTo([FallbackValue]);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>An invalid fallback uses the target metadata default rather than general string conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidFallbackUsesMetadataDefault()
    {
        const int InvalidFallback = 123;
        var source = new Source(FirstValue);
        var target = new TextBox { Text = PreviousValue };
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            FallbackValue = InvalidFallback,
        });

        await Assert.That(source.StoredValue).IsEqualTo(string.Empty);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A valid null fallback is sent to the source before target coercion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullFallbackIsSentToSource()
    {
        var source = new Source(FirstValue);
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            FallbackValue = null,
        });

        await Assert.That(source.StoredValue).IsNull();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A nested target edit writes before publication while the outer activation retains its source proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSetterCanMakeANestedTargetEdit()
    {
        var source = new Source(FirstValue);
        var target = new TextBox { Text = PreviousValue };
        var changes = new List<string>();
        TextChangedEventHandler handler = (_, _) => changes.Add(target.Text);
        target.AddHandler(TextBoxBase.TextChangedEvent, handler);
        source.ReadTarget = () => target.Text;
        source.DuringWrite = () =>
        {
            source.DuringWrite = null;
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
        };
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = FallbackValue,
        });

        await Assert.That(source.WriteCount).IsEqualTo(AttachmentAndEditWrites);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(string.Empty);
        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
        await Assert.That(target.Text).IsEqualTo(EditedValue);
        await Assert.That(changes).IsEquivalentTo([EditedValue, EditedValue]);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Clearing the binding during its initial setter leaves the target at its default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSetterCanClearBinding()
    {
        var source = new Source(FirstValue);
        var target = new TextBox { Text = PreviousValue };
        var changes = new List<string>();
        TextChangedEventHandler handler = (_, _) => changes.Add(target.Text);
        target.AddHandler(TextBoxBase.TextChangedEvent, handler);
        source.ReadTarget = () => target.Text;
        source.DuringWrite = () => BindingOperations.ClearBinding(target, TextBox.TextProperty);
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = FallbackValue,
        });

        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBox.TextProperty)).IsNull();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(string.Empty);
        await Assert.That(changes).IsEquivalentTo([string.Empty]);
        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
        target.SetCurrentValue(TextBox.TextProperty, EditedValue);
        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
    }

    /// <summary>A content element also exposes its metadata default during source-only activation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementInitialActivationUsesFallback()
    {
        var source = new Source(FirstValue);
        var target = new Run { Text = PreviousValue };
        source.ReadTarget = () => target.Text;
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, Run.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = FallbackValue,
        });

        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(string.Empty);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo(FallbackValue);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A plain dependency object supports an explicit source-only binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainDependencyObjectInitialActivationUsesFallback()
    {
        var source = new Source(FirstValue);
        var target = new DependencyObject();
        target.SetValue(PlainValueProperty, PreviousValue);
        source.ReadTarget = () => (string)target.GetValue(PlainValueProperty);
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, PlainValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = FallbackValue,
        });

        await Assert.That(source.StoredValue).IsEqualTo(FallbackValue);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(string.Empty);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.GetValue(PlainValueProperty)).IsEqualTo(FallbackValue);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A plain dependency object writes a proposed edit before committing its target value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainDependencyObjectWritesBeforeTargetPublication()
    {
        var source = new Source(FirstValue);
        var target = new DependencyObject();
        source.ReadTarget = () => (string)target.GetValue(PlainValueProperty);
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, PlainValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            FallbackValue = FallbackValue,
        });

        target.SetCurrentValue(PlainValueProperty, EditedValue);
        var observedDuringWrite = source.TargetDuringWrite;
        source.ThrowSecurity = true;
        var failure = await Assert.That(() => target.SetCurrentValue(PlainValueProperty, SecondValue)).Throws<TargetInvocationException>();

        await Assert.That(observedDuringWrite).IsEqualTo(FallbackValue);
        await Assert.That(source.StoredValue).IsEqualTo(EditedValue);
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(target.GetValue(PlainValueProperty)).IsEqualTo(EditedValue);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A critical visual source setter leaves the previous target value uncommitted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualCriticalSetterLeavesTargetUnchanged()
    {
        var source = new Source(FirstValue);
        var target = new TextBox();
        source.ReadTarget = () => target.Text;
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            FallbackValue = FallbackValue,
        });

        source.ThrowSecurity = true;
        var failure = await Assert.That(() => target.SetCurrentValue(TextBox.TextProperty, EditedValue)).Throws<TargetInvocationException>();
        var afterFailure = target.Text;
        source.ThrowSecurity = false;
        target.SetCurrentValue(TextBox.TextProperty, EditedValue);

        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(afterFailure).IsEqualTo(FallbackValue);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(FallbackValue);
        await Assert.That(source.StoredValue).IsEqualTo(EditedValue);
        await Assert.That(target.Text).IsEqualTo(EditedValue);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A read-only source leaves the failed raw expression attached without reading the getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainDependencyObjectRetainsReadOnlySourceFailure()
    {
        var source = new ReadOnlySource();
        var target = new DependencyObject();
        target.SetValue(PlainValueProperty, PreviousValue);
        var binding = new Binding(nameof(ReadOnlySource.Value)) { Source = source, Mode = BindingMode.OneWayToSource };

        await Assert.That(() => BindingOperations.SetBinding(target, PlainValueProperty, binding)).Throws<InvalidOperationException>();
        using var expression = BindingOperations.GetBindingExpression(target, PlainValueProperty);

        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.GetValue(PlainValueProperty)).IsEqualTo(string.Empty);
    }

    /// <summary>A freezable exposes its metadata default during source-only activation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezableInitialActivationUsesFallback()
    {
        const double PreviousOpacity = 0.3;
        const double FallbackOpacity = 0.7;
        var target = new SolidColorBrush { Opacity = PreviousOpacity };
        var source = new OpacitySource { ReadTarget = () => target.Opacity };
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, SolidColorBrush.OpacityProperty, new Binding(nameof(OpacitySource.Value))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = FallbackOpacity,
        });

        await Assert.That(source.StoredValue).IsEqualTo(FallbackOpacity);
        await Assert.That(source.TargetDuringWrite).IsEqualTo(1.0);
        await Assert.That(source.ReadCount).IsEqualTo(0);
        await Assert.That(target.Opacity).IsEqualTo(FallbackOpacity);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A changed root writes the fallback while retaining the displayed edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewContextUsesActivationValueUntilAnotherTargetEdit()
    {
        var first = new Source(FirstValue);
        var second = new Source(SecondValue);
        var target = new TextBox { DataContext = first };
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(nameof(Source.Value))
        {
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            FallbackValue = FallbackValue,
        });

        target.SetCurrentValue(TextBox.TextProperty, EditedValue);
        target.DataContext = second;
        var replacementValue = second.StoredValue;
        expression.UpdateSource();

        await Assert.That(replacementValue).IsEqualTo(FallbackValue);
        await Assert.That(second.StoredValue).IsEqualTo(FallbackValue);
        await Assert.That(second.WriteCount).IsEqualTo(AttachmentAndEditWrites);
        await Assert.That(second.ReadCount).IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo(EditedValue);
    }

    /// <summary>A pending explicit edit is written to the old current item before currency moves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrencyChangeCommitsPendingExplicitEdit()
    {
        var first = new Source(FirstValue);
        var second = new Source(SecondValue);
        var view = new CollectionView(new[] { first, second });
        var target = new TextBox();
        using var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("/Value")
        {
            Source = view,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(TextBox.TextProperty, EditedValue);
        _ = view.MoveCurrentToNext();

        await Assert.That(first.StoredValue).IsEqualTo(EditedValue);
        await Assert.That(first.WriteCount).IsEqualTo(AttachmentAndEditWrites);
        await Assert.That(target.Text).IsEqualTo(SecondValue);
        await Assert.That(second.ReadCount).IsEqualTo(1);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Currency changes transfer the new item to the target and redirect subsequent target edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrencyChangeReadsNewItemAndRedirectsSourceUpdates()
    {
        var first = new Source(FirstValue);
        var second = new Source(SecondValue);
        var view = new CollectionView(new[] { first, second });
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("/Value")
        {
            Source = view,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });

        var initialFirstValue = first.StoredValue;
        var initialFirstReads = first.ReadCount;
        var initialFirstWrites = first.WriteCount;
        var initialSecondReads = second.ReadCount;
        var moved = view.MoveCurrentToNext();
        var movedTarget = target.Text;
        var movedSecondReads = second.ReadCount;
        var movedSecondWrites = second.WriteCount;
        target.SetCurrentValue(TextBox.TextProperty, EditedValue);

        await Assert.That(initialFirstValue).IsEqualTo(string.Empty);
        await Assert.That(initialFirstReads).IsEqualTo(0);
        await Assert.That(initialFirstWrites).IsEqualTo(1);
        await Assert.That(initialSecondReads).IsEqualTo(0);
        await Assert.That(moved).IsTrue();
        await Assert.That(movedTarget).IsEqualTo(SecondValue);
        await Assert.That(movedSecondReads).IsEqualTo(1);
        await Assert.That(movedSecondWrites).IsEqualTo(0);
        await Assert.That(first.WriteCount).IsEqualTo(1);
        await Assert.That(second.StoredValue).IsEqualTo(EditedValue);
        await Assert.That(second.WriteCount).IsEqualTo(1);
    }

    /// <summary>A source-only first child is selected without reading either candidate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PriorityBindingSelectsSourceOnlyFirstChild()
    {
        var first = new Source(FirstValue);
        var second = new Source(SecondValue);
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value))
        {
            Source = first,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = second });
        var target = new TextBox();
        using var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);

        var initialValue = first.StoredValue;
        var initialWrites = first.WriteCount;
        target.SetCurrentValue(TextBox.TextProperty, EditedValue);

        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(expression.ActiveBindingExpression!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(first.ReadCount).IsEqualTo(0);
        await Assert.That(second.ReadCount).IsEqualTo(0);
        await Assert.That(initialValue).IsEqualTo(string.Empty);
        await Assert.That(initialWrites).IsEqualTo(1);
        await Assert.That(first.StoredValue).IsEqualTo(EditedValue);
        await Assert.That(first.WriteCount).IsEqualTo(AttachmentAndEditWrites);
    }

    /// <summary>A missing source-only path remains selected and reports a path error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PriorityBindingKeepsMissingSourceOnlyFirstChildSelected()
    {
        var first = new Source(FirstValue);
        var second = new Source(SecondValue);
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding("Missing") { Source = first, Mode = BindingMode.OneWayToSource });
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = second });
        var target = new TextBox();
        using var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);

        await Assert.That(expression.ActiveBindingExpression).IsSameReferenceAs(expression.BindingExpressions[0]);
        await Assert.That(expression.ActiveBindingExpression!.Status).IsEqualTo(BindingStatus.PathError);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(first.ReadCount).IsEqualTo(0);
        await Assert.That(first.WriteCount).IsEqualTo(0);
        await Assert.That(second.ReadCount).IsEqualTo(0);
    }

    /// <summary>A priority target refresh replaces the activation proposal for later source writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PriorityTargetRefreshUpdatesSourceWriteProposal()
    {
        var source = new Source(FirstValue);
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWayToSource });
        var target = new TextBox();
        using var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);

        source.Value = SecondValue;
        expression.UpdateTarget();
        var displayed = target.Text;
        expression.UpdateSource();

        await Assert.That(displayed).IsEqualTo(SecondValue);
        await Assert.That(source.StoredValue).IsEqualTo(SecondValue);
        await Assert.That(source.ReadCount).IsEqualTo(1);
    }

    /// <summary>Records leaf reads and writes without counting test inspection.</summary>
    /// <param name="value">The initial source value.</param>
    private sealed class Source(string value)
    {
        /// <summary>Gets or sets the bound property.</summary>
        public string Value
        {
            get
            {
                ReadCount++;
                return StoredValue;
            }

            set
            {
                WriteCount++;
                TargetDuringWrite = ReadTarget?.Invoke();
                if (ThrowSecurity)
                {
                    throw new SecurityException("blocked");
                }

                DuringWrite?.Invoke();
                StoredValue = value;
            }
        }

        /// <summary>Gets the stored value without reading the bound property.</summary>
        internal string StoredValue { get; private set; } = value;

        /// <summary>Gets the number of bound-property reads.</summary>
        internal int ReadCount { get; private set; }

        /// <summary>Gets the number of bound-property writes.</summary>
        internal int WriteCount { get; private set; }

        /// <summary>Gets or sets the target-value observation used during a write.</summary>
        internal Func<string>? ReadTarget { get; set; }

        /// <summary>Gets the target value observed by the latest source setter.</summary>
        internal string? TargetDuringWrite { get; private set; }

        /// <summary>Gets or sets whether the source setter raises a critical exception.</summary>
        internal bool ThrowSecurity { get; set; }

        /// <summary>Gets or sets the callback invoked before storing a source proposal.</summary>
        internal Action? DuringWrite { get; set; }
    }

    /// <summary>Records an opacity source and its target during source writes.</summary>
    private sealed class OpacitySource
    {
        /// <summary>Gets or sets the bound value.</summary>
        public double Value
        {
            get
            {
                ReadCount++;
                return StoredValue;
            }

            set
            {
                TargetDuringWrite = ReadTarget?.Invoke();
                StoredValue = value;
            }
        }

        /// <summary>Gets the stored value without invoking the getter.</summary>
        internal double StoredValue { get; private set; }

        /// <summary>Gets the getter call count.</summary>
        internal int ReadCount { get; private set; }

        /// <summary>Gets or sets the target observer.</summary>
        internal Func<double>? ReadTarget { get; set; }

        /// <summary>Gets the target observed during the source write.</summary>
        internal double? TargetDuringWrite { get; private set; }
    }

    /// <summary>Records accesses to a getter-only source.</summary>
    private sealed class ReadOnlySource
    {
        /// <summary>Gets the source value.</summary>
        public string Value
        {
            get
            {
                ReadCount++;
                return FirstValue;
            }
        }

        /// <summary>Gets the getter call count.</summary>
        internal int ReadCount { get; private set; }
    }
}
