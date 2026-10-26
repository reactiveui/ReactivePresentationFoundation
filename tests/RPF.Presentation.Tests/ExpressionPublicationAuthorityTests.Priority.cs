// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks certified hidden-source exemptions without retrying the higher expression.</summary>
public sealed partial class ExpressionPublicationAuthorityTests
{
    /// <summary>The distinct-identity effective acceptance case.</summary>
    private const string DistinctAcceptance = "distinct";

    /// <summary>The equal declared-value coercion proposal case.</summary>
    private const string EqualCoercionAcceptance = "equal-coercion";

    /// <summary>The higher template-trigger acceptance case.</summary>
    private const string HigherAcceptance = "higher";

    /// <summary>The replacing local source case.</summary>
    private const string LocalAcceptance = "local";

    /// <summary>The coercion proposal equal only to the replaced value, not accepted storage.</summary>
    private const string PriorEqualCoercionAcceptance = "prior-equal-coercion";

    /// <summary>Hidden lower writes and removals preserve a valid local or template transfer.</summary>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <param name="clear">Whether the callback removes an existing style.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task HiddenLowerSourcePreservesMainExpression(bool template, bool clear)
    {
        var (owner, source, expression) = Prepare(template);
        if (clear)
        {
            owner.SetLowerStyle(LowerStyle);
        }

        var callbacks = new List<object?>();
        owner.Coercing = candidate =>
        {
            callbacks.Add(candidate);
            if (clear)
            {
                owner.ClearLowerStyle();
            }
            else
            {
                owner.SetLowerStyle(LowerStyle);
            }

            return candidate;
        };
        expression.UpdateTarget();
        await Check(Equals(owner.GetValue(Element.ValueProperty), Candidate), "A hidden lower mutation cannot cancel the still-owned higher transfer.");
        await Check(callbacks.Count == 1, "The actual coercer must complete once without automatic retry.");
        await Check(ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, Element.ValueProperty)), "The original expression must remain installed.");
        GC.KeepAlive(source);
    }

    /// <summary>Post-write Core equality preserves hidden work without reviving distinct or higher source attempts.</summary>
    /// <param name="operation">The accepted source in the actual Core equality callback.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("hidden")]
    [Arguments(DistinctAcceptance)]
    [Arguments(EqualCoercionAcceptance)]
    [Arguments(PriorEqualCoercionAcceptance)]
    [Arguments(HigherAcceptance)]
    [Arguments(LocalAcceptance)]
    [Arguments("current")]
    public async Task PostwriteEqualityPreservesStickyPriorityAuthority(string operation)
    {
        var owner = new IdentityElement();
        var originalState = new IdentityPayload("original");
        object original = new IdentityValue(originalState);
        object incoming = new IdentityValue(new("incoming"));
        object nested = new IdentityValue(new(operation switch
        {
            EqualCoercionAcceptance => "incoming",
            PriorEqualCoercionAcceptance => "original",
            _ => operation,
        }));
        var source = new IdentitySource(original);
        var binding = new Binding(nameof(IdentitySource.Value)) { Source = source, Mode = BindingMode.OneWay };
        var expression = operation == HigherAcceptance ? owner.SetTemplateBinding(IdentityElement.ValueProperty, binding) : BindingOperations.SetBinding(owner, IdentityElement.ValueProperty, binding);
        var coercers = new List<object?>();
        var comparisons = new List<object?>();
        owner.Coercing = candidate =>
        {
            coercers.Add(candidate);
            originalState.Comparing = () =>
            {
                comparisons.Add(original);
                AcceptPostwriteSource(owner, operation, nested);
            };
            object lower = new IdentityValue(new("lower"));
            owner.SetLower(lower);
            return candidate;
        };
        source.Value = incoming;
        expression.UpdateTarget();
        var expected = operation is "hidden" or EqualCoercionAcceptance ? incoming : nested;
        await Check(coercers.Count == 1 && comparisons.Count == 1, "Both the main coercer and actual Core comparison must execute exactly once.");
        await Check(ReferenceEquals(owner.GetValue(IdentityElement.ValueProperty), expected), "Only a hidden identity-preserving source can leave the higher main phase valid.");
        await CheckPostwriteRaw(owner, expression, operation, incoming, nested);
        owner.CoerceValue(IdentityElement.ValueProperty);
        await Check(
            ReferenceEquals(owner.GetValue(IdentityElement.ValueProperty), operation is DistinctAcceptance or PriorEqualCoercionAcceptance ? incoming : expected),
            "Explicit refresh must reveal late raw values while preserving current or higher source winners.");
    }

    /// <summary>Checks raw ownership independently of effective ownership.</summary>
    /// <param name="owner">The target.</param>
    /// <param name="expression">The installed expression.</param>
    /// <param name="operation">The accepted source operation.</param>
    /// <param name="incoming">The expression raw candidate.</param>
    /// <param name="nested">The accepted nested identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckPostwriteRaw(IdentityElement owner, BindingExpressionBase expression, string operation, object incoming, object nested)
    {
        var expected = operation switch
        {
            HigherAcceptance => DependencyProperty.UnsetValue,
            LocalAcceptance => nested,
            _ => incoming,
        };
        var rawPreserved = operation == HigherAcceptance
            ? !owner.HasLocalValue(IdentityElement.ValueProperty)
            : owner.CaptureRawSourceValues().Exists(value => ReferenceEquals(value, expected));
        await Check(rawPreserved, "Late raw admission must preserve local replacement and template layering.");
        await Check(
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(owner, IdentityElement.ValueProperty)) != (operation == LocalAcceptance),
            "Only actual local ownership replacement may retire the expression.");
    }

    /// <summary>Accepts a real nested mutation during Core equality.</summary>
    /// <param name="owner">The target.</param>
    /// <param name="operation">The accepted source kind.</param>
    /// <param name="nested">The independently observed nested identity.</param>
    private static void AcceptPostwriteSource(IdentityElement owner, string operation, object nested)
    {
        if (operation == LocalAcceptance)
        {
            owner.SetValue(IdentityElement.ValueProperty, nested);
        }
        else if (operation == "current")
        {
            owner.SetCurrentValue(IdentityElement.ValueProperty, nested);
        }
        else if (operation == HigherAcceptance)
        {
            owner.SetHigher(nested);
        }
        else
        {
            if (operation is DistinctAcceptance or EqualCoercionAcceptance or PriorEqualCoercionAcceptance)
            {
                owner.Coercing = _ => nested;
            }

            object trigger = new IdentityValue(new("trigger"));
            owner.SetHiddenTrigger(trigger);
        }
    }

    /// <summary>Declares native value equality while retaining the mutable callback state.</summary>
    /// <param name="state">The application payload state.</param>
    private readonly struct IdentityValue(IdentityPayload? state) : IEquatable<IdentityValue>
    {
        /// <summary>Gets the retained application state.</summary>
        internal IdentityPayload? State { get; } = state;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is IdentityValue other && Equals(other);

        /// <inheritdoc/>
        public bool Equals(IdentityValue other) => State is null ? other.State is null : State.Equals(other.State);

        /// <inheritdoc/>
        public override int GetHashCode() => State?.GetHashCode() ?? 0;
    }

    /// <summary>Provides real raw layers and metadata coercion.</summary>
    private sealed class IdentityElement : FrameworkElement
    {
        /// <summary>Identifies the actual bound payload.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "PostwriteIdentityValue",
            typeof(IdentityValue),
            typeof(IdentityElement),
            new(default(IdentityValue), null, static (owner, value) => ((IdentityElement)owner).Coerce(value)));

        /// <summary>Gets or sets one-shot metadata coercion.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Accepts a hidden style value.</summary>
        /// <param name="value">The style value.</param>
        internal void SetLower(object value) => SetStyleValue(ValueProperty, value);

        /// <summary>Accepts a hidden trigger value.</summary>
        /// <param name="value">The trigger value.</param>
        internal void SetHiddenTrigger(object value) => SetStyleTriggerValue(ValueProperty, value);

        /// <summary>Accepts a higher template trigger value.</summary>
        /// <param name="value">The higher value.</param>
        internal void SetHigher(object value) => SetParentTemplateTriggerValue(ValueProperty, value);

        /// <summary>Consumes one callback before nested work.</summary>
        /// <param name="value">The candidate.</param>
        /// <returns>The application result.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }
    }

    /// <summary>Provides explicit source transfer without event retries.</summary>
    /// <param name="value">The initial source.</param>
    private sealed class IdentitySource(object value)
    {
        /// <summary>Gets or sets the actual source payload.</summary>
        public object Value { get; set; } = value;
    }

    /// <summary>Retains mutable application state for declared value equality.</summary>
    /// <param name="group">The equality group independent of identity.</param>
    private sealed class IdentityPayload(string group)
    {
        /// <summary>Gets the value equality group.</summary>
        internal string Group { get; } = group;

        /// <summary>Gets or sets one-shot comparison reentry.</summary>
        internal Action? Comparing { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            var callback = Comparing;
            Comparing = null;
            callback?.Invoke();
            return obj is IdentityPayload payload && payload.Group == Group;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Group);
    }
}
