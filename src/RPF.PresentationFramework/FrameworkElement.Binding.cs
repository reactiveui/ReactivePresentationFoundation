// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element behavior.</summary>
public partial class FrameworkElement
{
    /// <summary>The number of active bindings snapshotted locally without allocating.</summary>
    private const int BindingSnapshotCapacity = 8;

    /// <inheritdoc/>
    internal override IDisposable? BeginPreparedTargetPublication(DependencyProperty property, object? value, object publicationIdentity) =>
        _bindings.TryGetValue(property, out var binding) && binding is Data.BindingExpression expression
            ? expression.BeginInitialTargetProposal(value, publicationIdentity) ?? expression.BeginSourceOnlyTargetProposal(value, publicationIdentity)
            : base.BeginPreparedTargetPublication(property, value, publicationIdentity);

    /// <summary>Captures locally attached dependency-property binding identities before retirement callbacks.</summary>
    /// <returns>The independent list of locally bound dependency properties.</returns>
    internal List<DependencyProperty> GetLocalBindingProperties()
    {
        VerifyAccess();
        var properties = new List<DependencyProperty>();
        foreach (var pair in _bindings)
        {
            if (pair.Key is DependencyProperty property && pair.Value is { IsTemplate: false, IsDetached: false })
            {
                properties.Add(property);
            }
        }

        return properties;
    }

    /// <inheritdoc/>
    internal override Expression? ReadProjectedLocalExpression(DependencyProperty property) =>
        base.ReadProjectedLocalExpression(property) ??
        (_bindings.GetValueOrDefault(property) is { IsTemplate: false } binding ? binding : null);

    /// <inheritdoc/>
    internal override void AcceptPreparedExpressionIdentity(DependencyProperty property, Expression expression)
    {
        if (expression is not Data.BindingExpressionBase binding || !ReferenceEquals(binding.Target, this) || !ReferenceEquals(binding.TargetProperty, property))
        {
            return;
        }

        _bindings[property] = binding;
    }

    /// <inheritdoc/>
    internal override Dictionary<DependencyProperty, Expression>? CaptureProjectedLocalExpressions()
    {
        Dictionary<DependencyProperty, Expression>? expressions = null;
        foreach (var pair in _bindings)
        {
            if (pair.Key is DependencyProperty property && pair.Value is { IsTemplate: false } binding &&
                base.ReadProjectedLocalExpression(property) is null)
            {
                (expressions ??= [])[property] = binding;
            }
        }

        return expressions;
    }

    /// <summary>Reports current local expressions independently of whether their latest request produced a value.</summary>
    /// <param name="property">The dependency property identity.</param>
    /// <returns>Whether a local binding or local dynamic resource owns the property.</returns>
    internal override bool HasLocalExpression(DependencyProperty property) =>
        base.HasLocalExpression(property) ||
        (_bindings.TryGetValue(property, out var binding) && binding is { IsTemplate: false, IsDetached: false });

    /// <summary>Supersedes only an expression whose origin is affected by an accepted target write.</summary>
    /// <param name="property">The changed property identity.</param>
    /// <param name="priority">The changed value layer.</param>
    /// <param name="changesBaseValue">Whether the request changes a precedence layer.</param>
    internal override void InvalidateExpressionValueRequest(DependencyProperty property, ExpressionValuePriority priority, bool changesBaseValue = true)
    {
        base.InvalidateExpressionValueRequest(property, priority, changesBaseValue);
        if (!_bindings.TryGetValue(property, out var binding) || binding is null)
        {
            return;
        }

        var origin = binding.IsTemplate ? ExpressionValuePriority.Template : ExpressionValuePriority.Local;
        if (!changesBaseValue || priority < origin)
        {
            binding.InvalidateEffectiveValueRequest();
        }
        else if (priority == origin)
        {
            binding.InvalidateValueRequest();
        }
    }

    /// <summary>Retires a failed candidate while retaining the first observable error.</summary>
    /// <param name="expression">The failed candidate.</param>
    /// <param name="failure">The original or first cleanup error.</param>
    private static void RetireBinding(Data.BindingExpressionBase? expression, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            expression?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Resolves a named target to its dependency property or CLR metadata.</summary>
    /// <param name="property">The CLR property name.</param>
    /// <returns>The canonical target identity.</returns>
    private object ResolveBindingProperty(string property)
    {
        var type = GetType();
        var clrProperty = RPF.RuntimeTypeRegistry.GetPublicProperty(type, property) ??
            throw new InvalidOperationException($"Binding target '{property}' does not exist.");
        return (object?)Data.BindingValueObserver.FindDependencyProperty(type, property) ?? clrProperty;
    }

    /// <summary>Assigns a binding after resolving a named target.</summary>
    /// <param name="property">The CLR property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <param name="templateBinding">Whether the expression represents a TemplateBinding extension.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpression SetNamedBinding(string property, Data.Binding binding, bool template, bool templateBinding = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentNullException.ThrowIfNull(binding);
        binding.SealDefinition();
        VerifyAccess();
        var key = ResolveBindingProperty(property);
        if (key is DependencyProperty dependencyProperty)
        {
            return SetDependencyBinding(dependencyProperty, binding, template, templateBinding);
        }

        ReserveBinding(key);
        try
        {
            return (Data.BindingExpression)AdmitBinding(
                key,
                new Data.BindingExpression(this, (Reflection.PropertyInfo)key, binding, template) { IsTemplateBinding = templateBinding });
        }
        catch
        {
            CancelBindingReservation(key);
            throw;
        }
    }

    /// <summary>Assigns a binding definition after resolving a named dependency-property target.</summary>
    /// <param name="property">The CLR property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpressionBase SetNamedBindingBase(string property, Data.BindingBase binding, bool template)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentNullException.ThrowIfNull(binding);
        VerifyAccess();
        var key = ResolveBindingProperty(property);
        if (key is not DependencyProperty dependencyProperty)
        {
            throw new NotSupportedException("Composite bindings require a dependency-property target.");
        }

        return SetDependencyBinding(dependencyProperty, binding, template);
    }

    /// <summary>Assigns a binding while retaining dependency property identity.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <param name="templateBinding">Whether the expression represents a TemplateBinding extension.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpression SetDependencyBinding(DependencyProperty property, Data.Binding binding, bool template, bool templateBinding = false)
    {
        var expression = SetDependencyBinding(property, (Data.BindingBase)binding, template);
        expression.IsTemplateBinding = templateBinding;
        return (Data.BindingExpression)expression;
    }

    /// <summary>Assigns a binding definition while retaining dependency property identity.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="template">Whether the expression supplies a template value.</param>
    /// <returns>The active expression.</returns>
    private Data.BindingExpressionBase SetDependencyBinding(DependencyProperty property, Data.BindingBase binding, bool template)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(binding);
        VerifyAccess();
        if (property.ReadOnly || property.GetMetadata(GetType()) is FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            throw new ArgumentException("The target dependency property does not permit data binding.", nameof(property));
        }

        binding.ValidateForTarget(this, property);

        ReserveBinding(property);
        try
        {
            var expression = binding.CreateExpression(this, property, template);
            return AdmitBinding(property, expression);
        }
        catch
        {
            CancelBindingReservation(property);
            throw;
        }
    }

    /// <summary>Routes a resource or template-binding expression to its owning layer.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value was an expression handled here.</returns>
    private bool TrySetMarkupExpression(DependencyProperty property, object? value)
    {
        if (value is ResourceReferenceExpression)
        {
            SetResourceReferenceValue(property, value);
            return true;
        }

        if (value is not TemplateBindingExpression templateBinding)
        {
            return false;
        }

        _ = SetTemplateBinding(property, templateBinding.TemplateBindingExtension.CreateBinding(), true);
        return true;
    }

    /// <summary>Recognizes a generic markup consumer's already installed expression before value validation.</summary>
    /// <param name="property">The consumer's target property.</param>
    /// <param name="value">The supplied markup value.</param>
    /// <returns>Whether the owned active expression has already supplied the value.</returns>
    private bool TryAcceptBindingExpression(DependencyProperty property, object? value)
    {
        if (value is not Expression)
        {
            return false;
        }

        if (value is Data.BindingExpressionBase { IsDetached: false } expression && ReferenceEquals(expression.Target, this)
            && ReferenceEquals(expression.TargetProperty, property) && ReferenceEquals(_bindings.GetValueOrDefault(property), expression))
        {
            return true;
        }

        throw new ArgumentException("The expression is not the current binding for this target and property.", nameof(value));
    }

    /// <summary>Reserves one property before application-owned retirement or source construction can reenter.</summary>
    /// <param name="property">The attachment's canonical property identity.</param>
    private void ReserveBinding(object property)
    {
        var previous = _bindings.GetValueOrDefault(property);
        _bindings[property] = null;
        try
        {
            previous?.Dispose();
        }
        catch
        {
            CancelBindingReservation(property);
            throw;
        }

        if (IsBindingReserved(property))
        {
            return;
        }

        throw new InvalidOperationException("Binding attachment was superseded during the previous expression's retirement.");
    }

    /// <summary>Publishes a constructed candidate only while its per-property reservation remains current.</summary>
    /// <param name="property">The canonical target identity.</param>
    /// <param name="expression">The real candidate and its owned source observer.</param>
    /// <returns>The attached expression, or its retired candidate when a construction callback superseded it.</returns>
    private Data.BindingExpressionBase AdmitBinding(object property, Data.BindingExpressionBase expression)
    {
        if (!IsBindingReserved(property))
        {
            expression.Dispose();
            return expression;
        }

        _bindings[property] = expression;
        try
        {
            expression.RefreshExpression();
            expression.RefreshBindingGroupMembership();
        }
        catch (Exception exception)
        {
            if (expression is Data.BindingExpression { RetainsFailedVisualAttachment: true } &&
                ReferenceEquals(_bindings.GetValueOrDefault(property), expression))
            {
                throw;
            }

            if (ReferenceEquals(_bindings.GetValueOrDefault(property), expression))
            {
                _ = _bindings.Remove(property);
            }

            var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
            RetireBinding(expression, ref failure);
            original.Throw();
        }

        return expression;
    }

    /// <summary>Reports whether synchronous callbacks have left this property's reservation untouched.</summary>
    /// <param name="property">The canonical target identity.</param>
    /// <returns>Whether an unpublished reservation remains.</returns>
    private bool IsBindingReserved(object property) => _bindings.TryGetValue(property, out var current) && current is null;

    /// <summary>Removes only an unpublished reservation after construction failure.</summary>
    /// <param name="property">The canonical target identity.</param>
    private void CancelBindingReservation(object property)
    {
        if (!IsBindingReserved(property))
        {
            return;
        }

        _ = _bindings.Remove(property);
    }

    /// <summary>Detaches a binding without clearing its target value.</summary>
    /// <param name="property">The canonical target identity.</param>
    private void RemoveBinding(object property)
    {
        if (!_bindings.Remove(property, out var expression))
        {
            return;
        }

        expression?.Dispose();
    }

    /// <summary>Validates a local replacement before retiring its one-way binding.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="value">The requested local value.</param>
    /// <returns>Whether a captured one-way binding handled the request.</returns>
    private bool TryReplaceValidatedBinding(DependencyProperty property, object? value)
    {
        var replaced = _bindings.GetValueOrDefault(property);
        if (replaced is not { IsTemplate: false, PreservesTargetAssignment: false })
        {
            return false;
        }

        ValidateLocalValueRequest(property, value);
        if (!ReferenceEquals(_bindings.GetValueOrDefault(property), replaced))
        {
            return true;
        }

        RemoveBinding(property);
        if (ReferenceEquals(property, StyleProperty))
        {
            SetLocalStyle(value, true);
        }
        else
        {
            SetValidatedLocalValue(property, value);
        }

        return true;
    }

    /// <summary>Applies an assignment while preserving the binding's target layer.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="value">The requested local value.</param>
    /// <returns>Whether a source-writing binding handled the assignment.</returns>
    private bool TrySetBoundValue(DependencyProperty property, object? value)
    {
        if (TryReplaceValidatedBinding(property, value))
        {
            return true;
        }

        if (_bindings.TryGetValue(property, out var binding) && binding is { IsTemplate: false, PreservesTargetAssignment: true })
        {
            SetCurrentValue(property, value);
            return true;
        }

        if (binding?.IsTemplate == true)
        {
            return false;
        }

        RemoveBinding(property);
        return false;
    }

    /// <summary>Retains GC-tracked expression references across reentrant refresh callbacks.</summary>
    [Runtime.CompilerServices.InlineArray(BindingSnapshotCapacity)]
    private struct BindingSnapshot
    {
        /// <summary>Gets or sets the first slot supplying the inline array's sole backing field.</summary>
        internal Data.BindingExpressionBase? First { readonly get; set; }
    }
}
