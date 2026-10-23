// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises canonical priority selection through actual style condition owners.</summary>
[NotInParallel]
public sealed class PriorityBindingConditionTests
{
    /// <summary>The inactive style width.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The active condition width.</summary>
    private const double ActiveWidth = 40;

    /// <summary>A higher source recovers priority and its later failure restores the lower source.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstAvailableChildRecoversAndFails(bool multiple)
    {
        var first = new Source();
        var second = new Source { Value = true };
        var binding = CreatePriority(first, second);
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multiple) };
        var initial = element.Width;
        first.Value = false;
        var recovered = element.Width;
        first.Value = DependencyProperty.UnsetValue;
        var failed = element.Width;
        second.Value = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(recovered).IsEqualTo(OrdinaryWidth);
        await Assert.That(failed).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        element.Style = null;
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
    }

    /// <summary>A child fallback participates in selection before the parent fallback.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildFallbackWinsAndParentFallbackHandlesExhaustion(bool multiple)
    {
        var first = new Source();
        var binding = new PriorityBinding { FallbackValue = false };
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = first, FallbackValue = true });
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multiple) };
        var childFallback = element.Width;
        var exhausted = new PriorityBinding { FallbackValue = true };
        exhausted.Bindings.Add(new Binding(nameof(Source.Value)) { Source = first });
        element.Style = CreateStyle(exhausted, true, multiple);
        await Assert.That(childFallback).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>An empty priority condition transfers the untargeted object's null default.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyPriorityUsesObjectDefault(bool multiple)
    {
        var binding = new PriorityBinding();
        var element = new FrameworkElement { Style = CreateStyle(binding, null, multiple) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>DoNothing retains a settled priority result while preserving higher-child recovery.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DoNothingRetainsSelectedValue(bool multiple)
    {
        var source = new Source { Value = true };
        var lower = new Source { Value = false };
        var binding = CreatePriority(source, lower);
        ((Binding)binding.Bindings[0]).Converter = new Converter(static value => Equals(value, false) ? Binding.DoNothing : value);
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multiple) };
        var initial = element.Width;
        source.Value = false;
        var retained = element.Width;
        source.Value = DependencyProperty.UnsetValue;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(retained).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>An initial DoNothing preserves the parent default without probing a lower source.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialDoNothingKeepsDefaultAndLowerSourceDormant(bool multiple)
    {
        var first = new Source { Value = true };
        var lower = new Source { Value = true, ThrowOnAdd = true };
        var binding = CreatePriority(first, lower);
        ((Binding)binding.Bindings[0]).Converter = new Converter(static _ => Binding.DoNothing);
        var element = new FrameworkElement { Style = CreateStyle(binding, null, multiple) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(lower.Subscribers).IsEqualTo(0);
    }

    /// <summary>Null is available, and effective child null replacement inherits the parent policy.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <param name="childOverride">Whether the child supplies its own replacement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NullSelectionUsesEffectiveTargetNullValue(bool multiple, bool childOverride)
    {
        var first = new Source { Value = null };
        var lower = new Source { Value = false };
        var binding = CreatePriority(first, lower);
        binding.TargetNullValue = true;
        if (childOverride)
        {
            binding.Bindings[0].TargetNullValue = "child";
        }

        var expected = childOverride ? (object)"child" : true;
        var element = new FrameworkElement { Style = CreateStyle(binding, expected, multiple) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        element.Style = CreateStyle(CreatePriority(first, lower), null, multiple);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Priority children receive object converter targets and ignore string formatting.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterUsesObjectTarget(bool multiple)
    {
        Type? actual = null;
        var converter = new Converter(static value => value) { TargetType = value => actual = value };
        var binding = new PriorityBinding { StringFormat = "{invalid" };
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = new Source { Value = true }, Converter = converter });
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multiple) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(actual).IsEqualTo(typeof(object));
    }

    /// <summary>Implicit contexts can replace unavailable routes and return priority to the new source.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DataContextReplacementKeepsActualOwner(bool multiple)
    {
        var source = new Source();
        var replacement = new Source { Value = false };
        var fallback = new Source { Value = true };
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value)));
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = fallback });
        var element = new FrameworkElement { DataContext = source, Style = CreateStyle(binding, true, multiple) };
        var initial = element.Width;
        element.DataContext = replacement;
        var replaced = element.Width;
        replacement.Value = true;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(replaced).IsEqualTo(OrdinaryWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>ElementName and RelativeSource Self resolve using the actual styled element.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NamedAndSelfRoutesKeepActualContext(bool multiple)
    {
        var source = new Border { Height = ActiveWidth };
        var element = new FrameworkElement { Height = OrdinaryWidth };
        var scope = new NameScope();
        NameScope.SetNameScope(element, scope);
        scope.RegisterName(nameof(source), source);
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(FrameworkElement.Height)) { ElementName = nameof(source) });
        element.Style = CreateStyle(binding, ActiveWidth, multiple);
        var named = element.Width;
        source.Height = OrdinaryWidth;
        var changed = element.Width;
        var self = new PriorityBinding();
        self.Bindings.Add(new Binding(nameof(FrameworkElement.Height)) { RelativeSource = RelativeSource.Self });
        element.Style = CreateStyle(self, ActiveWidth, multiple);
        element.Height = ActiveWidth;
        await Assert.That(named).IsEqualTo(ActiveWidth);
        await Assert.That(changed).IsEqualTo(OrdinaryWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A lower producer remains dormant until selection requires its value.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LowerProducerStartsOnlyWhenNeeded(bool multiple)
    {
        var first = new Source { Value = true };
        var lower = new Source { Value = false, ThrowOnAdd = true };
        var element = new FrameworkElement { Style = CreateStyle(CreatePriority(first, lower), true, multiple) };
        var initial = element.Width;
        var dormant = lower.Subscribers;
        var failure = Capture(() => first.Value = DependencyProperty.UnsetValue);
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(dormant).IsEqualTo(0);
        await Assert.That(failure).IsSameReferenceAs(lower.AddFailure);
        element.Style = null;
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(lower.Subscribers).IsEqualTo(0);
    }

    /// <summary>A source mutation inside conversion invalidates the stale priority transfer.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterReentrySettlesCurrentSource(bool multiple)
    {
        var source = new Source { Value = false };
        var changed = false;
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = new Converter(value =>
            {
                if (!changed)
                {
                    changed = true;
                    source.Value = true;
                }

                return value;
            }),
        });
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multiple) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Retirement releases every observed producer and ignores captured source callbacks.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetirementRetainsFirstFailureAndIgnoresLateCallbacks(bool multiple)
    {
        var first = new Source { ThrowOnRemove = true };
        var second = new Source { Value = true, ThrowOnRemove = true };
        var element = new FrameworkElement { Style = CreateStyle(CreatePriority(first, second), true, multiple) };
        var initial = element.Width;
        var late = first.CaptureNotification();
        var failure = Capture(() => element.Style = null);
        late();
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(failure).IsSameReferenceAs(first.RemoveFailure);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
        await Assert.That(double.IsNaN(element.Width)).IsTrue();
    }

    /// <summary>A failing converter preserves its newer style and retires the old priority expression.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterFailurePreservesReplacementStyle(bool multiple)
    {
        var source = new Source { Value = true, ThrowOnRemove = true };
        var replacementSource = new Source { Value = true };
        var replacement = CreateStyle(CreatePriority(replacementSource), true, multiple);
        var element = new FrameworkElement();
        var expected = new InvalidOperationException("priority condition converter failure");
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value))
        {
            Source = source,
            Converter = new Converter(_ =>
            {
                element.Style = replacement;
                throw expected;
            }),
        });
        var failure = Capture(() => element.Style = CreateStyle(binding, true, multiple));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(element.Style).IsSameReferenceAs(replacement);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacementSource.Subscribers).IsEqualTo(1);
    }

    /// <summary>Partial initialization retains acquisition failure while retiring independent sources.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PartialInitializationReleasesAllAcquiredSources(bool multiple)
    {
        var first = new Source { ThrowOnRemove = true };
        var second = new Source { ThrowOnAdd = true, ThrowOnRemove = true };
        var element = new FrameworkElement();
        var failure = Capture(() => element.Style = CreateStyle(CreatePriority(first, second), true, multiple));
        await Assert.That(failure).IsSameReferenceAs(second.AddFailure);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
    }

    /// <summary>Source acquisition can replace a style after the priority parent has been retained.</summary>
    /// <param name="multiple">Whether the owner uses MultiDataTrigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegistrationReentryRetiresTheRetainedParent(bool multiple)
    {
        var element = new FrameworkElement();
        var replacementSource = new Source { Value = true };
        var replacement = CreateStyle(CreatePriority(replacementSource), true, multiple);
        var source = new Source { Value = true, Added = () => element.Style = replacement };
        element.Style = CreateStyle(CreatePriority(source), true, multiple);
        await Assert.That(element.Style).IsSameReferenceAs(replacement);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacementSource.Subscribers).IsEqualTo(1);
    }

    /// <summary>Creates the ordered actual source binding definitions.</summary>
    /// <param name="sources">The sources in priority order.</param>
    /// <returns>The priority definition.</returns>
    private static PriorityBinding CreatePriority(params Source[] sources)
    {
        var binding = new PriorityBinding();
        foreach (var source in sources)
        {
            binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = source });
        }

        return binding;
    }

    /// <summary>Creates a real trigger owning the priority condition.</summary>
    /// <param name="binding">The priority definition.</param>
    /// <param name="expected">The expected condition value.</param>
    /// <param name="multiple">Whether to construct MultiDataTrigger.</param>
    /// <returns>The style definition.</returns>
    private static Style CreateStyle(PriorityBinding binding, object? expected, bool multiple)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        if (multiple)
        {
            var trigger = new MultiDataTrigger();
            trigger.Conditions.Add(new Condition { Binding = binding, Value = expected });
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
            style.Triggers.Add(trigger);
        }
        else
        {
            var trigger = new DataTrigger { Binding = binding, Value = expected };
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
            style.Triggers.Add(trigger);
        }

        return style;
    }

    /// <summary>Captures the original exception from a real condition operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs application conversion through the real child expression.</summary>
    /// <param name="convert">The application conversion.</param>
    private sealed class Converter(Func<object?, object?> convert) : IValueConverter
    {
        /// <summary>Gets or sets a callback inspecting the actual target type.</summary>
        public Action<Type>? TargetType { get; set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            TargetType?.Invoke(targetType);
            return convert(value)!;
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Supplies independently failing actual producer subscriptions and late callbacks.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>Retains the actual registered event handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                Subscribers++;
                Added?.Invoke();
                if (!ThrowOnAdd)
                {
                    return;
                }

                throw AddFailure;
            }
            remove
            {
                _handlers -= value;
                Subscribers--;
                if (!ThrowOnRemove)
                {
                    return;
                }

                throw RemoveFailure;
            }
        }

        /// <summary>Gets or sets an application callback invoked by source acquisition.</summary>
        public Action? Added { get; set; }

        /// <summary>Gets or sets whether acquisition throws after registration.</summary>
        public bool ThrowOnAdd { get; set; }

        /// <summary>Gets or sets whether release throws after deregistration.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Gets the exact acquisition failure.</summary>
        public Exception AddFailure { get; } = new InvalidOperationException("priority producer registration failure");

        /// <summary>Gets the exact retirement failure.</summary>
        public Exception RemoveFailure { get; } = new InvalidOperationException("priority producer retirement failure");

        /// <summary>Gets the actual subscription count.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets or sets a value including canonical transfer sentinels.</summary>
        public object? Value
        {
            get => field;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Value)));
            }
        } = DependencyProperty.UnsetValue;

        /// <summary>Captures the current notification delegates before retirement.</summary>
        /// <returns>A callback invoking the actual captured producer handlers.</returns>
        public Action CaptureNotification()
        {
            var captured = _handlers;
            return () => captured?.Invoke(this, new(nameof(Value)));
        }
    }
}
