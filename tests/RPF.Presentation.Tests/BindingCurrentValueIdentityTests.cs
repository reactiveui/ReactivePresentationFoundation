// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Shares current-value local identity regressions with native WPF.</summary>
[NotInParallel]
public sealed class BindingCurrentValueIdentityTests
{
    /// <summary>The initial source and resource value.</summary>
    private const string InitialValue = "first";

    /// <summary>The current target proposal.</summary>
    private const string CurrentValue = "current";

    /// <summary>The source setter's normalized result.</summary>
    private const string NormalizedValue = "CURRENT";

    /// <summary>The subsequent source notification.</summary>
    private const string ChangedValue = "changed";

    /// <summary>The resource identity used by both framework owners.</summary>
    private const string ResourceKey = "current-identity-resource";

    /// <summary>The arbitrary target property shared by all owner cohorts.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "CurrentIdentity",
        typeof(object),
        typeof(BindingCurrentValueIdentityTests),
        new FrameworkPropertyMetadata(null));

    /// <summary>Source-writing bindings retain raw identity through accepted, pending and rejected proposals.</summary>
    /// <param name="cohort">The owner, binding shape and source-update policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("content-one-way")]
    [Arguments("content-two-way")]
    [Arguments("content-two-way-explicit")]
    [Arguments("content-two-way-lost-focus")]
    [Arguments("content-two-way-rejected")]
    [Arguments("content-two-way-normalized")]
    [Arguments("dependency")]
    [Arguments("freezable")]
    [Arguments("framework-one-way")]
    [Arguments("framework-two-way")]
    [Arguments("multi-one-way")]
    [Arguments("multi-two-way")]
    [Arguments("priority")]
    [Arguments("priority-two-way")]
    public async Task SetCurrentRetainsBindingIdentity(string cohort)
    {
        var twoWay = cohort.Contains("two-way", StringComparison.Ordinal);
        var deferred = cohort.EndsWith("explicit", StringComparison.Ordinal) || cohort.EndsWith("lost-focus", StringComparison.Ordinal);
        var rejected = cohort.EndsWith("rejected", StringComparison.Ordinal);
        var normalized = cohort.EndsWith("normalized", StringComparison.Ordinal);
        var observed = await OnSta(() =>
        {
            var source = new Source { RejectWrites = rejected, NormalizeWrites = normalized };
            var target = CreateTarget(cohort);
            var expression = BindingOperations.SetBinding(target, ValueProperty, CreateDefinition(cohort, source, twoWay));
            var initialRaw = target.ReadLocalValue(ValueProperty);
            target.SetCurrentValue(ValueProperty, CurrentValue);
            var raw = target.ReadLocalValue(ValueProperty);
            var value = target.GetValue(ValueProperty);
            var written = source.Value;
            var enumerated = FindLocal(target);
            expression.UpdateSource();
            var afterFlush = target.ReadLocalValue(ValueProperty);
            source.RejectWrites = false;
            source.NormalizeWrites = false;
            source.Value = ChangedValue;
            return (
                InitialRawMatches: ReferenceEquals(initialRaw, expression),
                RawMatches: ReferenceEquals(raw, expression),
                EnumerationMatches: ReferenceEquals(enumerated, expression),
                FlushedMatches: ReferenceEquals(afterFlush, expression),
                value,
                written,
                Forwarded: target.GetValue(ValueProperty));
        });
        await Assert.That(observed.InitialRawMatches).IsTrue();
        await Assert.That(observed.RawMatches).IsEqualTo(twoWay);
        await Assert.That(observed.EnumerationMatches).IsEqualTo(twoWay);
        await Assert.That(observed.FlushedMatches).IsEqualTo(twoWay);
        await Assert.That(observed.value).IsEqualTo(normalized ? NormalizedValue : CurrentValue);
        var acceptedValue = normalized ? NormalizedValue : CurrentValue;
        var expectedSource = twoWay && !deferred && !rejected ? acceptedValue : InitialValue;
        await Assert.That(observed.written).IsEqualTo(expectedSource);
        await Assert.That(observed.Forwarded).IsEqualTo(ChangedValue);
    }

    /// <summary>Frozen current-value clones retain a scalar independently of the original bound source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCurrentValueCloneKeepsScalarSnapshot()
    {
        var observed = await OnSta(static () =>
        {
            var source = new Source();
            var brush = new SolidColorBrush();
            _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(Source.Value)) { Source = source });
            brush.SetCurrentValue(ValueProperty, CurrentValue);
            var canFreezeBinding = brush.CanFreeze;
            var clone = brush.CloneCurrentValue();
            clone.Freeze();
            source.Value = ChangedValue;
            return (canFreezeBinding, clone.IsFrozen, Raw: clone.ReadLocalValue(ValueProperty), Enumerated: FindLocal(clone), Value: clone.GetValue(ValueProperty));
        });
        await Assert.That(observed.canFreezeBinding).IsFalse();
        await Assert.That(observed.IsFrozen).IsTrue();
        await Assert.That(observed.Raw).IsEqualTo(CurrentValue);
        await Assert.That(observed.Enumerated).IsEqualTo(CurrentValue);
        await Assert.That(observed.Value).IsEqualTo(CurrentValue);
    }

    /// <summary>An unresolved priority binding keeps its own raw identity while accepting a current proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InactivePriorityRetainsIdentity()
    {
        var observed = await OnSta(static () =>
        {
            var target = new FrameworkElement();
            var priority = new PriorityBinding();
            priority.Bindings.Add(new Binding("Missing") { Source = new Source() });
            var expression = BindingOperations.SetBinding(target, ValueProperty, priority);
            target.SetCurrentValue(ValueProperty, CurrentValue);
            return (RawMatches: ReferenceEquals(target.ReadLocalValue(ValueProperty), expression), EnumerationMatches: ReferenceEquals(FindLocal(target), expression));
        });
        await Assert.That(observed.RawMatches).IsTrue();
        await Assert.That(observed.EnumerationMatches).IsTrue();
    }

    /// <summary>Dynamic resource current proposals retain their ordinary scalar local projection.</summary>
    /// <param name="content">Whether the resource owner is nonvisual framework content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetCurrentResourceExposesScalar(bool content)
    {
        var observed = await OnSta(() =>
        {
            DependencyObject target;
            if (content)
            {
                var run = new Run();
                run.Resources[ResourceKey] = InitialValue;
                run.SetResourceReference(ValueProperty, ResourceKey);
                target = run;
            }
            else
            {
                var element = new FrameworkElement();
                element.Resources[ResourceKey] = InitialValue;
                element.SetResourceReference(ValueProperty, ResourceKey);
                target = element;
            }

            target.SetCurrentValue(ValueProperty, CurrentValue);
            return (Raw: target.ReadLocalValue(ValueProperty), Enumerated: FindLocal(target), Value: target.GetValue(ValueProperty));
        });
        await Assert.That(observed.Raw).IsEqualTo(CurrentValue);
        await Assert.That(observed.Enumerated).IsEqualTo(CurrentValue);
        await Assert.That(observed.Value).IsEqualTo(CurrentValue);
    }

    /// <summary>Creates the actual owner without introducing an unrelated logical context.</summary>
    /// <param name="cohort">The requested owner cohort.</param>
    /// <returns>The receiving owner.</returns>
    private static DependencyObject CreateTarget(string cohort) => cohort switch
    {
        _ when cohort.StartsWith("content", StringComparison.Ordinal) => new Run(),
        "dependency" => new DependencyObject(),
        "freezable" => new SolidColorBrush(),
        _ => new FrameworkElement(),
    };

    /// <summary>Creates a single, aggregate or priority binding with an explicit source.</summary>
    /// <param name="cohort">The requested shape and update timing.</param>
    /// <param name="source">The actual source owner.</param>
    /// <param name="twoWay">Whether the binding writes source values.</param>
    /// <returns>The retained binding definition.</returns>
    private static BindingBase CreateDefinition(string cohort, Source source, bool twoWay)
    {
        var mode = twoWay ? BindingMode.TwoWay : BindingMode.OneWay;
        var single = new Binding(nameof(Source.Value)) { Source = source, Mode = mode, ValidatesOnExceptions = true };
        single.UpdateSourceTrigger = ResolveUpdateTrigger(cohort);
        if (cohort.StartsWith("multi", StringComparison.Ordinal))
        {
            var multi = new MultiBinding { Mode = mode, Converter = new IdentityConverter() };
            multi.Bindings.Add(single);
            return multi;
        }

        if (cohort.StartsWith("priority", StringComparison.Ordinal))
        {
            var priority = new PriorityBinding();
            priority.Bindings.Add(single);
            return priority;
        }

        return single;
    }

    /// <summary>Selects deferred content timing or immediate source updates.</summary>
    /// <param name="cohort">The requested source-update cohort.</param>
    /// <returns>The requested update trigger.</returns>
    private static UpdateSourceTrigger ResolveUpdateTrigger(string cohort) => cohort switch
    {
        _ when cohort.EndsWith("explicit", StringComparison.Ordinal) => UpdateSourceTrigger.Explicit,
        _ when cohort.EndsWith("lost-focus", StringComparison.Ordinal) => UpdateSourceTrigger.LostFocus,
        _ => UpdateSourceTrigger.PropertyChanged,
    };

    /// <summary>Finds the target property's raw enumeration entry.</summary>
    /// <param name="target">The owner to inspect.</param>
    /// <returns>The local entry, or null when absent.</returns>
    private static object? FindLocal(DependencyObject target)
    {
        var enumerator = target.GetLocalValueEnumerator();
        while (enumerator.MoveNext())
        {
            if (ReferenceEquals(enumerator.Current.Property, ValueProperty))
            {
                return enumerator.Current.Value;
            }
        }

        return null;
    }

    /// <summary>Runs all dispatcher-affine operations before returning captured observations.</summary>
    /// <typeparam name="T">The captured observation type.</typeparam>
    /// <param name="action">The owner-thread operation.</param>
    /// <returns>The captured observations.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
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
        return completion.Task;
    }

    /// <summary>Provides observable accepted, normalized and rejected source writes.</summary>
    public sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether source writes fail.</summary>
        public bool RejectWrites { get; set; }

        /// <summary>Gets or sets whether accepted source writes normalize their text.</summary>
        public bool NormalizeWrites { get; set; }

        /// <summary>Gets or sets the observed source value.</summary>
        public string Value
        {
            get;
            set
            {
                if (RejectWrites)
                {
                    throw new InvalidOperationException("The source rejected its value.");
                }

                field = NormalizeWrites ? value.ToUpperInvariant() : value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = InitialValue;
    }

    /// <summary>Transfers the sole aggregate value without changing its type.</summary>
    private sealed class IdentityConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => [value];
    }
}
