// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks typed lazy current modifiers without exposing providers as property values.</summary>
public sealed class DeferredCurrentValueTests
{
    /// <summary>The physical edit projection.</summary>
    private const string Edited = "a!bcd";

    /// <summary>The deferred current projection.</summary>
    private const string Current = "current";

    /// <summary>The initial raw assignment.</summary>
    private const string Original = "original";

    /// <summary>The later assignment.</summary>
    private const string Replacement = "replacement";

    /// <summary>The reentrant winner.</summary>
    private const string Winner = "winner";

    /// <summary>A concrete nonnullable value.</summary>
    private const int Number = 42;

    /// <summary>The number of guarded foreign-thread entry points.</summary>
    private const int ForeignEntryPoints = 5;

    /// <summary>Effective reads materialize once while local projections remain live until then.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalProjectionDoesNotMaterializeEffectiveValue()
    {
        var owner = CreateOwner();
        var text = "abcd";
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return text;
        });
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo("abcd");
        var enumerator = owner.GetLocalValueEnumerator();
        _ = enumerator.MoveNext();
        await Assert.That(enumerator.Current.Value).IsEqualTo("abcd");
        text = Edited;
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Edited);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Edited);
        var materializedCalls = calls;
        text = "later";
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Edited);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Edited);
        await Assert.That(calls).IsEqualTo(materializedCalls);
    }

    /// <summary>Enumeration snapshots raw keys before a deferred projection mutates the local dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationToleratesReentrantLocalDictionaryMutation()
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            owner.SetValue(Owner.AuxiliaryProperty, Replacement);
            return Current;
        });
        var values = owner.GetLocalValueEnumerator();
        await Assert.That(values.Count).IsEqualTo(1);
        _ = values.MoveNext();
        await Assert.That(values.Current.Value).IsEqualTo(Current);
        await Assert.That(owner.ReadLocalValue(Owner.AuxiliaryProperty)).IsEqualTo(Replacement);
    }

    /// <summary>Ordinary and already resolved locals preserve their stable enumeration projection.</summary>
    /// <param name="resolvedCurrent">Whether a deferred current reference has already materialized.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StableEnumerationUsesStoredProjection(bool resolvedCurrent)
    {
        var owner = CreateOwner();
        if (resolvedCurrent)
        {
            owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Current);
            _ = owner.GetValue(Owner.TextProperty);
        }

        var values = owner.GetLocalValueEnumerator();
        await Assert.That(values.Count).IsEqualTo(1);
        _ = values.MoveNext();
        await Assert.That(values.Current.Value).IsEqualTo(resolvedCurrent ? Current : Original);
    }

    /// <summary>A current modifier on a default does not fabricate a local assignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultModifierRetainsNonlocalOrigin()
    {
        var owner = new Owner();
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return Current;
        });
        await Assert.That(owner.HasNonDefaultValueSource(Owner.TextProperty)).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.HasLocalValue(Owner.TextProperty)).IsFalse();
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Current);
        await Assert.That(owner.GetLocalValueEnumerator().Count).IsEqualTo(1);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
    }

    /// <summary>A newer accepted request during source classification cancels the older installation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantOriginLookupRetainsNewerRequest()
    {
        var owner = new Owner();
        var obsoleteCalls = 0;
        owner.ReadingDefaultStyle = () => owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Winner);
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            obsoleteCalls++;
            return Current;
        });
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
        await Assert.That(obsoleteCalls).IsEqualTo(0);
    }

    /// <summary>An accepted raw replacement retires the deferred modifier.</summary>
    /// <param name="operation">The replacing operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("set")]
    [Arguments("clear")]
    [Arguments(Current)]
    [Arguments("deferred")]
    public async Task ReplacementRetiresDeferredRequest(string operation)
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => "deferred");
        if (operation == "set")
        {
            owner.SetValue(Owner.TextProperty, Replacement);
        }
        else if (operation == "clear")
        {
            owner.ClearValue(Owner.TextProperty);
        }
        else if (operation == Current)
        {
            owner.SetCurrentValue(Owner.TextProperty, Replacement);
        }
        else
        {
            owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Replacement);
        }

        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(operation == "clear" ? "default" : Replacement);
    }

    /// <summary>A provider cannot overwrite a newer installation performed while it runs.</summary>
    /// <param name="deferred">Whether the nested winner is also deferred.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantProviderCannotReplaceNewerRequest(bool deferred)
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            if (deferred)
            {
                owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Winner);
            }
            else
            {
                owner.SetCurrentValue(Owner.TextProperty, Winner);
            }

            return "obsolete";
        });
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
    }

    /// <summary>Provider failures preserve exact exception identity and permit another read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedProviderRemainsUnresolved()
    {
        var owner = CreateOwner();
        var failure = new InvalidOperationException("provider");
        var fail = true;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => fail ? throw failure : "recovered");
        var actual = Capture(() => owner.GetValue(Owner.TextProperty));
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        fail = false;
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo("recovered");
    }

    /// <summary>Ordinary observers and coercion receive only the declared property's value type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaterializationCachesTypedValuesWithoutPublishing()
    {
        var owner = CreateOwner();
        var observed = new List<object?>();
        using var subscription = owner.ObserveValue(Owner.TextProperty).Subscribe(new Observer(observed.Add));
        owner.Coercing = static value => ((string)value!).ToUpperInvariant();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Current);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
        await Assert.That(observed.Count).IsEqualTo(1);
        await Assert.That(owner.LastChange.NewValue).IsEqualTo(Original);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Current);
        var raw = new Dictionary<DependencyProperty, object?>();
        owner.CopyLocalValuesTo(raw);
        await Assert.That(raw[Owner.TextProperty]).IsEqualTo(Original);
    }

    /// <summary>Accepted deferred projections do not repeat mutation callbacks; explicit coercion remains a mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolutionSkipsMutationCallbacksAndExplicitCoercionRunsOnce()
    {
        var owner = new Owner();
        var validations = 0;
        var coercions = 0;
        var modifications = 0;
        var property = DependencyProperty.Register(
            "AcceptedEffectiveProjection",
            typeof(string),
            typeof(Owner),
            new(string.Empty, null, (_, value) =>
            {
                coercions++;
                return value;
            }),
            _ =>
            {
                validations++;
                return true;
            });
        owner.SetValue(property, Original);
        var acceptedValidations = validations;
        var acceptedCoercions = coercions;
        owner.Evaluating = value =>
        {
            modifications++;
            return value;
        };
        owner.InstallDeferredCurrentValueRequest(property, static () => Current);
        await Assert.That(owner.ReadLocalValue(property)).IsEqualTo(Current);
        await Assert.That(owner.GetValue(property)).IsEqualTo(Current);
        await Assert.That(validations).IsEqualTo(acceptedValidations);
        await Assert.That(coercions).IsEqualTo(acceptedCoercions);
        await Assert.That(modifications).IsEqualTo(0);
        owner.CoerceValue(property);
        await Assert.That(coercions).IsEqualTo(acceptedCoercions + 1);
        await Assert.That(modifications).IsEqualTo(1);
        await Assert.That(owner.GetValue(property)).IsEqualTo(Current);
    }

    /// <summary>Explicit coercion resolves an unread effective reference before its one normal modifier callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitCoercionMaterializesUnreadReference()
    {
        var owner = CreateOwner();
        var calls = 0;
        var coercions = 0;
        owner.Coercing = value =>
        {
            coercions++;
            return value;
        };
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return Current;
        });
        owner.CoerceValue(Owner.TextProperty);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(coercions).IsEqualTo(1);
    }

    /// <summary>Wrong property types remain rejected without poisoning later reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidProviderValueDoesNotMaterialize()
    {
        var owner = CreateOwner();
        object value = Number;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => value);
        await Assert.That(() => owner.GetValue(Owner.TextProperty)).Throws<ArgumentException>();
        value = "valid";
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo("valid");
    }

    /// <summary>Null is rejected for nonnullable value properties and retained entries can retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullValueTypeProjectionIsRejectedWithoutCaching()
    {
        var owner = new Owner();
        object? value = null;
        owner.InstallDeferredCurrentValueRequest(Owner.NumberProperty, () => value);
        await Assert.That(() => owner.GetValue(Owner.NumberProperty)).Throws<ArgumentException>();
        value = Number;
        await Assert.That(owner.GetValue(Owner.NumberProperty)).IsEqualTo(Number);
    }

    /// <summary>Nullable value and reference properties retain real null as a valid materialized value.</summary>
    /// <param name="nullableValue">Whether the property has nullable value type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullableProjectionCachesNull(bool nullableValue)
    {
        var owner = new Owner();
        var property = nullableValue ? Owner.NullableNumberProperty : Owner.TextProperty;
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(property, () =>
        {
            calls++;
            return null;
        });
        await Assert.That(owner.GetValue(property)).IsNull();
        await Assert.That(owner.GetValue(property)).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>The unset sentinel cannot escape as an object-typed property's materialized value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsetProjectionIsRejectedWithoutCaching()
    {
        var owner = new Owner();
        object? value = DependencyProperty.UnsetValue;
        owner.InstallDeferredCurrentValueRequest(Owner.ObjectProperty, () => value);
        await Assert.That(() => owner.GetValue(Owner.ObjectProperty)).Throws<ArgumentException>();
        value = Current;
        await Assert.That(owner.GetValue(Owner.ObjectProperty)).IsEqualTo(Current);
    }

    /// <summary>An observable captured before installation resolves the current request when subscribed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EarlierObservableReplaysFreshTypedValue()
    {
        var owner = CreateOwner();
        var observable = owner.ObserveValue(Owner.TextProperty);
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Current);
        var observed = new List<object?>();
        using var subscription = observable.Subscribe(new Observer(observed.Add));
        await Assert.That(observed.Count).IsEqualTo(1);
        await Assert.That(observed[0]).IsEqualTo(Current);
        await Assert.That(owner.LastChange.NewValue).IsEqualTo(Original);
    }

    /// <summary>A new observation resolves before replay and never exposes the provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewObservableMaterializesBeforeReplay()
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Current);
        var observed = new List<object?>();
        using var subscription = owner.ObserveValue(Owner.TextProperty).Subscribe(new Observer(observed.Add));
        await Assert.That(observed.Count).IsEqualTo(1);
        await Assert.That(observed[0]).IsEqualTo(Current);
    }

    /// <summary>A throwing provider retains its original failure even after accepting a successor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingReentrantProviderPreservesWinnerAndFirstException()
    {
        var owner = CreateOwner();
        var failure = new InvalidOperationException("first");
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Winner);
            throw failure;
        });
        var actual = Capture(() => owner.GetValue(Owner.TextProperty));
        await Assert.That(ReferenceEquals(actual, failure)).IsTrue();
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
    }

    /// <summary>Direct recursive resolution fails predictably and the original request can retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveProviderDoesNotCorruptRequest()
    {
        var owner = CreateOwner();
        var recurse = true;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => recurse ? owner.GetValue(Owner.TextProperty) : Current);
        await Assert.That(() => owner.GetValue(Owner.TextProperty)).Throws<InvalidOperationException>();
        recurse = false;
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
    }

    /// <summary>An accepted local source mutation replaces a factory's outstanding request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderCanAcceptNewLocalSource()
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            owner.SetValue(Owner.TextProperty, Winner);
            return "obsolete-local";
        });
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Winner);
    }

    /// <summary>A hidden raw source update is retained without recursively evaluating the unchanged higher provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderCanUpdateHiddenLowerSource()
    {
        var owner = CreateOwner();
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            owner.AssignStyle(Replacement);
            return Current;
        });
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
        owner.ClearValue(Owner.TextProperty);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Replacement);
    }

    /// <summary>Deferred factories do not run on foreign threads through any read or observation boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadAccessDoesNotEvaluateProvider()
    {
        var owner = CreateOwner();
        var observable = owner.ObserveValue(Owner.TextProperty);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return Current;
        });
        var failures = new List<Exception?>();
        var thread = new Thread(() =>
        {
            failures.Add(Capture(() => owner.GetValue(Owner.TextProperty)));
            failures.Add(Capture(() => owner.ReadLocalValue(Owner.TextProperty)));
            failures.Add(Capture(() => owner.GetLocalValueEnumerator()));
            failures.Add(Capture(() => observable.Subscribe(new Observer(static _ => { })).Dispose()));
            failures.Add(Capture(() => owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Replacement)));
        });
        thread.Start();
        thread.Join();
        await Assert.That(failures.Count).IsEqualTo(ForeignEntryPoints);
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>A deferred modifier preserves the real local expression and its later source authority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredModifierPreservesExpressionOwnership()
    {
        var owner = new Owner();
        var expression = new LocalExpression(owner);
        owner.AttachLocalExpression(Owner.TextProperty, expression);
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Current);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(Current);
        await Assert.That(ReferenceEquals(owner.GetLocalExpression(Owner.TextProperty), expression)).IsTrue();
        await Assert.That(expression.IsDetached).IsFalse();
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Current);
        expression.Transfer(Replacement);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Replacement);
        await Assert.That(ReferenceEquals(owner.ReadLocalValue(Owner.TextProperty), expression)).IsTrue();
    }

    /// <summary>Freeze resolves the real effective value and publishes an ordinary immutable snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeCapturesTypedValueAndReleasesProvider()
    {
        var node = new FrozenOwner();
        var calls = 0;
        node.InstallDeferredCurrentValueRequest(FrozenOwner.ValueProperty, () =>
        {
            calls++;
            return Current;
        });
        node.Freeze();
        var count = calls;
        object? value = null;
        var thread = new Thread(() => value = node.GetValue(FrozenOwner.ValueProperty));
        thread.Start();
        thread.Join();
        await Assert.That(value).IsEqualTo(Current);
        await Assert.That(calls).IsEqualTo(count);
        await Assert.That(node.IsFrozen).IsTrue();
    }

    /// <summary>Constructs an owner with an independently retained local source.</summary>
    /// <returns>The initialized owner.</returns>
    private static Owner CreateOwner()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        return owner;
    }

    /// <summary>Captures the first synchronous failure without changing exception identity.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The thrown exception, if any.</returns>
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

    /// <summary>A property owner with ordinary metadata coercion.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>An independent local dictionary mutation identity.</summary>
        internal static readonly DependencyProperty AuxiliaryProperty = DependencyProperty.Register("Auxiliary", typeof(string), typeof(Owner), new(string.Empty));

        /// <summary>A nonnullable value projection identity.</summary>
        internal static readonly DependencyProperty NumberProperty = DependencyProperty.Register("NumericProjection", typeof(int), typeof(Owner), new(0));

        /// <summary>A nullable value projection identity.</summary>
        internal static readonly DependencyProperty NullableNumberProperty = DependencyProperty.Register("NullableNumber", typeof(int?), typeof(Owner), new(null));

        /// <summary>An object projection identity.</summary>
        internal static readonly DependencyProperty ObjectProperty = DependencyProperty.Register("Payload", typeof(object), typeof(Owner), new(null));

        /// <summary>The string property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(Owner),
            new(
            "default",
            static (owner, change) => ((Owner)owner).LastChange = change,
            static (owner, value) => ((Owner)owner).Coercing?.Invoke(value) ?? value));

        /// <summary>Gets or sets the coercion callback.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets the effective modifier callback.</summary>
        internal Func<object?, object?>? Evaluating { get; set; }

        /// <summary>Gets or sets one-shot source-lookup reentrancy.</summary>
        internal Action? ReadingDefaultStyle { get; set; }

        /// <summary>Gets or sets the last metadata change.</summary>
        internal DependencyPropertyChangedEventArgs LastChange { get; set; }

        /// <summary>Assigns an actual lower style source.</summary>
        /// <param name="value">The style value.</param>
        internal void AssignStyle(string value) => SetStyleValue(TextProperty, value);

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) => Evaluating?.Invoke(baseValue) ?? baseValue;

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            var callback = ReadingDefaultStyle;
            ReadingDefaultStyle = null;
            callback?.Invoke();
            return base.TryGetDefaultStyleValue(dependencyProperty, out value);
        }
    }

    /// <summary>Records actual observable property values.</summary>
    /// <param name="next">The recording callback.</param>
    private sealed class Observer(Action<object?> next) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted() { }
    }

    /// <summary>A real raw-local expression with explicit source-transfer ownership.</summary>
    /// <param name="owner">The target owner.</param>
    private sealed class LocalExpression(Owner owner) : Expression(owner)
    {
        /// <summary>Stores the actual accepted source base.</summary>
        private object? _value = Original;

        /// <inheritdoc/>
        internal override bool UsesRawLocalStorage => true;

        /// <inheritdoc/>
        internal override bool HasAcceptedLocalBase => true;

        /// <inheritdoc/>
        internal override object? LocalBaseValue => _value;

        /// <inheritdoc/>
        internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(property, Owner.TextProperty);

        /// <inheritdoc/>
        internal override void InitializeLocalSource() => Transfer(Original);

        /// <inheritdoc/>
        internal override void AcceptLocalBase(object? value) => _value = value;

        /// <summary>Starts an actual source request and transfers its value.</summary>
        /// <param name="value">The source value.</param>
        internal void Transfer(string value) => owner.SetExpressionValue(Owner.TextProperty, value, this, BeginValueRequest(), false);
    }

    /// <summary>An immutable snapshot fixture.</summary>
    private sealed class FrozenOwner : Freezable
    {
        /// <summary>The typed deferred property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(FrozenOwner), new(string.Empty));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FrozenOwner();
    }
}
