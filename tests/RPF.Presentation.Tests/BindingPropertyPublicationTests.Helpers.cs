// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Supplies observable sources and real callback-enabled property owners.</summary>
public sealed partial class BindingPropertyPublicationTests
{
    /// <summary>The initial diagnostic payload label.</summary>
    private const string InitialLabel = "initial";

    /// <summary>The incoming diagnostic payload label.</summary>
    private const string IncomingLabel = "incoming";

    /// <summary>The literal target operation.</summary>
    private const string LiteralAction = "literal";

    /// <summary>The replacement binding operation.</summary>
    private const string ReplaceAction = "replace";

    /// <summary>The actual coercion callback boundary.</summary>
    private const string CoercePhase = "coerce";

    /// <summary>The unrelated property's assigned width.</summary>
    private const double OtherWidth = 17;

    /// <summary>Runs the newer application owner operation.</summary>
    /// <param name="target">The real property owner.</param>
    /// <param name="property">The target identity.</param>
    /// <param name="replacement">The replacement definition.</param>
    /// <param name="template">Whether the original expression occupies the template layer.</param>
    /// <param name="action">The selected newer operation.</param>
    /// <param name="expression">The original expression.</param>
    /// <param name="literal">The newer literal payload.</param>
    private static void ApplyWinner(FrameworkElement target, DependencyProperty property, Binding replacement, bool template, string action, BindingExpressionBase expression, object literal)
    {
        if (action == ReplaceAction)
        {
            _ = Attach(target, property, replacement, template);
        }
        else if (action == LiteralAction)
        {
            target.SetValue(property, literal);
        }
        else
        {
            expression.Dispose();
        }
    }

    /// <summary>Creates an actual supported binding definition.</summary>
    /// <param name="source">The observed producer.</param>
    /// <param name="template">Whether the definition is used in a template.</param>
    /// <returns>The concrete definition.</returns>
    private static Binding Define(Source source, bool template) => new(nameof(Source.Value)) { Source = source, Mode = template ? BindingMode.OneWay : BindingMode.TwoWay };

    /// <summary>Attaches through the existing public current or template entry point.</summary>
    /// <param name="target">The real property owner.</param>
    /// <param name="property">The target identity.</param>
    /// <param name="definition">The concrete definition.</param>
    /// <param name="template">Whether to use the template layer.</param>
    /// <returns>The real expression.</returns>
    private static BindingExpressionBase Attach(FrameworkElement target, DependencyProperty property, Binding definition, bool template) =>
        template ? target.SetTemplateBinding(property, definition) : target.SetBinding(property, definition);

    /// <summary>Captures the original public operation failure.</summary>
    /// <param name="operation">The operation to execute.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Counts actual target subscriptions retained by the property store.</summary>
    /// <param name="target">The observed target.</param>
    /// <returns>The retained subscription count.</returns>
    private static int CountPropertyObservers(DependencyObject target)
    {
        var store = typeof(DependencyObject).GetField("_properties", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target);
        return store is null ? 0 : ((Array)store.GetType().GetField("_subscribers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!).Length;
    }

    /// <summary>Counts actual typed LostFocus registrations.</summary>
    /// <param name="target">The observed target.</param>
    /// <returns>The retained registration count.</returns>
    private static int CountFocusHandlers(UIElement target)
    {
        var handlers = (System.Collections.IDictionary)typeof(UIElement).GetField("_typedHandlers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
        return handlers[UIElement.LostFocusEvent] is System.Collections.ICollection registrations ? registrations.Count : 0;
    }

    /// <summary>Declares native value equality while retaining the mutable callback state.</summary>
    /// <param name="state">The application payload state.</param>
    private readonly struct PayloadValue(Payload? state) : IEquatable<PayloadValue>
    {
        /// <summary>Gets the retained application state.</summary>
        internal Payload? State { get; } = state;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is PayloadValue other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(PayloadValue other) => State is null ? other.State is null : State.Equals(other.State);

        /// <inheritdoc/>
        public override int GetHashCode() => State?.GetHashCode() ?? 0;
    }

    /// <summary>Exposes a real source event with a directly observed subscription count.</summary>
    /// <param name="initial">The initial payload.</param>
    private sealed class Source(object initial) : INotifyPropertyChanged
    {
        /// <summary>The currently owned notification handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove => _handlers -= value;
        }

        /// <summary>Gets the physically retained producer subscriptions.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the actual bound value.</summary>
        public object Value
        {
            get;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Value)));
            }
        } = initial;
    }

    /// <summary>Runs application code from the actual object equality callback.</summary>
    /// <param name="label">The diagnostic value label.</param>
    private sealed class Payload(string label)
    {
        /// <summary>Gets the diagnostic value label.</summary>
        public string Label { get; } = label;

        /// <summary>Gets or sets the equality callback.</summary>
        public Action? Compared { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            Compared?.Invoke();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    /// <summary>Invokes application callbacks from genuine public/protected property pipeline hooks.</summary>
    /// <param name="phase">The selected callback boundary.</param>
    private sealed class PublicationTarget(string phase) : FrameworkElement
    {
        /// <summary>Gets or sets the callback armed state.</summary>
        public bool Armed { get; set; }

        /// <summary>Gets or sets the reentrant application operation.</summary>
        public Action? Reenter { get; set; }

        /// <summary>Gets or sets an explicit coercion constraint.</summary>
        public Func<object?, object?>? Coercion { get; set; }

        /// <summary>Gets or sets a one-shot scope cleanup failure.</summary>
        public Exception? EndFailure { get; set; }

        /// <summary>Gets the actual callback invocation count.</summary>
        public int Invocations { get; private set; }

        /// <summary>Gets the entered scope count.</summary>
        public int Begins { get; private set; }

        /// <summary>Gets the completed scope count.</summary>
        public int Ends { get; private set; }

        /// <summary>Gets committed effective payloads.</summary>
        public List<object?> Committed { get; } = [];

        /// <summary>Gets the owned property identity.</summary>
        public DependencyProperty Property { get; private set; } = null!;

        /// <summary>Registers a property whose validator, coercer and equality are real callbacks.</summary>
        /// <param name="initial">The default and initial payload.</param>
        /// <returns>The registered identity.</returns>
        public DependencyProperty CreateProperty(object initial)
        {
            ((PayloadValue)initial).State!.Compared = () => Invoke("equals");
            Property = DependencyProperty.Register(
                $"Owned{Guid.NewGuid():N}",
                typeof(PayloadValue),
                typeof(PublicationTarget),
                new(initial, (_, _) => Invoke("metadata"), (_, value) =>
                {
                    Invoke(CoercePhase);
                    return Coercion is { } constrain ? constrain(value) : value;
                }),
                _ =>
                {
                    Invoke("validate");
                    return true;
                });
            return Property;
        }

        /// <summary>Reads the actual precedence-layer value separately from the effective cache.</summary>
        /// <returns>The current resolved base value.</returns>
        public object? ReadBase() => GetBaseValue(Property);

        /// <summary>Assigns a real lower-priority style value.</summary>
        /// <param name="value">The style payload.</param>
        public void SetStyle(object value) => SetStyleValue(Property, value);

        /// <summary>Assigns a real higher-priority parent template trigger value.</summary>
        /// <param name="value">The trigger payload.</param>
        public void SetParentTrigger(object value) => SetParentTemplateTriggerValue(Property, value);

        /// <summary>Removes the real higher-priority parent template trigger value.</summary>
        public void ClearParentTrigger() => ClearParentTemplateTriggerValue(Property);

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            if (dependencyProperty == Property)
            {
                Invoke("evaluate");
            }

            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            if (args.Property == Property)
            {
                Begins++;
                Invoke("begin");
            }

            return base.BeginPropertyChange(args);
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            if (args.Property == Property)
            {
                Ends++;
            }

            base.EndPropertyChange(args, state);
            if (EndFailure is not { } failure)
            {
                return;
            }

            EndFailure = null;
            throw failure;
        }

        /// <inheritdoc/>
        protected override void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
        {
            if (args.Property == Property)
            {
                Committed.Add(args.NewValue);
            }

            base.OnEffectiveValueCommitted(args);
        }

        /// <summary>Runs one application callback at the selected actual pipeline boundary.</summary>
        /// <param name="currentPhase">The boundary reached by the real operation.</param>
        private void Invoke(string currentPhase)
        {
            if (!Armed || phase != currentPhase)
            {
                return;
            }

            Armed = false;
            Invocations++;
            Reenter?.Invoke();
        }
    }
}
